using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// [추가] 치트: 지금 풀고 있는 퍼즐 하나만 바로 풀기 (F6 또는 치트키 창 "지금 퍼즐 바로 풀기")
// - 퍼즐 화면이 열려 있으면 일시 정지 메뉴가 안 열리므로 F6을 쓰면 됨 (치트키 창 버튼은 걸어 다니는 퍼즐용)
// - 찾는 순서: 아누비스 시험 판 > 소베크 착시/격자 판 > 토트 화면(책상, 달 시계, 벽화) > 마지막으로 연 퍼즐 > 풀고 있는 퍼즐 > 가장 가까운 퍼즐
// - 푸는 방법: 퍼즐에 Complete()가 있으면 그것 (연출 포함), 없으면 OnSuccessInternal() (정답 처리와 같음)
// - 각 퍼즐 스크립트는 고치지 않고 리플렉션으로 부름 (팀원 파일 충돌 방지)
public static class CheatSolvePuzzle
{
    private const float NearDistance = 6f; // 이 거리 안의 퍼즐만 "가장 가까운 퍼즐"로 봄
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void SolveCurrent()
    {
        if (!GameCheats.Enabled) return;
        string scene = SceneManager.GetActiveScene().name;
        Debug.Log($"[CheatSolvePuzzle] 지금 퍼즐 풀기 시도 ({scene})");
        try
        {
            if (TryAnubis()) return;
            if (TrySobek()) return;
            if (TryThoth()) return;
            if (TryPuzzleBase()) return;
            CheatRunner.Toast("지금 풀고 있는 퍼즐이 없습니다 (퍼즐을 연 상태에서 F6)");
        }
        catch (Exception e)
        {
            Debug.LogError($"[CheatSolvePuzzle] 오류: {e}");
            CheatRunner.Toast("퍼즐 풀기 치트 오류 (콘솔 확인)");
        }
    }

    // ================= 아누비스: 걷는 시험 판 + 실전 퍼즐 (AnubisCheats F1과 같음) =================
    private static bool TryAnubis()
    {
        foreach (AnubisTrialBoard board in UnityEngine.Object.FindObjectsByType<AnubisTrialBoard>(FindObjectsSortMode.None))
        {
            if (!board.IsActive) continue;
            board.CheatClear();
            CheatRunner.Toast($"[치트] 아누비스 시험 통과: {board.name}");
            return true;
        }
        AnubisCheats ac = UnityEngine.Object.FindFirstObjectByType<AnubisCheats>();
        if (ac != null && PuzzleOverlayFocus.IsActive && Call(ac, "SolveOpenPuzzle"))
        {
            CheatRunner.Toast("[치트] 열린 아누비스 퍼즐 풀기");
            return true;
        }
        return false;
    }

    // ================= 소베크: 착시 퍼즐 씬, 격자 판 =================
    private static bool TrySobek()
    {
        SobekIllusionFlow flow = UnityEngine.Object.FindFirstObjectByType<SobekIllusionFlow>();
        if (flow != null)
        {
            flow.CheatClearCurrent();
            CheatRunner.Toast("[치트] 소베크 지금 구역 클리어");
            return true;
        }
        foreach (SobekBoard board in UnityEngine.Object.FindObjectsByType<SobekBoard>(FindObjectsSortMode.None))
        {
            if (!board.HintActive) continue;
            if (!Call(board, "AutoSolve")) continue;
            CheatRunner.Toast($"[치트] 소베크 판 자동 진행: {board.name}");
            return true;
        }
        return false;
    }

    // ================= 토트: 열린 화면 (서기관 책상, 달 시계, 벽화 맞추기) =================
    private static bool TryThoth()
    {
        foreach (ThothPanel panel in UnityEngine.Object.FindObjectsByType<ThothPanel>(FindObjectsSortMode.None))
        {
            if (!panel.IsOpen) continue;
            if (Field<bool>(panel, "solving")) { CheatRunner.Toast("이미 풀리는 중입니다"); return true; }

            if (panel is ThothDesk)
            {
                // 거짓 기록이 놓인 칸을 골라 줌
                int[] order = Field<int[]>(panel, "order");
                for (int slot = 0; order != null && slot < order.Length; slot++)
                {
                    if (order[slot] != ThothLines.FalseRecord) continue;
                    Call(panel, "Pick", slot);
                    CheatRunner.Toast("[치트] 서기관 책상: 거짓 기록 고르기");
                    return true;
                }
            }
            else if (panel is ThothMoonDial)
            {
                StartRoutine(panel, "Solve");
                CheatRunner.Toast("[치트] 달 시계 맞추기");
                return true;
            }
            else if (panel is ThothFrescoUI)
            {
                // 9조각을 모두 제자리에 놓은 것으로 하고 완성 연출
                string fresco = Field<string>(panel, "fresco");
                if (!string.IsNullOrEmpty(fresco))
                    for (int i = 0; i < ThothFrescoData.PieceCount; i++) ThothState.Set(ThothIds.Placed(fresco, i));
                StartRoutine(panel, "Solve");
                CheatRunner.Toast("[치트] 벽화 맞추기 완성");
                return true;
            }
        }
        return false;
    }

