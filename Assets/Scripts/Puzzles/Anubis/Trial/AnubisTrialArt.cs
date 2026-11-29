using System.Collections.Generic;
using TMPro;
using UnityEngine;

// [추가] 걷는 시험 그림 묶음 (아트팀 그림을 연결만 함, 새 그림 없음)
// - Tools > Anubis > 걷는 시험 설치 가 아래 경로의 그림을 자동으로 넣음. 비어 있는 칸은 임시 도형으로 그림
//   바닥/벽: image/Test/Anubis_tiles   보물, 심장, 깃털, 저울: image/A_P   자칼 A-06 / 암무트 A-07: image/A
public class AnubisTrialArt : ScriptableObject
{
    [Header("바닥 / 벽")]
    public Sprite[] floors;
    public Sprite wall;
    public Sprite voidTile;

    [Header("물건")]
    [Tooltip("단지 a, b, c, d (황금 단지 / 흙의 단지 / 흑요석 추 / 청동 그릇)")]
    public Sprite[] jars;
    public Sprite pedestal;
    [Tooltip("토트의 추: 무게 1~9 (눈금 석판 A_tile_1 ~ 9)")]
    public Sprite[] tablets;
    public Sprite load;
    public Sprite heart;
    public Sprite feather;
    public Sprite beam;
    public Sprite fulcrum;
    public Sprite lever;
    [Tooltip("[추가] 판 안의 장치 (꺼짐 / 풀림)")]
    public Sprite device;
    public Sprite deviceOn;

    [Header("자칼 (A-06) / 암무트 (A-07)")]
    public Sprite[] jackalRun;
    public Sprite jackalSignal;
    public Sprite[] ammitIdle;
    public Sprite[] ammitMove;
    public Sprite[] ammitOpen;

    [Header("기타")]
    [Tooltip("조명 영향 없이 그리는 재질 (Sprite-Unlit-Default). 비우면 기본 재질")]
    public Material unlitMaterial;
    [Tooltip("한글 TMP 폰트 (MonoplexKR-Regular SDF)")]
    public TMP_FontAsset font;

    // ================= 임시 도형 (그림이 없을 때) =================
    private static readonly Dictionary<string, Sprite> generated = new Dictionary<string, Sprite>();

    public static Sprite Square => Make("sq", 16, (x, y, s) => 1f);
    public static Sprite Circle => Make("circle", 32, (x, y, s) =>
    {
        float dx = x - s * 0.5f + 0.5f, dy = y - s * 0.5f + 0.5f;
        return Mathf.Clamp01(s * 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
    });
    public static Sprite Outline => Make("outline", 32, (x, y, s) => (x < 3 || y < 3 || x >= s - 3 || y >= s - 3) ? 1f : 0f);

    // 자칼 발자국 (발바닥 + 발가락 4개)
    public static Sprite Paw => Make("paw", 32, (x, y, s) =>
    {
        float a = Blob(x, y, 16, 11, 6.5f);
        a = Mathf.Max(a, Blob(x, y, 8, 20, 3.2f));
        a = Mathf.Max(a, Blob(x, y, 13, 25, 3.2f));
        a = Mathf.Max(a, Blob(x, y, 19, 25, 3.2f));
        a = Mathf.Max(a, Blob(x, y, 24, 20, 3.2f));
        return a;
    });

    // 어둠 구멍: 가운데 투명 -> 가장자리 검정 (반지름 1 기준, 바깥 0.25는 부드럽게)
    public static Sprite LightHole => Make("hole", 128, (x, y, s) =>
    {
        float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, r));
    });

    private static float Blob(int x, int y, float cx, float cy, float r)
    {
        float dx = x - cx, dy = y - cy;
        return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
    }

    private static Sprite Make(string key, int size, System.Func<int, int, int, float> alpha)
    {
        if (generated.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y, size));
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sp.name = "AnubisTrial_" + key;
        generated[key] = sp;
        return sp;
    }

    public static Sprite Pick(Sprite[] list, int index)
    {
        if (list == null || list.Length == 0) return null;
        return list[Mathf.Clamp(index, 0, list.Length - 1)];
    }

    // 그림을 칸 크기(size 유닛)에 맞춰 늘이거나 줄임 (PPU가 달라도 같은 크기)
    public static void Fit(SpriteRenderer sr, float size)
    {
        if (sr == null || sr.sprite == null) return;
        Vector2 s = sr.sprite.bounds.size;
        float m = Mathf.Max(s.x, s.y);
        if (m <= 0.0001f) return;
        float k = size / m;
        sr.transform.localScale = new Vector3(k, k, 1f);
    }
}
