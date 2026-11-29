using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// [추가] 아누비스의 신전 리모델링 메뉴 (Puzzle_Test_Anubis_Tilemap 씬을 연 상태에서)
//   Tools > Anubis > 걷는 시험 > 3. 신전 리모델링 (맵 1.5배 + 벽화 복도 + 오브젝트 + 횃불 + 비석 + 이야기)
// 하는 일
//   1) 맵 1.5배: 바닥/벽 타일을 1.5배 크기로 다시 깔고, 방 안 오브젝트 위치도 1.5배로 옮김 (오브젝트 크기는 그대로)
//      원래 타일은 Grid_Backup (꺼짐)으로 복사해 둠
//   2) 벽화 복도: 입구 북쪽에 긴 복도 + 벽화 4장 + 횃불. 플레이어는 복도 서쪽 끝에서 시작
//   3) 임시 그림(image/Test/Object)을 아누비스 분위기 그림으로: 횃불 = 바스테트와 같은 벽 횃대 + 움직이는 불꽃,
//      비석 = 아누비스 비석, 제단 = 빛나는 제단, 심판의 제단 = 아누비스의 문, 기둥 = 아누비스 기둥, 석상, 스카라베,
//      바닥 양피지 조각 = 양피지 그림, 석문 = 봉인석. 바닥 가운데 아누비스 문양, 방마다 단지 장식
//   4) 비석 글(Clue_ANUBIS_*)을 새 시험 규칙으로, 오른쪽 석상을 아누비스 신상(대화)으로 + 새 대사
//   5) Managers에 AnubisStory(초상화) + AnubisTempleIntro(처음 이야기)
// 맵 1.5배는 한 번만 (AnubisTemple_Remodeled 표시가 있으면 그림, 글, 이야기만 다시 적용)
// 끝나면 Ctrl+S
public static class AnubisTempleRemodel
{
    private const float Scale = 1.5f;
    private const string Marker = "AnubisTemple_Remodeled";
    private const string TileFolder = "Assets/TilePalettes/Anubis/";
    private const string ClueFolder = "Assets/Scripts/Puzzles/Anubis/Data/Clues/";

    // 위치를 옮기지 않는 최상위 오브젝트
    private static readonly HashSet<string> SkipRoots = new HashSet<string>
    {
        "Grid", "Grid_Backup", "Main Camera", "EventSystem", "AnubisTrials", Marker
    };

