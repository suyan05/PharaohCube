using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 게임 마지막: 아누비스 심판을 통과하면 처음 시작한 발굴 현장(Prologue_Dig)으로 돌아와 끝남
// 흐름: 아누비스 형판 -> GameEpilogue.Begin() -> 검은 화면 + 문구 -> Prologue_Dig
//       -> (발굴 현장 오프닝 연출, 목표 안내는 끄고) 해 질 녘 자막 -> 주인공 대사 -> "끝" 자막 -> 타이틀
// 발굴 현장 씬 파일은 건드리지 않음: 씬이 열릴 때 이 코드가 오프닝 감독(DigSiteDirector)을 끄고 에필로그를 대신 돌림
// 테스트: 아무 씬에서나 Play 중 GameEpilogue.Begin(null)
public class GameEpilogue : MonoBehaviour
{
    public const string SceneName = "Prologue_Dig";
    public const string FlagDone = "F_GAME_CLEAR";
    private const string TitleScene = "Title";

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
        Transform player = CineActor.Player();
        if (player != null) CineCamera.Focus(player.position);
        CineCamera.Zoom(4.5f, 0.1f);
        GameAudio.Music("bgm_prologue_desert", 2f);

        yield return TitleCardUI.Show("기자 고원 남쪽, 발굴 캠프", "발굴 48일째, 해 질 녘", 2.4f);
        yield return ScreenFader.FadeIn(2f);
        yield return new WaitForSeconds(0.8f);
        if (player != null) yield return EmoteBalloonUI.Show(player, "...", 1.2f);

        yield return Cine.Say("나",
            "...여기는, 캠프?",
            "B구역 구덩이 앞이야. 모래폭풍에 쓰러져서 꿈이라도 꾼 걸까.",
            "라, 바스테트, 토트, 호루스, 소베크... 그리고 아누비스의 저울.");
        yield return new WaitForSeconds(0.5f);
        yield return Cine.Say("나",
            "아니야. 손에 이게 있어. 여섯 면이 모두 채워진 큐브.",
            "멈춰 있던 태양의 배가 다시 떠올랐겠지. 고마워요, 여섯 신이여.");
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
}