    // ================= 공통 퍼즐 (라, 바스테트, 호루스 등 PuzzleBase) =================
    private static bool TryPuzzleBase()
    {
        PuzzleBase target = PickPuzzle();
        if (target == null) return false;
        Solve(target);
        CheatRunner.Toast($"[치트] 퍼즐 풀기: {target.name}");
        return true;
    }

    private static PuzzleBase PickPuzzle()
    {
        // 1) 마지막으로 연 퍼즐 (화면형 퍼즐)
        PuzzleBase last = PuzzleBase.LastOpened;
        if (Usable(last) && (PuzzleOverlayFocus.IsActive || Near(last, NearDistance))) return last;

        PuzzleBase[] all = UnityEngine.Object.FindObjectsByType<PuzzleBase>(FindObjectsSortMode.None);

        // 2) 지금 풀고 있다고 알려 주는 퍼즐 (걷는 퍼즐 등, IAnimalHintSource.HintActive)
        foreach (PuzzleBase p in all)
            if (Usable(p) && p is IAnimalHintSource h && h.HintActive) return p;

        // 3) 플레이어 가까이에 있는 안 푼 퍼즐
        Transform player = Player();
        if (player == null) return Usable(last) ? last : null;
        PuzzleBase best = null;
        float bestDist = NearDistance;
        foreach (PuzzleBase p in all)
        {
            if (!Usable(p) || !p.CanEnter()) continue;
            float d = Vector2.Distance(player.position, p.transform.position);
            if (d < bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    private static bool Usable(PuzzleBase p) => p != null && p.isActiveAndEnabled && !p.IsCleared;

    private static bool Near(PuzzleBase p, float dist)
    {
        Transform player = Player();
        return player != null && Vector2.Distance(player.position, p.transform.position) <= dist;
    }

    private static Transform Player()
    {
        GameObject go = GameObject.FindWithTag("Player");
        return go != null ? go.transform : null;
    }

    // Complete()가 있으면 연출까지 (호루스 등), 없으면 정답 처리
    private static void Solve(PuzzleBase p)
    {
        MethodInfo complete = FindMethod(p.GetType(), "Complete", 0);
        if (complete != null)
        {
            object r = complete.Invoke(p, null);
            if (r is IEnumerator routine) p.StartCoroutine(routine);
            return;
        }
        MethodInfo success = FindMethod(p.GetType(), "OnSuccessInternal", 0);
        if (success != null) success.Invoke(p, null);
    }

    // ================= 리플렉션 도우미 =================
    private static MethodInfo FindMethod(Type t, string name, int args)
    {
        for (; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            foreach (MethodInfo m in t.GetMethods(Any | BindingFlags.DeclaredOnly))
                if (m.Name == name && m.GetParameters().Length == args) return m;
        return null;
    }

    private static bool Call(object target, string name, params object[] args)
    {
        MethodInfo m = FindMethod(target.GetType(), name, args.Length);
        if (m == null) { Debug.LogWarning($"[CheatSolvePuzzle] {target.GetType().Name}.{name} 없음"); return false; }
        object r = m.Invoke(target, args);
        if (r is IEnumerator routine && target is MonoBehaviour mb) mb.StartCoroutine(routine);
        return true;
    }

    private static void StartRoutine(MonoBehaviour target, string name) => Call(target, name);

    private static T Field<T>(object target, string name)
    {
        for (Type t = target.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null && f.GetValue(target) is T v) return v;
        }
        return default;
    }
}

// [추가] F6 단축키 (퍼즐 화면이 열려 있어도 동작). 씬이 바뀌어도 유지
public class CheatSolvePuzzleKey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (FindFirstObjectByType<CheatSolvePuzzleKey>() != null) return; // [수정] 항상 만들고, 키는 치트가 켜졌을 때만 동작
        var go = new GameObject("CheatSolvePuzzleKey");
        DontDestroyOnLoad(go);
        go.AddComponent<CheatSolvePuzzleKey>();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (!GameCheats.Enabled) return; // [추가] 개발자 키 조합으로 켜기 전에는 꺼짐
        if (kb == null || !kb.f6Key.wasPressedThisFrame) return;
        if (CheatWindow.IsOpen) return; // 창 안에서는 버튼으로
        CheatSolvePuzzle.SolveCurrent();
    }
}
