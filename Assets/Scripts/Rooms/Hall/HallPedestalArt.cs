using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// [추가] 중앙 홀 신전 받침, 동물 석판, 원초의 물 (김하연 님 그림 적용)
// - 바닥의 AI 문양(Ra/Bastet/Thoth/Horus/Sobek Motif)을 숨기고 그 자리에 받침을 세움
// - 그 신전을 끝냈으면: 받침에 금빛이 들어오고 그 위에 동물 석판 + 빛줄기 + 반짝임
//   숨은 방 보물까지 찾았으면 금테 석판 (금테 / 눈 반짝임을 번갈아)
// - 가운데 아누비스 문양 자리는 원초의 물 (소베크를 끝냈으면 물이 빠지고 계단)
//   [추가] 소베크를 끝낸 뒤 홀에 처음 오면 물 빠지는 그림 2~7번을 차례로 보여 주는 연출 (한 번만)
// 그림: Resources/HallArt (원본 Assets/image/Hall/World)
// 씬에 안 놓아도 중앙 홀 씬이 열리면 자동으로 생김
public class HallPedestalArt : MonoBehaviour
{
    private const string Folder = "HallArt/";
    private static readonly string[] Gods = { "라", "바스테트", "토트", "호루스", "소베크", "아누비스" };
    private static readonly string[] MotifNames = { "Ra", "Bastet", "Thoth", "Horus", "Sobek", "Anubis" };
    private static readonly string[] Codes = { "RA", "BA", "TH", "HO", "SO", "AN" };
    private static readonly string[] HiddenItems = { "ITEM_RA_EMBER", "ITEM_BASTET_VESSEL", "ITEM_THOTH_TABLET", "ITEM_HORUS_BLESSING", "ITEM_SOBEK_TOOTH", "" };
    private const int WaterIndex = 5; // 아누비스 자리 = 원초의 물
    private const string DrainSeenFlag = "F_HALL_WATER_DRAINED"; // 물 빠지는 연출을 봤는지

    [Header("물 빠지는 연출")]
    [Tooltip("그림 한 장(2~7번)을 보여 주는 시간 (초)")]
    [Range(0.1f, 1f)] [SerializeField] private float drainFrameSeconds = 0.4f;
    [Tooltip("홀 도착 연출이 시작될 때까지 기다리는 시간 (초)")]
    [Range(0f, 5f)] [SerializeField] private float drainDelay = 1.5f;
    private SpriteRenderer water;

    [Header("크기, 위치 (유닛)")]
    [SerializeField] private float slateHeight = 1.0f;     // 받침 가운데에서 석판 가운데까지
    [SerializeField] private float beamHeight = 2.4f;      // 받침 가운데에서 빛줄기 가운데까지
    [SerializeField] private float sparkleFps = 6f;
    [SerializeField] private float goldBlinkSeconds = 0.6f;

    [Header("빛")]
    [SerializeField] private Color glowColor = new Color(1f, 0.82f, 0.45f);
    [Range(0.5f, 5f)] [SerializeField] private float glowRadius = 2.2f;
    [Range(0f, 2f)] [SerializeField] private float glowIntensity = 0.7f;

    // 애니메이션 대상 (할당 없이 매 프레임 갱신)
    private SpriteRenderer[] sparkles = new SpriteRenderer[6];
    private SpriteRenderer[] goldSlates = new SpriteRenderer[6];
    private Sprite[] sparkleFrames;
    private Sprite[] goldA = new Sprite[6];
    private Sprite[] goldB = new Sprite[6];

