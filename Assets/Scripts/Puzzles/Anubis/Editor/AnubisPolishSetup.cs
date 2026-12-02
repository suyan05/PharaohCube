using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// [추가] 아누비스 신전 정리 (걷는 시험 5번 메뉴)
// 1) 플레이어 빛: 머리 위 횃대 그림을 없애고 라의 방처럼 플레이어 둘레 따뜻한 빛 (PlayerTorchTemp)
// 2) 바닥 횃불: [수정] 예전 횃불 그대로 (한 번 바꿨던 바닥 횃대를 원래대로 되돌림)
// 3) 대화창: 아래 네모(다음 표시)와 빈 초상화 -> 대사창 그림, 아누비스 초상화 연결
// 4) 쓰지 않는 것 끄기: 바닥 양피지 조각, 사자의 서(Tab) 버튼, 스카라베 장식
// 5) 아누비스 신상 대사를 새 시험(A1~A5)에 맞게
// 다시 눌러도 안전 (이미 바뀐 것은 건너뜀). 실행 후 Ctrl+S
public static class AnubisPolishSetup
{
    private const string SceneName = "Puzzle_Test_Anubis_Tilemap";
    private const string StandPath = "Assets/image/Anubis/World/Anubis_Obj_TorchStand.png";
    private const string SconcePath = "Assets/Resources/Horus/PixelFx/HO_Sconce_Base.png";
    private const string PortraitPath = "Assets/image/Illustration/Anubis.png";
    private const string BoxPath = "Assets/image/ui/UI_Dialog_Box.png";
    private const string NextPath = "Assets/image/ui/UI_Dialog_Next.png";
    private const float StandHeight = 1.5f;  // 바닥 횃대 높이 (칸)

