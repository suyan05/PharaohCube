#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 메뉴: Tools/Sobek/8. 섬이 떠오르는 순서 잠금 (통나무 대신)
// Sobek_Hub에 덧붙임 (여러 번 실행해도 됨)
//  1) 예전 통나무(Lock_S2~S4)와 어둠(Fog_S2~S4)을 끔 (지우지는 않음)
//  2) IslandRise_S2~S4 만들기: 다리 안쪽 끝의 보이지 않는 벽 + 섬 자리 어두운 물빛 + 같이 떠오를 것 목록
//     같이 떠오를 것: 섬 땅(Path_Island_Sx), 다리(Path_Bridge_Sx), 섬 위에 놓인 것(문, 비석, 기둥, 발판 장식 등)
//  3) 케프리 대사 중 '통나무' 안내를 '섬이 떠오른다' 안내로 바꿈
public static class SobekIslandRiseSetup
{
    private const string FogPath = "Assets/image/Sobek/World/Sobek_Fx_Fog.png";
    private const float HubCenterX = 23f;

    private static readonly (string id, string island, string flag)[] Islands =
    {
        ("S2", "악어 등 다리", SobekIds.FlagS1Clear),
        ("S3", "범람하는 나일", SobekIds.FlagS2Clear),
        ("S4", "두 개의 수면", SobekIds.FlagS3Clear),
    };

    // 섬 위에 있어도 같이 움직이면 안 되는 것 (이름 앞부분)
    private static readonly string[] Skip =
    {
        "Lock_", "Fog_", "IslandRise", "IslandRises", "BridgeLocks", "CameraZone", "Murals_", "Mural_", "Wall", "Water", "Flood",
        "Floor", "HiddenRoom", "Lower_", "Player", "Main Camera", "Managers", "Sobek_Croc", "Exit_", "Spine", "StatueIsland", "GaugeIsland",
    };

