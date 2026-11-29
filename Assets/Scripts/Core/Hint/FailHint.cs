using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 3번 틀리면 힌트 (라, 호루스, 토트의 메인 + 서브 퍼즐 공용)
// - 같은 퍼즐에서 3번 틀릴 때마다 케프리 힌트 상자가 뜸: 1단계(방향) -> 2단계(규칙) -> 3단계(거의 정답)
// - PuzzleBase 퍼즐(라 P1/P4/P5, 호루스 H2/H4/H5 등)은 OnFail을 알아서 듣고, 아닌 퍼즐은 FailHint.Report("키")를 부름
// - 퍼즐에 원래 힌트(IPuzzleHintProvider, 밤 힌트 버튼)가 있으면 그 힌트(그림)도 같이 켬
// - 성공하면 그 퍼즐의 틀린 횟수는 0으로
// - 라/호루스/토트 씬에서만 스스로 생김 (팀원 방은 AnimalHint를 씀 -> 건드리지 않음)
public class FailHint : MonoBehaviour
{
    public const int FailsPerHint = 3;
    private static readonly string[] MyScenes = { "_Ra", "Horus", "Thoth" };

    private static FailHint instance;
    private readonly Dictionary<string, int> fails = new Dictionary<string, int>();
    private readonly HashSet<PuzzleBase> hooked = new HashSet<PuzzleBase>();

    // ================= 밖에서 부르는 곳 =================
    // PuzzleBase가 아닌 퍼즐이 틀렸을 때 (키 = FailHintTexts에 있는 이름)
    public static void Report(string key)
    {
        if (instance == null) Create();
        if (instance != null) instance.CountFail(key, null);
    }

    // 퍼즐을 풀었을 때 (틀린 횟수 초기화)
    public static void Solved(string key)
    {
        if (instance != null) instance.fails.Remove(key);
    }

    public static int FailCount(string key)
    {
        int n;
        return instance != null && instance.fails.TryGetValue(key, out n) ? n : 0;
    }

    // ================= 자동 생성 =================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (IsMyScene(SceneManager.GetActiveScene().name)) Create();
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && IsMyScene(s.name)) Create();
    }

    private static bool IsMyScene(string scene)
    {
        foreach (string k in MyScenes) if (!string.IsNullOrEmpty(scene) && scene.Contains(k)) return true;
        return false;
    }

    private static void Create()
    {
        if (instance != null) return;
        instance = new GameObject("FailHint (자동)").AddComponent<FailHint>();
    }

    private void OnDestroy()
    {
        hooked.Clear(); // 퍼즐과 이 오브젝트는 같은 씬에서 같이 사라짐 (따로 떼지 않아도 됨)
        if (instance == this) instance = null;
    }

    // ================= PuzzleBase 퍼즐 찾아서 듣기 =================
    private IEnumerator Start()
    {
        HookAll();
        yield return new WaitForSeconds(1.5f); // 실행 중에 생기는 퍼즐(라 부트스트랩 등)도 잡음
        HookAll();
    }

    private void HookAll()
    {
        try
        {
            foreach (PuzzleBase p in FindObjectsByType<PuzzleBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string key = p.GetType().Name;
                if (hooked.Contains(p) || !FailHintTexts.Has(key)) continue;
                hooked.Add(p);
                PuzzleBase captured = p;
                p.OnFail += () => CountFail(key, captured);
                p.OnSuccess += () => fails.Remove(key);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[FailHint] 퍼즐 찾기 오류: {e}");
        }
    }

    // ================= 틀림 세기 -> 3번마다 힌트 =================
    private void CountFail(string key, PuzzleBase puzzle)
    {
        try
        {
            int n;
            fails.TryGetValue(key, out n);
            n++;
            fails[key] = n;
            Debug.Log($"[FailHint] {key} 틀림 {n}번");
            if (n % FailsPerHint != 0) return;
            int stage = Mathf.Min(n / FailsPerHint - 1, 2);
            FailHintToast.Show(stage, BuildText(key, puzzle, stage));
        }
        catch (Exception e)
        {
            Debug.LogError($"[FailHint] 힌트 오류 ({key}): {e}");
        }
    }

    // 퍼즐 자체 힌트(그림)를 켤 수 있으면 같이 켜고, 글은 표에서
    private static string BuildText(string key, PuzzleBase puzzle, int stage)
    {
        string text = FailHintTexts.Get(key, stage, puzzle);
        var provider = puzzle as IPuzzleHintProvider;
        if (provider == null || !provider.HintAvailable) return text;
        string own = provider.RequestHint();
        return string.IsNullOrEmpty(own) ? text : text + "\n" + own;
    }
}
