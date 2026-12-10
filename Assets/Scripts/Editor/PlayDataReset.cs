using System.IO;
using UnityEditor;
using UnityEngine;

// [추가] 플레이 기록 초기화 (빌드 전에 "이어하기"가 남지 않게)
// 메뉴: PharaohCube > 플레이 기록 초기화
// - 이어하기 저장 파일 (persistentDataPath/pharaohcube_save.json): 에디터와 빌드가 같은 파일을 씀
// - 수첩 유물 카드 기록 (PlayerPrefs PC_ACH_*)
// - 큐브 형판 기록 (PlayerPrefs Plate_*, Face_*, FinalSealUnlocked)
// - 설정(소리, 화면, 언어)은 남김. 설정까지 지우려면 "전체 초기화"
// - 이어하기는 저장 파일만 보므로, 이것만 지우면 빌드(exe)의 시작 화면에서도 이어하기가 사라짐
// - PlayerPrefs(유물 카드, 설정)는 에디터와 빌드가 따로 저장. 빌드 쪽 유물 카드는 새 게임을 누르면 지워짐
public static class PlayDataReset
{
    private const string MenuRoot = "PharaohCube/플레이 기록 초기화/";

    // 판 기록으로 지울 PlayerPrefs 키 (설정 PC_Set_* 는 제외)
    private static readonly string[] ProgressKeys = { "PC_ACH_UNLOCKED", "PC_ACH_NEW", "FinalSealUnlocked" };
    private const int PlateCount = 6; // 형판, 큐브 면 개수 (SaveManager와 같음)

    [MenuItem(MenuRoot + "플레이 기록 지우기 (설정은 유지)", priority = 1)]
    private static void ResetProgress()
    {
        if (!EditorUtility.DisplayDialog("플레이 기록 초기화",
                "이어하기 저장, 수첩 유물 카드, 큐브 형판 기록을 지웁니다.\n(설정은 유지)\n\n계속할까요?",
                "지우기", "취소")) return;

        int n = 0;
        n += DeleteSaveFile();
        n += DeleteProgressKeys();
        ClearRuntime();
        Debug.Log($"[PlayDataReset] 플레이 기록 초기화 완료 ({n}개 항목). 이제 시작 화면에 이어하기가 나오지 않음");
        EditorUtility.DisplayDialog("플레이 기록 초기화", "초기화했습니다.\n시작 화면에 '이어하기'가 나오지 않습니다.", "확인");
    }

    [MenuItem(MenuRoot + "전체 초기화 (설정까지)", priority = 2)]
    private static void ResetAll()
    {
        if (!EditorUtility.DisplayDialog("전체 초기화",
                "이어하기 저장, 유물 카드, 형판 기록에 더해\n소리, 화면, 언어 설정까지 모두 처음 상태로 지웁니다.\n\n계속할까요?",
                "모두 지우기", "취소")) return;

        int n = DeleteSaveFile();
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        ClearRuntime();
        Debug.Log($"[PlayDataReset] 전체 초기화 완료 (저장 파일 {n}개, PlayerPrefs 전부)");
        EditorUtility.DisplayDialog("전체 초기화", "모든 기록과 설정을 지웠습니다.", "확인");
    }

    [MenuItem(MenuRoot + "저장 폴더 열기", priority = 20)]
    private static void OpenFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

    // ================= 지우기 =================
    private static int DeleteSaveFile()
    {
        if (!SaveSystem.HasSave) return 0;
        SaveSystem.Delete();
        Debug.Log($"[PlayDataReset] 저장 파일 삭제: {SaveSystem.FilePath}");
        return 1;
    }

    // 에디터 PlayerPrefs에서 판 기록만
    private static int DeleteProgressKeys()
    {
        int n = 0;
        foreach (string k in ProgressKeys) n += DeleteKey(k);
        for (int i = 0; i < PlateCount; i++)
        {
            n += DeleteKey("Plate_" + i);
            n += DeleteKey("Face_" + i);
        }
        PlayerPrefs.Save();
        return n;
    }

    private static int DeleteKey(string key)
    {
        if (!PlayerPrefs.HasKey(key)) return 0;
        PlayerPrefs.DeleteKey(key);
        return 1;
    }

    // 플레이 중이면 메모리에 남은 기록도 비움
    private static void ClearRuntime()
    {
        if (!Application.isPlaying) return;
        AchievementSystem.ClearForNewGame();
        NotebookNotes.Clear();
    }
}
