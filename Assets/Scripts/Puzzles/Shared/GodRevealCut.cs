using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [추가] 형판 직전 신 공개 컷 (라의 엔딩 컷과 같은 모양)
// - 화면 가득 신 일러스트 (GodIllustration의 그림을 씀) + 후광
// - 왼쪽 위: 큰 이름 "태양의 신, 라" + 작은 별칭 "신들의 왕" (어두운 띠 + 테두리)
// - 아래: 신의 대사창 (화면 안에 다 보이게, 한 글자씩, E / Space / 클릭 = 다음)
// 번호: 0 라, 1 바스테트, 2 토트, 3 호루스, 4 소베크, 5 아누비스 (GodIllustration과 같은 순서)
// 쓰는 곳: 바스테트/소베크(BastetEnding), 아누비스(AnubisTrialDirector, AnubisRoomProgress)
// 사용: yield return GodRevealCut.Play(5, "그대의 심장은 깃털처럼 가볍다.");
public static class GodRevealCut
{
    private const int SortingOrder = 1500; // 각 방 엔딩 화면(900~1000)보다 위 (GodIllustration과 같음)
    private static readonly Color Gold = new Color(1f, 0.78f, 0.3f, 1f);
    private static readonly Color Paper = new Color(0.96f, 0.93f, 0.85f, 0.97f);
    private static readonly Color Ink = new Color(0.22f, 0.15f, 0.1f, 1f);
    private static readonly Color NameColor = new Color(0.78f, 0.36f, 0.16f, 1f);

    // 큰 이름 / 별칭 / 대사창 이름
    private static readonly string[] Titles = { "태양의 신, 라", "고양이 여신, 바스테트", "지혜의 신, 토트", "하늘의 신, 호루스", "나일의 신, 소베크", "심판의 신, 아누비스" };
    private static readonly string[] Subtitles = { "신들의 왕", "집과 가정의 수호자", "신들의 서기관", "왕권의 수호자", "물과 풍요의 주인", "저승의 안내자" };
    private static readonly string[] Speakers = { "라", "바스테트", "토트", "호루스", "소베크", "아누비스" };

    public static string SpeakerOf(int god) => god >= 0 && god < Speakers.Length ? Speakers[god] : "";

    // 일러스트 + 이름 -> (대사가 있으면 차례로) -> 사라짐. 말하는 사람 = 그 신
    public static IEnumerator Play(int god, params string[] lines)
    {
        var list = new DialogueLine[lines != null ? lines.Length : 0];
        for (int i = 0; i < list.Length; i++) list[i] = new DialogueLine(SpeakerOf(god), lines[i]);
        yield return Play(god, list);
    }

    // [추가] 말하는 사람이 줄마다 다른 대사 (예: 토트의 방 마지막 대사)
    public static IEnumerator Play(int god, DialogueLine[] lines)
    {
        Sprite art = GodIllustration.Get(god);
        if (art == null)
        {
            Debug.LogWarning($"[GodRevealCut] {god}번 일러스트 없음 -> 메뉴 PharaohCube -> Hall -> 신 일러스트 연결");
            yield break;
        }
        GameObject go = null;
        CanvasGroup group = null, titleGroup = null, boxGroup = null;
        Text body = null, speaker = null;
        try
        {
            go = Build(art, god, out group, out titleGroup, out boxGroup, out body, out speaker);
            GameAudio.Play("sfx_dream_shimmer", 0.8f, 0.7f);
        }
        catch (Exception e)
        {
            Debug.LogError($"[GodRevealCut] 화면 만들기 오류: {e}");
            if (go != null) UnityEngine.Object.Destroy(go);
            yield break;
        }

        yield return Fade(group, 0f, 1f, 1f);
        yield return Fade(titleGroup, 0f, 1f, 0.6f);
        if (lines != null && lines.Length > 0)
        {
            yield return Fade(boxGroup, 0f, 1f, 0.3f);
            foreach (DialogueLine line in lines)
            {
                if (line == null) continue;
                speaker.text = string.IsNullOrEmpty(line.speaker) ? SpeakerOf(god) : line.speaker;
                yield return TypeLine(body, line.text);
            }
        }
        else
        {
            yield return WaitPress(6f);
        }
        yield return Fade(group, 1f, 0f, 0.7f);
        UnityEngine.Object.Destroy(go);
        Debug.Log($"[GodRevealCut] {SpeakerOf(god)} 공개 컷 끝");
    }

