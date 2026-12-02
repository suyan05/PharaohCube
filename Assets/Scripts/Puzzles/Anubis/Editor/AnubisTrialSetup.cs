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
//   5) [추가] A5 제단(Altar_A6_Path) + 꺼 둔 소베크 착시 퍼즐(AnubisA5_Illusion), 제단 잠금 순서 A4 > A5 > 심판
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
        SetupIllusionA5(log); // [추가] A5 착시 갈림길 + 제단 잠금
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
        // [수정] 서브 시험을 다른 방 메인 퍼즐 방식으로 교체 (라 / 바스테트 / 토트 / 호루스, 소베크는 A5 착시 갈림길)
        //        예전 지도(A1~A4, M)는 AnubisTrialDesigns에 그대로 남아 있음 (쓰지 않음)
        const string ctlNew = "방향키 이동, E 살피기/누르기, R 처음으로, X 나가기";
        string[] sets = { "가", "나", "다" };

        // ---- A1 밤의 열두 시간 (라 방식: 단서 추론 + 원판 순서) ----
        // 시간 아이콘: 0 라, 1 메헨, 2 아펩, 3 케프리, 4 오시리스, 5 문지기 뱀 (세 세트 모두 답이 하나뿐인지 확인함)
        int[][] hOrder = { new[] { 0, 1, 5, 2, 4, 3 }, new[] { 5, 0, 4, 1, 2, 3 }, new[] { 1, 5, 0, 2, 4, 3 } };
        string[][] hClues =
        {
            new[]
            {
                "숫양 머리의 라가 맨 먼저 서쪽 어둠에 든다.",
                "새벽을 여는 케프리는 언제나 마지막이다.",
                "메헨 뱀은 라 바로 다음에 태양의 배를 감싼다.",
                "아펩은 문지기 뱀 바로 다음에 덤벼든다.",
                "오시리스는 아펩보다 뒤에 만난다.",
            },
            new[]
            {
                "문지기 뱀이 맨 먼저 첫 문을 연다.",
                "케프리는 아펩 바로 다음에 깨어난다.",
                "라는 오시리스보다도, 메헨보다도 앞선다.",
                "메헨 뱀은 아펩과 바로 붙어 있다.",
                "오시리스는 세 번째 시간에 머문다.",
            },
            new[]
            {
                "새벽을 여는 케프리는 언제나 마지막이다.",
                "라는 세 번째 시간에 배에 오른다. 앞에 두 신이 있다.",
                "메헨 뱀은 문지기 뱀보다 앞선다.",
                "아펩은 라보다 뒤, 오시리스보다 앞에 온다.",
                "문지기 뱀은 첫 번째가 아니다.",
            },
        };
        var h = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            h.Add(new AnubisTrialVariant
            {
                label = sets[i],
                map = Join(AnubisTrialDesigns.Hours[i]),
                order = hOrder[i],
                clues = hClues[i],
                scrollText = "밤의 열두 시간 (세트 " + sets[i] + ")\n태양의 배는 밤마다 두아트를 지나 새벽에 다시 떠오른다.\n비석에 새겨진 시간의 차례를 모아 원판에 여섯 신을 순서대로 놓아라.",
            });
        result[0] = Save("A1", AnubisTrialKind.Hours, "밤의 열두 시간",
            "밤의 열두 시간: 단서 비석 다섯 개(E)를 읽고, 가운데 시간 원판(E)에 여섯 신이 태양의 배를 만나는 순서를 넣어라.",
            ctlNew, AnubisItemIds.GoldJar, "SCROLL_ANUBIS_1", false, 4f, 0, 0, false, h, log);

        // ---- A2 미라 만들기 의식 (바스테트 방식: 낮엔 빛난 바닥 순서, 밤엔 석상 눈 거꾸로) ----
        // 바닥판: 0 물 항아리, 1 나트론, 2 갈고리, 3 카노푸스 단지, 4 붕대, 5 황금 가면 / 석상 번호는 지도에서 왼쪽 위부터
        int[][] sun = { new[] { 0, 2, 1, 3, 4, 5 }, new[] { 5, 0, 3, 2, 4, 1 }, new[] { 2, 4, 0, 5, 1, 3 } };
        int[][] moon = { new[] { 2, 0, 3, 1 }, new[] { 1, 3, 0, 2 }, new[] { 3, 1, 2, 0 } };
        var r = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            r.Add(new AnubisTrialVariant
            {
                label = sets[i],
                map = Join(AnubisTrialDesigns.Rites[i]),
                order = sun[i],
                order2 = moon[i],
                scrollText = "방부사의 의식 (세트 " + sets[i] + ")\n종이 울리면 의식의 도구가 차례로 빛난다. 빛난 순서 그대로 밟아라. 의식은 점점 길어진다.\n해가 지면 자칼 사제들의 눈이 빛난다. 마지막에 빛난 사제부터 거꾸로 깨워라.",
            });
        result[1] = Save("A2", AnubisTrialKind.Rites, "미라 만들기 의식",
            "미라 만들기 의식: 종(E)을 치면 바닥판이 빛나는 순서를 보여 준다. 같은 순서로 밟아라 (4 > 5 > 6개). 밤이 오면 석상 눈이 빛난 순서를 거꾸로 E.",
            ctlNew, AnubisItemIds.ClayPot, "SCROLL_ANUBIS_2", false, 4f, 0, 0, false, r, log);

        // ---- A3 이름의 미로 (토트 방식: 카르투시 읽는 방향 + 상형문자 길) ----
        // 상형문자: 0 앙크, 1 깃털, 2 자칼, 3 물결, 4 눈, 5 갈대 / order = 읽는 순서 (나, 다는 카르투시가 오른쪽부터 쓰여 있음)
        int[][] nm = { new[] { 0, 4, 3, 1, 5 }, new[] { 2, 0, 5, 4, 1 }, new[] { 3, 5, 2, 0, 4 } };
        bool[] rev = { false, true, true };
        var n = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            n.Add(new AnubisTrialVariant
            {
                label = sets[i],
                map = Join(AnubisTrialDesigns.Name[i]),
                order = nm[i],
                reverseRead = rev[i],
                clues = new[] { "망자의 이름을 부르며 걸어라. 카르투시(E)의 자칼이 바라보는 쪽 끝부터 읽고, 바닥 글자를 그 순서대로만 밟는다. 마지막 글자 다음엔 다시 첫 글자. 다른 글자를 밟으면 떨어진다." },
                scrollText = "토트의 기록 (세트 " + sets[i] + ")\n이름을 잃은 자는 두아트를 건널 수 없다. 이집트의 글은 그림이 바라보는 쪽에서 시작된다.",
            });
        result[2] = Save("A3", AnubisTrialKind.Name, "이름의 미로",
            "이름의 미로: 오른쪽 아래 카르투시(E)에서 망자의 이름을 읽어라. 바닥 글자를 이름 순서대로만 밟아 위쪽 문까지 가라. 틀린 글자를 밟으면 처음으로.",
            ctlNew, AnubisItemIds.Obsidian, "SCROLL_ANUBIS_3", false, 4f, 0, 0, false, n, log);

        // ---- A4 오시리스 가문의 별 (호루스 방식: 가문 관계 추론 + 별 잇기) ----
        // 별: 0 사흐(오시리스), 1 소프데트(이시스), 2 네프티스, 3 세트, 4 아누비스. 첫 비석 = 세트마다 바뀌는 잇는 규칙
        int[][] st = { new[] { 0, 3, 1, 2, 4 }, new[] { 4, 2, 1, 3, 0 }, new[] { 4, 2, 0, 3, 1 } };
        string[] rule =
        {
            "규칙: 먼저 태어난 신의 별부터 차례로 이어라.",
            "규칙: 가장 늦게 태어난 신의 별부터 거슬러 이어라.",
            "규칙: 아들 > 어머니 > 아버지 > 어머니의 남편 > 아버지의 아내 순으로 이어라. 아들은 아누비스다.",
        };
        string[] family =
        {
            "오시리스는 게브와 누트의 맏아들, 세트는 그 바로 다음에 태어났다.",
            "이시스는 세트보다 늦게, 네프티스는 네 남매 중 막내로 태어났다.",
            "아누비스는 네프티스와 오시리스의 아들이다. 다섯 중 가장 늦게 태어났다.",
            "이시스는 오시리스의 아내, 세트는 네프티스의 남편이다.",
        };
        var s4 = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            s4.Add(new AnubisTrialVariant
            {
                label = sets[i],
                map = Join(AnubisTrialDesigns.Stars[i]),
                order = st[i],
                clues = new[] { rule[i], family[0], family[1], family[2], family[3] },
                scrollText = "오시리스 가문의 별 (세트 " + sets[i] + ")\n하늘의 별은 신들의 영혼이다. 첫 비석의 규칙대로 가문의 별을 이어라.",
            });
        result[3] = Save("A4", AnubisTrialKind.Stars, "오시리스 가문의 별",
            "오시리스 가문의 별: 첫 비석이 별을 잇는 규칙, 나머지 비석이 가문의 관계다. 가운데 가문의 별(E)에 순서대로 이어라.",
            ctlNew, AnubisItemIds.BronzeBowl, "SCROLL_ANUBIS_4", false, 4f, 0, 0, false, s4, log);

        // ---- 메인 두 진리의 방: 다섯 서브 답을 모아 판결 ----
        // order = A2 낮 의식 / order2 = A3 이름 / order3 = A1 시간 / order4 = A4 별 (같은 세트의 답)
        var m = new List<AnubisTrialVariant>();
        for (int i = 0; i < 3; i++)
            m.Add(new AnubisTrialVariant
            {
                label = sets[i],
                map = Join(AnubisTrialDesigns.M2[i]),
                order = sun[i],
                order2 = nm[i],
                order3 = hOrder[i],
                order4 = st[i],
                heartWeight = 6,
                featherWeight = 1,
            });
        result[4] = Save("MAIN", AnubisTrialKind.Judgment, "두 진리의 방",
            "두 진리의 방: 다섯 시험에서 얻은 답을 다시 증명하라. 시간 원판, 의식의 종, 이름의 미로, 가문의 별, 회전 다리. 하나를 지날 때마다 심장이 가벼워진다. 다섯을 모두 지나고 판결 레버(K)를 밀어라. 실수 다섯 번이면 암무트가 깨어난다.",
            "방향키 이동, E 살피기/누르기, R 확인 지점으로, X 나가기",
            "", "", false, 2.5f, 0, 5, true, m, log);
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

    // ================= 아이템 이름 (서브 보상 4개 + [추가] A5 길을 여는 열쇠) =================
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
            (AnubisItemIds.GoldJar, "황금 단지", "밤의 열두 시간을 건너 얻은 보물. 다음 제단의 봉인을 푼다", I + "icon_relic_gold_jar.png"),
            (AnubisItemIds.ClayPot, "흙의 단지", "미라 만들기 의식을 마치고 얻은 보물. 다음 제단의 봉인을 푼다", I + "icon_relic_clay_pot.png"),
            (AnubisItemIds.Obsidian, "흑요석 추", "망자의 이름을 불러 얻은 보물. 다음 제단의 봉인을 푼다", I + "icon_relic_obsidian_weight.png"),
            (AnubisItemIds.BronzeBowl, "청동 그릇", "오시리스 가문의 별을 이어 얻은 보물. 다음 제단의 봉인을 푼다", I + "icon_relic_bronze_bowl.png"),
            (AnubisItemIds.PathKey, "길을 여는 열쇠", "두아트의 갈림길을 하나로 이어 얻은 열쇠. 심판의 제단을 연다", "Assets/image/Sobek/UI/Common_Icon_SobekAmuletRotate.png"), // [추가] A5
        };
        var have = new HashSet<string>();
        for (int i = 0; i < list.arraySize; i++) have.Add(list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue);
        foreach (var d in defs)
        {
            if (have.Contains(d.Item1))
            {
                // [수정] 이미 있으면 설명만 새 시험에 맞게 바꿈
                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty old = list.GetArrayElementAtIndex(i);
                    if (old.FindPropertyRelative("id").stringValue == d.Item1) old.FindPropertyRelative("description").stringValue = d.Item3;
                }
                log.Add($"아이템 {d.Item1} 설명 갱신");
                continue;
            }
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

    // ================= [추가] A5 길을 여는 자의 갈림길 (소베크 착시 퍼즐 재사용) =================
    // - 제단 A5: Altar_A4_MagicSquare를 복사해 오른쪽(+3)에 만듦 (이미 있으면 그대로, 위치는 직접 옮겨도 됨)
    // - 퍼즐: 씬 맨 위에 꺼 둔 AnubisA5_Illusion (카메라, 조명, 착시 판). 제단에서 E -> 신전을 잠시 끄고 이것을 켬
    // - 잠금: A5 = 청동 그릇(A4 보상) 필요, 심판의 제단 = 길을 여는 열쇠(A5 보상) 필요
    private const string A5AltarName = "Altar_A6_Path";
    private const string A5LevelPath = DataFolder + "/SobekIllusion_A5_Anubis.asset"; // 이름 끝(A5_Anubis)으로 배경 Sobek_Backdrop_A5_Anubis를 찾음
    private const string A5Design = @"
