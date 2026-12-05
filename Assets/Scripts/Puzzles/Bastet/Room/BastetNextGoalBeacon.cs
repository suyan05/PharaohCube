using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 바스테트 방 "지금 갈 곳" 길잡이 (아누비스 다음 제단 길잡이와 같은 표시)
// - 방이 어두워 입구 비석, 봉인석, 석상을 찾기 어렵다는 플레이 테스트 결과 반영
// - 지금 목표: (홀 벽화 4장을 본 뒤) 입구 비석(읽기 전) > B1 > B5 순서에서 아직 풀지 않은 첫 퍼즐
//   봉인석(BastetRoomGate)이 닫혀 있고 넣을 아이템을 가지고 있으면 봉인석, 아니면 그 퍼즐을 시작하는 석상/제단
// - 가까이 가면 표시를 숨김 (석상 앞에서 걷는 퍼즐을 푸는 동안 가리지 않게)
// 붙이는 곳: 없음 (BastetRoomProgress가 있는 씬이 열리면 자동으로 생김)
public class BastetNextGoalBeacon : AnubisNextAltarBeacon
{
    private BastetRoomProgress progress;
    private BastetRoomGate[] gates = new BastetRoomGate[0];
    private BastetPuzzleStarter[] starters = new BastetPuzzleStarter[0];
    private BastetAltarInteractable[] altarsB = new BastetAltarInteractable[0];
    private BastetClueStele hallStele;
    private BastetMural[] murals = new BastetMural[0];
    private bool scanned;

    // ================= 자동 생성 =================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void HookBastet()
    {
        SceneManager.sceneLoaded -= OnBastetSceneLoaded;
        SceneManager.sceneLoaded += OnBastetSceneLoaded;
        TrySpawnBastet();
    }

    private static void OnBastetSceneLoaded(Scene s, LoadSceneMode m) => TrySpawnBastet();

    private static void TrySpawnBastet()
    {
        if (FindFirstObjectByType<BastetRoomProgress>() == null) return; // 바스테트 방이 아님
        SpawnIfMissing<BastetNextGoalBeacon>("BastetNextGoalBeacon");
    }

    // ================= 목표 고르기 =================
    private void Scan()
    {
        if (scanned) return;
        scanned = true;
        progress = FindFirstObjectByType<BastetRoomProgress>();
        gates = FindObjectsByType<BastetRoomGate>(FindObjectsSortMode.None);
        starters = FindObjectsByType<BastetPuzzleStarter>(FindObjectsSortMode.None);
        altarsB = FindObjectsByType<BastetAltarInteractable>(FindObjectsSortMode.None);
        murals = FindObjectsByType<BastetMural>(FindObjectsSortMode.None);
        foreach (BastetClueStele s in FindObjectsByType<BastetClueStele>(FindObjectsSortMode.None))
            if (s.ClueId == "BASTET_HALL") hallStele = s;
    }

    private static bool HasFlag(string f) => !string.IsNullOrEmpty(f) && GameManager.Instance != null && GameManager.Instance.HasFlag(f);
    private static bool HasItem(string id) => !string.IsNullOrEmpty(id) && ItemInventory.Instance != null && ItemInventory.Instance.Has(id);

    protected override Transform FindTarget()
    {
        Scan();
        // 0) 가운데 홀 벽화 4장 (처음 목표): 벽화마다 "!"가 떠 있고 한 복도에 모여 있어서 길잡이는 쉼
        if (murals.Length > 0 && !HasFlag(BastetStoryIds.FlagMuralsAll)) return null;
        // 1) 입구 비석
        if (!HasFlag(BastetItemIds.FlagHallRead)) return hallStele != null ? hallStele.transform : null;
        if (progress == null) return null;

        // 2) 아직 풀지 않은 첫 퍼즐
        for (int i = 0; i < progress.Count; i++)
        {
            PuzzleBase p = progress.PuzzleAt(i);
            if (p == null) continue;
            string flag = progress.FlagAt(i);
            if (p.IsCleared || HasFlag(flag)) continue;

            // 그 방 봉인석이 닫혀 있고, 넣을 아이템을 가지고 있으면 봉인석
            foreach (BastetRoomGate g in gates)
                if (g != null && !g.IsOpen && g.ClearFlag == flag && HasItem(g.RequiredItemId)) return g.transform;

            // 아니면 퍼즐을 시작하는 석상 / 제단
            foreach (BastetPuzzleStarter s in starters) if (s != null && s.Target == p) return s.transform;
            foreach (BastetAltarInteractable a in altarsB) if (a != null && a.TargetPuzzle == p) return a.transform;
            return p.transform;
        }
        return null; // 모두 끝남
    }
}
