using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 게임 마지막: 아누비스 심판을 통과하면 처음 시작한 발굴 현장(Prologue_Dig)으로 돌아와 끝남
// 흐름: 아누비스 형판 -> GameEpilogue.Begin() -> 검은 화면 + 문구 -> Prologue_Dig
//       -> (발굴 현장 오프닝 연출, 목표 안내는 끄고) 해 질 녘 자막
//       -> [수정] 스핑크스 앞에서처럼 눈꺼풀이 깜빡이며 뜸 (뿌옇다가 또렷해짐)
//       -> 처음에 빠졌던 발굴 구덩이(B구역 줄 친 곳) 안에 엎드려 있음, 손에 마아트의 깃털, 옆에 큐브
//       -> 일어나서 깃털과 큐브를 봄 -> 주인공 대사, 무전 -> "끝" 자막 -> 타이틀
// 발굴 현장 씬 파일은 건드리지 않음: 씬이 열릴 때 이 코드가 오프닝 감독(DigSiteDirector)을 끄고 에필로그를 대신 돌림
// 테스트: 아무 씬에서나 Play 중 GameEpilogue.Begin(null)
public class GameEpilogue : MonoBehaviour
{
    public const string SceneName = "Prologue_Dig";
    public const string FlagDone = "F_GAME_CLEAR";
    private const string TitleScene = "Title";

    [Header("깨어나는 곳 (Prologue_Dig 발굴 구덩이: 줄 x 18.5~25.5, y 2~7 가운데)")]
    [SerializeField] private Vector2 wakePoint = new Vector2(22.1f, 4.4f);
    [SerializeField] private Vector2 cubeOffset = new Vector2(0.85f, -0.2f);   // 손 옆에 놓인 큐브
    [Range(0.3f, 1.5f)] [SerializeField] private float featherScale = 0.8f; // [추가] 깃털 크기 (마아트의 깃털 16x33 그림 기준)
    [SerializeField] private Vector2 featherOffset = new Vector2(0.3f, -0.25f); // 손에 든 깃털 (서 있을 때 기준) [수정] 모자 옆에 떠 보여서 손 높이로 내림
    [SerializeField, Min(1f)] private float wakeZoom = 3.2f;

    private Transform player;
    private SpriteRenderer feather, cube, cubeGlow;

    private static bool pending;

