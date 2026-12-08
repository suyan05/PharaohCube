using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// [추가] 아누비스 걷는 시험 감독 (씬에 하나, Managers 아래 "AnubisTrialDirector")
// - 씬 시작: 문제 세트를 무작위로 고름 (가/나/다) + 방 양피지 글을 세트에 맞게 바꿈
// - 메인 통과: 토트 대사 -> F_ANUBIS_MAIN_DONE -> 아누비스 공개 컷(GodRevealCut) -> 자칼 형판 -> [추가] 발굴 현장 엔딩(GameEpilogue)
// - 메인 실패: 암무트가 어둠에서 나와 플레이어에게 다가옴
//   부적이 있으면 (토트의 석판 -> 소베크의 이빨 -> 호루스의 축복 순서로 하나) 부적이 부서지며 시간이 되감김
//     -> 모든 판이 다음 세트. 토트의 석판: 서브 보상 유지, 메인만 다시 / 다른 부적: 서브 보상 회수, A1부터 다시
//   부적이 없으면 암무트가 플레이어를 삼키고 -> 방 전체를 삼키고 -> 플레이어는 미라가 됨 -> E: 아누비스의 방 처음부터
// - 부적은 부서지기 전까지 원래 효과 그대로: 호루스 = 저울 무게 합계, 소베크 = 실수 1번 더, 토트 = 서브 초기화 1번 막기
public class AnubisTrialDirector : MonoBehaviour
{
    [Header("시험 판")]
    [SerializeField] private AnubisTrialBoard mainBoard;
    [SerializeField] private AnubisTrialBoard[] subBoards = new AnubisTrialBoard[4];
    [SerializeField] private AnubisTrialArt art;

    [Header("부활 위치")]
    [Tooltip("서브부터 다시 할 때 돌아갈 곳 (A1 앞, Respawn_A1)")]
    [SerializeField] private Transform hubRespawn;

    [Header("세트")]
    [Tooltip("켜면 새로 들어올 때마다 무작위 세트, 끄면 항상 '가'부터")]
    [SerializeField] private bool randomStart = true;

    [Header("보상")]
    [SerializeField] private string plateItemId = "PLATE_ANUBIS";
    [SerializeField] private int illustrationIndex = 5; // GodIllustration: 5 아누비스

    [Header("암무트 연출")]
    [Tooltip("암무트 크기 (유닛, 가로)")]
    [Range(1f, 6f)] [SerializeField] private float ammitSize = 3.2f;
    [Tooltip("방을 삼키는 시간 (초)")]
    [Range(1f, 8f)] [SerializeField] private float devourTime = 3.5f;

    // 부적 사용 순서 (앞에 있는 것부터 부서짐)
    private static readonly string[] AmuletOrder = { AnubisSecondChance.ThothTablet, AnubisSecondChance.SobekTooth, AnubisSecondChance.HorusBlessing };

    private bool running;
    private bool forceNoAmulet; // [추가] 치트 실패 엔딩: 부적이 있어도 쓰지 않음

    // [추가] 다른 방에서 "클리어 실패 엔딩" 치트를 누르면 이 씬을 불러온 뒤 바로 실패 엔딩
    public static bool PendingFailCheat;

    private void Awake()
    {
        AnubisTrialState.Begin(randomStart);
    }

    private void Start()
    {
        if (mainBoard != null)
        {
            mainBoard.Failed += HandleMainFailed;
            mainBoard.Cleared += HandleMainCleared;
        }
        AnubisTrialState.Changed += ApplyScrollTexts;
        StartCoroutine(LateScrollTexts());
        if (PendingFailCheat)
        {
            PendingFailCheat = false;
            StartCoroutine(LateFailCheat());
        }
    }

    private IEnumerator LateFailCheat()
    {
        yield return new WaitForSecondsRealtime(1.2f); // 씬 시작 연출, 페이드가 끝난 뒤
        CheatFailEnding();
    }

    private void OnDestroy()
    {
        if (mainBoard != null)
        {
            mainBoard.Failed -= HandleMainFailed;
            mainBoard.Cleared -= HandleMainCleared;
        }
        AnubisTrialState.Changed -= ApplyScrollTexts;
    }

    // 예전 퍼즐 변형 관리(AnubisVariantManager)가 Start에서 양피지 글을 바꾸므로 한 프레임 뒤에 덮어씀
    private IEnumerator LateScrollTexts()
    {
        yield return null;
        ApplyScrollTexts();
    }

    private void ApplyScrollTexts()
    {
        foreach (AnubisTrialBoard b in AllBoards())
        {
            if (b == null || b.Data == null || string.IsNullOrEmpty(b.Data.ScrollId)) continue;
            AnubisTrialVariant v = b.Data.GetVariant(AnubisTrialState.SetIndex);
            if (v != null && !string.IsNullOrEmpty(v.scrollText)) AnubisVariantManager.SetScrollText(b.Data.ScrollId, v.scrollText);
        }
    }

    private IEnumerable<AnubisTrialBoard> AllBoards()
    {
        if (subBoards != null) foreach (var b in subBoards) if (b != null) yield return b;
        if (mainBoard != null) yield return mainBoard;
    }

