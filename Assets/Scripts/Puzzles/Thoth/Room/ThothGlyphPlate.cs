using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 지혜의 문 앞 바닥 글자판 하나 (따오기 / 저울 / 갈대 펜 / 달 / 눈) - 위에 서서 E = 이 글자 읊기
// 잠들어 있을 땐 어둡게, 깨어나면 천천히 숨 쉬듯 밝아졌다 어두워짐, 맞게 읊으면 금빛
// [수정] 마지막 퍼즐이 안 보이던 문제
//   1) 천창 달빛 바닥 그림(Floor_Moonbeam)과 글자판이 같은 '항상 아래' 순서(500)라 달빛이 아래쪽 글자판을 덮었음
//      -> 글자판 순서를 달빛보다 위로 (Awake에서 정해서 YSortSystem이 등록할 때 이 값을 씀)
//   2) 잠든 글자판 밝기 0.45 = 바닥 타일보다 어두워서 어두운 서고(전역 조명 0.62)에 묻혔음 -> 0.72로
//   3) 글자판마다 작은 빛(Light2D): 잠듦 = 아주 약하게, 깨어남 = 푸른 달빛이 숨 쉼, 맞힘 = 금빛
// [최적화] 플래그 확인은 0.25초마다만 (예전: 글자판 5개가 매 프레임 확인)
public class ThothGlyphPlate : MonoBehaviour, IInteractable
{
    private const int OrderAboveMoonbeam = 2;
    private const float SleepTint = 0.72f;
    private const float CheckInterval = 0.25f;
    private static readonly Color AwakeLight = new Color(0.6f, 0.78f, 1f);
    private static readonly Color LitLight = new Color(1f, 0.8f, 0.4f);

    [SerializeField] private string glyph = "moon";
    [SerializeField] private SpriteRenderer art;

    private ThothGlyphSpell spell;
    private Light2D glow;
    private bool awake;
    private float nextCheck;

    public string Glyph => glyph;
    public bool Lit { get; private set; }

    private void Awake()
    {
        try
        {
            if (art != null && art.sortingOrder < OrderAboveMoonbeam) art.sortingOrder = OrderAboveMoonbeam;
            glow = CreateGlow();
        }
        catch (Exception e)
        {
            Debug.LogError($"[글자판 {glyph}] 준비 오류: {e}");
        }
    }

    private void Start()
    {
        spell = FindFirstObjectByType<ThothGlyphSpell>();
        awake = ThothState.Has(ThothIds.FrescoDone("C"));
        SetLit(Lit);
    }

    private Light2D CreateGlow()
    {
        var go = new GameObject("PlateGlow");
        go.transform.SetParent(transform, false);
        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.pointLightOuterRadius = 1.3f;
        l.pointLightInnerRadius = 0.25f;
        l.color = AwakeLight;
        l.intensity = 0.25f;
        return l;
    }

    private void Update()
    {
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + CheckInterval;
            awake = ThothState.Has(ThothIds.FrescoDone("C"));
        }
        if (Lit) return;
        float pulse = Mathf.Sin(Time.time * 2f + transform.position.x);
        float v = awake ? 0.9f + pulse * 0.1f : SleepTint;
        if (art != null) art.color = new Color(v, v, v, 1f);
        if (glow == null) return;
        glow.color = AwakeLight;
        glow.intensity = awake ? 0.75f + pulse * 0.25f : 0.25f;
    }

    public void SetLit(bool on)
    {
        Lit = on;
        if (glow != null)
        {
            glow.color = on ? LitLight : AwakeLight;
            glow.intensity = on ? 1.3f : 0.25f;
        }
        if (art == null) return;
        Sprite s = ThothState.Art($"World/TH_Plate_{glyph}{(on ? "_Lit" : "")}");
        if (s != null) art.sprite = s;
        art.color = Color.white;
    }

    public string GetPrompt()
    {
        if (!ThothState.Has(ThothIds.FrescoDone("C"))) return "E: 글자판 살펴보기";
        return $"E: '{ThothGlyphSpell.KoreanName(glyph)}' 글자 읊기";
    }

    public void Interact(GameObject who)
    {
        try
        {
            if (ThothState.Busy || spell == null) return;
            spell.Recite(this);
        }
        catch (Exception e)
        {
            Debug.LogError($"[글자판 {glyph}] Interact 오류: {e}");
        }
    }
}
