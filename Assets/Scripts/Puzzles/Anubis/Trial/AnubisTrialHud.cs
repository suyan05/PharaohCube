using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [추가] 걷는 시험 화면 UI (실행 중 코드로 생성, 씬에 미리 둘 필요 없음)
// - 왼쪽 위 안내 패널: 시험 이름 / 조작 / 기록, 무게, 게이지 (내용 길이에 맞춰 높이가 늘어남)
// - 화면 덮개: 검은 화면 페이드, 흰 번쩍임 (빠지기, 들어가기, 부활 연출)
// - 큰 글자: 화면 가운데 자막 (암무트 연출)
// 해상도 대응: Canvas Scaler 1920x1080 기준, 패널은 왼쪽 위 앵커 고정
public class AnubisTrialHud : MonoBehaviour
{
    private static AnubisTrialHud instance;

    private TextMeshProUGUI panelText;
    private GameObject panel;
    private Image cover;
    private TextMeshProUGUI caption;

    public static AnubisTrialHud Get(TMP_FontAsset font)
    {
        // [수정] 글꼴 없이 먼저 만들어지면(A5 착시 입구 등) 한글이 네모로 깨짐 -> 시험 그림 묶음의 한글 글꼴을 찾아 씀
        if (font == null) font = FindKoreanFont();
        if (instance != null)
        {
            instance.ApplyFont(font);
            return instance;
        }
        var go = new GameObject("AnubisTrialHud");
        instance = go.AddComponent<AnubisTrialHud>();
        instance.Build(font);
        return instance;
    }

    private static TMP_FontAsset FindKoreanFont()
    {
        var art = FindFirstObjectByType<AnubisTrialArt>(FindObjectsInactive.Include);
        if (art != null && art.font != null) return art.font;
        Debug.LogWarning("[AnubisTrialHud] 한글 글꼴을 못 찾음 (AnubisTrialArt.font 비어 있음) -> Tools/Anubis/걷는 시험/1번 메뉴");
        return null;
    }

    // [추가] 이미 만든 화면 글자의 글꼴을 바꿈 (기본 글꼴로 만들어졌던 경우)
    private void ApplyFont(TMP_FontAsset font)
    {
        if (font == null) return;
        if (panelText != null && panelText.font != font) panelText.font = font;
        if (caption != null && caption.font != font) caption.font = font;
    }

    private void Build(TMP_FontAsset font)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45; // 토스트(AnubisToast), 획득 팝업보다 아래가 되도록 낮게 시작 -> 덮개는 아래에서 따로 올림
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // ---- 안내 패널 (왼쪽 위) ----
        panel = new GameObject("Panel");
        panel.transform.SetParent(transform, false);
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.05f, 0.04f, 0.78f);
        bg.raycastTarget = false;
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);
        rt.sizeDelta = new Vector2(680f, 160f);
        var layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 12, 14);
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize; // 글 길이에 맞춰 높이 자동

        panelText = MakeText(panel.transform, "Text", font, 25f, TextAlignmentOptions.TopLeft);
        panel.SetActive(false);

        // ---- 화면 가운데 자막 ----
        caption = MakeText(transform, "Caption", font, 46f, TextAlignmentOptions.Center);
        var crt = caption.rectTransform;
        crt.anchorMin = new Vector2(0.1f, 0.12f);
        crt.anchorMax = new Vector2(0.9f, 0.32f);
        crt.offsetMin = crt.offsetMax = Vector2.zero;
        caption.gameObject.SetActive(false);

        // ---- 화면 덮개 (맨 위) ----
        var cgo = new GameObject("Cover");
        cgo.transform.SetParent(transform, false);
        cover = cgo.AddComponent<Image>();
        cover.color = new Color(0f, 0f, 0f, 0f);
        cover.raycastTarget = false;
        var cvr = (RectTransform)cgo.transform;
        cvr.anchorMin = Vector2.zero;
        cvr.anchorMax = Vector2.one;
        cvr.offsetMin = cvr.offsetMax = Vector2.zero;
        caption.transform.SetAsLastSibling(); // 자막은 덮개 위에
    }

    private static TextMeshProUGUI MakeText(Transform parent, string objName, TMP_FontAsset font, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = new Color(1f, 0.95f, 0.82f);
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    // ================= 안내 패널 =================
    public void Show(string content)
    {
        if (panel == null) return;
        if (!panel.activeSelf) panel.SetActive(true);
        panelText.text = content;
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    // ================= 자막 =================
    public void Caption(string text, Color color)
    {
        if (caption == null) return;
        caption.color = color;
        caption.text = text;
        caption.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    // ================= 화면 덮개 =================
    public void SetCover(Color c)
    {
        if (cover != null) cover.color = c;
    }

    // 지금 색에서 target 색으로 (실제 시간 기준 -> 일시정지 영향 없음)
    public IEnumerator FadeCover(Color target, float time)
    {
        if (cover == null) yield break;
        Color from = cover.color;
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            cover.color = Color.Lerp(from, target, Mathf.Clamp01(t / Mathf.Max(0.01f, time)));
            yield return null;
        }
        cover.color = target;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