    // ================= 메인 통과 =================
    private void HandleMainCleared(AnubisTrialBoard board)
    {
        if (running) return;
        StartCoroutine(ClearRoutine(board));
    }

    private IEnumerator ClearRoutine(AnubisTrialBoard board)
    {
        running = true;
        if (board != null)
        {
            Cine.Begin(true);
            CineCamera.Focus(board.LeverWorld);
            yield return Cine.Wait(0.8f);
            yield return Cine.Say("토트", "기록하노라. 심장과 깃털이 꼭 같다.");
            Cine.End();
        }

        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.HasFlag(AnubisObjectiveGuide.FlagMainDone)) gm.SetFlag(AnubisObjectiveGuide.FlagMainDone);

        if (board != null) yield return board.ExitRoutine(true);
        yield return new WaitForSecondsRealtime(0.8f);
        // [수정] 라의 엔딩처럼: 일러스트 + 왼쪽 위 "심판의 신, 아누비스 / 저승의 안내자" + 아래 대사창 (잘리지 않음)
        yield return GodRevealCut.Play(illustrationIndex,
            "다섯 시험을 모두 지났구나. 시간의 차례를 알고, 의식을 지키고, 이름을 잃지 않았다.",
            "가문의 별을 잇고, 갈라진 길을 하나로 이었다. 그대의 심장은 깃털처럼 가볍다.",
            "마지막 형판을 가져가라. 아알루의 갈대밭이 그대를 기다린다.");
        AnubisToast.Show("심판을 통과했다! 영혼이 아알루로 향한다.", 4f);
        if (ItemInventory.Instance != null && !ItemInventory.Instance.Has(plateItemId))
        {
            bool closed = false;
            ItemPopup.Grant(plateItemId, () => closed = true);
            while (!closed) yield return null;
        }
        // [추가] 마지막 형판은 중앙 홀로 돌아가지 않고 이 자리에서 큐브에 끼움 (여섯 면 완성)
        yield return new WaitForSecondsRealtime(0.4f);
        yield return HallCubeInsert.PlayRemote(5, art != null ? art.font : null);
        // [추가] 마지막 신전 -> 처음 시작한 발굴 현장으로 돌아가 게임 끝 (GameEpilogue)
        yield return new WaitForSecondsRealtime(0.8f);
        GameEpilogue.Begin(art != null ? art.font : null);
        running = false;
    }

    // [추가] 치트 (설정 > 치트키 > 모든 메인 완료 / F7): 메인을 푼 것과 똑같이 연출 -> 형판 -> 발굴 현장 엔딩
    //  - 메인 판 안이면 판 통과 연출부터, 밖이면 아누비스 공개 컷부터
    public void CheatClearMain()
    {
        if (running) return;
        if (mainBoard != null && mainBoard.IsActive) { mainBoard.CheatClear(); return; }
        Debug.Log("[AnubisTrialDirector] 치트: 메인 통과 연출", this);
        StartCoroutine(ClearRoutine(null));
    }

    // [추가] 치트 (설정 > 치트키 > 클리어 실패 엔딩): 부적이 있어도 쓰지 않고 암무트 -> 1인칭 삼킴 -> 신전 삼킴 -> 미라
    public void CheatFailEnding()
    {
        if (running) return;
        Debug.Log("[AnubisTrialDirector] 치트: 실패 엔딩", this);
        forceNoAmulet = true;
        StartCoroutine(FailRoutine(mainBoard, "치트: 심장이 깃털보다 무겁다."));
    }

    // 판 안이면 판 위 플레이어, 밖이면 실제 플레이어 위치
    private static Vector3 PlayerPos(AnubisTrialBoard board)
    {
        if (board != null && board.IsActive) return board.PlayerWorld;
        var pc = FindAnyObjectByType<PlayerController2D>();
        return pc != null ? pc.transform.position : Vector3.zero;
    }

    private static void HidePlayer(AnubisTrialBoard board)
    {
        if (board != null && board.IsActive) { board.SetPlayerVisible(false); return; }
        var pc = FindAnyObjectByType<PlayerController2D>();
        if (pc == null) return;
        foreach (var sr in pc.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
    }

    // ================= 메인 실패 =================
    private void HandleMainFailed(AnubisTrialBoard board, string reason)
    {
        if (running) return;
        StartCoroutine(FailRoutine(board, reason));
    }

    private IEnumerator FailRoutine(AnubisTrialBoard board, string reason)
    {
        running = true;
        Cine.Begin(false); // [수정] 실패 엔딩은 건너뛰기 없음 -> 오른쪽 위 작은 "E: 넘기기 ESC 길게: 건너뛰기" 글자(뭉개져 보임)가 안 나옴
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = PlayerPos(board);
        CineCamera.Focus(p);
        CineCamera.Zoom(4.2f, 0.8f);
        GameAudio.Play("sfx_rumble", 0.9f, 0.7f);
        hud.Caption(reason, new Color(1f, 0.6f, 0.5f));
        yield return CineCamera.Rumble(1.2f, 0.02f, 0.12f);

        // ---- 암무트 등장: 왼쪽 어둠에서 걸어 나옴 ----
        SpriteRenderer ammit = MakeAmmit(p + new Vector3(-6f, 0.4f, 0f));
        yield return MoveAmmit(ammit, p + new Vector3(-1.9f, 0.4f, 0f), 1.6f);
        hud.Caption("암무트: 심장을 먹는 자가 입을 벌린다.", new Color(1f, 0.55f, 0.45f));
        yield return OpenMouth(ammit, 0.8f);

        string amulet = forceNoAmulet ? null : FirstAmulet();
        forceNoAmulet = false;
        if (amulet != null)
        {
            yield return ReviveRoutine(board, ammit, amulet);
        }
        else
        {
            yield return DevourRoutine(board, ammit);
            yield break; // 씬을 다시 불러옴
        }
        running = false;
    }

    private static string FirstAmulet()
    {
        foreach (string id in AmuletOrder) if (AnubisSecondChance.Has(id)) return id;
        return null;
    }

    private static string AmuletName(string id)
    {
        if (id == AnubisSecondChance.ThothTablet) return "토트의 석판";
        if (id == AnubisSecondChance.SobekTooth) return "소베크의 이빨";
        if (id == AnubisSecondChance.HorusBlessing) return "호루스의 축복";
        return id;
    }

    // ---- 부적으로 부활 ----
    private IEnumerator ReviveRoutine(AnubisTrialBoard board, SpriteRenderer ammit, string amulet)
    {
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = board.PlayerWorld;

        // 부적이 떠올라 빛나다 부서짐
        SpriteRenderer charm = MakeIcon(amulet, p + new Vector3(0f, 1.2f, 0f));
        GameAudio.Play("sfx_th_chime", 0.9f, 0.8f);
        hud.Caption($"{AmuletName(amulet)}이(가) 빛난다!", new Color(1f, 0.92f, 0.6f));
        yield return Pulse(charm, 1.0f);
        GameAudio.Play("sfx_th_snap", 1f, 0.9f);
        CineCamera.Shake(0.4f, 0.15f);
        if (ItemInventory.Instance != null) ItemInventory.Instance.Consume(amulet);
        Debug.Log($"[AnubisTrialDirector] 부적 사용: {AmuletName(amulet)}");

        // 흰 번쩍임 + 암무트가 물러남 + 시간 되감기
        yield return hud.FadeCover(new Color(1f, 1f, 1f, 0.95f), 0.25f);
        if (charm != null) Destroy(charm.gameObject);
        StartCoroutine(MoveAmmit(ammit, ammit.transform.position + new Vector3(-6f, 0f, 0f), 1.2f));
        hud.Caption("부적이 부서지며 시간이 되감긴다...", Color.white);
        yield return new WaitForSecondsRealtime(1.0f);

        bool keepSubs = amulet == AnubisSecondChance.ThothTablet;
        AnubisTrialState.NextAttempt(); // 모든 판이 다음 세트로 (메인은 아래에서 다시 그림)
        board.ResetAttempt();

        if (keepSubs)
        {
            board.RestartInPlace();
        }
        else
        {
            TakeBackRewards();
            board.DetachNow(false, false);
            MovePlayer(hubRespawn != null ? hubRespawn.position : (board.ReturnPoint != null ? board.ReturnPoint.position : p));
        }
        if (ammit != null) Destroy(ammit.gameObject);
        CineCamera.Release();
        hud.Caption("", Color.white);
        yield return hud.FadeCover(new Color(1f, 1f, 1f, 0f), 0.6f);

        if (keepSubs)
            yield return Cine.Say("토트", "내가 기록을 고쳐 적었다. 네 시험에서 얻은 보물은 그대로 두마.", $"심판의 문양은 바뀌었다. 세트 {AnubisTrialState.SetLabel}. 다시 저울 앞에 서라.");
        else
            yield return Cine.Say("아누비스", "부적이 너를 한 번 살렸다. 그러나 시험의 문양은 모두 바뀌었다.", $"세트 {AnubisTrialState.SetLabel}. 첫 번째 시험부터 다시 증명하라.");
        Cine.End();
        AnubisToast.Show(RemainLine(), 4f);
    }

    private static string RemainLine()
    {
        int n = 0;
        foreach (string id in AmuletOrder) if (AnubisSecondChance.Has(id)) n++;
        return n > 0 ? $"남은 부적 {n}개. 실패하면 하나씩 부서진다." : "남은 부적이 없다. 이번 심판에 실패하면 되돌릴 수 없다.";
    }

    private void TakeBackRewards()
    {
        if (ItemInventory.Instance == null) return;
        foreach (AnubisTrialBoard b in subBoards)
        {
            if (b == null || b.Data == null) continue;
            string id = b.Data.RewardItemId;
            if (!string.IsNullOrEmpty(id) && ItemInventory.Instance.Has(id)) ItemInventory.Instance.Consume(id); // -> 제단 잠금, 석문이 다시 잠김
        }
        // [추가] A5 착시 갈림길 보상도 회수 (보드가 아니라 subBoards에 없음)
        if (ItemInventory.Instance.Has(AnubisItemIds.PathKey)) ItemInventory.Instance.Consume(AnubisItemIds.PathKey);
    }

    // ---- 부적 없음: 삼켜지고 미라가 됨 ----
    // [수정] 1) 1인칭: 어둠 속 두 눈 -> 턱이 화면 위아래를 덮음 -> 콱! (화면이 크게 흔들리고 암전)
    //        2) 신전을 한 입씩 물어뜯음: 물 때마다 콱 + 크게 흔들리며 그 둘레가 사라짐
    //        3) 미라: 관 앞에서 붕대가 발끝부터 감기고 -> 미라 그림으로 바뀌고 -> 관 뚜껑이 닫힘
    private IEnumerator DevourRoutine(AnubisTrialBoard board, SpriteRenderer ammit)
    {
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = PlayerPos(board);
        Sprite playerSprite = CapturePlayerSprite(board, out Vector3 playerScale);
        Debug.Log("[AnubisTrialDirector] 부적 없음 -> 1인칭 삼킴 연출 시작");

        // 1) 1인칭으로 삼켜짐
        hud.Caption("지킬 부적이 없다...", new Color(1f, 0.5f, 0.4f));
        CineCamera.Focus(p);
        CineCamera.Zoom(2.2f, 0.6f); // 플레이어 눈높이로 바짝
        yield return FirstPersonDevour(hud);
        HidePlayer(board);
        if (ammit != null) Destroy(ammit.gameObject);

        // 2) 방 전체를 한 입씩 삼킴
        if (board != null) board.DetachNow(false, false);
        TakeBackRewards(); // 처음부터 다시 하도록 서브 보상도 사라짐
        Camera cam = Camera.main;
        Vector3 center = CineCamera.MapCenter(Vector3.zero);
        CineCamera.Focus(center);
        CineCamera.Zoom(CineCamera.WideSize(1f, 12f), 0.05f);
        CineCamera.SnapZoom();
        if (cam != null) cam.backgroundColor = Color.black;
        yield return new WaitForSecondsRealtime(0.3f);
        SpriteRenderer big = MakeAmmit(center);
        big.transform.localScale *= 2.4f;
        big.sortingOrder = 200;
        CloseOverlay(0.4f);
        hud.Caption("암무트가 신전을 물어뜯는다.", new Color(1f, 0.55f, 0.45f));
        yield return DevourMap(center, big);

        // 3) 어둠 속에 남은 것: 관 앞의 미라
        yield return hud.FadeCover(Color.black, 0.6f);
        if (big != null) Destroy(big.gameObject);
        Vector3 tomb = center + new Vector3(0f, -400f, 0f); // 아무것도 없는 곳
        // [수정] 관 윗부분이 잘리던 문제: 카메라 범위(방 경계)를 관 가운데에 맞추고, 관 키에 맞춰 넓게 봄
        //        (예전: 범위 가운데가 관 발밑이라 카메라가 아래로 붙어 관 위가 화면 밖)
        float coffinH = playerSprite != null ? playerSprite.bounds.size.y * Mathf.Abs(playerScale.y) * 1.45f : 2.6f;
        float viewSize = Mathf.Max(2.4f, coffinH * 0.95f);
        Vector3 view = tomb + new Vector3(0f, coffinH * 0.5f - viewSize * 0.15f, 0f); // 아래 자막 자리만큼 관을 살짝 위로
        var follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.SetRoomBounds(new Bounds(view, new Vector3(2f, 2f, 1f)));
        Debug.Log($"[AnubisTrialDirector] 미라 화면: 관 높이 {coffinH:0.00}, 카메라 크기 {viewSize:0.00}");
        CineCamera.Focus(view);
        CineCamera.Zoom(viewSize, 0.05f);
        CineCamera.SnapZoom();
        if (follow != null) follow.SnapToTarget();
        hud.Caption("", Color.white);
        yield return MummyRoutine(hud, playerSprite, playerScale, tomb);

        hud.Caption("심장이 깃털보다 무거웠다.\n당신은 미라가 되어 영원히 두아트를 떠돈다.\n\n<size=70%>E: 아누비스의 방 처음부터</size>", new Color(0.95f, 0.88f, 0.7f));
        while (!Input.GetKeyDown(KeyCode.E) && !Input.GetKeyDown(KeyCode.Return)) yield return null;
        yield return hud.FadeCover(Color.black, 0.6f);
        Cine.End();
        Debug.Log("[AnubisTrialDirector] 미라 엔딩 -> 아누비스 방을 처음부터");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ================= [추가] 1인칭 삼킴 (화면 UI) =================
    private const string EndingPath = "Anubis/Ending/";
    [Header("[추가] 실패 엔딩 1인칭")]
    [Tooltip("턱이 열린 채 멈춰 있는 시간 (초)")]
    [Range(0.2f, 2f)] [SerializeField] private float jawHold = 0.7f;
    [Tooltip("턱이 닫힐 때 흔들림 세기")]
    [Range(0.1f, 1f)] [SerializeField] private float chompShake = 0.45f;

    private GameObject overlay;
    private Image throat, fade;
    private RectTransform jawTop, jawBottom, eyes;

    private void BuildOverlay()
    {
        if (overlay != null) return;
        overlay = new GameObject("AmmitFirstPerson", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 44; // 자막(AnubisTrialHud 45) 바로 아래
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        overlay.AddComponent<CanvasFitWhole>(); // 어떤 화면 비율이든 위아래 턱이 다 보이게
        var root = (RectTransform)overlay.transform;

        throat = UIImage(root, "Throat", null, new Color(0.22f, 0.02f, 0.03f, 0f));
        Stretch(throat.rectTransform, 1.4f);
        eyes = UIImage(root, "Eyes", Resources.Load<Sprite>(EndingPath + "Ammit_Eyes"), Color.white).rectTransform;
        eyes.sizeDelta = new Vector2(720f, 220f);
        eyes.anchoredPosition = new Vector2(0f, 120f);
        jawTop = Jaw(root, "JawTop", "Ammit_JawTop", 1f);
        jawBottom = Jaw(root, "JawBottom", "Ammit_JawBottom", -1f);
        fade = UIImage(root, "Fade", null, new Color(0f, 0f, 0f, 0f));
        Stretch(fade.rectTransform, 1.4f);
    }

    private RectTransform Jaw(RectTransform root, string name, string sprite, float side)
    {
        Image img = UIImage(root, name, Resources.Load<Sprite>(EndingPath + sprite), Color.white);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, side > 0 ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, side > 0 ? 0f : 1f); // 화면 밖에 붙어 있다가 안으로 내려옴/올라옴
        rt.sizeDelta = new Vector2(2600f, 2600f * 60f / 160f); // 그림 비율 그대로 (160x60)
        rt.anchoredPosition = Vector2.zero;
        if (img.sprite == null) img.color = new Color(0.2f, 0.25f, 0.12f); // 그림이 없으면 색 판
        return rt;
    }

    private static Image UIImage(RectTransform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.preserveAspect = false;
        return img;
    }

    private static void Stretch(RectTransform rt, float over)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = new Vector2(1920f * (over - 1f), 1080f * (over - 1f)); // 흔들려도 가장자리가 안 보이게 조금 크게
    }

    private IEnumerator FirstPersonDevour(AnubisTrialHud hud)
    {
        BuildOverlay();
        overlay.SetActive(true);
        float jawH = jawTop.sizeDelta.y;

        // (1) 어둠이 덮이고 두 눈이 다가옴
        GameAudio.Play("sfx_ammit_growl", 1f);
        eyes.localScale = Vector3.one * 0.4f;
        SetAlpha(eyes, 0f);
        for (float t = 0f; t < 1.3f; t += Time.unscaledDeltaTime)
        {
            float k = t / 1.3f;
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(0f, 0.85f, k));
            SetAlpha(eyes, Mathf.Clamp01(k * 2f));
            eyes.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.6f, k * k);
            yield return null;
        }

        // (2) 턱이 화면 위아래에서 들어와 입이 쩍 벌어짐 (눈은 위로 사라짐)
        hud.Caption("암무트의 입이 눈앞을 덮는다.", new Color(1f, 0.5f, 0.4f));
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            jawTop.anchoredPosition = new Vector2(0f, -jawH * 0.62f * k);
            jawBottom.anchoredPosition = new Vector2(0f, jawH * 0.62f * k);
            throat.color = new Color(0.22f, 0.02f, 0.03f, k);
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.85f, 0f, k));
            eyes.anchoredPosition = new Vector2(0f, 120f + 600f * k);
            yield return null;
        }
        CineCamera.Shake(jawHold, 0.05f);
        yield return new WaitForSecondsRealtime(jawHold);

        // (3) 콱! 턱이 닫히며 크게 흔들리고 암전
        float closed = jawH * 0.5f + 1080f * 0.5f * 0.5f; // 화면 가운데에서 이빨이 맞물리는 위치
        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.12f;
            jawTop.anchoredPosition = new Vector2(0f, Mathf.Lerp(-jawH * 0.62f, -closed, k));
            jawBottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(jawH * 0.62f, closed, k));
            yield return null;
        }
        jawTop.anchoredPosition = new Vector2(0f, -closed);
        jawBottom.anchoredPosition = new Vector2(0f, closed);
        GameAudio.Play("sfx_ammit_chomp", 1f);
        CineCamera.Shake(0.7f, chompShake);
        StartCoroutine(ShakeOverlay(0.5f, 40f));
        yield return new WaitForSecondsRealtime(0.25f);
        fade.color = Color.black;
        hud.Caption("", Color.white);
        yield return new WaitForSecondsRealtime(0.7f);
        Debug.Log("[AnubisTrialDirector] 1인칭 삼킴 끝 -> 신전 삼키기");
    }

    // 화면 UI 자체도 흔들기 (카메라 흔들림은 UI에 안 먹으므로)
    private IEnumerator ShakeOverlay(float time, float px)
    {
        var root = (RectTransform)overlay.transform;
        var kids = new List<RectTransform>();
        foreach (RectTransform k in root) kids.Add(k);
        var basePos = new List<Vector2>();
        foreach (var k in kids) basePos.Add(k.anchoredPosition);
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float a = px * (1f - t / time);
            Vector2 o = new Vector2(Random.Range(-a, a), Random.Range(-a, a));
            for (int i = 0; i < kids.Count; i++) kids[i].anchoredPosition = basePos[i] + o;
            yield return null;
        }
        for (int i = 0; i < kids.Count; i++) kids[i].anchoredPosition = basePos[i];
    }

    private static void SetAlpha(RectTransform rt, float a)
    {
        var img = rt.GetComponent<Image>();
        if (img != null) { Color c = img.color; c.a = a; img.color = c; }
    }

    // 1인칭 화면을 걷어 냄 (검은 화면 -> 신전)
    private void CloseOverlay(float time)
    {
        if (overlay == null) return;
        StartCoroutine(CloseOverlayRoutine(time));
    }

    private IEnumerator CloseOverlayRoutine(float time)
    {
        jawTop.anchoredPosition = jawBottom.anchoredPosition = Vector2.zero;
        throat.color = Color.clear;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0f, 0f, 0f, 1f - t / time);
            yield return null;
        }
        overlay.SetActive(false);
    }

    // [수정] 신전을 한 입씩: 물 때마다 콱 소리 + 큰 흔들림 + 그 둘레가 한꺼번에 사라짐
    [Tooltip("신전을 몇 입에 삼키는지")]
    [Range(3, 12)] [SerializeField] private int devourBites = 7;

    private IEnumerator DevourMap(Vector3 center, SpriteRenderer keep)
    {
        var tiles = new List<(Tilemap map, Vector3Int cell, float dist)>();
        foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            BoundsInt b = tm.cellBounds;
            foreach (Vector3Int c in b.allPositionsWithin)
            {
                if (!tm.HasTile(c)) continue;
                float d = Vector2.Distance(tm.GetCellCenterWorld(c), center);
                tiles.Add((tm, c, d));
            }
        }
        tiles.Sort((a, b) => a.dist.CompareTo(b.dist));

        var sprites = new List<(SpriteRenderer sr, float dist)>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr == keep || !sr.enabled) continue;
            sprites.Add((sr, Vector2.Distance(sr.transform.position, center)));
        }
        sprites.Sort((a, b) => a.dist.CompareTo(b.dist));
        var lights = new List<Light2D>(FindObjectsByType<Light2D>(FindObjectsSortMode.None));

        float maxD = 1f;
        if (tiles.Count > 0) maxD = Mathf.Max(maxD, tiles[tiles.Count - 1].dist);
        if (sprites.Count > 0) maxD = Mathf.Max(maxD, Mathf.Min(sprites[sprites.Count - 1].dist, maxD + 5f));

        int ti = 0, si = 0;
        float bite = Mathf.Max(0.3f, devourTime / Mathf.Max(1, devourBites));
        Vector3 baseScale = keep != null ? keep.transform.localScale : Vector3.one;
        for (int n = 1; n <= devourBites; n++)
        {
            // 입을 벌렸다가 (크게)
            if (keep != null) StartCoroutine(OpenMouth(keep, bite * 0.5f));
            for (float t = 0f; t < bite * 0.6f; t += Time.deltaTime)
            {
                if (keep != null) keep.transform.localScale = baseScale * (1f + 0.15f * (t / (bite * 0.6f)));
                yield return null;
            }
            // 콱! 이번 고리까지 한꺼번에 사라짐
            float r = maxD * n / devourBites + 0.5f;
            while (ti < tiles.Count && tiles[ti].dist <= r) { if (tiles[ti].map != null) tiles[ti].map.SetTile(tiles[ti].cell, null); ti++; }
            while (si < sprites.Count && sprites[si].dist <= r) { if (sprites[si].sr != null) sprites[si].sr.enabled = false; si++; }
            foreach (Light2D l in lights)
                if (l != null && l.enabled && Vector2.Distance(l.transform.position, center) <= r) l.enabled = false;
            if (keep != null) keep.transform.localScale = baseScale;
            GameAudio.Play("sfx_ammit_chomp", 0.9f, Random.Range(0.85f, 1.1f));
            CineCamera.Shake(0.35f, 0.25f + 0.05f * n);
            Debug.Log($"[AnubisTrialDirector] 신전 물어뜯기 {n}/{devourBites} (반지름 {r:0.#})");
            yield return new WaitForSeconds(bite * 0.4f);
        }
        for (; ti < tiles.Count; ti++) if (tiles[ti].map != null) tiles[ti].map.SetTile(tiles[ti].cell, null);
        for (; si < sprites.Count; si++) if (sprites[si].sr != null) sprites[si].sr.enabled = false;
        CineCamera.Shake(0.8f, 0.6f);
        GameAudio.Play("sfx_ammit_growl", 0.8f, 0.8f);
        yield return new WaitForSeconds(0.8f);
    }

    // ================= 그림 도우미 =================
    private SpriteRenderer MakeAmmit(Vector3 pos)
    {
        var go = new GameObject("Ammit");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AnubisTrialArt.Pick(art != null ? art.ammitIdle : null, 0) ?? AnubisTrialArt.Circle;
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 20; // 어둠보다 위
        if (sr.sprite == AnubisTrialArt.Circle) sr.color = new Color(0.55f, 0.4f, 0.25f);
        Vector2 s = sr.sprite.bounds.size;
        float k = ammitSize / Mathf.Max(0.01f, s.x);
        go.transform.localScale = new Vector3(k, k, 1f);
        return sr;
    }

    private IEnumerator MoveAmmit(SpriteRenderer a, Vector3 to, float time)
    {
        if (a == null) yield break;
        Vector3 from = a.transform.position;
        a.flipX = to.x > from.x; // 그림이 왼쪽을 보고 있음 -> 오른쪽으로 갈 때 뒤집기
        float t = 0f;
        int frame = 0;
        float frameT = 0f;
        while (t < time && a != null)
        {
            t += Time.deltaTime;
            frameT += Time.deltaTime;
            a.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            if (frameT > 0.18f && art != null && art.ammitMove != null && art.ammitMove.Length > 0)
            {
                frameT = 0f;
                frame++;
                a.sprite = art.ammitMove[frame % art.ammitMove.Length];
            }
            yield return null;
        }
    }

    private IEnumerator OpenMouth(SpriteRenderer a, float time)
    {
        if (a == null) yield break;
        Sprite[] frames = art != null ? art.ammitOpen : null;
        if (frames == null || frames.Length == 0) { yield return new WaitForSeconds(time); yield break; }
        float t = 0f;
        int i = 0;
        while (t < time && a != null)
        {
            a.sprite = frames[Mathf.Min(i, frames.Length - 1)];
            i++;
            yield return new WaitForSeconds(0.2f);
            t += 0.2f;
        }
    }

    private SpriteRenderer MakeIcon(string itemId, Vector3 pos)
    {
        Sprite icon = null;
        if (ItemCatalog.Main != null && ItemCatalog.Main.TryGet(itemId, out ItemDefinition def)) icon = def.icon;
        var go = new GameObject("Amulet");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = icon != null ? icon : AnubisTrialArt.Circle;
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 30;
        if (icon == null) sr.color = new Color(1f, 0.85f, 0.4f);
        AnubisTrialArt.Fit(sr, 0.9f);
        return sr;
    }

    private static IEnumerator Pulse(SpriteRenderer sr, float time)
    {
        if (sr == null) yield break;
        Vector3 baseScale = sr.transform.localScale;
        float t = 0f;
        while (t < time && sr != null)
        {
            t += Time.deltaTime;
            float k = 1f + 0.25f * Mathf.Sin(t * 14f) * (t / time);
            sr.transform.localScale = baseScale * k;
            sr.transform.position += new Vector3(0f, Time.deltaTime * 0.3f, 0f);
            yield return null;
        }
    }

    private static Sprite CapturePlayerSprite(AnubisTrialBoard board, out Vector3 scale)
    {
        scale = Vector3.one;
        var pc = FindAnyObjectByType<PlayerController2D>();
        if (pc == null) return null;
        SpriteRenderer best = null;
        foreach (var sr in pc.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null) continue;
            if (best == null || sr.sprite.bounds.size.sqrMagnitude > best.sprite.bounds.size.sqrMagnitude) best = sr;
        }
        if (best == null) return null;
        scale = best.transform.lossyScale;
        return best.sprite;
    }

    // ================= [수정] 미라 연출 =================
    // 관(안쪽) 앞에 플레이어가 서 있음 -> 붕대 띠가 발끝부터 한 줄씩 감김 (플레이어 윤곽 안에만)
    // -> 미라 그림으로 바뀌며 눈이 붉게 빛남 -> 관 뚜껑이 옆에서 밀려와 닫힘 (쿵 + 흔들림)
    private IEnumerator MummyRoutine(AnubisTrialHud hud, Sprite body, Vector3 scale, Vector3 pos)
    {
        Sprite open = Resources.Load<Sprite>(EndingPath + "Anubis_Coffin_Open");
        Sprite lid = Resources.Load<Sprite>(EndingPath + "Anubis_Coffin_Lid");
        Sprite mummyArt = Resources.Load<Sprite>(EndingPath + "Anubis_Mummy");

        // 플레이어 (발밑 기준으로 관 안에 세움)
        Sprite s = body != null ? body : AnubisTrialArt.Circle;
        float playerH = s.bounds.size.y * Mathf.Abs(scale.y);
        SpriteRenderer coffin = WorldSprite("Coffin", open, pos, 30, playerH * 1.45f); // 관은 사람보다 조금 크게
        var playerGo = new GameObject("DoomedPlayer");
        playerGo.transform.position = pos + new Vector3(0f, 0.25f, 0f);
        playerGo.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 1f);
        var pr = playerGo.AddComponent<SpriteRenderer>();
        pr.sprite = s;
        Unlit(pr, 40);
        pr.transform.position += new Vector3(0f, -s.bounds.min.y * playerGo.transform.localScale.y, 0f);
        var mask = playerGo.AddComponent<SpriteMask>();
        mask.sprite = s;

        yield return FadeHud(hud, 1.0f);
        yield return new WaitForSecondsRealtime(0.4f);

        // 붕대 띠: 발끝부터 머리까지 한 줄씩 (오른쪽에서 왼쪽으로 쓱)
        hud.Caption("붕대가 발끝부터 감겨 올라온다...", new Color(0.9f, 0.85f, 0.7f));
        GameAudio.Play("sfx_wind_gust", 0.5f, 0.8f);
        Bounds b = s.bounds;
        const int strips = 9;
        float stripH = b.size.y / strips;
        for (int i = 0; i < strips; i++)
        {
            var go = new GameObject("Bandage_" + i);
            go.transform.SetParent(playerGo.transform, false);
            var w = go.AddComponent<SpriteRenderer>();
            w.sprite = AnubisTrialArt.Square;
            w.color = i % 2 == 0 ? new Color(0.92f, 0.86f, 0.7f) : new Color(0.82f, 0.74f, 0.56f);
            Unlit(w, 41);
            w.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            float y = b.min.y + stripH * (i + 0.5f);
            Vector2 ss = w.sprite.bounds.size;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 8f : -8f); // 비스듬히 감김
            float targetX = b.size.x * 1.4f / ss.x;
            go.transform.localPosition = new Vector3(b.center.x + b.size.x, y, 0f);
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                float k = t / 0.16f;
                go.transform.localScale = new Vector3(targetX * k, stripH * 1.15f / ss.y, 1f);
                go.transform.localPosition = new Vector3(Mathf.Lerp(b.center.x + b.size.x * 0.7f, b.center.x, k), y, 0f);
                yield return null;
            }
            go.transform.localScale = new Vector3(targetX, stripH * 1.15f / ss.y, 1f);
            go.transform.localPosition = new Vector3(b.center.x, y, 0f);
            GameAudio.PlayThrottled("sfx_th_paper", 0.05f, 0.35f);
        }
        yield return new WaitForSecondsRealtime(0.3f);

        // 미라 그림으로 바뀜 (같은 키로 맞춤) + 눈이 빛남
        SpriteRenderer mummy = WorldSprite("Mummy", mummyArt, pos + new Vector3(0f, 0.25f, 0f), 42, playerH);
        Color mc = Color.white; mc.a = 0f;
        mummy.color = mc;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t / 0.8f;
            mummy.color = new Color(1f, 1f, 1f, k);
            foreach (var r in playerGo.GetComponentsInChildren<SpriteRenderer>()) { Color c = r.color; c.a = 1f - k; r.color = c; }
            yield return null;
        }
        Destroy(playerGo);
        hud.Caption("심장이 깃털보다 무거웠다.", new Color(0.95f, 0.88f, 0.7f));
        GameAudio.Play("sfx_ammit_growl", 0.4f, 1.4f);
        yield return PulseColor(mummy, new Color(1f, 0.75f, 0.7f), 0.8f);

        // 관 뚜껑이 오른쪽에서 밀려와 닫힘
        SpriteRenderer lidSr = WorldSprite("CoffinLid", lid, pos + new Vector3(3f, 0f, 0f), 45, playerH * 1.45f);
        Vector3 from = lidSr.transform.position;
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            lidSr.transform.position = Vector3.Lerp(from, pos, Mathf.SmoothStep(0f, 1f, t / 0.9f));
            yield return null;
        }
        lidSr.transform.position = pos;
        GameAudio.Play("sfx_ammit_chomp", 0.7f, 0.6f);
        CineCamera.Shake(0.5f, 0.2f);
        hud.Caption("심장이 깃털보다 무거웠다.\n당신은 미라가 되어 영원히 두아트를 떠돈다.", new Color(0.95f, 0.88f, 0.7f));
        yield return new WaitForSecondsRealtime(2.2f);
        if (coffin != null) coffin.sortingOrder = 30;
    }

    private SpriteRenderer WorldSprite(string name, Sprite sprite, Vector3 pos, int order, float height)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : AnubisTrialArt.Square;
        Unlit(sr, order);
        if (sprite == null) sr.color = new Color(0.8f, 0.65f, 0.3f);
        float h = sr.sprite.bounds.size.y;
        float k = height / Mathf.Max(0.01f, h);
        go.transform.localScale = new Vector3(k, k, 1f);
        return sr;
    }

    private void Unlit(SpriteRenderer sr, int order)
    {
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = order;
    }

    private static IEnumerator FadeHud(AnubisTrialHud hud, float time) => hud.FadeCover(new Color(0f, 0f, 0f, 0f), time);

    private static IEnumerator PulseColor(SpriteRenderer sr, Color to, float time)
    {
        for (float t = 0f; t < time && sr != null; t += Time.deltaTime)
        {
            sr.color = Color.Lerp(Color.white, to, Mathf.PingPong(t * 4f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = Color.white;
    }

    private static void MovePlayer(Vector3 pos)
    {
        var pc = FindAnyObjectByType<PlayerController2D>();
        if (pc == null) return;
        var rb = pc.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = pos;
        }
        pc.transform.position = new Vector3(pos.x, pos.y, pc.transform.position.z);
        Camera cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.SnapToTarget();
    }

    // ================= 테스트 =================
    [ContextMenu("테스트: 지금 부적 상태로 심판 실패 (Play 중, 메인 판 안에서)")]
    private void TestFail()
    {
        if (!Application.isPlaying || mainBoard == null || !mainBoard.IsActive) { Debug.Log("[AnubisTrialDirector] Play 중 메인 판에 들어간 뒤 눌러 주세요"); return; }
        HandleMainFailed(mainBoard, "테스트: 저울이 기울었다.");
    }

    [ContextMenu("테스트: 다음 세트로 (Play 중)")]
    private void TestNextSet()
    {
        if (Application.isPlaying) AnubisTrialState.NextAttempt();
    }

#if UNITY_EDITOR
    public void EditorSetup(AnubisTrialBoard main, AnubisTrialBoard[] subs, AnubisTrialArt artSet, Transform respawn)
    {
        mainBoard = main;
        subBoards = subs;
        art = artSet;
        hubRespawn = respawn;
    }
#endif
}
