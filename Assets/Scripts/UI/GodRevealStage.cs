using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// [추가] 신 일러스트 공용 등장 연출 - 라 엔딩(RaFinaleCut)과 같은 느낌을 다른 신에게도
// - 하얗게 번쩍 -> 일러스트가 살짝 다가오며(1.12배 -> 1배) 드러남 -> 이름 + 별칭이 떠오름
// - 뒤: 천천히 도는 빛줄기 + 큰 후광 / 일러스트: HolyFx(후광, 테두리 오라, 빛기둥, 비네트, 숨쉬기)
// - 아래에서 위로 날리는 빛 입자 (신마다 색이 다름: 토트 = 푸른 달빛, 호루스 = 하늘빛 줄기 + 금빛 입자)
// - 이름 띠는 일러스트와 안 겹치는 쪽에 (토트 = 오른쪽 위, 나머지 = 왼쪽 위)
// 쓰는 법: GodRevealStage cut = GodRevealStage.Create(2); yield return cut.Open(); (대사) yield return cut.Close();
// - 정렬 94 (기본): 대사창(100)보다 아래 -> 대사가 일러스트 위에 뜸 (라 엔딩과 같음)
// - 그림: GodIllustration (Assets/image/Illustration/*.png) -> 없으면 fallback 그림 -> 그것도 없으면 null
public class GodRevealStage : MonoBehaviour
{
    public const int DefaultOrder = 94;
    private const float EmberInterval = 0.08f;
    private const float RaySpeed = -5f;

    private struct Theme
    {
        public string name, sub;
        public Vector2 titlePos;
        public Color accent, ray, ember, holy;

        public Theme(string n, string s, float titleX, Color a, Color r, Color e, Color h)
        {
            name = n; sub = s; titlePos = new Vector2(titleX, 250f);
            accent = a; ray = r; ember = e; holy = h;
        }
    }

    // 0 라, 1 바스테트, 2 토트, 3 호루스, 4 소베크, 5 아누비스 (GodIllustration과 같은 순서)
    private static readonly Theme[] Themes =
    {
        new Theme("태양의 신, 라", "신들의 왕", -640f, new Color(1f, 0.78f, 0.3f), new Color(1f, 0.68f, 0.25f, 0.28f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.78f, 0.35f)),
        new Theme("고양이 여신, 바스테트", "집과 왕을 지키는 수호자", -640f, new Color(0.98f, 0.82f, 0.45f), new Color(1f, 0.75f, 0.4f, 0.22f), new Color(1f, 0.75f, 0.35f), new Color(1f, 0.82f, 0.5f)),
        new Theme("지혜의 신, 토트", "달과 문자의 서기관", 640f, new Color(0.82f, 0.9f, 1f), new Color(0.55f, 0.72f, 1f, 0.26f), new Color(0.72f, 0.85f, 1f), new Color(0.72f, 0.85f, 1f)),
        new Theme("하늘의 신, 호루스", "왕을 지키는 매", -640f, new Color(1f, 0.82f, 0.4f), new Color(0.45f, 0.7f, 1f, 0.26f), new Color(1f, 0.8f, 0.4f), new Color(1f, 0.85f, 0.5f)),
        new Theme("나일의 신, 소베크", "물과 풍요의 주인", -640f, new Color(0.65f, 0.95f, 0.82f), new Color(0.3f, 0.8f, 0.7f, 0.22f), new Color(0.5f, 0.95f, 0.85f), new Color(0.6f, 0.95f, 0.8f)),
        new Theme("죽음의 신, 아누비스", "심장을 다는 저울의 주인", -640f, new Color(0.95f, 0.8f, 0.45f), new Color(0.6f, 0.45f, 0.9f, 0.22f), new Color(0.85f, 0.7f, 1f), new Color(0.9f, 0.75f, 0.5f))
    };

    private class Ember
    {
        public RectTransform rt;
        public Image img;
        public float speed, sway, age, life;
    }

