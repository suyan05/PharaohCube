#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [추가] 메뉴: Tools/Bastet/카메라 방 영역 만들기
// 퍼즐 방(B1~B5) 가이드마다 자식 "CameraZone" (가운데 홀은 기본 카메라)(CameraRoomZone + 트리거)을 만듦
// -> 방에 들어가면 카메라가 방 밖(파란 빈 화면)을 보여 주지 않고, 큰 방(B5 16x7)은 방 전체가 보이게 줌 아웃
// + Main Camera의 CameraFollow2D 맵 경계(Bounds Tilemap)가 비어 있으면 Ground 타일맵을 넣음 (통로에서도 맵 밖 안 보임)
// [수정] 방 크기를 가이드(BastetRoomArea.Size)가 아니라 지금 칠한 Ground 타일에서 찾음
//        -> 맵을 넓혀 다시 칠한 뒤 이 메뉴만 다시 누르면 카메라가 새 방 전체를 보여 줌
public static class BastetCameraZones
{
    [MenuItem("Tools/Bastet/카메라 방 영역 만들기")]
    private static void Menu()
    {
        var log = new StringBuilder("[BastetCameraZones] 카메라 방 영역\n");
        int n = Build(log);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("카메라 방 영역", n > 0 ? $"방 {n}개에 카메라 영역을 만들었습니다.\nPlay 해서 방마다 화면을 확인한 뒤 Ctrl+S" :
            "방 가이드(BastetRoomArea)를 찾지 못했습니다.\n먼저 Tools/Bastet/★ 지금 맵(타일)에 맞춰 배치를 실행해 주세요.", "확인");
    }

    public static int Build(StringBuilder log)
    {
        int count = 0;
        Tilemap groundMap = FindGround(); // [추가]
        if (groundMap == null) log.AppendLine("- 경고: Ground 타일맵이 없음 -> 방 가이드 크기로 만듦");
        foreach (BastetRoomArea area in Object.FindObjectsByType<BastetRoomArea>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // [수정] 가운데 홀은 넓어서 전체를 보여 주면 너무 작아짐 -> 기본 카메라 (영역 없음)
            if (area.name == "Hall_Center")
            {
                Transform old = area.transform.Find("CameraZone");
                if (old != null) { Undo.DestroyObjectImmediate(old.gameObject); log.AppendLine("- Hall_Center: 카메라 영역 지움 (기본 카메라)"); }
                continue;
            }
            Transform t = area.transform.Find("CameraZone");
            if (t == null)
            {
                var go = new GameObject("CameraZone");
                Undo.RegisterCreatedObjectUndo(go, "CameraZone");
                go.transform.SetParent(area.transform, false);
                t = go.transform;
            }
            // [수정] 지금 타일에서 방 바닥 사각형을 찾아 그 가운데에 놓음 (못 찾으면 가이드 크기)
            Vector2 floor = area.Size;
            Vector3 center = area.transform.position;
            if (groundMap != null && FindFloorRect(groundMap, area.transform.position, out Vector3 c, out Vector2 s2))
            {
                center = c;
                floor = s2;
            }
            else log.AppendLine($"- {area.name}: 타일에서 방을 못 찾아 가이드 크기 사용");
            t.position = new Vector3(center.x, center.y, area.transform.position.z);
            var box = t.GetComponent<BoxCollider2D>();
            if (box == null) box = Undo.AddComponent<BoxCollider2D>(t.gameObject);
            box.isTrigger = true;
            var zone = t.GetComponent<CameraRoomZone>();
            if (zone == null) zone = Undo.AddComponent<CameraRoomZone>(t.gameObject);
            // 트리거 = 방 바닥 크기 (통로 입구에서 바로 바뀌지 않게 가로·세로 0.5칸씩 안쪽)
            Vector2 size = floor - new Vector2(0.5f, 0.5f);
            zone.EditorSetup(size, new Vector4(1.25f, 1.25f, 1.25f, 2.5f));
            EditorUtility.SetDirty(zone);
            count++;
            log.AppendLine($"- {area.name}: 카메라 영역 {floor.x:0.#} x {floor.y:0.#}칸 (가운데 {center.x:0.##}, {center.y:0.##})");
        }

        // 맵 경계
        Camera main = Camera.main;
        // [수정] 맵 경계도 늘어난 Ground로 (비어 있을 때만 넣던 것을 항상 Ground로)
        CameraFollow2D follow = main != null ? main.GetComponent<CameraFollow2D>() : null;
        if (follow != null)
        {
            var so = new SerializedObject(follow);
            SerializedProperty p = so.FindProperty("boundsTilemap");
            if (p != null && groundMap != null && p.objectReferenceValue != groundMap)
            {
                Tilemap ground = groundMap;
                ground.CompressBounds(); // 지운 칸까지 경계에 남지 않게
                if (ground != null)
                {
                    p.objectReferenceValue = ground;
                    so.ApplyModifiedProperties();
                    log.AppendLine("- Main Camera 맵 경계 = Ground 타일맵");
                }
            }
        }
        else log.AppendLine("- 경고: Main Camera에 CameraFollow2D 없음");

        if (count > 0) EditorSceneManager.MarkAllScenesDirty();
        return count;
    }