    [MenuItem("Tools/Anubis/걷는 시험/5. 불빛, 횃불, 대화창, 소품 정리", priority = 5)]
    private static void Run()
    {
        if (SceneManager.GetActiveScene().name != SceneName)
        {
            EditorUtility.DisplayDialog("아누비스 정리", SceneName + " 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        var log = new List<string>();
        PlayerLight(log);
        FloorTorches(log);
        Dialogues(log);
        HideUnused(log);
        ShrineLines(log);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[AnubisPolishSetup] 완료 -> Ctrl+S로 씬 저장\n- " + string.Join("\n- ", log));
    }

    private static Sprite S(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    // ================= 1) 플레이어 빛 =================
    private static void PlayerLight(List<string> log)
    {
        var pc = Object.FindFirstObjectByType<PlayerController2D>(FindObjectsInactive.Include);
        if (pc == null) { log.Add("경고: 플레이어(PlayerController2D)를 못 찾음"); return; }
        GameObject player = pc.gameObject;

        // 머리 위 횃대 (예전 Light_on 그림이 리모델링 때 벽 횃대로 바뀐 것) -> 끔
        int off = 0;
        foreach (Transform child in player.GetComponentsInChildren<Transform>(true))
        {
            if (child == player.transform) continue;
            bool torchArt = child.GetComponent<HorusPixelFlame>() != null || child.name.StartsWith("Light_on");
            if (!torchArt || !child.gameObject.activeSelf) continue;
            Undo.RecordObject(child.gameObject, "Hide Head Torch");
            child.gameObject.SetActive(false);
            off++;
        }

        // 라의 방과 같은 플레이어 빛 (걸어가는 쪽으로 퍼지는 반원 + 발밑 둥근 빛 + 일렁임)
        var torch = player.GetComponent<PlayerTorchTemp>();
        if (torch == null) torch = Undo.AddComponent<PlayerTorchTemp>(player);
        var so = new SerializedObject(torch);
        so.FindProperty("startWithTorch").boolValue = true;
        so.FindProperty("burnSeconds").floatValue = 100000f; // 아누비스 신전에는 다시 붙일 화로가 없음 -> 꺼지지 않게
        so.FindProperty("baseRadius").floatValue = 4f;
        so.FindProperty("intensity").floatValue = 1.1f;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(torch);
        log.Add($"플레이어: 머리 위 횃대 {off}개 끔, 라의 방과 같은 플레이어 빛(PlayerTorchTemp) 연결 (꺼지지 않음)");
    }

    // ================= 2) 바닥 횃불: [수정] 예전 횃불 그대로 되돌림 =================
    // 4번 메뉴 리모델링 때의 금빛 횃대 + 픽셀 불꽃 그대로. 5번 메뉴 첫 판이 바닥 횃대로 바꿨던 것을 원래 자리, 크기로 되돌림
    // (값은 커밋 40c721c 씬의 Light 묶음 그대로, 묶음 안 순서로 찾음)
    private struct Saved
    {
        public int[] path; public Vector2 pos; public float scale;
        public Saved(int[] p, float x, float y, float s) { path = p; pos = new Vector2(x, y); scale = s; }
    }

    private static readonly Saved[] TorchTransforms =
    {
        new Saved(new[] { 0 }, -28.470001f, 10.11f, 1.0666667f),
        new Saved(new[] { 0, 0 }, -0.14062463f, -9.309375f, 1f),
        new Saved(new[] { 0, 1 }, 9.590626f, 0.21093784f, 1f),
        new Saved(new[] { 0, 2 }, 9.590626f, -9.590624f, 1f),
        new Saved(new[] { 1 }, -9.847575f, 10.39923f, 1.0666667f),
        new Saved(new[] { 1, 0 }, 9.843749f, 0.1265627f, 1f),
        new Saved(new[] { 1, 1 }, -2.9109378f, -5.34375f, 1f),
        new Saved(new[] { 1, 2 }, 12.670311f, -5.090625f, 1f),
        new Saved(new[] { 1, 3 }, 15.918749f, 2.503125f, 1f),
        new Saved(new[] { 1, 4 }, -6.4406247f, 2.8406246f, 1f),
        new Saved(new[] { 1, 5 }, -6.581249f, -11.025f, 1f),
        new Saved(new[] { 1, 6 }, 15.637499f, -11.30625f, 1f),
        new Saved(new[] { 2 }, 17.744999f, -0.04077053f, 1.0666667f),
        new Saved(new[] { 2, 0 }, -8.240623f, 9.576563f, 1f),
        new Saved(new[] { 3 }, -28.687576f, -16.49577f, 1.0666667f),
        new Saved(new[] { 4 }, -11.572575f, -15.98577f, 1.0666667f),
        new Saved(new[] { 4, 0 }, 12.796874f, 0f, 1f),
        new Saved(new[] { 4, 1 }, 15.848437f, 6.7781243f, 1f),
        new Saved(new[] { 4, 2 }, -2.9531262f, 6.679687f, 1f),
    };

    private static void FloorTorches(List<string> log)
    {
        Sprite stand = S(StandPath);
        Sprite sconce = S(SconcePath);
        if (sconce == null) { log.Add("경고: " + SconcePath + " 없음"); return; }
        var frames = new Sprite[8];
        for (int i = 0; i < 8; i++) frames[i] = S($"Assets/Resources/Horus/PixelFx/HO_Flame_{i}.png");
        GameObject root = null;
        foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == "Light") { root = r; break; }
        if (root == null) { log.Add("바닥 횃불: Light 묶음 없음 -> 건너뜀"); return; }

        int restored = 0;
        foreach (Saved s in TorchTransforms)
        {
            Transform t = root.transform;
            foreach (int i in s.path) t = i < t.childCount ? t.GetChild(i) : null;
            if (t == null) continue;
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr == null || (sr.sprite != stand && sr.sprite != sconce)) continue; // 횃불이 아닌 것은 건드리지 않음
            Undo.RecordObject(t, "Restore Torch");
            Undo.RecordObject(sr, "Restore Torch");
            t.localPosition = new Vector3(s.pos.x, s.pos.y, 0f);
            t.localScale = new Vector3(s.scale, s.scale, 1f);
            sr.sprite = sconce;
            var flame = t.GetComponent<HorusPixelFlame>();
            if (flame != null)
            {
                Undo.RecordObject(flame, "Restore Torch");
                flame.Setup(frames, sconce);
                EditorUtility.SetDirty(flame);
            }
            restored++;
        }
        log.Add($"바닥 횃불 {restored}개: 예전 횃불(금빛 횃대 + 불꽃) 그대로 되돌림");
    }

    // ================= 3) 대화창 =================
    private static void Dialogues(List<string> log)
    {
        Sprite box = S(BoxPath), next = S(NextPath), portrait = S(PortraitPath);

        // 아래 작은 네모 = 다음 표시 그림이 비어 있어서 생긴 것 -> 씬에 대사창을 두고 그림 연결
        var dlg = Object.FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);
        if (dlg == null)
        {
            var go = new GameObject("DialogueBox");
            Undo.RegisterCreatedObjectUndo(go, "DialogueBox");
            dlg = go.AddComponent<DialogueBox>();
        }
        var so = new SerializedObject(dlg);
        if (box != null) so.FindProperty("boxSprite").objectReferenceValue = box;
        if (next != null) so.FindProperty("nextSprite").objectReferenceValue = next;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(dlg);
        log.Add("이야기 대사창(DialogueBox): 대사창 틀 + 다음 표시 그림 연결 -> 아래 네모 사라짐");

        // 신상 대화창(RaDialogue)의 빈 파란 네모 -> 아누비스 초상화
        var ra = Object.FindFirstObjectByType<RaDialogue>(FindObjectsInactive.Include);
        if (ra != null)
        {
            var rs = new SerializedObject(ra);
            if (portrait != null)
            {
                rs.FindProperty("portraitDefault").objectReferenceValue = portrait;
                rs.FindProperty("portraitGlow").objectReferenceValue = portrait;
                rs.FindProperty("portraitNight").objectReferenceValue = portrait;
            }
            if (box != null && rs.FindProperty("dialogBoxSprite").objectReferenceValue == null) rs.FindProperty("dialogBoxSprite").objectReferenceValue = box;
            if (next != null && rs.FindProperty("nextSprite").objectReferenceValue == null) rs.FindProperty("nextSprite").objectReferenceValue = next;
            rs.FindProperty("speakerName").stringValue = "아누비스";
            rs.ApplyModifiedProperties();
            EditorUtility.SetDirty(ra);
            log.Add("신상 대화창(RaDialogue): 빈 파란 네모 -> 아누비스 초상화");
        }
    }

