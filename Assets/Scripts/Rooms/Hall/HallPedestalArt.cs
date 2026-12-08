using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// [추가] 중앙 홀 신전 받침, 동물 석판, 원초의 물 (김하연 님 그림 적용)
// - 바닥의 AI 문양(Ra/Bastet/Thoth/Horus/Sobek Motif)을 숨기고 그 자리에 받침을 세움
// - 그 신전을 끝냈으면: 받침에 금빛이 들어오고 그 위에 동물 석판 + 빛줄기 + 반짝임
//   숨은 방 보물까지 찾았으면 금테 석판 (금테 / 눈 반짝임을 번갈아)
// - [수정] 홀의 물 타일(water_0)을 전부 원초의 물 그림으로 바꿔 그림 (웅덩이 크기에 맞춰 칸마다 잘라 붙임)
// - [수정] 소베크를 끝내고 홀에 처음 오면: 큐브 끼우기 연출이 끝난 뒤 물이 소용돌이치며 빠짐 (그림 2~8번)
//   -> 물 충돌이 없어지고 가운데 계단이 드러남 -> 계단에 닿으면 아누비스의 신전으로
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
    private const int TilePixels = 32; // 홀 타일 1칸 = 32px
    private const string DrainSeenFlag = "F_HALL_WATER_DRAINED"; // 물 빠지는 연출을 봤는지

    [Header("물 빠지는 연출, 계단")]
    [Tooltip("그림 한 장(2~8번)을 보여 주는 시간 (초)")]
    [Range(0.1f, 1f)] [SerializeField] private float drainFrameSeconds = 0.45f;
    [Tooltip("계단에 이 거리(유닛)만큼 다가가면 아누비스의 신전으로")]
    [Range(0.3f, 2f)] [SerializeField] private float stairsEnterDistance = 0.8f;
    [TextArea(1, 2)] [SerializeField] private string stairsMessage = "물이 빠진 계단을 따라 심판의 신전으로 내려간다...";

    // 물 칸 (그림 조각을 바꿔 끼움)
    private readonly List<SpriteRenderer> waterCells = new List<SpriteRenderer>();
    private readonly List<Vector2Int> waterArt = new List<Vector2Int>(); // 칸마다 그림의 (열, 행)
    private readonly List<KeyValuePair<Tilemap, Vector3Int>> waterTiles = new List<KeyValuePair<Tilemap, Vector3Int>>();
    private readonly Dictionary<int, Sprite> pieces = new Dictionary<int, Sprite>();
    private Vector3 poolCenter;
    private bool stairsOpen, leaving;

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
            if (i != WaterIndex) MakePedestal(i, at); // 가운데(아누비스) 자리는 물 웅덩이 -> 문양만 숨김
            made++;
        }
        int water = ConvertWaterTiles();
        Debug.Log($"[HallPedestalArt] 받침 {made}곳, 물 타일 {water}칸 적용");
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

    // [수정] 홀 물 타일을 원초의 물 그림으로: 옛 타일은 투명하게(충돌은 물이 빠질 때까지 남음), 같은 칸에 그림 조각을 깔아 줌
    //  그림(192x128 = 6x4칸)을 웅덩이 가운데에 맞춰 칸 좌표로 잘라 붙임 -> 위아래 남는 줄은 가장자리 줄을 이어 씀
    private int ConvertWaterTiles()
    {
        var cells = new Dictionary<Vector3Int, Vector3>();
        var renderers = new Dictionary<Vector3Int, TilemapRenderer>();
        foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            TilemapRenderer tr = tm.GetComponent<TilemapRenderer>();
            foreach (Vector3Int c in tm.cellBounds.allPositionsWithin)
            {
                TileBase tile = tm.GetTile(c);
                if (tile == null || !tile.name.StartsWith("water", StringComparison.OrdinalIgnoreCase)) continue;
                tm.SetTileFlags(c, TileFlags.None);
                tm.SetColor(c, new Color(1f, 1f, 1f, 0f)); // 옛 물 타일 숨김
                waterTiles.Add(new KeyValuePair<Tilemap, Vector3Int>(tm, c));
                if (!cells.ContainsKey(c)) cells[c] = tm.GetCellCenterWorld(c);
                if (tr != null && (!renderers.ContainsKey(c) || tr.sortingOrder > renderers[c].sortingOrder)) renderers[c] = tr; // 위에 그려지는 쪽에 맞춤
            }
        }
        if (cells.Count == 0) return 0;

        // 웅덩이 범위
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        Vector3 sum = Vector3.zero;
        foreach (var kv in cells)
        {
            minX = Mathf.Min(minX, kv.Key.x); maxX = Mathf.Max(maxX, kv.Key.x);
            minY = Mathf.Min(minY, kv.Key.y); maxY = Mathf.Max(maxY, kv.Key.y);
            sum += kv.Value;
        }
        poolCenter = sum / cells.Count;
        Sprite first = Load("Water_1");
        if (first == null) return 0;
        int cols = Mathf.Max(1, Mathf.RoundToInt(first.textureRect.width / TilePixels));
        int rows = Mathf.Max(1, Mathf.RoundToInt(first.textureRect.height / TilePixels));
        int offX = (maxX - minX + 1 - cols) / 2, offY = (maxY - minY + 1 - rows) / 2;

        foreach (var kv in cells)
        {
            int col = Mathf.Clamp(kv.Key.x - minX - offX, 0, cols - 1);
            int row = Mathf.Clamp(kv.Key.y - minY - offY, 0, rows - 1);
            var go = new GameObject($"Floor_Water_{kv.Key.x}_{kv.Key.y}");
            go.transform.SetParent(transform, false);
            go.transform.position = kv.Value;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (renderers.TryGetValue(kv.Key, out TilemapRenderer tr)) { sr.sortingLayerID = tr.sortingLayerID; sr.sortingOrder = tr.sortingOrder + 1; }
            waterCells.Add(sr);
            waterArt.Add(new Vector2Int(col, row));
        }

        bool sobekDone = IsCleared("소베크");
        bool seen = HasFlag(DrainSeenFlag);
        if (sobekDone && seen) { ShowWaterFrame(8); OpenStairs(); }
        else ShowWaterFrame(1);
        if (sobekDone && !seen) StartCoroutine(DrainRoutine());
        return cells.Count;
    }

    // 물 그림 n번(1~8)으로 모든 칸을 바꿈 (조각은 한 번 만들면 다시 씀)
    private void ShowWaterFrame(int n)
    {
        Sprite frame = Load("Water_" + n);
        if (frame == null) return;
        Rect r = frame.textureRect;
        for (int i = 0; i < waterCells.Count; i++)
        {
            Vector2Int a = waterArt[i];
            int key = n * 1000 + a.y * 100 + a.x;
            if (!pieces.TryGetValue(key, out Sprite piece))
            {
                piece = Sprite.Create(frame.texture, new Rect(r.x + a.x * TilePixels, r.y + a.y * TilePixels, TilePixels, TilePixels), new Vector2(0.5f, 0.5f), TilePixels);
                piece.name = $"HallWater_{n}_{a.x}_{a.y}";
                pieces[key] = piece;
            }
            waterCells[i].sprite = piece;
        }
    }

    // [추가] 소베크를 끝낸 뒤 첫 방문: 큐브 끼우기 등 홀 도착 연출이 끝나면 물이 빠짐 (한 번만)
    private IEnumerator DrainRoutine()
    {
        yield return new WaitForSeconds(1.5f);
        float waited = 0f;
        while (Cine.Running && waited < 90f) { waited += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSeconds(0.3f);
        while (Cine.Running) yield return null;

        Cine.Begin(true);
        CineCamera.Focus(poolCenter);
        GameAudio.Play("sfx_rumble", 0.9f);
        CineCamera.Shake(drainFrameSeconds * 8f, 0.06f);
        yield return Cine.Wait(0.6f);
        for (int n = 2; n <= 8; n++)
        {
            ShowWaterFrame(n);
            yield return Cine.Wait(drainFrameSeconds);
        }
        OpenStairs();
        SetFlagOnce(DrainSeenFlag);
        Debug.Log("[HallPedestalArt] 원초의 물이 빠짐 -> 가운데 계단 열림");
        yield return Cine.Say("나", "가운데 물이 소용돌이치며 빠졌어... 아래로 내려가는 계단이 드러났다!", "저 계단이 아누비스의 신전으로 이어지는 길이야.");
        Cine.End();
    }

    // 물 충돌 없애기 (충돌이 있는 타일맵의 물 칸만 지움) + 계단 입장 켜기
    private void OpenStairs()
    {
        foreach (var kv in waterTiles)
        {
            if (kv.Key != null && kv.Key.GetComponent<TilemapCollider2D>() != null) kv.Key.SetTile(kv.Value, null);
        }
        stairsOpen = true;
    }

    private static int Mod(int a, int m) => ((a % m) + m) % m;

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
        if (stairsOpen && !leaving) CheckStairs();
        if (sparkleFrames == null) return;
        int f = (int)(Time.time * sparkleFps) % sparkleFrames.Length;
        bool b = Mathf.FloorToInt(Time.time / Mathf.Max(0.1f, goldBlinkSeconds)) % 2 == 1;
        for (int i = 0; i < sparkles.Length; i++)
        {
            if (sparkles[i] != null) sparkles[i].sprite = sparkleFrames[f];
            if (goldSlates[i] != null) goldSlates[i].sprite = b && goldB[i] != null ? goldB[i] : goldA[i];
        }
    }

    // 계단 가운데에 닿으면 아누비스의 신전으로 (팀 공용 어두워짐 + 글)
    private void CheckStairs()
    {
        if (Cine.Running || DialogueBox.IsOpen || ItemPopup.IsShowing) return;
        Transform player = CineActor.Player();
        if (player == null) return;
        Vector2 d = (Vector2)(player.position - poolCenter);
        if (d.sqrMagnitude > stairsEnterDistance * stairsEnterDistance) return;
        if (!Application.CanStreamedLevelBeLoaded(SobekIds.AnubisScene))
        {
            Debug.LogWarning($"[HallPedestalArt] '{SobekIds.AnubisScene}' 씬이 Scene List에 없음");
            return;
        }
        leaving = true;
        AnubisSceneFader.Begin(SobekIds.AnubisScene, stairsMessage, BastetMuralViewer.FindKoreanFont(), 0.8f, 0.6f, 0.8f);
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