    [MenuItem("Tools/Anubis/걷는 시험/3. 신전 리모델링 (맵 1.5배, 벽화 복도, 오브젝트, 횃불, 비석, 이야기)", priority = 3)]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.Contains("Anubis_Tilemap"))
        {
            EditorUtility.DisplayDialog("아누비스 신전 리모델링", "Puzzle_Test_Anubis_Tilemap 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        var log = new List<string>();
        bool already = GameObject.Find(Marker) != null;
        Vector3 galleryCenter = Vector3.zero;
        if (!already)
        {
            if (!EditorUtility.DisplayDialog("아누비스 신전 리모델링",
                    "맵을 1.5배로 넓히고 벽화 복도를 만듭니다.\n원래 타일은 Grid_Backup으로 복사해 둡니다.\n(씬을 저장하기 전이면 다시 열어서 되돌릴 수 있습니다)", "진행", "취소")) return;
            galleryCenter = RebuildMap(log);
            var m = new GameObject(Marker);
            Undo.RegisterCreatedObjectUndo(m, "Remodel Marker");
            m.transform.position = galleryCenter;
            m.SetActive(false);
        }
        else
        {
            galleryCenter = GameObject.Find(Marker).transform.position;
            log.Add("맵 1.5배는 이미 적용됨 -> 그림, 글, 이야기만 다시 적용");
        }

        ReplaceArt(log);
        if (!already) AddDecor(log);
        RewriteSteles(log);
        SetupShrine(log);
        SetupStory(galleryCenter, log);
        FixTrialArt(log);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[AnubisTempleRemodel] 완료 -> Ctrl+S로 저장\n- " + string.Join("\n- ", log));
    }

    // [추가] 맵, 복도, 이야기는 건드리지 않고 그림 교체 + 비석 글만 (이미 넓힌 씬에서 쓰기)
    [MenuItem("Tools/Anubis/걷는 시험/4. 그림 교체 + 비석 글만 (맵은 그대로)", priority = 4)]
    public static void ArtAndStelesOnly()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.Contains("Anubis_Tilemap"))
        {
            EditorUtility.DisplayDialog("그림 교체 + 비석 글", "Puzzle_Test_Anubis_Tilemap 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        var log = new List<string>();
        ReplaceArt(log);
        RewriteSteles(log);
        FixTrialArt(log);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[AnubisTempleRemodel] 그림 교체 + 비석 글만 적용 -> Ctrl+S로 저장\n- " + string.Join("\n- ", log));
    }

    // ================= 1) 맵 1.5배 + 벽화 복도 =================
    private static Vector3 RebuildMap(List<string> log)
    {
        Tilemap ground = FindTilemap("Ground"), wall = FindTilemap("Wall");
        if (ground == null || wall == null) { log.Add("경고: Grid/Ground, Grid/Wall 타일맵을 못 찾음 -> 맵은 건드리지 않음"); return Vector3.zero; }

        // 원래 타일 복사해 두기
        GameObject grid = ground.transform.parent.gameObject;
        GameObject backup = Object.Instantiate(grid);
        backup.name = "Grid_Backup";
        backup.SetActive(false);
        Undo.RegisterCreatedObjectUndo(backup, "Grid Backup");
        log.Add("원래 타일맵을 Grid_Backup(꺼짐)으로 복사");

        // 원래 바닥 칸 = 바닥 타일이 있고 벽 타일이 없는 칸
        var oldFloor = new HashSet<Vector2Int>();
        foreach (Vector3Int c in ground.cellBounds.allPositionsWithin)
            if (ground.HasTile(c) && !wall.HasTile(c)) oldFloor.Add(new Vector2Int(c.x, c.y));

        var floor = new HashSet<Vector2Int>();
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (Vector2Int c in oldFloor)
        {
            minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
        }
        for (int y = Mathf.FloorToInt(minY * Scale) - 2; y <= Mathf.CeilToInt((maxY + 1) * Scale) + 2; y++)
            for (int x = Mathf.FloorToInt(minX * Scale) - 2; x <= Mathf.CeilToInt((maxX + 1) * Scale) + 2; x++)
                if (oldFloor.Contains(new Vector2Int(Mathf.FloorToInt(x / Scale), Mathf.FloorToInt(y / Scale)))) floor.Add(new Vector2Int(x, y));

        // 입구 복도 맨 위 줄 -> 그 위에 벽화 복도 (서쪽으로 길게)
        int topY = int.MinValue;
        foreach (Vector2Int c in floor) topY = Mathf.Max(topY, c.y);
        int topMin = int.MaxValue, topMax = int.MinValue;
        foreach (Vector2Int c in floor) if (c.y == topY) { topMin = Mathf.Min(topMin, c.x); topMax = Mathf.Max(topMax, c.x); }
        int gx0 = topMin - 24, gx1 = topMax, gy0 = topY + 1, gy1 = topY + 5;
        for (int y = gy0; y <= gy1; y++)
            for (int x = gx0; x <= gx1; x++) floor.Add(new Vector2Int(x, y));
        log.Add($"벽화 복도: x {gx0}~{gx1}, y {gy0}~{gy1} (입구 복도 위)");

        // 타일 다시 깔기
        TileBase[] floors =
        {
            Tile("Anubis_floor_1"), Tile("Anubis_floor_2"), Tile("Anubis_floor_3"), Tile("Anubis_floor_4"),
            Tile("Anubis_floor_5"), Tile("Anubis_floor_6"), Tile("Anubis_floor_crack_1"), Tile("Anubis_floor_crack_2")
        };
        TileBase faceA = Tile("Anubis_wall_face_a"), faceB = Tile("Anubis_wall_face_b"), top = Tile("Anubis_wall_top_center");
        Undo.RegisterCompleteObjectUndo(new Object[] { ground, wall }, "Rebuild Anubis Map");
        ground.ClearAllTiles();
        wall.ClearAllTiles();
        int floorCount = 0, wallCount = 0;
        foreach (Vector2Int c in floor)
        {
            int h = Mathf.Abs(c.x * 73856093 ^ c.y * 19349663);
            TileBase t = floors[h % 10 < 8 ? h % 6 : 6 + h % 2]; // 금 간 바닥은 드물게
            if (t != null) { ground.SetTile(new Vector3Int(c.x, c.y, 0), t); floorCount++; }
        }
        var wallCells = new HashSet<Vector2Int>();
        foreach (Vector2Int c in floor)
            for (int dy = -2; dy <= 3; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (!floor.Contains(n)) wallCells.Add(n);
                }
        foreach (Vector2Int c in wallCells)
        {
            bool face = floor.Contains(new Vector2Int(c.x, c.y - 1)); // 바닥 바로 위 칸 = 벽 앞면 (벽돌)
            TileBase t = face ? (((c.x % 2) + 2) % 2 == 0 ? faceA : faceB) : top;
            if (t == null) continue;
            var p = new Vector3Int(c.x, c.y, 0);
            wall.SetTile(p, t);
            if (floors[0] != null) ground.SetTile(p, floors[0]); // 벽 밑에도 바닥 (카메라 경계용)
            wallCount++;
        }
        ground.CompressBounds();
        wall.CompressBounds();
        log.Add($"타일: 바닥 {floorCount}칸, 벽 {wallCount}칸 (1.5배)");

        // 오브젝트 위치 1.5배
        var all = new List<Transform>();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (SkipRoots.Contains(root.name) || root.GetComponent<Canvas>() != null) continue;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (!(t is RectTransform) && t.GetComponentInParent<Canvas>(true) == null) all.Add(t);
        }
        var oldPos = new Dictionary<Transform, Vector3>();
        foreach (Transform t in all) oldPos[t] = t.position;
        foreach (Transform t in all)
        {
            Undo.RecordObject(t, "Scale Positions");
            Vector3 p = oldPos[t];
            t.position = new Vector3(p.x * Scale, p.y * Scale, p.z);
        }
        int lights = 0;
        foreach (Transform t in all)
        {
            var l = t.GetComponent<Light2D>();
            if (l == null || l.lightType != Light2D.LightType.Point) continue;
            Undo.RecordObject(l, "Light Radius");
            l.pointLightOuterRadius *= Scale;
            l.pointLightInnerRadius *= Scale;
            lights++;
        }
        log.Add($"오브젝트 {all.Count}개 위치 1.5배, 빛 {lights}개 반경 1.5배");

        // 석문은 넓어진 복도를 다 막도록
        GameObject gate = Find("Gate_G");
        if (gate != null)
        {
            var box = gate.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                Undo.RecordObject(box, "Gate Size");
                Vector3 ls = gate.transform.lossyScale;
                box.size = new Vector2(7f / Mathf.Max(0.01f, Mathf.Abs(ls.x)), box.size.y);
                box.offset = Vector2.zero;
            }
        }

        // 벽화 복도: 벽화 4장 + 횃불 + 시작 자리
        float wallY = gy1 + 1; // 복도 위쪽 벽 앞면 줄
        BuildGallery(gx0, gx1, gy0, gy1, wallY, log);
        Vector3 center = new Vector3((gx0 + gx1 + 1) * 0.5f, (gy0 + gy1 + 1) * 0.5f, 0f);
        MovePlayerStart(new Vector3(gx0 + 1.5f, (gy0 + gy1 + 1) * 0.5f, 0f), log);
        return center;
    }

    private static void BuildGallery(int gx0, int gx1, int gy0, int gy1, float wallY, List<string> log)
    {
        GameObject root = Find("Anubis_MuralGallery");
        if (root == null)
        {
            root = new GameObject("Anubis_MuralGallery");
            Undo.RegisterCreatedObjectUndo(root, "Mural Gallery");
        }
        Sprite bubble = S("Assets/image/ui/UI_Prompt_New.png");
        float span = gx1 - gx0 - 6f;
        for (int i = 1; i <= 4; i++)
        {
            float x = gx0 + 3f + span * (i - 0.5f) / 4f;
            string n = $"Mural_Anubis_{i}";
            Transform old = root.transform.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var go = new GameObject(n);
            Undo.RegisterCreatedObjectUndo(go, "Mural");
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(x, wallY - 0.1f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = S($"Assets/image/Anubis/Story/Anubis_Mural{i}.png");
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.6f, 2.4f);
            col.offset = new Vector2(0f, -0.4f);
            var b = new GameObject("NewBubble");
            b.transform.SetParent(go.transform, false);
            b.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var bsr = b.AddComponent<SpriteRenderer>();
            bsr.sprite = bubble;
            if (bubble != null) FitHeight(bsr, 0.55f);
            var mural = go.AddComponent<AnubisMural>();
            mural.EditorSetup(i, 49 + i, sr, bsr);
            if (sr.sprite == null) log.Add($"경고: Anubis_Mural{i}.png 없음 -> Tools/AnubisArt/anubis_murals.py 그림이 프로젝트에 있는지 확인");

            // 벽화 사이 횃불
            if (i < 4)
            {
                float tx = gx0 + 3f + span * i / 4f;
                MakeSconce(root.transform, $"Torch_Gallery_{i}", new Vector3(tx, wallY + 0.2f, 0f), 4.5f);
            }
        }
        MakeSconce(root.transform, "Torch_Gallery_0", new Vector3(gx0 + 1.2f, wallY + 0.2f, 0f), 4.5f);
        log.Add("벽화 복도: 벽화 4장(E로 보기, 수첩 노트 50~53) + 벽 횃불 4개");
    }

    private static void MovePlayerStart(Vector3 pos, List<string> log)
    {
        var pc = Object.FindFirstObjectByType<PlayerController2D>(FindObjectsInactive.Include);
        if (pc == null) { log.Add("경고: 플레이어를 못 찾아 시작 위치를 못 옮김"); return; }
        Undo.RecordObject(pc.transform, "Player Start");
        pc.transform.position = new Vector3(pos.x, pos.y, pc.transform.position.z);
        log.Add($"플레이어 시작 위치: 벽화 복도 서쪽 끝 ({pos.x:0.#}, {pos.y:0.#})");
    }

    // ================= 2) 그림 바꾸기 =================
    // [수정] 아트팀 그림 대신 타일과 같은 도트 그림(Tools/AnubisArt/anubis_props.py, 24px = 1칸)으로 교체
    //  - 처음 임시 그림(image/Test/Object)이든, 지난번에 바꾼 아트팀 그림이든 모두 찾아서 바꿈
    //  - 도트 그림은 크기 배율 1 그대로 (픽셀이 고르게 보이게)
    private const string W = "Assets/image/Anubis/World/";

    private static void ReplaceArt(List<string> log)
    {
        Sprite sconce = S("Assets/Resources/Horus/PixelFx/HO_Sconce_Base.png");
        Sprite stele = S(W + "Anubis_Obj_Stele.png");
        Sprite altar = S(W + "Anubis_Obj_Altar.png");
        Sprite gate = S(W + "Anubis_Obj_JudgeGate.png");
        Sprite pillar = S(W + "Anubis_Obj_Pillar.png");
        Sprite statue = S(W + "Anubis_Obj_Statue.png");
        Sprite scarab = S(W + "Anubis_Obj_Scarab.png");
        Sprite seal = S(W + "Anubis_Obj_SealStone.png");
        Sprite floorSeal = S(W + "Anubis_Obj_FloorSeal.png");
        var scrolls = new[] { S(W + "Anubis_Obj_Scroll1.png"), S(W + "Anubis_Obj_Scroll2.png"), S(W + "Anubis_Obj_Scroll3.png") };
        var jars = new[] { S(W + "Anubis_Obj_Jar1.png"), S(W + "Anubis_Obj_Jar2.png"), S(W + "Anubis_Obj_Jar3.png"), S(W + "Anubis_Obj_Jar4.png") };
        if (pillar == null) log.Add("경고: Assets/image/Anubis/World 도트 그림이 없음 -> anubis_props.py 그림이 프로젝트에 있는지 확인");

        int torches = 0, steles = 0, altars = 0, misc = 0, pieces = 0, decor = 0;
        // 부모부터 처리 (부모 크기가 바뀌어도 자식은 자기 차례에 다시 맞춤)
        var list = new List<SpriteRenderer>(Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        list.Sort((a, b) => Depth(a.transform).CompareTo(Depth(b.transform)));
        foreach (SpriteRenderer sr in list)
        {
            if (sr.gameObject.scene != SceneManager.GetActiveScene() || sr.GetComponentInParent<Canvas>(true) != null) continue;
            if (sr.transform.root.name == "AnubisTrials" || sr.transform.root.name == "Grid_Backup") continue;
            // 임시 그림은 조각 이름이 "Pillar_0"처럼 _0이 붙음 -> 그림 파일(텍스처) 이름으로 비교
            string sp = sr.sprite == null ? "" : (sr.sprite.texture != null ? sr.sprite.texture.name : sr.sprite.name);
            string go = sr.gameObject.name;

            if (sp == "Light_on" || sp == "Light_off" || (sp == "HO_Sconce_Base" && sr.GetComponent<HorusPixelFlame>() == null))
            {
                if (sconce == null) continue;
                Swap(sr, sconce, 1.0f);
                AddFlame(sr.gameObject, sconce);
                torches++;
            }
            else if (Is(sp, "Slate", "Anubis_Obj_Stele") && stele != null) { Native(sr, stele); steles++; }
            else if (Is(sp, "situation_off", "situation_on", "A_P6_01", "A_P6_02", "Anubis_Obj_Altar") && altar != null) { Native(sr, altar); altars++; }
            else if (Is(sp, "P5_off", "P5_on", "The Gate of Anubis", "Anubis_Obj_JudgeGate") && gate != null) { Native(sr, gate); altars++; }
            else if (Is(sp, "Pillar", "pillar-Anubis", "Anubis_Obj_Pillar") && pillar != null) { Native(sr, pillar); misc++; }
            else if (Is(sp, "statue", "Ob_00", "Anubis_Obj_Statue") && statue != null) { Native(sr, statue); misc++; }
            else if ((Is(sp, "Scarab", "Anubis_Obj_Scarab") || sp.StartsWith("A-01")) && scarab != null) { Native(sr, scarab); misc++; }
            else if (go == "Gate_G" && seal != null) { Native(sr, seal); misc++; }
            else if (go == "Floor_AnubisMotif" && floorSeal != null) { Native(sr, floorSeal); sr.color = Color.white; decor++; }
            else if (go.StartsWith("Deco_Jar_"))
            {
                Sprite j = jars[Mathf.Abs(go.GetHashCode()) % jars.Length];
                if (j == null) continue;
                Native(sr, j);
                decor++;
            }
            else if (go.StartsWith("ScrollPiece_"))
            {
                int k = 0;
                int.TryParse(go.Substring("ScrollPiece_".Length), out k);
                Sprite p = scrolls[Mathf.Abs(k - 1) % scrolls.Length];
                if (p == null) continue;
                Native(sr, p);
                Undo.RecordObject(sr, "Scroll Piece");
                sr.color = Color.white;
                pieces++;
            }
        }
        log.Add($"그림 교체(도트): 횃불 {torches}, 비석 {steles}, 제단 {altars}, 기둥/석상/스카라베/석문 {misc}, 양피지 조각 {pieces}, 장식 {decor}");
    }

    private static bool Is(string name, params string[] options)
    {
        foreach (string o in options) if (name == o) return true;
        return false;
    }

    // 도트 그림 원래 크기 그대로 (24px = 1칸, 배율 1)
    private static void Native(SpriteRenderer sr, Sprite sprite) => Swap(sr, sprite, sprite.bounds.size.y);

    // 그림을 바꾸고, 세상 크기(높이)를 맞추고, 같은 오브젝트의 BoxCollider2D 세상 크기는 그대로 유지
    private static void Swap(SpriteRenderer sr, Sprite sprite, float worldHeight)
    {
        Undo.RecordObject(sr, "Swap Sprite");
        Undo.RecordObject(sr.transform, "Swap Sprite");
        var box = sr.GetComponent<BoxCollider2D>();
        Vector2 boxWorld = Vector2.zero, offWorld = Vector2.zero;
        Vector3 before = sr.transform.lossyScale;
        if (box != null)
        {
            boxWorld = new Vector2(box.size.x * Mathf.Abs(before.x), box.size.y * Mathf.Abs(before.y));
            offWorld = new Vector2(box.offset.x * before.x, box.offset.y * before.y);
        }
        // 자식(빛, 말풍선, 다른 기둥 등)의 세상 위치는 그대로 두기
        var kids = new List<(Transform t, Vector3 pos, Vector3 scale)>();
        foreach (Transform c in sr.transform)
        {
            Undo.RecordObject(c, "Keep Child");
            kids.Add((c, c.position, c.lossyScale));
        }
        sr.sprite = sprite;
        sr.color = new Color(1f, 1f, 1f, sr.color.a);
        sr.drawMode = SpriteDrawMode.Simple;
        FitHeight(sr, worldHeight);
        Vector3 ps = sr.transform.lossyScale;
        foreach (var k in kids)
        {
            k.t.localScale = new Vector3(k.scale.x / NonZero(ps.x), k.scale.y / NonZero(ps.y), k.t.localScale.z);
            k.t.position = k.pos;
        }
        if (box != null)
        {
            Undo.RecordObject(box, "Keep Collider");
            Vector3 after = sr.transform.lossyScale;
            box.size = new Vector2(boxWorld.x / Mathf.Max(0.0001f, Mathf.Abs(after.x)), boxWorld.y / Mathf.Max(0.0001f, Mathf.Abs(after.y)));
            box.offset = new Vector2(offWorld.x / (Mathf.Abs(after.x) < 0.0001f ? 1f : after.x), offWorld.y / (Mathf.Abs(after.y) < 0.0001f ? 1f : after.y));
        }
    }

    private static void SwapWidth(SpriteRenderer sr, Sprite sprite, float worldWidth)
    {
        float h = sprite.bounds.size.x > 0.0001f ? worldWidth * sprite.bounds.size.y / sprite.bounds.size.x : 1f;
        Swap(sr, sprite, h);
        var box = sr.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Vector3 ls = sr.transform.lossyScale;
            box.size = new Vector2(worldWidth / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), Mathf.Max(box.size.y, 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.y))));
        }
    }

    private static float NonZero(float v) => Mathf.Abs(v) < 0.0001f ? 0.0001f : v;

    private static int Depth(Transform t)
    {
        int d = 0;
        for (Transform p = t.parent; p != null; p = p.parent) d++;
        return d;
    }

    private static void FitHeight(SpriteRenderer sr, float worldHeight)
    {
        if (sr.sprite == null) return;
        float h = sr.sprite.bounds.size.y;
        if (h <= 0.0001f) return;
        Transform t = sr.transform;
        Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
        float k = worldHeight / h;
        float sx = Mathf.Sign(t.localScale.x == 0f ? 1f : t.localScale.x);
        t.localScale = new Vector3(sx * k / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), k / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
    }

    // 바스테트 방과 같은 벽 횃대 + 움직이는 픽셀 불꽃 (HorusPixelFlame, 불꽃 그림은 Resources/Horus/PixelFx)
    private static void AddFlame(GameObject go, Sprite baseSprite)
    {
        var flame = go.GetComponent<HorusPixelFlame>();
        if (flame == null) flame = Undo.AddComponent<HorusPixelFlame>(go);
        var frames = new Sprite[8];
        for (int i = 0; i < 8; i++) frames[i] = S($"Assets/Resources/Horus/PixelFx/HO_Flame_{i}.png");
        flame.Setup(frames, baseSprite);
        EditorUtility.SetDirty(flame);
    }

    private static void MakeSconce(Transform parent, string n, Vector3 pos, float radius)
    {
        Transform old = parent.Find(n);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var go = new GameObject(n);
        Undo.RegisterCreatedObjectUndo(go, "Sconce");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        Sprite b = S("Assets/Resources/Horus/PixelFx/HO_Sconce_Base.png");
        sr.sprite = b;
        sr.sortingLayerName = "Objects";
        var lgo = new GameObject("Light");
        lgo.transform.SetParent(go.transform, false);
        lgo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        var l = lgo.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = 0.5f;
        l.intensity = 1.6f;
        l.color = new Color(1f, 0.72f, 0.42f);
        if (b != null) AddFlame(go, b);
    }

    // ================= 3) 분위기 장식 =================
    private static void AddDecor(List<string> log)
    {
        GameObject root = new GameObject("Anubis_Decor");
        Undo.RegisterCreatedObjectUndo(root, "Decor");

        // 홀 바닥 가운데 아누비스 문양 (바닥 위, 물건 아래)
        Sprite motif = S("Assets/TilePalettes/Central/Imige/Anubis_Motif.png");
        GameObject hub = Find("Obj_Puzzle/Altar_A2_Gear") ?? Find("Altar_A2_Gear");
        if (motif != null)
        {
            var go = new GameObject("Floor_AnubisMotif");
            go.transform.SetParent(root.transform, false);
            go.transform.position = hub != null ? hub.transform.position + new Vector3(0f, -2.2f, 0f) : Vector3.zero;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = motif;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 5;
            sr.color = new Color(1f, 1f, 1f, 0.55f);
            FitHeight(sr, 4.5f);
        }

        // 방마다 단지 장식 (제단 양옆 뒤쪽, 충돌 없음)
        int jars = 0;
        string[] altars = { "Altar_A1_Sand", "Altar_A3_Lever", "Altar_A4_MagicSquare", "Altar_A5_Main" };
        for (int a = 0; a < altars.Length; a++)
        {
            GameObject altar = Find(altars[a]);
            if (altar == null) continue;
            for (int k = 0; k < 2; k++)
            {
                Sprite jar = S($"Assets/image/A_P/A_P3/A_P3_0{1 + (a * 2 + k) % 6}.png");
                if (jar == null) continue;
                var go = new GameObject($"Deco_Jar_{altars[a]}_{k}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = altar.transform.position + new Vector3(k == 0 ? -2.2f : 2.2f, 0.6f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = jar;
                sr.sortingLayerName = "Objects";
                sr.sortingOrder = -1;
                FitHeight(sr, 0.9f);
                jars++;
            }
        }
        log.Add($"장식: 홀 바닥 아누비스 문양 + 단지 {jars}개");
    }

    // ================= 4) 비석 글 / 신상 대사 =================
    private static void RewriteSteles(List<string> log)
    {
        var texts = new (string id, string title, string body)[]
        {
            ("ANUBIS_HALL", "심판의 전당",
                "제단 넷, 시험 넷. 제단에 손을 얹으면 두아트의 시험장으로 끌려간다.\n시험을 통과할 때마다 보물 하나가 돌아오고 다음 제단이 깨어난다.\n보물 넷이 모이면 남쪽 심판의 문이 열린다. 그 안에서는 네 시험을 한꺼번에 치른다."),
            ("ANUBIS_A1", "카노푸스 단지의 방",
                "시험장 입구 옆 네 아들의 원판을 마우스로 맞추면 받침이 깨어난다.\n개코원숭이는 나일이 흘러가는 쪽, 사람은 흘러오는 쪽, 자칼은 해 뜨는 쪽, 매는 해 지는 쪽.\n그다음 단지를 밀어 같은 그림의 받침에. 당길 수는 없다. (Z 되돌리기, R 처음으로)"),
            ("ANUBIS_A2", "42 심판관의 회랑",
                "입구 옆 장치에서 찢어진 기록의 앞 조각과 뒤 조각을 마우스로 맞춰 망자의 기록을 되살려라.\n기록에 있는 죄를 '했다', 없는 죄를 '하지 않았다'고 한 바닥만 참이다.\n거짓을 밟으면 처음 자리로 떨어진다."),
            ("ANUBIS_A3", "저울추의 방",
                "추 넷은 생김새가 같다. 입구 옆 토트의 저울에서 마우스로 달아 보아 무게를 밝혀라 (횟수 제한).\n추를 E로 들어 저울대에 모두 올리고, 왼쪽(무게 x 칸)과 오른쪽이 같을 때 레버를 당겨라.\n틀리면 추가 모두 처음 자리로 굴러간다."),
            ("ANUBIS_A4", "자칼의 길",
                "자칼은 잠들어 있다. 입구 옆 사흐의 별자리 고리를 마우스로 돌려 별을 한 줄로 세우면 깨어난다.\n확인 지점마다 자칼이 길을 한 번 보여 주고 발자국은 곧 사라진다. Q로 세 번까지 다시 부른다.\n횃불 빛 밖은 보이지 않는다. 라의 불씨와 바스테트의 그릇이 빛을 넓혀 준다."),
        };
        int n = 0;
        foreach (var t in texts)
        {
            var data = AssetDatabase.LoadAssetAtPath<ClueData>($"{ClueFolder}Clue_{t.id}.asset");
            if (data == null) { log.Add($"비석 글 {t.id}: 에셋 없음 -> 건너뜀"); continue; }
            var so = new SerializedObject(data);
            so.FindProperty("day.title").stringValue = t.title;
            so.FindProperty("day.body").stringValue = t.body;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(data);
            n++;
        }
        log.Add($"비석 글 {n}개를 새 시험 규칙으로");
    }

    private static void SetupShrine(List<string> log)
    {
        GameObject statue = Find("statue_0");
        if (statue == null) { log.Add("오른쪽 석상(statue_0)이 없어 아누비스 신상 대화를 건너뜀"); return; }
        var shrine = statue.GetComponent<AnubisShrine>();
        if (shrine == null) shrine = Undo.AddComponent<AnubisShrine>(statue);
        if (statue.GetComponent<Collider2D>() == null)
        {
            var box = Undo.AddComponent<BoxCollider2D>(statue);
            box.isTrigger = true;
        }
        Transform bt = statue.transform.Find("NewBubble");
        SpriteRenderer bubble;
        if (bt == null)
        {
            var b = new GameObject("NewBubble");
            Undo.RegisterCreatedObjectUndo(b, "Shrine Bubble");
            b.transform.SetParent(statue.transform, false);
            bubble = b.AddComponent<SpriteRenderer>();
            bubble.sprite = S("Assets/image/ui/UI_Prompt_New.png");
            bubble.sortingLayerName = "Objects";
            bubble.sortingOrder = 5;
            var sr = statue.GetComponent<SpriteRenderer>();
            float top = sr != null && sr.sprite != null ? sr.sprite.bounds.max.y : 2f;
            b.transform.localPosition = new Vector3(0f, top + 0.3f / Mathf.Max(0.01f, statue.transform.lossyScale.y), 0f);
            b.transform.localScale = Vector3.one / Mathf.Max(0.01f, statue.transform.lossyScale.y) * 0.5f;
        }
        else bubble = bt.GetComponent<SpriteRenderer>();

        var so = new SerializedObject(shrine);
        so.FindProperty("dialogue").objectReferenceValue = Object.FindFirstObjectByType<RaDialogue>(FindObjectsInactive.Include);
        so.FindProperty("newBubble").objectReferenceValue = bubble;
        Lines(so, "introLines",
            (0, "망자여, 두아트의 심판정에 온 것을 환영한다. 나는 저울을 지키는 자, 아누비스다."),
            (2, "네 심장은 마아트의 깃털과 함께 저울에 오른다. 그 전에 네 제단에서 시험을 치러라."),
            (0, "제단에 손을 얹으면 시험장으로 끌려간다. 단지를 밀고, 참된 고백을 밟고, 추를 나르고, 자칼을 따르라."),
            (0, "비석과 바닥의 양피지 조각이 각 시험의 규칙을 말해 줄 것이다."));
        Lines(so, "progressLines",
            (0, "불이 켜진 제단으로 가라. 시험을 하나 통과할 때마다 다음 제단이 깨어난다."),
            (0, "시험장에서 막히면 R로 다시, Z로 한 걸음 되돌려라. X로 나오면 그 시험은 처음부터다."));
        Lines(so, "readyLines",
            (1, "네 개의 보물을 모두 되찾았구나."),
            (2, "남쪽 심판의 문으로 가라. 그 안에서는 어둠, 고백, 단지, 저울을 한꺼번에 치른다."),
            (2, "실수가 쌓이면 암무트가 깨어난다. 다른 신의 부적을 지녔다면 한 번은 너를 지켜 줄 것이다. 부적이 없다면... 미라가 되어 영원히 떠돌 것이다."));
        Lines(so, "penaltyLines",
            (2, "저울이 기울었고, 부적이 부서졌다."),
            (0, "시험의 문양은 모두 바뀌었다. 다시 걸어라."));
        Lines(so, "clearedLines",
            (1, "심장과 깃털이 평형을 이루었다. 너의 영혼은 진실하다."),
            (1, "마지막 형판을 가져가라. 큐브의 여섯 면이 모이면, 멈춘 배가 다시 떠오를 것이다."));
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(shrine);
        log.Add("오른쪽 석상(statue_0) = 아누비스 신상 대화 (새 대사)");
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

    // ================= 5) 이야기 =================
    private static void SetupStory(Vector3 galleryCenter, List<string> log)
    {
        GameObject managers = Find("Managers");
        var story = Object.FindFirstObjectByType<AnubisStory>(FindObjectsInactive.Include);
        if (story == null)
        {
            var go = new GameObject("AnubisStory");
            Undo.RegisterCreatedObjectUndo(go, "Anubis Story");
            if (managers != null) go.transform.SetParent(managers.transform, false);
            story = go.AddComponent<AnubisStory>();
        }
        story.EditorSetup(S("Assets/image/Illustration/Anubis.png"), S("Assets/image/Common/Icon/Common_Icon_Scarab.png"));
        EditorUtility.SetDirty(story);

        var intro = Object.FindFirstObjectByType<AnubisTempleIntro>(FindObjectsInactive.Include);
        if (intro == null)
        {
            var go = new GameObject("AnubisTempleIntro");
            Undo.RegisterCreatedObjectUndo(go, "Anubis Intro");
            if (managers != null) go.transform.SetParent(managers.transform, false);
            intro = go.AddComponent<AnubisTempleIntro>();
        }
        Transform look = intro.transform.Find("LookAt");
        if (look == null)
        {
            look = new GameObject("LookAt").transform;
            look.SetParent(intro.transform, false);
        }
        look.position = galleryCenter;
        intro.EditorSetup(look);
        EditorUtility.SetDirty(intro);
        log.Add("이야기: AnubisStory(초상화) + AnubisTempleIntro(처음 들어왔을 때, 벽화 복도)");
    }

    // 암무트 그림 중 테두리가 있는 한 장(A-07-SPECIAL)을 입 벌리기 연출에서 뺌
    private static void FixTrialArt(List<string> log)
    {
        var art = AssetDatabase.LoadAssetAtPath<AnubisTrialArt>("Assets/Scripts/Puzzles/Anubis/Data/Trial/AnubisTrialArt.asset");
        if (art == null) return;
        // [추가] 시험 판 장치도 도트 그림으로
        Sprite dev = S(W + "Anubis_Obj_Device.png"), devOn = S(W + "Anubis_Obj_Device_On.png");
        if (dev != null && art.device != dev) { art.device = dev; art.deviceOn = devOn; EditorUtility.SetDirty(art); log.Add("시험 판 장치 그림 -> 도트 그림"); }
        if (art.ammitOpen == null) return;
        var keep = new List<Sprite>();
        foreach (Sprite s in art.ammitOpen) if (s != null && s.name != "A-07-SPECIAL" && (s.texture == null || s.texture.name != "A-07-SPECIAL")) keep.Add(s);
        if (keep.Count == art.ammitOpen.Length) return;
        art.ammitOpen = keep.ToArray();
        EditorUtility.SetDirty(art);
        log.Add("암무트 입 벌리기 그림에서 테두리 있는 A-07-SPECIAL 뺌");
    }

    // ================= 공용 =================
    private static Tilemap FindTilemap(string n)
    {
        foreach (Tilemap t in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == n && t.transform.parent != null && t.transform.parent.name == "Grid") return t;
        return null;
    }

    private static TileBase Tile(string n) => AssetDatabase.LoadAssetAtPath<TileBase>(TileFolder + n + ".asset");

    private static Sprite S(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) return sp;
        return null;
    }

    private static GameObject Find(string pathOrName)
    {
        GameObject g = GameObject.Find(pathOrName);
        if (g != null) return g;
        string n = pathOrName.Contains("/") ? pathOrName.Substring(pathOrName.LastIndexOf('/') + 1) : pathOrName;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == n && t.gameObject.scene == SceneManager.GetActiveScene() && t.root.name != "Grid_Backup") return t.gameObject;
        return null;
    }
}