seg -1 1 -3 0 5 1
seg 0 3 2 0 4 1
seg 3 1 -1 1 2 1
seg -3 2 4 0 3 1
seg -5 6 -2 0 5 1
seg -3 3 -4 0 5 1
seg 4 2 -1 1 4 1
seg 0 4 -5 1 3 1
seg -1 4 0 1 5 1
mech Rotate 4 0 pivot -2 5 -4 cells -2,5,-4 -1,5,-4 0,5,-4 offs
mech Slide 3 0 pivot 0 0 0 cells -3,4,4 -3,4,5 -3,4,6 offs 0,0,0 0,0,2 0,0,4
mech Water 3 0 pivot 0 0 0 cells -1,-1,4 0,-1,4 1,-1,4 offs
plate 2 4 -5 0
plate -5 6 2 1
plate -3 3 -1 2
start 2 4 0
goal -3 2 4
yaw 0
water -0.55";

    private static void SetupIllusionA5(List<string> log)
    {
        // ---- 데이터 ----
        var level = AssetDatabase.LoadAssetAtPath<SobekIllusionLevel>(A5LevelPath);
        bool made = level == null;
        if (made) level = ScriptableObject.CreateInstance<SobekIllusionLevel>();
        level.EditorParse("두아트의 갈림길",
            "섬의 팔(청록), 자칼 등 다리(주황), 나일의 물(파랑) 세 장치가 모두 필요하다. 신전을 돌려 끊어진 길이 맞닿는 자리를 찾자.",
            A5Design, 9.5f);
        level.EditorSetColors(new Color(0.42f, 0.38f, 0.46f), new Color(0.2f, 0.17f, 0.25f), new Color(0.78f, 0.62f, 0.26f),
            new Color(0.45f, 0.8f, 1f), new Color(1f, 0.82f, 0.3f), new Color(0.1f, 0.12f, 0.3f), new Color(0.03f, 0.025f, 0.07f));
        if (made) AssetDatabase.CreateAsset(level, A5LevelPath);
        EditorUtility.SetDirty(level);
        var sol = level.BuildModel().Solve(level.StartYaw, out int states);
        log.Add(sol == null ? "<color=red>A5 착시 퍼즐: 정답 없음!</color>" : $"A5 착시 퍼즐: 정답 {sol.Count - 1}수 (상태 {states}개)");

        string illuFolder = SobekDataSetup.DataRoot + "/Illusion";
        var block = AssetDatabase.LoadAssetAtPath<Material>(illuFolder + "/Mat_SobekIllusion_Block.mat");
        var marker = AssetDatabase.LoadAssetAtPath<Material>(illuFolder + "/Mat_SobekIllusion_Marker.mat");
        if (block == null || marker == null)
        {
            log.Add("경고: 소베크 착시 머티리얼이 없음 -> Tools/Sobek/5 메뉴를 한 번 실행한 뒤 이 메뉴를 다시 눌러 주세요 (A5 건너뜀)");
            return;
        }

        // ---- 퍼즐 묶음 (꺼 둠) ----
        GameObject root = FindByName("AnubisA5_Illusion");
        if (root != null) Undo.DestroyObjectImmediate(root); // 다시 누르면 새로 만듦
        root = new GameObject("AnubisA5_Illusion");
        Undo.RegisterCreatedObjectUndo(root, "A5 Illusion");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        var light = new GameObject("Global Light 2D").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light.transform.SetParent(root.transform, false);
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
        light.intensity = 1f;

        var rigGo = new GameObject("IllusionCameraRig");
        rigGo.transform.SetParent(root.transform, false);
        rigGo.transform.position = level.Center();
        var camGo = new GameObject("Illusion Camera");
        camGo.tag = "MainCamera"; // 켜져 있는 동안 Camera.main (신전 카메라는 꺼져 있음)
        camGo.transform.SetParent(rigGo.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = level.BackgroundColor;
        cam.depth = 5;
        var rig = rigGo.AddComponent<SobekIllusionCamera>();
        rig.EditorSetup(cam, level.CameraSize);
        rig.SetYawImmediate(level.StartYaw);

        var bgo = new GameObject("Board_A5");
        bgo.transform.SetParent(root.transform, false);
        var board = bgo.AddComponent<SobekIllusionBoard>();
        SpriteRenderer avatar = IlluSprite(bgo.transform, "Avatar", null, 20);
        Sprite altarArt = SobekDataSetup.World("Sobek_Illusion_Altar") ?? SobekDataSetup.World("Sobek_Obj_Altar");
        SpriteRenderer goal = IlluSprite(bgo.transform, "GoalAltar", altarArt, 10);
        board.EditorSetup(level, rig, block, marker, avatar, goal, font, "A5 - ", "갈림길이 하나의 길로 이어졌다.");
        SobekIllusionArtPatch.ApplyFromPrefab(board); // 플레이어 그림 (앞/뒤 걷기)
        EditorUtility.SetDirty(board);
        root.SetActive(false);
        log.Add("AnubisA5_Illusion 만듦 (꺼 둠: 카메라 + 조명 + 착시 판)");

        // ---- 제단 A5 ----
        GameObject altar = FindByName(A5AltarName);
        if (altar == null)
        {
            GameObject src = FindByName("Altar_A4_MagicSquare");
            if (src == null) { log.Add("경고: Altar_A4_MagicSquare를 못 찾아 A5 제단을 만들지 못함"); return; }
            altar = Object.Instantiate(src, src.transform.parent);
            altar.name = A5AltarName;
            altar.transform.position = src.transform.position + new Vector3(3f, 0f, 0f);
            Undo.RegisterCreatedObjectUndo(altar, "A5 Altar");
            log.Add($"{A5AltarName} 만듦 (A4 제단 복사, 오른쪽 3칸) -> 원하는 자리로 옮겨 주세요");
        }
        var oldTrial = altar.GetComponent<AnubisTrialAltar>();
        if (oldTrial != null) Undo.DestroyObjectImmediate(oldTrial);
        var oldStation = altar.GetComponent<AnubisAltarStation>();
        if (oldStation != null) Undo.DestroyObjectImmediate(oldStation);
        if (altar.GetComponent<Collider2D>() == null)
        {
            var box = Undo.AddComponent<BoxCollider2D>(altar);
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 1.2f);
        }
        Transform back = altar.transform.Find("TrialReturn");
        if (back == null)
        {
            var go = new GameObject("TrialReturn");
            Undo.RegisterCreatedObjectUndo(go, "Trial Return");
            go.transform.SetParent(altar.transform, false);
            go.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            back = go.transform;
        }
        var gate = altar.GetComponent<AnubisIllusionGate>();
        if (gate == null) gate = Undo.AddComponent<AnubisIllusionGate>(altar);
        Undo.RecordObject(gate, "A5 Gate");
        gate.EditorSetup(root, board, back);
        EditorUtility.SetDirty(gate);

        SetLock(altar, AnubisItemIds.BronzeBowl, "제단이 봉인되어 있습니다.\n오시리스 가문의 별(A4)을 먼저 이으십시오.", "어딘가에서 물소리가 들립니다.\n길을 여는 자의 제단이 깨어났습니다.", log);
        GameObject main = FindByName("Altar_A5_Main");
        if (main != null)
            SetLock(main, AnubisItemIds.PathKey, "심판의 제단이 봉인되어 있습니다.\n다섯 시험을 모두 통과하십시오.", "다섯 시험을 모두 통과했습니다.\n심판의 저울에 불이 들어왔습니다.", log);

        // 목표 안내 단계도 새 시험에 맞게
        var guide = Object.FindFirstObjectByType<AnubisObjectiveGuide>(FindObjectsInactive.Include);
        if (guide != null)
        {
            Undo.RecordObject(guide, "Objective Guide");
            guide.EditorResetSteps();
            EditorUtility.SetDirty(guide);
            log.Add("목표 안내 단계를 새 시험(A1~A5 + 심판)으로 바꿈");
        }
    }

    private static void SetLock(GameObject altar, string required, string lockedMsg, string unlockMsg, List<string> log)
    {
        var lk = altar.GetComponent<AnubisAltarLock>();
        if (lk == null) lk = Undo.AddComponent<AnubisAltarLock>(altar);
        var so = new SerializedObject(lk);
        so.FindProperty("alwaysLocked").boolValue = false;
        so.FindProperty("requiredItem").stringValue = required;
        so.FindProperty("lockedMessage").stringValue = lockedMsg;
        so.FindProperty("unlockMessage").stringValue = unlockMsg;
        so.ApplyModifiedProperties();
        log.Add($"{altar.name}: '{required}' 얻으면 열림");
    }

    private static SpriteRenderer IlluSprite(Transform parent, string n, Sprite sprite, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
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