    private readonly List<Ember> embers = new List<Ember>();
    private Theme theme;
    private RectTransform root, stage, rays;
    private CanvasGroup whole, titleGroup;
    private Image flash;
    private float emberTimer;
    private bool running;

    // ================= 만들기 =================
    public static GodRevealStage Create(int god, Sprite fallback = null, int sortingOrder = DefaultOrder)
    {
        Sprite art = GodIllustration.Get(god);
        if (art == null) art = fallback;
        if (art == null || god < 0 || god >= Themes.Length)
        {
            Debug.LogWarning($"[GodRevealStage] {god}번 일러스트 없음 -> 메뉴 PharaohCube -> Hall -> 신 일러스트 연결");
            return null;
        }
        var go = new GameObject("GodRevealStage_" + god);
        GodRevealStage cut = go.AddComponent<GodRevealStage>();
        try
        {
            cut.Build(art, Themes[god], sortingOrder);
            return cut;
        }
        catch (Exception e)
        {
            Debug.LogError($"[GodRevealStage] 화면 만들기 오류: {e}");
            Destroy(go);
            return null;
        }
    }

    private void Build(Sprite art, Theme t, int sortingOrder)
    {
        theme = t;
        root = UIBuild.CreateCanvas(transform, "GodRevealCanvas", sortingOrder, out _);
        whole = root.gameObject.AddComponent<CanvasGroup>();
        Image bg = UIBuild.Stretch(root, "Bg").gameObject.AddComponent<Image>();
        bg.color = new Color(t.ray.r * 0.07f, t.ray.g * 0.07f, t.ray.b * 0.07f, 1f); // 뒤쪽 클릭도 막음

        stage = UIBuild.Stretch(root, "Stage");
        BuildRays(stage);
        Image pic = UIBuild.Image(stage, "Illustration", new Vector2(0f, -20f), new Vector2(1920f, 1080f), art, Color.white);
        pic.preserveAspect = true;
        HolyFx.Attach(stage, pic, t.holy);

        BuildTitle();
        flash = UIBuild.Stretch(root, "Flash").gameObject.AddComponent<Image>();
        flash.color = new Color(1f, 0.97f, 0.9f, 1f); // 처음엔 하얗게 덮고 시작 (Open에서 걷힘)
        flash.raycastTarget = false;
    }

    // 일러스트 배경이 투명이라 뒤에서 도는 빛줄기 + 후광이 보임
    private void BuildRays(RectTransform parent)
    {
        Vector2 center = new Vector2(0f, 150f);
        Image ray = UIBuild.Image(parent, "Rays", center, new Vector2(2600f, 2600f), RaFinaleShapes.Rays(), Color.white);
        ray.color = theme.ray;
        rays = ray.rectTransform;
        Image glow = UIBuild.Image(parent, "Glow", center, new Vector2(1400f, 1400f), FxSprites.Soft, Color.white);
        glow.color = new Color(theme.ray.r, theme.ray.g, theme.ray.b, 0.55f);
    }

    // 어두운 띠 + 이름(큰 글씨) + 금빛 가는 줄 + 별칭
    private void BuildTitle()
    {
        Font titleFont = PuzzleUITheme.GetTitleFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Font bodyFont = PuzzleUITheme.GetBodyFont() ?? titleFont;
        RectTransform t = UIBuild.Stretch(root, "Title");
        titleGroup = t.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        Vector2 p = theme.titlePos;

        Image band = UIBuild.Image(t, "Band", p, new Vector2(680f, 190f), FxSprites.Soft, Color.white);
        band.color = new Color(0f, 0f, 0f, 0.6f);
        Text title = UIBuild.Text(t, "Name", titleFont, 64, p + new Vector2(0f, 22f), new Vector2(680f, 80f), theme.accent);
        title.text = theme.name;
        Image line = UIBuild.Image(t, "Line", p + new Vector2(0f, -22f), new Vector2(420f, 6f), FxSprites.Soft, Color.white);
        line.color = new Color(theme.accent.r, theme.accent.g, theme.accent.b, 0.8f);
        Text sub = UIBuild.Text(t, "Sub", bodyFont, 30, p + new Vector2(0f, -50f), new Vector2(680f, 44f), new Color(1f, 0.95f, 0.85f, 1f));
        sub.text = theme.sub;
        Readable(title, 3f);
        Readable(sub, 2f);
    }

