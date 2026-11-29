using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// [추가] 3번 틀리면 뜨는 케프리 힌트 상자 (화면 위쪽 가운데, 퍼즐 화면 위에도 보임)
// 게임을 멈추지 않음: 몇 초 뒤 저절로 사라짐 (다음 힌트가 오면 바로 바뀜)
public class FailHintToast : MonoBehaviour
{
    private const int SortingOrder = 150;     // 퍼즐 화면(80~95), 대사창(100), 아이템 팝업(110) 위
    private const float ShowSeconds = 9f;
    private static FailHintToast instance;

    private CanvasGroup group;
    private Text title, body;
    private Coroutine routine;

    public static void Show(int stage, string text)
    {
        try
        {
            if (instance == null) instance = new GameObject("FailHintToast").AddComponent<FailHintToast>();
            instance.Play(stage, text);
        }
        catch (Exception e)
        {
            Debug.LogError($"[FailHintToast] 표시 오류: {e}");
        }
    }

    private void Awake()
    {
        RectTransform root = UIBuild.CreateCanvas(transform, "FailHintCanvas", SortingOrder, out GameObject canvasGo);
        group = canvasGo.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0f;
        Font font = PuzzleUITheme.GetBodyFont();
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var pos = new Vector2(0f, 400f);
        UIBuild.Image(root, "Border", pos, new Vector2(1004f, 184f), null, new Color(0.85f, 0.68f, 0.3f, 1f));
        UIBuild.Image(root, "Panel", pos, new Vector2(1000f, 180f), null, new Color(0.1f, 0.08f, 0.06f, 0.94f));
        title = UIBuild.Text(root, "Title", font, 30, pos + new Vector2(0f, 56f), new Vector2(940f, 44f), new Color(0.95f, 0.8f, 0.42f));
        body = UIBuild.Text(root, "Body", font, 28, pos + new Vector2(0f, -18f), new Vector2(940f, 110f), Color.white);
    }

    private void Play(int stage, string text)
    {
        title.text = $"케프리의 힌트 ({stage + 1}/3)";
        body.text = text;
        GameAudio.Play("sfx_discover", 0.6f);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        yield return Fade(1f, 0.25f);
        yield return new WaitForSecondsRealtime(ShowSeconds);
        yield return Fade(0f, 0.5f);
        routine = null;
    }

    private IEnumerator Fade(float to, float seconds)
    {
        float from = group.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        group.alpha = to;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
