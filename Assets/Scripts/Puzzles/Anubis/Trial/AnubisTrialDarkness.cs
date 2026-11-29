using UnityEngine;

// [추가] 시험 판의 어둠 (플레이어 둘레만 횃불 빛으로 보이고 나머지는 캄캄)
// - 가운데 구멍 그림 1장 + 둘레를 덮는 검은 사각형 4장. 플레이어를 따라다님
// - 반지름(칸) = 기본 2 + 라의 불씨 1 + 바스테트의 그릇 1 (AnubisTrialBoard가 정해 줌)
// - 켜고 끌 때 부드럽게 (매 프레임 새 객체 생성 없음)
public class AnubisTrialDarkness : MonoBehaviour
{
    private const float Cover = 60f; // 둘레를 덮는 크기 (유닛)

    private SpriteRenderer hole;
    private readonly SpriteRenderer[] sides = new SpriteRenderer[4];
    private Transform follow;
    private float radius = 2.5f;
    private float alpha;
    private float targetAlpha;

    public bool IsDark => targetAlpha > 0.5f;

    public void Build(Material mat, string sortingLayer, int order)
    {
        hole = MakeQuad("Hole", AnubisTrialArt.LightHole, mat, sortingLayer, order);
        for (int i = 0; i < 4; i++) sides[i] = MakeQuad("Side" + i, AnubisTrialArt.Square, mat, sortingLayer, order);
        Apply();
    }

    private SpriteRenderer MakeQuad(string n, Sprite s, Material mat, string layer, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.color = new Color(0f, 0f, 0f, 0f);
        return sr;
    }

    public void SetFollow(Transform t) => follow = t;

    // radiusCells = 보이는 칸 수 (빛 경계는 그보다 반 칸 밖에서 완전히 어두워짐)
    public void SetRadius(float radiusCells)
    {
        radius = Mathf.Max(0.5f, radiusCells + 0.5f);
        Apply();
    }

    public void SetDark(bool on, bool instant = false)
    {
        targetAlpha = on ? 1f : 0f;
        if (instant) { alpha = targetAlpha; Apply(); }
    }

    private void LateUpdate()
    {
        if (!Mathf.Approximately(alpha, targetAlpha))
        {
            alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime * 2.5f);
            Apply();
        }
        if (follow != null && alpha > 0f)
            transform.position = new Vector3(follow.position.x, follow.position.y, transform.position.z);
    }

    private void Apply()
    {
        if (hole == null) return;
        // 구멍 그림 크기: 지름 = 반지름 x 2 (그림 안쪽 72%까지 투명)
        float d = radius * 2f / 0.86f;
        hole.transform.localScale = new Vector3(d, d, 1f);
        Color c = new Color(0f, 0f, 0f, alpha);
        hole.color = c;

        float half = d * 0.5f;
        // 위, 아래, 왼쪽, 오른쪽 (구멍 그림 바깥을 덮음)
        Place(sides[0], new Vector2(0f, half + Cover * 0.5f), new Vector2(Cover * 2f + d, Cover), c);
        Place(sides[1], new Vector2(0f, -half - Cover * 0.5f), new Vector2(Cover * 2f + d, Cover), c);
        Place(sides[2], new Vector2(-half - Cover * 0.5f, 0f), new Vector2(Cover, d), c);
        Place(sides[3], new Vector2(half + Cover * 0.5f, 0f), new Vector2(Cover, d), c);
        bool show = alpha > 0.001f;
        hole.enabled = show;
        foreach (var s in sides) s.enabled = show;
    }

    private static void Place(SpriteRenderer sr, Vector2 pos, Vector2 size, Color c)
    {
        sr.transform.localPosition = pos;
        // Square 그림은 1유닛(16px, PPU 16)
        sr.transform.localScale = new Vector3(size.x, size.y, 1f);
        sr.color = c;
    }
}