    // ================= 자동 생성 =================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != HallScenes.Main) return;
        if (FindFirstObjectByType<HallPedestalArt>() != null) return; // 두 번 만들지 않기
        new GameObject("HallPedestalArt").AddComponent<HallPedestalArt>();
    }

    private IEnumerator Start()
    {
        yield return null; // 저장 플래그, 인벤토리가 먼저 준비되도록 한 프레임 기다림
        try
        {
            Build();
        }
        catch (Exception e)
        {
            Debug.LogError($"[HallPedestalArt] 오류: {e}");
        }
    }

    // ================= 만들기 =================
    private void Build()
    {
        sparkleFrames = new[] { Load("Sparkle_1"), Load("Sparkle_2"), Load("Sparkle_3") };
        int made = 0;
        foreach (SpriteRenderer motif in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (motif == null || motif.sprite == null || !motif.sprite.name.Contains("Motif")) continue;
            int i = Array.IndexOf(MotifNames, motif.gameObject.name.Trim());
            if (i < 0) continue;

            Vector3 at = motif.transform.position;
            motif.enabled = false; // AI 문양 숨김
            if (i == WaterIndex) MakeWater(at);
            else MakePedestal(i, at);
            made++;
        }
        Debug.Log($"[HallPedestalArt] 받침, 물 {made}곳 적용");
    }

    private void MakePedestal(int i, Vector3 at)
    {
        bool cleared = IsCleared(Gods[i]);
        bool gold = cleared && HasItem(HiddenItems[i]);

        // 받침: 끝낸 신전은 금빛 (그림 이름은 _off가 빛나는 쪽)
        SpriteRenderer pedestal = MakeSprite("Pedestal_" + Codes[i], at, Load($"Support_{Codes[i]}_{(cleared ? "off" : "on")}"), 0);
        BoxCollider2D col = pedestal.gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 0.45f);
        col.offset = new Vector2(0f, -0.25f);
        if (!cleared) return;

        // 석판 (_on = 기본, _off = 금테, twinkle_off = 금테 + 눈 반짝임)
        Sprite plain = Load($"Slate_{Codes[i]}_on");
        SpriteRenderer slate = MakeSprite("Slate_" + Codes[i], at + Vector3.up * slateHeight, gold ? Load($"Slate_{Codes[i]}_off") : plain, 0);
        if (gold)
        {
            goldSlates[i] = slate;
            goldA[i] = Load($"Slate_{Codes[i]}_off");
            goldB[i] = Load($"Slate_{Codes[i]}_twinkle_off");
        }

        // 빛줄기 + 반짝임 + 주변 빛
        SpriteRenderer beam = MakeSprite("LightBeam_" + Codes[i], at + Vector3.up * beamHeight, Load("LightBeam"), 0);
        beam.color = new Color(1f, 1f, 1f, 0.75f);
        beam.transform.localScale = new Vector3(1f, 1.6f, 1f);
        sparkles[i] = MakeSprite("Sparkle_" + Codes[i], at + Vector3.up * slateHeight, sparkleFrames[0], 1);
        RaGlowFx.PointLight(slate.transform, Vector3.zero, glowColor, glowRadius, glowIntensity);
    }

    private void MakeWater(Vector3 at)
    {
        // 소베크를 끝내면 각성으로 물이 빠져 계단이 드러남 (마지막 그림)
        bool drained = IsCleared("소베크");
        bool seen = HasFlag(DrainSeenFlag);
        water = MakeSprite("Floor_PrimordialWater", at, Load(drained && seen ? "Water_8" : "Water_1"), 0);
        water.sortingLayerName = "Ground";
        water.sortingOrder = 2; // 바닥 타일 위
        if (drained && !seen) StartCoroutine(DrainRoutine()); // [추가] 처음 한 번 물 빠지는 연출
    }

    // [추가] 물이 소용돌이치며 빠지고 아누비스로 가는 계단이 드러남 (그림 1 -> 8)
    private IEnumerator DrainRoutine()
    {
        yield return new WaitForSeconds(drainDelay);
        float waited = 0f;
        while (Cine.Running && waited < 60f) { waited += Time.unscaledDeltaTime; yield return null; } // 홀 도착 연출이 끝날 때까지
        if (water == null) yield break;

        Cine.Begin(true);
        CineCamera.Focus(water.transform.position);
        GameAudio.Play("sfx_rumble", 0.9f);
        CineCamera.Shake(drainFrameSeconds * 7f, 0.06f);
        yield return Cine.Wait(0.5f);
        for (int i = 2; i <= 8; i++)
        {
            water.sprite = Load("Water_" + i);
            yield return Cine.Wait(drainFrameSeconds);
        }
        SetFlagOnce(DrainSeenFlag);
        Debug.Log("[HallPedestalArt] 원초의 물이 빠짐 -> 계단");
        yield return Cine.Say("나", "가운데 물이 소용돌이치며 빠졌어... 아래로 내려가는 계단이 드러났다!");
        Cine.End();
    }

    private SpriteRenderer MakeSprite(string objName, Vector3 at, Sprite sprite, int order)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Objects"; // 플레이어와 같은 레이어 -> YSortSystem이 앞뒤를 맞춤
        sr.sortingOrder = order;
        return sr;
    }

    // ================= 애니메이션 (할당 없음) =================
    private void Update()
    {
        if (sparkleFrames == null) return;
        int f = (int)(Time.time * sparkleFps) % sparkleFrames.Length;
        bool b = Mathf.FloorToInt(Time.time / Mathf.Max(0.1f, goldBlinkSeconds)) % 2 == 1;
        for (int i = 0; i < sparkles.Length; i++)
        {
            if (sparkles[i] != null) sparkles[i].sprite = sparkleFrames[f];
            if (goldSlates[i] != null) goldSlates[i].sprite = b && goldB[i] != null ? goldB[i] : goldA[i];
        }
    }

    // ================= 진행 확인 =================
    private static bool IsCleared(string god)
    {
        if (GameManager.Instance == null) return false;
        foreach (HallRoute r in HallRoute.Defaults())
        {
            if (r != null && r.god == god && !string.IsNullOrEmpty(r.clearFlag) && GameManager.Instance.HasFlag(r.clearFlag)) return true;
        }
        return false;
    }

    private static bool HasFlag(string flag)
    {
        return !string.IsNullOrEmpty(flag) && GameManager.Instance != null && GameManager.Instance.HasFlag(flag);
    }

    private static void SetFlagOnce(string flag)
    {
        if (GameManager.Instance != null && !GameManager.Instance.HasFlag(flag)) GameManager.Instance.SetFlag(flag);
    }

    private static bool HasItem(string id)
    {
        return !string.IsNullOrEmpty(id) && ItemInventory.Instance != null && ItemInventory.Instance.Has(id);
    }

    private static Sprite Load(string file)
    {
        Sprite s = Resources.Load<Sprite>(Folder + file);
        if (s == null) Debug.LogWarning($"[HallPedestalArt] 그림 없음: Resources/{Folder}{file}");
        return s;
    }

    // Scene 뷰: 받침 자리 표시
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.6f);
        foreach (Transform t in transform) Gizmos.DrawWireCube(t.position, new Vector3(1f, 1f, 0f));
    }
}