    // ================= 4) 쓰지 않는 것 끄기 =================
    private static void HideUnused(List<string> log)
    {
        int pieces = 0;
        foreach (var p in Object.FindObjectsByType<AnubisScrollPiece>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (Hide(p.gameObject)) pieces++;
        foreach (var h in Object.FindObjectsByType<AnubisScrollHintBox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Hide(h.gameObject);
        log.Add($"바닥 양피지 조각 {pieces}개 끔 (새 시험은 시험장 비석이 규칙을 알려 줌)");

        var nb = Object.FindFirstObjectByType<AnubisNotebookManager>(FindObjectsInactive.Include);
        if (nb != null && nb.enabled)
        {
            Undo.RecordObject(nb, "Notebook Off");
            nb.enabled = false; // Tab으로 열리지 않게
        }
        int ui = 0;
        foreach (string n in new[] { "Btn_Notebook", "Panel_Notebook" })
            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == n && Hide(t.gameObject)) ui++;
        log.Add($"사자의 서(Tab) 버튼, 창 {ui}개 끔 (예전 저울 퍼즐용)");

        int scarab = 0;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == "Scarab" && Hide(root)) scarab++;
        log.Add(scarab > 0 ? "스카라베(벌레) 장식 묶음 끔" : "스카라베 장식: 이미 꺼져 있음");
    }

    private static bool Hide(GameObject go)
    {
        if (go == null || !go.activeSelf) return false;
        Undo.RecordObject(go, "Hide Unused");
        go.SetActive(false);
        return true;
    }

    // ================= 5) 신상 대사 =================
    private static void ShrineLines(List<string> log)
    {
        var shrine = Object.FindFirstObjectByType<AnubisShrine>(FindObjectsInactive.Include);
        if (shrine == null) { log.Add("아누비스 신상(AnubisShrine) 없음 -> 대사 건너뜀"); return; }
        var so = new SerializedObject(shrine);
        var items = so.FindProperty("trialItems");
        string[] ids = { AnubisItemIds.GoldJar, AnubisItemIds.ClayPot, AnubisItemIds.Obsidian, AnubisItemIds.BronzeBowl, AnubisItemIds.PathKey };
        items.arraySize = ids.Length;
        for (int i = 0; i < ids.Length; i++) items.GetArrayElementAtIndex(i).stringValue = ids[i];
        Lines(so, "introLines",
            (0, "망자여, 두아트의 심판정에 온 것을 환영한다. 나는 저울을 지키는 자, 아누비스다."),
            (2, "네 심장은 마아트의 깃털과 함께 저울에 오른다. 그 전에 다섯 제단에서 시험을 치러라."),
            (0, "밤의 열두 시간, 미라 만들기 의식, 이름의 미로, 오시리스 가문의 별, 그리고 두아트의 갈림길."),
            (0, "시험장 안의 비석이 규칙을 말해 줄 것이다. 막히면 H로 힌트를 들어라."));
        Lines(so, "progressLines",
            (0, "불이 켜진 제단으로 가라. 시험을 하나 통과할 때마다 다음 제단이 깨어난다."),
            (0, "시험장에서 R로 처음부터, X로 나올 수 있다. 시험마다 얻은 답을 잊지 마라. 심판에서 다시 묻는다."));
        Lines(so, "readyLines",
            (1, "다섯 시험을 모두 지났구나."),
            (2, "남쪽 심판의 제단으로 가라. 두 진리의 방에서 다섯 답을 다시 증명해야 한다."),
            (2, "실수가 다섯 번 쌓이면 암무트가 깨어난다. 다른 신의 부적이 있다면 한 번은 너를 지켜 줄 것이다."));
        Lines(so, "penaltyLines",
            (2, "저울이 기울었고, 부적이 부서졌다."),
            (0, "시험의 문양은 모두 바뀌었다. 다시 걸어라."));
        Lines(so, "clearedLines",
            (1, "심장과 깃털이 평형을 이루었다. 너의 영혼은 진실하다."),
            (1, "아알루의 갈대밭으로 가는 길이 열렸다. 가거라, 의로운 자여."));
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(shrine);
        log.Add("아누비스 신상 대사: 새 시험 다섯 개 기준으로 (필요한 보물 5개)");
    }

    private static void Lines(SerializedObject so, string field, params (int portrait, string text)[] lines)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            SerializedProperty e = p.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("portrait").enumValueIndex = lines[i].portrait;
            e.FindPropertyRelative("text").stringValue = lines[i].text;
        }
    }
}