    // ================= [추가] 타일에서 방 찾기 =================
    private static Tilemap FindGround()
    {
        foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tm.name == "Ground") return tm;
        return null;
    }

    // seed(방 가이드 위치)를 포함하는 '바닥만으로 된' 사각형 중 가장 덜 길쭉하고 큰 것 = 그 방
    // (통로는 폭이 2~3칸이라 짧은 변이 작아서 뽑히지 않음)
    private static bool FindFloorRect(Tilemap ground, Vector3 seedWorld, out Vector3 center, out Vector2 size)
    {
        center = seedWorld;
        size = Vector2.zero;
        ground.CompressBounds();
        BoundsInt b = ground.cellBounds;
        int w = b.size.x, h = b.size.y;
        if (w <= 0 || h <= 0) return false;

        // 바닥 칸 누적합 (사각형 안이 전부 바닥인지 O(1)로 확인)
        var sum = new int[w + 1, h + 1];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                sum[x + 1, y + 1] = (ground.HasTile(new Vector3Int(b.xMin + x, b.yMin + y, 0)) ? 1 : 0)
                                    + sum[x, y + 1] + sum[x + 1, y] - sum[x, y];

        Vector3Int sc = ground.WorldToCell(seedWorld);
        int sx = sc.x - b.xMin, sy = sc.y - b.yMin;
        if (!IsFloor(sum, sx, sy, w, h) && !NearestFloor(sum, w, h, ref sx, ref sy)) return false;

        int bestScore = -1, bx0 = 0, by0 = 0, bx1 = 0, by1 = 0;
        for (int x0 = sx; x0 >= 0 && IsFloor(sum, x0, sy, w, h); x0--)
            for (int x1 = sx; x1 < w && IsFloor(sum, x1, sy, w, h); x1++)
                for (int y0 = sy; y0 >= 0; y0--)
                {
                    if (Count(sum, x0, y0, x1, sy) != (x1 - x0 + 1) * (sy - y0 + 1)) break;
                    for (int y1 = sy; y1 < h; y1++)
                    {
                        int rw = x1 - x0 + 1, rh = y1 - y0 + 1;
                        if (Count(sum, x0, y0, x1, y1) != rw * rh) break;
                        int score = Mathf.Min(rw, rh) * 10000 + rw * rh; // 짧은 변 우선, 그다음 넓이
                        if (score > bestScore) { bestScore = score; bx0 = x0; by0 = y0; bx1 = x1; by1 = y1; }
                    }
                }
        if (bestScore < 0) return false;

        Vector3 min = ground.CellToWorld(new Vector3Int(b.xMin + bx0, b.yMin + by0, 0));
        Vector3 max = ground.CellToWorld(new Vector3Int(b.xMin + bx1 + 1, b.yMin + by1 + 1, 0));
        center = (min + max) * 0.5f;
        size = new Vector2(max.x - min.x, max.y - min.y);
        return true;
    }

    private static int Count(int[,] s, int x0, int y0, int x1, int y1) =>
        s[x1 + 1, y1 + 1] - s[x0, y1 + 1] - s[x1 + 1, y0] + s[x0, y0];

    private static bool IsFloor(int[,] s, int x, int y, int w, int h) =>
        x >= 0 && y >= 0 && x < w && y < h && Count(s, x, y, x, y) == 1;

    // 가이드 자리가 벽이면 가장 가까운 바닥 칸 (반경 6칸)
    private static bool NearestFloor(int[,] s, int w, int h, ref int sx, ref int sy)
    {
        for (int r = 1; r <= 6; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (IsFloor(s, sx + dx, sy + dy, w, h)) { sx += dx; sy += dy; return true; }
        return false;
    }
}
#endif
