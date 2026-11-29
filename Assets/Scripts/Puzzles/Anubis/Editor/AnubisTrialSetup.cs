using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// [추가] 아누비스 걷는 시험 설치 메뉴 (Puzzle_Test_Anubis_Tilemap 씬을 연 상태에서)
//   Tools > Anubis > 걷는 시험 > 1. 데이터 + 그림 연결 + 씬 배치 (한 번에)
// 하는 일
//   1) Data/Trial 폴더에 시험 데이터 5개(A1~A4, MAIN) + 그림 묶음(AnubisTrialArt) 만들기 (다시 누르면 지도, 글만 새로 씀)
//   2) 팀 ItemCatalog에 서브 보상 4개 이름, 아이콘 넣기 (없을 때만)
//   3) 씬: 방 바깥 빈 곳에 시험 판 5개 배치 (AnubisTrials), 제단 A1~A5의 예전 마우스 퍼즐 입구(AnubisAltarStation)를
//      걷는 시험 입구(AnubisTrialAltar)로 바꿈. 예전 퍼즐 패널, 스크립트는 지우지 않고 꺼진 채로 남음
//   4) Managers에 AnubisTrialDirector (부적 부활, 암무트 연출, 미라 엔딩)
//   끝나면 Ctrl+S로 씬 저장
public static class AnubisTrialSetup
{
    private const string DataFolder = "Assets/Scripts/Puzzles/Anubis/Data/Trial";
    private const string ArtPath = DataFolder + "/AnubisTrialArt.asset";
    private const string CatalogPath = "Assets/Resources/ItemCatalog.asset";
    private const string FontPath = "Assets/Fonts/MonoplexKR/MonoplexKR-Regular SDF.asset";
    private const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const string SceneKey = "Anubis_Tilemap";

    // 판을 놓을 곳 (방 바깥 빈 공간, 판 왼쪽 아래 모서리)
    private static readonly Vector3[] BoardPos =
    {
        new Vector3(40f, 10f, 0f), new Vector3(60f, 10f, 0f), new Vector3(80f, 10f, 0f), new Vector3(100f, 10f, 0f), new Vector3(40f, -40f, 0f)
    };
    private static readonly string[] AltarNames = { "Altar_A1_Sand", "Altar_A2_Gear", "Altar_A3_Lever", "Altar_A4_MagicSquare", "Altar_A5_Main" };
    private static readonly string[] Ids = { "A1", "A2", "A3", "A4", "MAIN" };

