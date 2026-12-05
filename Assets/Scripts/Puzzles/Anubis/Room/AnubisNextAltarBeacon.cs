using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [추가] 아누비스 방 "지금 가야 할 제단" 길잡이
// - 방이 어두워 불이 켜진 제단을 찾기 어렵다는 플레이 테스트 결과 반영
// - 지금 제단 = A1 > A2 > A3 > A4 > A5(길을 여는 자) > 심판 순서에서, 봉인이 풀렸고 아직 통과하지 않은 첫 제단
// - 제단 위: 작은 금빛 빛무리 + 위아래로 흔들리는 "!" 말풍선 ([수정] 화살표가 너무 커서 "!"로)
// - 제단이 화면 밖이면: 화면 가장자리에 그쪽을 가리키는 화살표
// - 연출, 대사, 퍼즐 화면, 일시 정지, 시험장 안에서는 숨김
// 붙이는 곳: 없음 (아누비스 제단(AnubisTrialAltar)이 있는 씬이 열리면 자동으로 생김)
// - [추가] 바스테트 방은 BastetNextGoalBeacon (이 클래스를 이어받아 목표만 다르게 고름)
public class AnubisNextAltarBeacon : MonoBehaviour
{
    private const float RefreshInterval = 0.5f; // 목표 제단을 다시 고르는 간격 (매 프레임 찾지 않음)
    private const float MarkerHeight = 1.3f;    // 제단 위로 띄우는 높이 (월드 단위)
    private const float MarkHeight = 0.5f;      // [추가] "!" 표시 높이 (월드 단위)
    private const float EdgeMargin = 70f;       // 화면 가장자리 화살표의 안쪽 여백 (캔버스 단위, 왼쪽, 오른쪽)
    private const float TopMargin = 150f;       // 위: 목표 안내 띠, 수첩 버튼 아래
    private const float BottomMargin = 170f;    // 아래: 상호작용 안내, 소지품 칸 위

    private static readonly Color Gold = new Color(1f, 0.82f, 0.35f, 1f);

    private Transform target;
    private float refreshTimer;

    private Transform marker;          // 월드: 빛무리 + 화살표 묶음
    private SpriteRenderer glow, arrow;
    private RectTransform canvasRect, edgeArrow;
    private Image edgeImage;
    private Camera cam;
    private PlayerController2D player;