    // ================= 만들기 =================
    private static GameObject Build(Sprite art, int god, out CanvasGroup group, out CanvasGroup titleGroup, out CanvasGroup boxGroup, out Text body, out Text speaker)
    {
        RectTransform root = UIBuild.CreateCanvas(null, "GodRevealCut", SortingOrder, out GameObject go);
        group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        Font titleFont = PuzzleUITheme.GetTitleFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Font bodyFont = PuzzleUITheme.GetBodyFont() ?? titleFont;

        // 배경 (뒤 게임 화면이 비치지 않게 완전히 검게) + 일러스트 + 후광
        Image bg = UIBuild.Stretch(root, "Bg").gameObject.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.03f, 0.02f, 1f);
        Image pic = UIBuild.Image(root, "Illustration", new Vector2(0f, -20f), new Vector2(1920f, 1080f), art, Color.white);
        pic.preserveAspect = true;
        HolyFx.Attach(root, pic, new Color(1f, 0.85f, 0.5f));

        // 왼쪽 위 이름 (라의 엔딩과 같은 자리)
        RectTransform t = UIBuild.Stretch(root, "Title");
        titleGroup = t.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        Image band = UIBuild.Image(t, "Band", new Vector2(-600f, 290f), new Vector2(700f, 180f), FxSprites.Soft, Color.white);
        band.color = new Color(0f, 0f, 0f, 0.55f);
        Text title = UIBuild.Text(t, "Name", titleFont, 64, new Vector2(-600f, 310f), new Vector2(760f, 84f), Gold);
        title.text = god >= 0 && god < Titles.Length ? Titles[god] : "";
        Text sub = UIBuild.Text(t, "Sub", bodyFont, 30, new Vector2(-600f, 242f), new Vector2(700f, 44f), new Color(1f, 0.93f, 0.78f, 1f));
        sub.text = god >= 0 && god < Subtitles.Length ? Subtitles[god] : "";
        Readable(title, 3f);
        Readable(sub, 2f);

        // 아래 대사창 (1440 x 200, 화면 아래 끝에서 60px 위 -> 잘리지 않음)
        RectTransform box = UIBuild.Rect(root, "DialogBox", new Vector2(0f, -330f), new Vector2(1440f, 200f));
        boxGroup = box.gameObject.AddComponent<CanvasGroup>();
        boxGroup.alpha = 0f;
        Image frame = box.gameObject.AddComponent<Image>();
        frame.color = new Color(0.55f, 0.4f, 0.2f, 1f); // 테두리
        frame.raycastTarget = false;
        Image paper = UIBuild.Image(box, "Paper", Vector2.zero, new Vector2(1428f, 188f), null, Paper);
        paper.raycastTarget = false;
        speaker = UIBuild.Text(box, "Speaker", bodyFont, 32, new Vector2(-560f, 58f), new Vector2(260f, 44f), NameColor);
        speaker.alignment = TextAnchor.MiddleLeft;
        speaker.text = SpeakerOf(god);
        body = UIBuild.Text(box, "Body", bodyFont, 30, new Vector2(20f, -18f), new Vector2(1300f, 110f), Ink);
        body.alignment = TextAnchor.UpperLeft;
        body.text = "";
        return go;
    }

    private static void Readable(Text text, float px)
    {
        Outline line = text.gameObject.AddComponent<Outline>();
        line.effectColor = new Color(0.18f, 0.08f, 0.02f, 0.95f);
        line.effectDistance = new Vector2(px, -px);
        Shadow glow = text.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(1f, 0.6f, 0.15f, 0.45f);
        glow.effectDistance = new Vector2(0f, -px * 2f);
    }

    // ================= 대사 =================
    private static IEnumerator TypeLine(Text body, string line)
    {
        line = line ?? "";
        body.text = "";
        yield return new WaitForSecondsRealtime(0.15f);
        float shown = 0f;
        while (shown < line.Length && !Cine.Skipping)
        {
            if (Pressed()) break; // 나오는 중에 누르면 한 번에 다 보임
            shown += Time.unscaledDeltaTime * 30f;
            body.text = line.Substring(0, Mathf.Min(line.Length, (int)shown));
            yield return null;
        }
        body.text = line;
        yield return null; // 같은 프레임의 입력으로 바로 넘어가지 않게
        yield return WaitPress(8f);
    }

    private static IEnumerator Fade(CanvasGroup g, float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds && !Cine.Skipping; t += Time.unscaledDeltaTime)
        {
            g.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        g.alpha = to;
    }

    private static IEnumerator WaitPress(float holdSeconds)
    {
        yield return new WaitForSecondsRealtime(0.3f);
        for (float t = 0f; t < holdSeconds && !Cine.Skipping; t += Time.unscaledDeltaTime)
        {
            if (Pressed()) yield break;
            yield return null;
        }
    }

    private static bool Pressed()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool key = kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        return key || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }
}