    // ================= 밖에서 부름 =================
    public static void Begin(TMP_FontAsset font)
    {
        if (!Application.CanStreamedLevelBeLoaded(SceneName))
        {
            Debug.LogError($"[GameEpilogue] '{SceneName}' 씬이 Build Profiles 씬 목록에 없음");
            return;
        }
        pending = true;
        if (GameManager.Instance != null && !GameManager.Instance.HasFlag(FlagDone)) GameManager.Instance.SetFlag(FlagDone);
        Debug.Log("[GameEpilogue] 마지막 심판 통과 -> 발굴 현장으로");
        if (font == null) font = BastetMuralViewer.FindKoreanFont(); // [수정] 글꼴이 비면 문구가 네모로 깨짐 -> 한글 글꼴을 찾음
        AnubisSceneFader.Begin(SceneName, "여섯 면이 모두 채워진 큐브가 눈부시게 빛난다...", font, 1.6f, 1.4f, 0.1f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 새 씬의 Awake 뒤, Start 전에 불림 -> 오프닝 감독을 끄면 오프닝 연출이 시작되지 않음
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!pending || scene.name != SceneName) return;
        pending = false;
        try
        {
            foreach (var d in FindObjectsByType<DigSiteDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None)) d.enabled = false;
            foreach (var c in FindObjectsByType<DigIntroCutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            new GameObject("GameEpilogue").AddComponent<GameEpilogue>();
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameEpilogue] 준비 오류: {e}");
        }
    }

    // ================= 에필로그 =================
    private IEnumerator Start()
    {
        ScreenFader.SetBlack();
        yield return null;
        var hint = GameObject.Find("ControlsHintUI (자동)"); // 처음 시작용 조작 안내는 숨김
        if (hint != null) hint.SetActive(false);

        Cine.Begin(false);
        GameAudio.Music("bgm_prologue_desert", 2f);
        yield return Prepare();

        yield return TitleCardUI.Show("기자 고원 남쪽, 발굴 캠프", "발굴 48일째, 해 질 녘", 2.4f);
        yield return OpenEyes();
        yield return Cine.Say("나", "...으.", "여기는... 모래 냄새. 캠프의 B구역 구덩이?");
        yield return GetUp();
        yield return LookAtTreasures();

        yield return Cine.Say("무전 (탐사대장)", "치직... 캠프, 들리나? 어제 폭풍 뒤로 연락이 끊겨서 걱정했다. 뭐 좀 찾았나?");
        yield return Cine.Say("나", "...네. 아주 오래된 이야기 하나를 찾았어요.");

        yield return new WaitForSeconds(0.6f);
        yield return ScreenFader.FadeOut(2f);
        Cine.End();
        yield return TitleCardUI.Show("파라오 큐브", "끝 - 플레이해 주셔서 감사합니다", 4f);
        Debug.Log("[GameEpilogue] 끝 -> 타이틀");
        GameAudio.StopMusic(1.5f);
        if (Application.CanStreamedLevelBeLoaded(TitleScene)) MenuFader.LoadScene(TitleScene);
        else Debug.LogWarning("[GameEpilogue] Title 씬이 씬 목록에 없어 여기서 멈춤");
    }

    // 검은 화면 뒤에서: 눈 감김 + 뿌옇게, 플레이어를 구덩이로 옮겨 엎드리게, 깃털과 큐브 놓기, 카메라 가까이
    private IEnumerator Prepare()
    {
        try
        {
            EyelidUI.SetClosed();
            DreamFX.SetHaze(1f);
        }
        catch (Exception e) { Debug.LogError($"[GameEpilogue] 눈꺼풀 준비 오류: {e}"); }

        player = CineActor.Player();
        if (player != null)
        {
            CineActor.Place(player, player.GetComponent<Rigidbody2D>(), wakePoint);
            yield return CineActor.Look(player, Vector2.up); // 등이 보이게 (엎드림)
            CineActor.LieDown(player, true);
        }
        else Debug.LogWarning("[GameEpilogue] 플레이어를 못 찾음 (태그 Player)");

        try
        {
            MakeProps();
            CineCamera.Focus(wakePoint + Vector2.up * 0.3f);
            CineCamera.Zoom(wakeZoom, 0.01f);
            CineCamera.SnapZoom();
        }
        catch (Exception e) { Debug.LogError($"[GameEpilogue] 소품 준비 오류: {e}"); }
        Debug.Log($"[GameEpilogue] 구덩이 {wakePoint}에서 엎드린 채 깨어남");
    }

    // 손에 든 깃털 (몸 그림을 따라 같이 눕고 일어남) + 옆에 놓인 큐브 (금빛으로 숨쉬듯 빛남)
    private void MakeProps()
    {
        SpriteRenderer body = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
        string layer = body != null ? body.sortingLayerName : "Default";
        int order = body != null ? body.sortingOrder : 0;

        Sprite featherArt = Resources.Load<Sprite>("Ending/End_Feather");
        Sprite cubeArt = Resources.Load<Sprite>("Ending/End_Cube");
        if (featherArt == null || cubeArt == null) Debug.LogWarning("[GameEpilogue] Resources/Ending/End_Feather, End_Cube 그림 없음 -> Tools/AnubisArt/epilogue_props.py");

        if (body != null && featherArt != null)
        {
            feather = new GameObject("EndFeather").AddComponent<SpriteRenderer>();
            feather.sprite = featherArt;
            feather.transform.SetParent(body.transform, false);              // 눕힌 몸을 따라 같이 돎
            feather.transform.localPosition = featherOffset / Mathf.Max(0.01f, body.transform.lossyScale.y);
            feather.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            feather.transform.localScale = Vector3.one * featherScale / Mathf.Max(0.01f, body.transform.lossyScale.y); // [수정] 새 깃털 그림(16x33)이 커서 줄임
            feather.sortingLayerName = layer;
            feather.sortingOrder = order + 1;
        }

        if (cubeArt != null)
        {
            cube = new GameObject("EndCube").AddComponent<SpriteRenderer>();
            cube.sprite = cubeArt;
            cube.transform.position = wakePoint + cubeOffset;
            cube.sortingLayerName = layer;
            cube.sortingOrder = order;
            cubeGlow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            cubeGlow.sprite = FxSprites.Soft;
            cubeGlow.transform.SetParent(cube.transform, false);
            cubeGlow.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            cubeGlow.transform.localScale = Vector3.one * 1.4f;
            cubeGlow.color = new Color(1f, 0.8f, 0.35f, 0.35f);
            cubeGlow.sortingLayerName = layer;
            cubeGlow.sortingOrder = order - 1;
            cube.gameObject.AddComponent<YSortHint>(); // 앞뒤 정렬은 발밑 높이로 (플레이어와 같이)
        }
    }

    private void Update()
    {
        if (cubeGlow == null) return; // 큐브가 숨쉬듯 빛남
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f);
        cubeGlow.color = new Color(1f, 0.8f, 0.35f, 0.2f + 0.3f * k);
    }

    // 스핑크스 앞에서 깨어날 때와 같은 눈꺼풀: 반쯤 떴다 감고, 더 떴다 감고, 다 뜸. 깜빡일수록 또렷해짐
    private IEnumerator OpenEyes()
    {
        yield return ScreenFader.FadeIn(0.01f);
        yield return new WaitForSeconds(0.5f);
        yield return EyelidUI.OpenTo(0.25f, 0.9f);
        yield return EyelidUI.OpenTo(0f, 0.3f);
        yield return new WaitForSeconds(0.4f);

        StartCoroutine(DreamFX.HazeTo(0.55f, 1.2f));
        yield return EyelidUI.OpenTo(0.6f, 0.8f);
        yield return EyelidUI.OpenTo(0.08f, 0.2f);

        StartCoroutine(DreamFX.HazeTo(0f, 1.6f));
        yield return EyelidUI.OpenTo(1f, 1.1f);
        EyelidUI.Hide();
    }

    // 엎드렸다가 일어나 앉고 -> 섬
    private IEnumerator GetUp()
    {
        if (player == null) yield break;
        yield return CineActor.Jitter(player, 0.4f, 0.03f);
        yield return new WaitForSeconds(0.3f);
        GameAudio.Play("sfx_step_sand_1", 0.6f, 0.8f);
        yield return CineActor.StandUp(player, 0.8f);
        CineCamera.Zoom(4.2f, 1f);
        yield return CineActor.Look(player, Vector2.down);
        yield return EmoteBalloonUI.Show(player, "...", 1f);
    }

    private IEnumerator LookAtTreasures()
    {
        yield return Cine.Say("나", "모래폭풍에 구덩이로 빠졌었지. 그럼 지금까지 꾼 게 전부 꿈...?",
            "...아니야. 손에 이게 있어. 하얀 깃털. 마아트의 깃털이야.");
        if (cube != null && player != null)
        {
            yield return CineActor.Look(player, Vector2.right);
            yield return EmoteBalloonUI.Show(player, "!", 0.8f);
            CineCamera.Focus((Vector2)cube.transform.position + Vector2.up * 0.4f);
            GameAudio.Play("sfx_dream_shimmer", 0.7f, 0.9f);
            yield return new WaitForSeconds(0.8f);
        }
        yield return Cine.Say("나",
            "그리고 큐브. 여섯 면이 모두 채워져 있어.",
            "라, 바스테트, 토트, 호루스, 소베크... 그리고 아누비스의 저울.",
            "멈춰 있던 태양의 배가 다시 떠올랐겠지. 고마워요, 여섯 신이여.");
        if (player != null) CineCamera.Focus((Vector2)player.position + Vector2.up * 0.4f);
    }
}