    // ================= 자동 생성 =================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawn();
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode m) => TrySpawn();

    private static void TrySpawn()
    {
        if (FindFirstObjectByType<AnubisNextAltarBeacon>() != null) return;
        if (FindFirstObjectByType<AnubisTrialAltar>() == null) return; // 아누비스 방이 아님
        new GameObject("AnubisNextAltarBeacon").AddComponent<AnubisNextAltarBeacon>();
        Debug.Log("[AnubisNextAltarBeacon] 다음 제단 길잡이 켬");
    }

    // ================= 만들기 =================
    private void Awake()
    {
        BuildMarker();
        BuildEdgeArrow();
    }

    private void BuildMarker()
    {
        marker = new GameObject("Marker").transform;
        marker.SetParent(transform, false);

        glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(marker, false);
        glow.sprite = FxSprites.Soft;
        glow.transform.localScale = Vector3.one * 1.1f; // [수정] 2.2 -> 1.1 (작게)
        glow.sortingLayerName = TopLayer();
        glow.sortingOrder = 400;
        glow.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f);

        // [수정] 큰 화살표 -> 방마다 쓰는 "!" 말풍선 (UI_Prompt_New), 높이 약 0.5칸
        arrow = new GameObject("Mark").AddComponent<SpriteRenderer>();
        arrow.transform.SetParent(marker, false);
        arrow.sprite = MarkSprite();
        float h = arrow.sprite != null ? arrow.sprite.bounds.size.y : 1f;
        arrow.transform.localScale = Vector3.one * (MarkHeight / Mathf.Max(0.01f, h));
        arrow.sortingLayerName = TopLayer();
        arrow.sortingOrder = 401;
        arrow.color = Color.white; // 그림 색 그대로
        marker.gameObject.SetActive(false);
    }

    private void BuildEdgeArrow()
    {
        canvasRect = UIBuild.CreateCanvas(transform, "BeaconCanvas", 58, out GameObject canvasGo); // 목표 안내(60) 아래
        canvasGo.GetComponent<GraphicRaycaster>().enabled = false;
        edgeArrow = UIBuild.Rect(canvasRect, "EdgeArrow", Vector2.zero, new Vector2(34f, 34f)); // [수정] 56 -> 34 (작게)
        edgeImage = edgeArrow.gameObject.AddComponent<Image>();
        edgeImage.sprite = ArrowSprite();
        edgeImage.color = Gold;
        edgeImage.raycastTarget = false;
        edgeArrow.gameObject.SetActive(false);
    }

    // 가장 위 정렬 레이어 (벽, 기둥에 가려지지 않게)
    private static string TopLayer()
    {
        SortingLayer[] layers = SortingLayer.layers;
        return layers.Length > 0 ? layers[layers.Length - 1].name : "Default";
    }

    // [추가] "!" 말풍선 그림: 씬에 있는 UI_Prompt_New(벽화, 비석 위 "!")를 빌려 씀, 없으면 코드로 그림
    private static Sprite markSprite;
    private static Sprite MarkSprite()
    {
        if (markSprite != null) return markSprite;
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (sr.sprite != null && sr.sprite.name.StartsWith("UI_Prompt_New")) { markSprite = sr.sprite; return markSprite; }

        // 코드로 그린 12x14 "!" (금색 판 + 어두운 느낌표)
        const int w = 12, hgt = 14;
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * hgt];
        Color32 gold = new Color32(240, 190, 70, 255), edge = new Color32(90, 55, 20, 255), clear = new Color32(0, 0, 0, 0);
        for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                bool inBox = y >= 2;                                         // 아래 2줄은 말풍선 꼬리 자리
                bool tail = y < 2 && x >= 5 && x <= 6 + (y == 1 ? 1 : 0) - 1; // 작은 꼬리
                bool border = inBox && (x == 0 || x == w - 1 || y == 2 || y == hgt - 1);
                bool bang = x >= 5 && x <= 6 && ((y >= 7 && y <= 11) || (y >= 4 && y <= 5));
                px[y * w + x] = !inBox ? (tail ? edge : clear) : border ? edge : bang ? edge : gold;
            }
        tex.SetPixels32(px);
        tex.Apply();
        markSprite = Sprite.Create(tex, new Rect(0, 0, w, hgt), new Vector2(0.5f, 0.5f), 32f);
        return markSprite;
    }

    // 12x12 도트 아래 화살표 (화면 가장자리 화살표에 씀)
    private static Sprite arrowSprite;
    private static Sprite ArrowSprite()
    {
        if (arrowSprite != null) return arrowSprite;
        const int n = 12;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            int half = (y - 2) / 2 + 1;
            for (int x = 0; x < n; x++)
            {
                bool on = y >= 2 && Mathf.Abs(x * 2 + 1 - n) <= half * 2 - 1;
                px[y * n + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        arrowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
        return arrowSprite;
    }

    // ================= 매 프레임 =================
    private void LateUpdate()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = RefreshInterval;
            target = FindTarget();
        }

        bool show = target != null && !Busy() && !PlayerNear(); // [추가] 바로 옆이면 상호작용 안내로 충분
        if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
        if (!show)
        {
            if (edgeArrow.gameObject.activeSelf) edgeArrow.gameObject.SetActive(false);
            return;
        }

        // 제단 위 빛무리 + 흔들리는 화살표
        float t = Time.unscaledTime;
        marker.position = target.position + Vector3.up * MarkerHeight;
        arrow.transform.localPosition = Vector3.up * (Mathf.Sin(t * 4f) * 0.08f);
        Color g = glow.color; g.a = 0.25f + 0.15f * Mathf.Sin(t * 3f); glow.color = g;

        PlaceEdgeArrow(t);
    }

    private const float HideDistance = 1.3f; // 이 거리 안이면 표시를 숨김 (월드 단위, 상호작용 거리와 비슷하게)

    private bool PlayerNear()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController2D>();
        return player != null && ((Vector2)(player.transform.position - target.position)).sqrMagnitude < HideDistance * HideDistance;
    }

    // 제단이 화면 밖이면 가장자리 화살표가 그쪽을 가리킴
    private void PlaceEdgeArrow(float t)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 v = cam.WorldToViewportPoint(target.position);
        bool onScreen = v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.08f && v.y < 0.9f;
        if (edgeArrow.gameObject.activeSelf == onScreen) edgeArrow.gameObject.SetActive(!onScreen);
        if (onScreen) return;

        Vector2 size = canvasRect.rect.size;
        Vector2 dir = new Vector2(v.x - 0.5f, v.y - 0.5f);
        if (v.z < 0f) dir = -dir;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
        // 화면 가운데에서 그 방향으로 나가다 가장자리(여백 안쪽)에 닿는 자리 (위, 아래 여백은 UI를 피해 더 넓게)
        float hx = size.x * 0.5f - EdgeMargin;
        float hy = dir.y >= 0f ? size.y * 0.5f - TopMargin : size.y * 0.5f - BottomMargin;
        float k = Mathf.Min(hx / Mathf.Max(0.0001f, Mathf.Abs(dir.x)), hy / Mathf.Max(0.0001f, Mathf.Abs(dir.y)));
        Vector2 pos = dir * k;
        edgeArrow.anchoredPosition = pos - dir.normalized * (Mathf.Sin(t * 4f) * 6f);
        // 그림은 아래(-y)를 가리킴 -> dir 쪽으로 돌림
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
        edgeArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // 연출, 대사, 퍼즐 화면, 일시 정지, 시험장 안, 조작 잠금 중에는 숨김
    private bool Busy()
    {
        if (Cine.Running || DialogueBox.IsOpen || PuzzleOverlayFocus.IsActive || PauseMenu.IsPaused || PlayerLock.IsLocked) return true;
        if (player == null) player = FindFirstObjectByType<PlayerController2D>();
        if (player != null && !player.enabled) return true;
        foreach (AnubisTrialAltar a in altars) if (a != null && a.Board != null && a.Board.IsActive) return true;
        return ExtraBusy();
    }

    // [추가] 방마다 더 숨길 때 (바스테트: 걷는 퍼즐을 푸는 중)
    protected virtual bool ExtraBusy() => false;

    // [추가] 아누비스 말고 다른 방에서도 같은 길잡이를 쓸 때 (BastetNextGoalBeacon)
    public static void SpawnIfMissing<T>(string label) where T : AnubisNextAltarBeacon
    {
        if (FindFirstObjectByType<AnubisNextAltarBeacon>() != null) return;
        new GameObject(label).AddComponent<T>();
        Debug.Log($"[{label}] 다음 목표 길잡이 켬");
    }

    // ================= 지금 갈 제단 고르기 =================
    private AnubisTrialAltar[] altars = new AnubisTrialAltar[0];
    private AnubisIllusionGate[] gates = new AnubisIllusionGate[0];
    private readonly List<(string id, Transform where, bool open, bool done)> order = new List<(string, Transform, bool, bool)>();

    protected virtual Transform FindTarget()
    {
        // 입구 비석을 읽기 전에는 목표 안내가 "비석 읽기"라서 제단을 가리키지 않음
        if (GameManager.Instance != null && !GameManager.Instance.HasFlag(AnubisObjectiveGuide.FlagHallSteleRead)) return null;
        if (altars.Length == 0) altars = FindObjectsByType<AnubisTrialAltar>(FindObjectsSortMode.None);
        if (gates.Length == 0) gates = FindObjectsByType<AnubisIllusionGate>(FindObjectsSortMode.None);

        order.Clear();
        foreach (AnubisTrialAltar a in altars)
        {
            if (a == null || a.Board == null || a.Board.Data == null) continue;
            AnubisAltarLock lk = a.GetComponent<AnubisAltarLock>();
            order.Add((a.Board.Data.IsMain ? "Z" : a.Board.Data.TrialId, a.transform, lk == null || !lk.IsLocked, a.Board.IsSolved));
        }
        foreach (AnubisIllusionGate g in gates)
        {
            if (g == null) continue;
            AnubisAltarLock lk = g.GetComponent<AnubisAltarLock>();
            order.Add(("A5", g.transform, lk == null || !lk.IsLocked, g.IsSolved));
        }
        order.Sort((x, y) => string.CompareOrdinal(x.id, y.id)); // A1 A2 A3 A4 A5 Z(심판)

        foreach (var o in order)
            if (o.open && !o.done) return o.where;
        return null; // 모두 끝났거나 열린 제단이 없음
    }

    [ContextMenu("테스트: 지금 가리키는 제단 로그")]
    private void LogTarget()
    {
        Transform t = FindTarget();
        Debug.Log(t != null ? $"[AnubisNextAltarBeacon] 지금 제단: {t.name}" : "[AnubisNextAltarBeacon] 가리킬 제단 없음", t);
    }
}
