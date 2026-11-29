using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [추가] 2D 정렬 레이어 검사 (내 담당 씬: 프롤로그, 중앙 홀, 라, 호루스, 토트)
// 메뉴: PharaohCube -> 정리 -> 2D 정렬 레이어 검사 (지금 열린 씬)
//       PharaohCube -> 정리 -> 없는 정렬 레이어 고치기 (지금 열린 씬)
// 규칙 (YSortSystem과 같음)
//   - 플레이어, 물건, 벽 장식 = 플레이어와 같은 레이어(Objects) -> 발밑 높이로 자동 앞뒤 정렬
//   - 바닥 타일맵 = Objects -10, 벽 타일맵 = Objects -9 (정렬 구간 1000 아래라 항상 뒤)
//   - 순서 20 이상 = 항상 위(빛, 효과), -5 이하 또는 이름에 Floor/Ground = 항상 아래
// 검사: 지워진 레이어를 쓰는 그림(어느 레이어에도 안 맞아 Default처럼 그려짐), 플레이어와 다른 레이어의 물건을 콘솔에 표시
public static class SortingLayerAudit
{
    [MenuItem("PharaohCube/정리/2D 정렬 레이어 검사 (지금 열린 씬)")]
    private static void Audit()
    {
        try
        {
            var report = new StringBuilder();
            int bad = 0, other = 0;
            int playerLayer = PlayerLayer();
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(r is SpriteRenderer) && !(r is TilemapRenderer)) continue;
                if (!SortingLayer.IsValid(r.sortingLayerID)) { bad++; report.AppendLine($"  [없는 레이어] {Path(r.transform)} (id {r.sortingLayerID})"); }
                else if (r.sortingLayerID != playerLayer && r is SpriteRenderer) { other++; report.AppendLine($"  [다른 레이어] {Path(r.transform)} -> {r.sortingLayerName} {r.sortingOrder}"); }
            }
            Debug.Log($"[2D 레이어 검사] {EditorSceneManager.GetActiveScene().name}: 없는 레이어 {bad}개 / 플레이어와 다른 레이어 그림 {other}개 (자동 앞뒤 정렬 안 됨)\n{report}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[2D 레이어 검사] 오류: {e}");
        }
    }

    // 지워진 레이어를 쓰는 그림 -> Default (지금 그려지는 모습 그대로, 값만 바르게)
    [MenuItem("PharaohCube/정리/없는 정렬 레이어 고치기 (지금 열린 씬)")]
    private static void FixInvalid()
    {
        int n = 0;
        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (SortingLayer.IsValid(r.sortingLayerID)) continue;
            Undo.RecordObject(r, "없는 정렬 레이어 고치기");
            r.sortingLayerID = 0;
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[2D 레이어 정리] 없는 레이어 {n}개 -> Default (저장은 Ctrl+S)");
    }

    private static int PlayerLayer()
    {
        PlayerController2D p = UnityEngine.Object.FindFirstObjectByType<PlayerController2D>(FindObjectsInactive.Include);
        SpriteRenderer sr = p != null ? p.GetComponentInChildren<SpriteRenderer>(true) : null;
        return sr != null ? sr.sortingLayerID : SortingLayer.NameToID("Objects");
    }

    private static string Path(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Insert(0, t.name);
        return string.Join("/", parts);
    }
}