    [MenuItem("Tools/Sobek/8. 섬이 떠오르는 순서 잠금 (통나무 대신)", priority = 8)]
    private static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SobekIds.HubScene)
        {
            string path = FindScene(SobekIds.HubScene);
            if (path == null) { EditorUtility.DisplayDialog("섬 떠오르기", $"{SobekIds.HubScene} 씬을 찾지 못했습니다.", "확인"); return; }
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        GameObject rootGo = GameObject.Find("SobekHub");
        if (rootGo == null) { EditorUtility.DisplayDialog("섬 떠오르기", "SobekHub 오브젝트가 없습니다.", "확인"); return; }
        Transform root = rootGo.transform;
        var log = new StringBuilder("[SobekIslandRiseSetup] 섬이 떠오르는 순서 잠금\n");
        Sprite fog = LoadSprite(FogPath);

        Transform parent = Child(root, "IslandRises");
        foreach (var isl in Islands)
        {
            // 1) 예전 통나무·어둠 끔
            foreach (string old in new[] { "Lock_" + isl.id, "Fog_" + isl.id })
            {
                GameObject o = Find(old);
                if (o != null && o.activeSelf) { Undo.RecordObject(o, "예전 잠금 끔"); o.SetActive(false); log.AppendLine($"- {old}: 끔"); }
            }

            GameObject island = Find("Path_Island_" + isl.id) ?? Find("Island_" + isl.id);
            GameObject bridge = Find("Path_Bridge_" + isl.id) ?? Find("Bridge_" + isl.id);
            if (island == null || bridge == null) { log.AppendLine($"- {isl.id}: 섬/다리 오브젝트 없음 -> 건너뜀"); continue; }
            Bounds ib = RendererBounds(island), bb = RendererBounds(bridge);
            bool left = bb.center.x < HubCenterX;
            float blockX = left ? bb.max.x - 0.7f : bb.min.x + 0.7f;

            // 2) 같이 떠오를 것
            var members = new List<Transform> { island.transform, bridge.transform };
            Bounds area = ib; area.Expand(new Vector3(0.6f, 0.6f, 0f));
            // 섬 위에 그림이 있는 것만 후보 -> 얕은 것(부모)부터 넣고, 이미 넣은 것의 자식은 부모와 같이 움직이므로 뺌
            var cands = new List<Transform>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t == null || t == root || t.gameObject.scene != scene || !t.IsChildOf(root) || SkipName(t.name)) continue;
                if (t.GetComponentInParent<SobekIslandRise>() != null || members.Contains(t)) continue;
                Renderer r = t.GetComponent<Renderer>();
                bool spawnPoint = r == null && t.name == "GateSpawn_" + isl.id;
                if (r == null && !spawnPoint) continue;
                Vector3 c = r != null ? r.bounds.center : t.position;
                Vector3 size = r != null ? r.bounds.size : Vector3.zero;
                if (size.x > 9f || size.y > 9f || !area.Contains(new Vector3(c.x, c.y, area.center.z))) continue;
                cands.Add(t);
            }
            cands.Sort((a, b) => Depth(a).CompareTo(Depth(b)));
            foreach (Transform t in cands) if (!HasAncestorIn(t, members)) members.Add(t);

            GameObject go = Child(parent, "IslandRise_" + isl.id).gameObject;
            go.transform.position = new Vector3(blockX, bb.center.y, 0f);
            var col = GetOrAdd<BoxCollider2D>(go);
            col.isTrigger = false;
            col.size = new Vector2(1.1f, bb.size.y + 0.2f);
            col.offset = Vector2.zero;

            // 섬 자리 어두운 물빛
            Transform dw = go.transform.Find("DarkWater");
            if (dw == null) { var d = new GameObject("DarkWater"); Undo.RegisterCreatedObjectUndo(d, "물빛"); d.transform.SetParent(go.transform, false); dw = d.transform; }
            Bounds all = ib; all.Encapsulate(bb); all.Expand(new Vector3(0.8f, 0.8f, 0f));
            dw.position = new Vector3(all.center.x, all.center.y, 0f);
            var sr = GetOrAdd<SpriteRenderer>(dw.gameObject);
            if (fog != null) sr.sprite = fog;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(all.size.x, all.size.y);
            sr.color = new Color(0.02f, 0.08f, 0.13f, 0.75f);
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = -10;

            var rise = GetOrAdd<SobekIslandRise>(go);
            rise.EditorSetup(isl.id, isl.island, isl.flag, members.ToArray(), sr);
            EditorUtility.SetDirty(rise);
            var names = new List<string>();
            foreach (Transform m in members) names.Add(m.name);
            log.AppendLine($"- IslandRise_{isl.id}: '{isl.island}' ({isl.flag} 뒤 떠오름) 같이 떠오를 것 {members.Count}개: {string.Join(", ", names)}");
        }

        UpdateLines(log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("섬 떠오르기", log.ToString().Replace("[SobekIslandRiseSetup] ", "") +
            "\n씬을 저장했습니다. 섬마다 '같이 떠오를 것'이 맞는지 IslandRise_Sx의 Members를 확인해 주세요.", "확인");
    }

    // 케프리 안내: 통나무 -> 섬
    private static void UpdateLines(StringBuilder log)
    {
        const string oldWord = "통나무";
        const string newLine = "섬마다 시험이 있어. 한 섬의 시험을 풀면 물속에 잠긴 다음 섬이 떠오를 거야. 소용돌이 섬부터 가자.";
        int changed = 0;
        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(mb is SobekHubState) && !(mb is SobekMural)) continue;
            var so = new SerializedObject(mb);
            SerializedProperty p = so.FindProperty(mb is SobekHubState ? "introLines" : "allSeenLines");
            if (p == null || !p.isArray) continue;
            bool any = false;
            for (int i = 0; i < p.arraySize; i++)
            {
                SerializedProperty e = p.GetArrayElementAtIndex(i);
                if (!e.stringValue.Contains(oldWord)) continue;
                e.stringValue = mb is SobekHubState ? newLine : "네 섬의 시험을 지나 부적을 모으자. 시험을 하나 풀 때마다 물속에서 다음 섬이 떠오를 거야.";
                any = true;
            }
            if (any) { so.ApplyModifiedProperties(); changed++; }
        }
        log.AppendLine(changed > 0 ? $"- 케프리 대사 {changed}곳: 통나무 안내 -> 섬이 떠오른다 안내" : "- 케프리 대사: 통나무 안내 없음 (그대로)");
    }

    // ================= 도우미 =================
    private static bool SkipName(string n)
    {
        foreach (string s in Skip) if (n.StartsWith(s)) return true;
        return false;
    }

    private static int Depth(Transform t)
    {
        int d = 0;
        for (Transform p = t.parent; p != null; p = p.parent) d++;
        return d;
    }

    private static bool HasAncestorIn(Transform t, List<Transform> list)
    {
        for (Transform p = t.parent; p != null; p = p.parent) if (list.Contains(p)) return true;
        return false;
    }

    private static Bounds RendererBounds(GameObject go)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) return r.bounds;
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer c in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(c.bounds);
        return b;
    }

    private static GameObject Find(string objName)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == objName && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    private static Transform Child(Transform parent, string objName)
    {
        Transform t = parent.Find(objName);
        if (t != null) return t;
        GameObject found = Find(objName);
        if (found != null) return found.transform;
        var go = new GameObject(objName);
        Undo.RegisterCreatedObjectUndo(go, objName);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static Sprite LoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) return sp;
        return null;
    }

    private static string FindScene(string sceneName)
    {
        foreach (string guid in AssetDatabase.FindAssets($"{sceneName} t:Scene"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName) return path;
        }
        return null;
    }
}
#endif
