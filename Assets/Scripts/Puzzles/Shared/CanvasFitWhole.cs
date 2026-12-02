using UnityEngine;
using UnityEngine.UI;

// [추가] 1920x1080 기준으로 만든 화면이 어떤 화면 비율에서도 잘리지 않게 맞춤
// - 화면이 16:9보다 넓으면(가로로 긴 모니터, Game 창) 높이에 맞춤 -> 위아래가 잘리지 않음
// - 16:9보다 좁으면(4:3 등) 너비에 맞춤 -> 좌우가 잘리지 않음
// 붙이는 곳: CanvasScaler(Scale With Screen Size)가 있는 Canvas. 코드에서 AddComponent로 붙임
[RequireComponent(typeof(CanvasScaler))]
public class CanvasFitWhole : MonoBehaviour
{
    private CanvasScaler scaler;
    private int lastW, lastH;

    private void Awake() => scaler = GetComponent<CanvasScaler>();

    private void OnEnable() => Apply(true);

    private void LateUpdate() => Apply(false);

    private void Apply(bool force)
    {
        if (scaler == null) scaler = GetComponent<CanvasScaler>();
        if (!force && Screen.width == lastW && Screen.height == lastH) return; // 크기가 바뀔 때만
        lastW = Screen.width;
        lastH = Screen.height;
        Vector2 r = scaler.referenceResolution;
        float screenAspect = lastH > 0 ? (float)lastW / lastH : 1f;
        float refAspect = r.y > 0f ? r.x / r.y : 16f / 9f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = screenAspect >= refAspect ? 1f : 0f;
        Debug.Log($"[CanvasFitWhole] {name}: 화면 {lastW}x{lastH} -> {(scaler.matchWidthOrHeight > 0.5f ? "높이" : "너비")}에 맞춤");
    }
}