    private void Readable(Text text, float px)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.05f, 0.02f, 0.95f);
        outline.effectDistance = new Vector2(px, -px);
        Shadow glow = text.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(theme.accent.r, theme.accent.g * 0.8f, theme.accent.b * 0.5f, 0.45f);
        glow.effectDistance = new Vector2(0f, -px * 2f);
    }

    // ================= 움직임 =================
    private void Update()
    {
        if (!running || rays == null) return;
        float dt = Time.unscaledDeltaTime;
        rays.Rotate(0f, 0f, RaySpeed * dt);
        emberTimer += dt;
        if (emberTimer > EmberInterval)
        {
            emberTimer = 0f;
            SpawnEmber();
        }
        for (int i = embers.Count - 1; i >= 0; i--) MoveEmber(embers[i], i, dt);
    }

    private void SpawnEmber()
    {
        float size = UnityEngine.Random.Range(8f, 22f);
        Vector2 pos = new Vector2(UnityEngine.Random.Range(-920f, 920f), -560f);
        Image img = UIBuild.Image(stage, "Ember", pos, new Vector2(size, size), FxSprites.Soft, Color.white);
        img.color = new Color(theme.ember.r, theme.ember.g * UnityEngine.Random.Range(0.8f, 1f), theme.ember.b, 0f);
        embers.Add(new Ember
        {
            rt = img.rectTransform,
            img = img,
            speed = UnityEngine.Random.Range(70f, 170f),
            sway = UnityEngine.Random.Range(0f, 6.28f),
            life = UnityEngine.Random.Range(4f, 7f)
        });
    }

    private void MoveEmber(Ember e, int index, float dt)
    {
        e.age += dt;
        if (e.age >= e.life || e.rt == null)
        {
            if (e.rt != null) Destroy(e.rt.gameObject);
            embers.RemoveAt(index);
            return;
        }
        float x = Mathf.Sin(e.age * 1.7f + e.sway) * 30f * dt;
        e.rt.anchoredPosition += new Vector2(x, e.speed * dt);
        Color c = e.img.color;
        c.a = Mathf.Sin(e.age / e.life * Mathf.PI) * 0.9f;
        e.img.color = c;
    }

    // ================= 장면 =================
    // 하얗게 번쩍 -> 신이 드러남 (살짝 다가오는 줌) -> 이름
    public IEnumerator Open()
    {
        if (flash == null) yield break;
        running = true;
        GameAudio.Play("sfx_dream_shimmer", 0.8f, 0.7f);
        StartCoroutine(Scale(stage, 1.12f, 1f, 5f));
        yield return Fade(a => { if (flash != null) flash.color = WithAlpha(flash.color, a); }, 1f, 0f, 1.8f);
        yield return Fade(a => { if (titleGroup != null) titleGroup.alpha = a; }, 0f, 1f, 0.8f);
    }

    // 전체가 어두워지며 사라짐 -> 스스로 지움
    public IEnumerator Close()
    {
        if (whole != null) yield return Fade(a => { if (whole != null) whole.alpha = a; }, 1f, 0f, 0.8f);
        running = false;
        if (this != null) Destroy(gameObject);
    }

    // ================= 도우미 =================
    private static IEnumerator Fade(Action<float> apply, float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds && !Cine.Skipping; t += Time.unscaledDeltaTime)
        {
            apply(Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        apply(to);
    }

    private static IEnumerator Scale(RectTransform rt, float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds && rt != null && !Cine.Skipping; t += Time.unscaledDeltaTime)
        {
            rt.localScale = Vector3.one * Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one * to;
    }

    private static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }
}