    // ================= 메뉴 =================
    [MenuItem("Tools/Anubis/걷는 시험/1. 데이터 + 그림 연결 + 씬 배치 (한 번에)", priority = 1)]
    public static void SetupAll()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.Contains(SceneKey))
        {
            EditorUtility.DisplayDialog("아누비스 걷는 시험", "Puzzle_Test_Anubis_Tilemap 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        var log = new List<string>();
        AnubisTrialArt art = EnsureArt(log);
        AnubisTrialData[] datas = EnsureData(log);
        EnsureCatalog(log);
        AssetDatabase.SaveAssets();
        PlaceInScene(art, datas, log);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[AnubisTrialSetup] 완료 -> Ctrl+S로 씬 저장\n- " + string.Join("\n- ", log));
    }

    [MenuItem("Tools/Anubis/걷는 시험/2. 데이터만 다시 만들기 (지도, 글 수정 후)", priority = 2)]
    public static void DataOnly()
    {
        var log = new List<string>();
        EnsureArt(log);
        EnsureData(log);
        AssetDatabase.SaveAssets();
        Debug.Log("[AnubisTrialSetup] 데이터 다시 만듦\n- " + string.Join("\n- ", log));
    }

    // ================= 그림 묶음 =================
    private static AnubisTrialArt EnsureArt(List<string> log)
    {
        EnsureFolder(DataFolder);
        var art = AssetDatabase.LoadAssetAtPath<AnubisTrialArt>(ArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<AnubisTrialArt>();
            AssetDatabase.CreateAsset(art, ArtPath);
            log.Add("그림 묶음 만듦: " + ArtPath);
        }
        // 비어 있는 칸만 채움 (아트팀이 직접 바꾼 그림은 그대로)
        const string T = "Assets/image/Test/Anubis_tiles/";
        const string P = "Assets/image/A_P/";
        const string A = "Assets/image/A/";
        if (IsEmpty(art.floors)) art.floors = Sprites(T + "Anubis_floor_1.png", T + "Anubis_floor_2.png", T + "Anubis_floor_3.png", T + "Anubis_floor_4.png", T + "Anubis_floor_6.png");
        if (art.wall == null) art.wall = S(T + "Anubis_wall_face_a.png");
        if (art.voidTile == null) art.voidTile = S(T + "Anubis_void.png");
        if (IsEmpty(art.jars)) art.jars = Sprites(P + "A5/A_Main_relic_gold_jar.png", P + "A5/A_Main_relic_clay_pot.png", P + "A5/A_Main_relic_obsidian_pyramid.png", P + "A5/A_Main_relic_bronze_bowll.png");
        if (art.pedestal == null) art.pedestal = S(P + "A1/Jar stand.png");
        if (IsEmpty(art.tablets))
        {
            var list = new List<string>();
            for (int i = 1; i <= 9; i++) list.Add($"{P}A_tile/A_tile_{i}.png");
            art.tablets = Sprites(list.ToArray());
        }
        if (art.load == null) art.load = S(P + "A3/A3_weight_obsidian.png");
        if (art.heart == null) art.heart = S(P + "A_P2/A_P2_16.png");
        if (art.feather == null) art.feather = S(P + "A_P2/A_P2_14.png");
        if (art.beam == null) art.beam = S(P + "A_P2/A_P2_02.png");
        if (art.fulcrum == null) art.fulcrum = S(P + "A_P2/A_P2_01.png");
        if (art.lever == null) art.lever = S(P + "A4/A4_btn_judge.png");
        if (art.device == null) art.device = S("Assets/image/Anubis/World/Anubis_Obj_Device.png");   // [추가] 장치 (꺼짐, 도트 그림)
        if (art.deviceOn == null) art.deviceOn = S("Assets/image/Anubis/World/Anubis_Obj_Device_On.png"); // [추가] 장치 (풀림)
        if (IsEmpty(art.jackalRun)) art.jackalRun = Sprites(A + "A-06-MOVE-01.png", A + "A-06-MOVE-02.png");
        if (art.jackalSignal == null) art.jackalSignal = S(A + "A-06-SIGNAL.png");
        if (IsEmpty(art.ammitIdle)) art.ammitIdle = Sprites(A + "A-07-IDLE-01.png", A + "A-07-IDLE-02.png");
        if (IsEmpty(art.ammitMove)) art.ammitMove = Sprites(A + "A-07-MOVE-01.png", A + "A-07-MOVE-02.png");
        if (IsEmpty(art.ammitOpen) || HasBordered(art.ammitOpen)) art.ammitOpen = Sprites(A + "A-07-SPECIAL-01.png", A + "A-07-SPECIAL-02.png"); // A-07-SPECIAL.png는 테두리가 있어 뺌
        if (art.unlitMaterial == null) art.unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        if (art.font == null) art.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        EditorUtility.SetDirty(art);

        if (art.unlitMaterial == null) log.Add("경고: Sprite-Unlit-Default 재질을 못 찾음 -> AnubisTrialArt의 Unlit Material 칸에 직접 넣어 주세요");
        if (art.font == null) log.Add("경고: MonoplexKR 폰트를 못 찾음 -> 무게 숫자가 안 보임");
        if (IsEmpty(art.jackalRun) || IsEmpty(art.ammitIdle)) log.Add("경고: 예림님 동물 그림(A-06 자칼, A-07 암무트)을 못 찾음 -> 임시 도형으로 나옴 (image/A 그림을 Sprite로 가져왔는지 확인)");
        return art;
    }

    private static bool HasBordered(Sprite[] a)
    {
        foreach (var s in a) if (s != null && (s.name == "A-07-SPECIAL" || (s.texture != null && s.texture.name == "A-07-SPECIAL"))) return true;
        return false;
    }

    private static bool IsEmpty(Sprite[] a)
    {
        if (a == null || a.Length == 0) return true;
        foreach (var s in a) if (s != null) return false;
        return true;
    }

    // 그림 하나 (Sprite Mode가 Multiple이어도 첫 조각)
    private static Sprite S(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) return sp;
        return null;
    }

    private static Sprite[] Sprites(params string[] paths)
    {
        var list = new List<Sprite>();
        foreach (string p in paths)
        {
            Sprite s = S(p);
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }

    // ================= 시험 데이터 =================
    private static AnubisTrialData[] EnsureData(List<string> log)
    {
        EnsureFolder(DataFolder);
        var result = new AnubisTrialData[5];
        const string ctlMove = "방향키 이동, Z 되돌리기, R 처음으로, X 나가기";

        // ---- A1 카노푸스 단지의 방 (밀기) ----
        var a1 = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            a1.Add(new AnubisTrialVariant
            {
                label = AnubisTrialState.SetLabelOf(i),
                map = Join(AnubisTrialDesigns.A1[i]),
                scrollText = "방부사의 창고 (세트 " + AnubisTrialState.SetLabelOf(i) + ")\n" +
                             "흩어진 보물 단지 넷을 같은 그림이 흐리게 새겨진 받침에 돌려놓아라.\n" +
                             "단지는 밀 수만 있고 당길 수 없다. 벽에 붙은 단지는 다시 떼어 낼 수 없으니, 밀기 전에 길을 생각하라.\n" +
                             "받침은 입구의 네 아들 원판을 맞춰야 깨어난다. 개코원숭이는 나일이 흘러가는 쪽을, 사람은 나일이 흘러오는 쪽을,\n" +
                             "자칼은 해가 뜨는 쪽을, 매는 해가 지는 쪽을 지킨다. (나일은 남에서 북으로 흐른다)",
            });
        result[0] = Save("A1", AnubisTrialKind.Canopic, "카노푸스 단지의 방",
            "카노푸스 단지의 방: 먼저 입구 옆 네 아들의 원판(E)을 맞춰 받침을 깨워라. 그다음 단지 넷을 밀어 같은 그림의 받침에 올려라.",
            ctlMove, AnubisItemIds.GoldJar, "SCROLL_ANUBIS_1", false, 4f, 0, 0, false, a1, log);

        // ---- A2 42 심판관의 회랑 (밟기) ----
        int[][] a2Sins = { new[] { 0, 1, 4, 8, 12 }, new[] { 2, 3, 5, 9, 13 }, new[] { 1, 6, 7, 10, 11 } };
        var a2 = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            a2.Add(new AnubisTrialVariant
            {
                label = AnubisTrialState.SetLabelOf(i),
                map = Join(AnubisTrialDesigns.A2[i]),
                sins = a2Sins[i],
                scrollText = "망자 네페르의 기록 (세트 " + AnubisTrialState.SetLabelOf(i) + ")\n" +
                             "망자의 기록은 찢어져 회랑 입구의 장치에 흩어져 있다. 앞 조각과 뒤 조각을 맞추면 기록이 된다.\n" +
                             "42 심판관 앞에서는 참된 고백만이 발을 받쳐 준다. 기록에 있는 죄는 '했다', 없는 죄는 '하지 않았다'고 한 바닥만 밟아라.",
            });
        result[1] = Save("A2", AnubisTrialKind.Confession, "42 심판관의 회랑",
            "42 심판관의 회랑: 입구 옆 기록 조각 장치(E)로 망자의 기록부터 맞춰라. 바라보는 칸의 고백이 왼쪽 위에 보인다. 거짓을 밟으면 처음으로 떨어진다.",
            ctlMove, AnubisItemIds.ClayPot, "SCROLL_ANUBIS_2", false, 4f, 0, 0, true, a2, log);

        // ---- A3 저울추의 방 (나르고 놓기) ----
        // 추 4개 + 고정 짐 2개 (왼쪽 짐, 오른쪽 짐 순서). 정답 1 / 1 / 2가지
        int[][] a3Tablets = { new[] { 1, 2, 3, 4 }, new[] { 1, 2, 3, 4 }, new[] { 2, 4, 5, 6 } };
        int[][] a3Load = { new[] { 7, 1 }, new[] { 8, 2 }, new[] { 8, 1 } };
        var a3 = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            a3.Add(new AnubisTrialVariant
            {
                label = AnubisTrialState.SetLabelOf(i),
                map = Join(AnubisTrialDesigns.A3[i]),
                tabletWeights = a3Tablets[i],
                loadWeights = a3Load[i],
                scrollText = "토트의 저울 (세트 " + AnubisTrialState.SetLabelOf(i) + ")\n" +
                             "저울대는 무게만 보지 않는다. 무게 x 받침점에서 떨어진 칸 수가 양쪽 같아야 수평이 된다.\n" +
                             "토트의 추는 모두 저울대에 올려야 하며, 한 칸에는 하나만 놓인다. 양쪽 끝의 짐도 잊지 마라.\n" +
                             "추는 생김새가 같아 무게를 알 수 없다. 입구 옆 토트의 저울(E)로 서로 달아 보아 어느 추가 몇 kg인지 밝혀라.\n" +
                             "틀리면 추가 모두 처음 자리로 굴러간다. 당기기 전에 계산하라.",
            });
        result[2] = Save("A3", AnubisTrialKind.Balance, "저울추의 방",
            "저울추의 방: 추 넷은 무게가 숨겨져 있다. 입구 옆 토트의 저울(E)로 달아 보고, E로 추를 들어 저울대에 놓아라. 양쪽이 같아지면 레버.",
            "방향키 이동, E 들기/놓기, 레버에 부딪히기 = 판결, Z 되돌리기, R 처음으로, X 나가기",
            AnubisItemIds.Obsidian, "SCROLL_ANUBIS_3", false, 4f, 0, 0, false, a3, log);

        // ---- A4 자칼의 길 (어둠) ----
        var a4 = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            a4.Add(new AnubisTrialVariant
            {
                label = AnubisTrialState.SetLabelOf(i),
                map = Join(AnubisTrialDesigns.A4[i]),
                scrollText = "자칼의 길 (세트 " + AnubisTrialState.SetLabelOf(i) + ")\n" +
                             "두아트의 어둠에서는 아누비스의 자칼만이 길을 안다. 갈림길마다 자칼이 한 번 앞서 달린다.\n" +
                             "자칼은 잠들어 있다. 입구 옆 사흐의 별자리 고리(E)를 맞춰야 깨어난다.\n" +
                             "빛나는 발자국은 곧 사라진다. 자칼은 세 번까지만 다시 불러 준다. 자칼이 밟지 않은 바닥은 무너진다. 횃불이 밝을수록 멀리 보인다.",
            });
        result[3] = Save("A4", AnubisTrialKind.JackalPath, "자칼의 길",
            "자칼의 길: 먼저 입구 옆 별자리 고리(E)로 잠든 자칼을 깨워라. 확인 지점에서 자칼이 다음 길을 보여 준다. 발자국을 기억하라.",
            "방향키 이동, Q 자칼 부르기(3번), R 확인 지점으로, X 나가기",
            AnubisItemIds.BronzeBowl, "SCROLL_ANUBIS_4", true, 2.5f, 3, 0, false, a4, log);

        // ---- 메인 두 진리의 방 ----
        int[][] mSins = { new[] { 0, 3, 6, 9, 11 }, new[] { 1, 4, 7, 10, 13 }, new[] { 2, 5, 8, 12, 0 } };
        int[][] mTablets = { new[] { 1, 2, 3, 5 }, new[] { 1, 2, 3, 5 }, new[] { 1, 2, 4, 6 } };
        var m = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            m.Add(new AnubisTrialVariant
            {
                label = AnubisTrialState.SetLabelOf(i),
                map = Join(AnubisTrialDesigns.M[i]),
                sins = mSins[i],
                tabletWeights = mTablets[i],
                jarWeights = new[] { 3, 1, 2, 5 },
                heartWeight = 4,
                featherWeight = 1,
            });
        result[4] = Save("MAIN", AnubisTrialKind.Judgment, "두 진리의 방",
            "두 진리의 방: 별자리로 자칼을 깨워 어둠을 지나고, 기록을 맞춰 진실의 바닥을 건너고, 토트의 저울로 추를 재어 심장의 저울을 맞춰라. 실수 다섯 번이면 끝이다.",
            "방향키 이동, E 들기/놓기, Q 우아스 지팡이, Z 되돌리기, R 확인 지점으로, X 나가기",
            "", "", false, 2.5f, 1, 5, true, m, log);
        return result;
    }

    private static string Join(string[] rows) => string.Join("\n", rows);

    private static AnubisTrialData Save(string id, AnubisTrialKind kind, string title, string intro, string controls,
        string reward, string scroll, bool dark, float footprint, int howl, int mistakes, bool mixed, List<AnubisTrialVariant> sets, List<string> log)
    {
        string path = $"{DataFolder}/AnubisTrial_{id}.asset";
        var d = AssetDatabase.LoadAssetAtPath<AnubisTrialData>(path);
        bool made = d == null;
        if (made)
        {
            d = ScriptableObject.CreateInstance<AnubisTrialData>();
            AssetDatabase.CreateAsset(d, path);
        }
        d.EditorFill(kind, id, title, intro, controls, reward, scroll, dark, footprint, howl, mistakes, mixed, sets);
        EditorUtility.SetDirty(d);
        log.Add((made ? "데이터 만듦: " : "데이터 새로 씀: ") + path);
        return d;
    }

    // ================= 아이템 이름 (서브 보상 4개) =================
    private static void EnsureCatalog(List<string> log)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
        if (catalog == null) { log.Add($"{CatalogPath} 없음 -> 아이템 이름 건너뜀"); return; }
        var so = new SerializedObject(catalog);
        SerializedProperty list = so.FindProperty("items");
        if (list == null) { log.Add("ItemCatalog에 items 목록이 없음 -> 건너뜀"); return; }

        const string I = "Assets/image/A_P/icon_relic/";
        var defs = new[]
        {
            (AnubisItemIds.GoldJar, "황금 단지", "카노푸스 단지의 방에서 되찾은 보물. 3kg. 심판의 저울에 올린다", I + "icon_relic_gold_jar.png"),
            (AnubisItemIds.ClayPot, "흙의 단지", "42 심판관의 회랑을 건너 얻은 보물. 1kg. 심판의 저울에 올린다", I + "icon_relic_clay_pot.png"),
            (AnubisItemIds.Obsidian, "흑요석 추", "토트의 저울을 맞춰 얻은 보물. 2kg. 심판의 저울에 올린다", I + "icon_relic_obsidian_weight.png"),
            (AnubisItemIds.BronzeBowl, "청동 그릇", "자칼의 길 끝에서 얻은 보물. 5kg. 심판의 저울에 올린다", I + "icon_relic_bronze_bowl.png"),
        };
        var have = new HashSet<string>();
        for (int i = 0; i < list.arraySize; i++) have.Add(list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue);
        foreach (var d in defs)
        {
            if (have.Contains(d.Item1)) { log.Add($"아이템 {d.Item1} 이미 있음"); continue; }
            list.arraySize++;
            SerializedProperty e = list.GetArrayElementAtIndex(list.arraySize - 1);
            e.FindPropertyRelative("id").stringValue = d.Item1;
            e.FindPropertyRelative("displayName").stringValue = d.Item2;
            e.FindPropertyRelative("description").stringValue = d.Item3;
            e.FindPropertyRelative("hidden").boolValue = false;
            e.FindPropertyRelative("icon").objectReferenceValue = S(d.Item4);
            log.Add($"아이템 {d.Item1} ({d.Item2}) 추가");
        }
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(catalog);
    }

    // ================= 씬 배치 =================
    private static void PlaceInScene(AnubisTrialArt art, AnubisTrialData[] datas, List<string> log)
    {
        GameObject root = GameObject.Find("AnubisTrials");
        if (root == null)
        {
            root = new GameObject("AnubisTrials");
            Undo.RegisterCreatedObjectUndo(root, "Anubis Trials");
            log.Add("AnubisTrials 만듦 (방 바깥 빈 곳에 시험 판 5개)");
        }

        var boards = new AnubisTrialBoard[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject altar = FindByName(AltarNames[i]);
            Transform back = null;
            if (altar != null)
            {
                Transform t = altar.transform.Find("TrialReturn");
                if (t == null)
                {
                    var go = new GameObject("TrialReturn");
                    Undo.RegisterCreatedObjectUndo(go, "Trial Return");
                    go.transform.SetParent(altar.transform, false);
                    go.transform.position = altar.transform.position + new Vector3(0f, -1.2f, 0f); // 제단 바로 앞(아래)
                    t = go.transform;
                }
                back = t;
            }
            else log.Add($"경고: {AltarNames[i]}를 못 찾음 -> 제단 연결 건너뜀");

            string boardName = "Trial_" + Ids[i];
            Transform bt = root.transform.Find(boardName);
            GameObject bgo;
            if (bt == null)
            {
                bgo = new GameObject(boardName);
                Undo.RegisterCreatedObjectUndo(bgo, "Trial Board");
                bgo.transform.SetParent(root.transform, false);
                bgo.transform.position = BoardPos[i];
            }
            else bgo = bt.gameObject;
            if (bgo.GetComponent<AnubisTrialView>() == null) Undo.AddComponent<AnubisTrialView>(bgo);
            AnubisTrialBoard board = bgo.GetComponent<AnubisTrialBoard>();
            if (board == null) board = Undo.AddComponent<AnubisTrialBoard>(bgo);
            Undo.RecordObject(board, "Trial Board");
            board.EditorSetup(datas[i], art, back);
            EditorUtility.SetDirty(board);
            boards[i] = board;

            if (altar == null) continue;
            // 예전 마우스 퍼즐 입구를 걷는 시험 입구로 (패널과 퍼즐 스크립트는 그대로 꺼져 있음)
            var oldStation = altar.GetComponent<AnubisAltarStation>();
            if (oldStation != null)
            {
                Undo.DestroyObjectImmediate(oldStation);
                log.Add($"{AltarNames[i]}: 예전 퍼즐 창 입구(AnubisAltarStation) 떼어 냄");
            }
            if (altar.GetComponent<Collider2D>() == null)
            {
                var box = Undo.AddComponent<BoxCollider2D>(altar);
                box.isTrigger = true;
                box.size = new Vector2(1.2f, 1.2f);
            }
            var trialAltar = altar.GetComponent<AnubisTrialAltar>();
            if (trialAltar == null) trialAltar = Undo.AddComponent<AnubisTrialAltar>(altar);
            Undo.RecordObject(trialAltar, "Trial Altar");
            trialAltar.EditorSetup(board, i == 4 ? "심판의 제단" : "시험의 제단");
            EditorUtility.SetDirty(trialAltar);
            log.Add($"{AltarNames[i]} -> {boardName} ({datas[i].DisplayName}) 연결");
        }

        // ---- 감독 ----
        GameObject managers = FindByName("Managers");
        var director = Object.FindFirstObjectByType<AnubisTrialDirector>(FindObjectsInactive.Include);
        if (director == null)
        {
            var go = new GameObject("AnubisTrialDirector");
            Undo.RegisterCreatedObjectUndo(go, "Trial Director");
            if (managers != null) go.transform.SetParent(managers.transform, false);
            director = go.AddComponent<AnubisTrialDirector>();
            log.Add("AnubisTrialDirector 만듦" + (managers != null ? " (Managers 아래)" : ""));
        }
        GameObject respawn = FindByName("Respawn_A1");
        Undo.RecordObject(director, "Trial Director");
        director.EditorSetup(boards[4], new[] { boards[0], boards[1], boards[2], boards[3] }, art, respawn != null ? respawn.transform : null);
        EditorUtility.SetDirty(director);
        if (respawn == null) log.Add("경고: Respawn_A1을 못 찾음 -> 부활 위치를 감독의 Hub Respawn 칸에 직접 넣어 주세요");
    }

    private static GameObject FindByName(string n)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == n && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
