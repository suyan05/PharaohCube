using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// [추가] 아누비스 걷는 시험 감독 (씬에 하나, Managers 아래 "AnubisTrialDirector")
// - 씬 시작: 문제 세트를 무작위로 고름 (가/나/다) + 방 양피지 글을 세트에 맞게 바꿈
// - 메인 통과: 아누비스, 토트 대사 -> F_ANUBIS_MAIN_DONE -> 아누비스 일러스트 -> 자칼 형판 (예전 AnubisRoomProgress와 같은 보상)
// - 메인 실패: 암무트가 어둠에서 나와 플레이어에게 다가옴
//   부적이 있으면 (토트의 석판 -> 소베크의 이빨 -> 호루스의 축복 순서로 하나) 부적이 부서지며 시간이 되감김
//     -> 모든 판이 다음 세트. 토트의 석판: 서브 보상 유지, 메인만 다시 / 다른 부적: 서브 보상 회수, A1부터 다시
//   부적이 없으면 암무트가 플레이어를 삼키고 -> 방 전체를 삼키고 -> 플레이어는 미라가 됨 -> E: 아누비스의 방 처음부터
// - 부적은 부서지기 전까지 원래 효과 그대로: 호루스 = 저울 무게 합계, 소베크 = 실수 1번 더, 토트 = 서브 초기화 1번 막기
public class AnubisTrialDirector : MonoBehaviour
{
    [Header("시험 판")]
    [SerializeField] private AnubisTrialBoard mainBoard;
    [SerializeField] private AnubisTrialBoard[] subBoards = new AnubisTrialBoard[4];
    [SerializeField] private AnubisTrialArt art;

    [Header("부활 위치")]
    [Tooltip("서브부터 다시 할 때 돌아갈 곳 (A1 앞, Respawn_A1)")]
    [SerializeField] private Transform hubRespawn;

    [Header("세트")]
    [Tooltip("켜면 새로 들어올 때마다 무작위 세트, 끄면 항상 '가'부터")]
    [SerializeField] private bool randomStart = true;

    [Header("보상")]
    [SerializeField] private string plateItemId = "PLATE_ANUBIS";
    [SerializeField] private int illustrationIndex = 5; // GodIllustration: 5 아누비스

    [Header("암무트 연출")]
    [Tooltip("암무트 크기 (유닛, 가로)")]
    [Range(1f, 6f)] [SerializeField] private float ammitSize = 3.2f;
    [Tooltip("방을 삼키는 시간 (초)")]
    [Range(1f, 8f)] [SerializeField] private float devourTime = 3.5f;

    // 부적 사용 순서 (앞에 있는 것부터 부서짐)
    private static readonly string[] AmuletOrder = { AnubisSecondChance.ThothTablet, AnubisSecondChance.SobekTooth, AnubisSecondChance.HorusBlessing };

    private bool running;

    private void Awake()
    {
        AnubisTrialState.Begin(randomStart);
    }

    private void Start()
    {
        if (mainBoard != null)
        {
            mainBoard.Failed += HandleMainFailed;
            mainBoard.Cleared += HandleMainCleared;
        }
        AnubisTrialState.Changed += ApplyScrollTexts;
        StartCoroutine(LateScrollTexts());
    }

    private void OnDestroy()
    {
        if (mainBoard != null)
        {
            mainBoard.Failed -= HandleMainFailed;
            mainBoard.Cleared -= HandleMainCleared;
        }
        AnubisTrialState.Changed -= ApplyScrollTexts;
    }

    // 예전 퍼즐 변형 관리(AnubisVariantManager)가 Start에서 양피지 글을 바꾸므로 한 프레임 뒤에 덮어씀
    private IEnumerator LateScrollTexts()
    {
        yield return null;
        ApplyScrollTexts();
    }

    private void ApplyScrollTexts()
    {
        foreach (AnubisTrialBoard b in AllBoards())
        {
            if (b == null || b.Data == null || string.IsNullOrEmpty(b.Data.ScrollId)) continue;
            AnubisTrialVariant v = b.Data.GetVariant(AnubisTrialState.SetIndex);
            if (v != null && !string.IsNullOrEmpty(v.scrollText)) AnubisVariantManager.SetScrollText(b.Data.ScrollId, v.scrollText);
        }
    }

    private IEnumerable<AnubisTrialBoard> AllBoards()
    {
        if (subBoards != null) foreach (var b in subBoards) if (b != null) yield return b;
        if (mainBoard != null) yield return mainBoard;
    }

    // ================= 메인 통과 =================
    private void HandleMainCleared(AnubisTrialBoard board)
    {
        if (running) return;
        StartCoroutine(ClearRoutine(board));
    }

    private IEnumerator ClearRoutine(AnubisTrialBoard board)
    {
        running = true;
        Cine.Begin(true);
        CineCamera.Focus(board.LeverWorld);
        yield return Cine.Wait(0.8f);
        yield return Cine.Say("토트", "기록하노라. 심장과 깃털이 꼭 같다.");
        yield return Cine.Say("아누비스", "어둠 속에서 길을 잃지 않았고, 거짓을 밟지 않았으며, 저울을 속이지 않았다.", "그대의 심장은 깃털처럼 가볍다. 아알루의 갈대밭으로 가라.");
        Cine.End();

        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.HasFlag(AnubisObjectiveGuide.FlagMainDone)) gm.SetFlag(AnubisObjectiveGuide.FlagMainDone);
        AnubisToast.Show("심판을 통과했다! 영혼이 아알루로 향한다.", 4f);

        yield return board.ExitRoutine(true);
        yield return new WaitForSecondsRealtime(0.8f);
        yield return GodIllustration.Play(illustrationIndex);
        if (ItemInventory.Instance != null && !ItemInventory.Instance.Has(plateItemId))
        {
            bool closed = false;
            ItemPopup.Grant(plateItemId, () => closed = true);
            while (!closed) yield return null;
        }
        running = false;
    }

    // ================= 메인 실패 =================
    private void HandleMainFailed(AnubisTrialBoard board, string reason)
    {
        if (running) return;
        StartCoroutine(FailRoutine(board, reason));
    }

    private IEnumerator FailRoutine(AnubisTrialBoard board, string reason)
    {
        running = true;
        Cine.Begin(true);
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = board.PlayerWorld;
        CineCamera.Focus(p);
        CineCamera.Zoom(4.2f, 0.8f);
        GameAudio.Play("sfx_rumble", 0.9f, 0.7f);
        hud.Caption(reason, new Color(1f, 0.6f, 0.5f));
        yield return CineCamera.Rumble(1.2f, 0.02f, 0.12f);

        // ---- 암무트 등장: 왼쪽 어둠에서 걸어 나옴 ----
        SpriteRenderer ammit = MakeAmmit(p + new Vector3(-6f, 0.4f, 0f));
        yield return MoveAmmit(ammit, p + new Vector3(-1.9f, 0.4f, 0f), 1.6f);
        hud.Caption("암무트: 심장을 먹는 자가 입을 벌린다.", new Color(1f, 0.55f, 0.45f));
        yield return OpenMouth(ammit, 0.8f);

        string amulet = FirstAmulet();
        if (amulet != null)
        {
            yield return ReviveRoutine(board, ammit, amulet);
        }
        else
        {
            yield return DevourRoutine(board, ammit);
            yield break; // 씬을 다시 불러옴
        }
        running = false;
    }

    private static string FirstAmulet()
    {
        foreach (string id in AmuletOrder) if (AnubisSecondChance.Has(id)) return id;
        return null;
    }

    private static string AmuletName(string id)
    {
        if (id == AnubisSecondChance.ThothTablet) return "토트의 석판";
        if (id == AnubisSecondChance.SobekTooth) return "소베크의 이빨";
        if (id == AnubisSecondChance.HorusBlessing) return "호루스의 축복";
        return id;
    }

    // ---- 부적으로 부활 ----
    private IEnumerator ReviveRoutine(AnubisTrialBoard board, SpriteRenderer ammit, string amulet)
    {
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = board.PlayerWorld;

        // 부적이 떠올라 빛나다 부서짐
        SpriteRenderer charm = MakeIcon(amulet, p + new Vector3(0f, 1.2f, 0f));
        GameAudio.Play("sfx_th_chime", 0.9f, 0.8f);
        hud.Caption($"{AmuletName(amulet)}이(가) 빛난다!", new Color(1f, 0.92f, 0.6f));
        yield return Pulse(charm, 1.0f);
        GameAudio.Play("sfx_th_snap", 1f, 0.9f);
        CineCamera.Shake(0.4f, 0.15f);
        if (ItemInventory.Instance != null) ItemInventory.Instance.Consume(amulet);
        Debug.Log($"[AnubisTrialDirector] 부적 사용: {AmuletName(amulet)}");

        // 흰 번쩍임 + 암무트가 물러남 + 시간 되감기
        yield return hud.FadeCover(new Color(1f, 1f, 1f, 0.95f), 0.25f);
        if (charm != null) Destroy(charm.gameObject);
        StartCoroutine(MoveAmmit(ammit, ammit.transform.position + new Vector3(-6f, 0f, 0f), 1.2f));
        hud.Caption("부적이 부서지며 시간이 되감긴다...", Color.white);
        yield return new WaitForSecondsRealtime(1.0f);

        bool keepSubs = amulet == AnubisSecondChance.ThothTablet;
        AnubisTrialState.NextAttempt(); // 모든 판이 다음 세트로 (메인은 아래에서 다시 그림)
        board.ResetAttempt();

        if (keepSubs)
        {
            board.RestartInPlace();
        }
        else
        {
            TakeBackRewards();
            board.DetachNow(false, false);
            MovePlayer(hubRespawn != null ? hubRespawn.position : (board.ReturnPoint != null ? board.ReturnPoint.position : p));
        }
        if (ammit != null) Destroy(ammit.gameObject);
        CineCamera.Release();
        hud.Caption("", Color.white);
        yield return hud.FadeCover(new Color(1f, 1f, 1f, 0f), 0.6f);

        if (keepSubs)
            yield return Cine.Say("토트", "내가 기록을 고쳐 적었다. 네 시험에서 얻은 보물은 그대로 두마.", $"심판의 문양은 바뀌었다. 세트 {AnubisTrialState.SetLabel}. 다시 저울 앞에 서라.");
        else
            yield return Cine.Say("아누비스", "부적이 너를 한 번 살렸다. 그러나 시험의 문양은 모두 바뀌었다.", $"세트 {AnubisTrialState.SetLabel}. 첫 번째 시험부터 다시 증명하라.");
        Cine.End();
        AnubisToast.Show(RemainLine(), 4f);
    }

    private static string RemainLine()
    {
        int n = 0;
        foreach (string id in AmuletOrder) if (AnubisSecondChance.Has(id)) n++;
        return n > 0 ? $"남은 부적 {n}개. 실패하면 하나씩 부서진다." : "남은 부적이 없다. 이번 심판에 실패하면 되돌릴 수 없다.";
    }

    private void TakeBackRewards()
    {
        if (ItemInventory.Instance == null) return;
        foreach (AnubisTrialBoard b in subBoards)
        {
            if (b == null || b.Data == null) continue;
            string id = b.Data.RewardItemId;
            if (!string.IsNullOrEmpty(id) && ItemInventory.Instance.Has(id)) ItemInventory.Instance.Consume(id); // -> 제단 잠금, 석문이 다시 잠김
        }
    }

    // ---- 부적 없음: 삼켜지고 미라가 됨 ----
    private IEnumerator DevourRoutine(AnubisTrialBoard board, SpriteRenderer ammit)
    {
        var hud = AnubisTrialHud.Get(art != null ? art.font : null);
        Vector3 p = board.PlayerWorld;
        Sprite playerSprite = CapturePlayerSprite(board, out Vector3 playerScale);

        // 1) 플레이어를 삼킴
        hud.Caption("지킬 부적이 없다...", new Color(1f, 0.5f, 0.4f));
        yield return MoveAmmit(ammit, p + new Vector3(-0.3f, 0.4f, 0f), 0.35f);
        GameAudio.Play("sfx_cat_hiss", 1f, 0.45f);
        CineCamera.Shake(0.6f, 0.25f);
        board.SetPlayerVisible(false);
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 1f), 0.15f);
        yield return new WaitForSecondsRealtime(0.4f);

        // 2) 방 전체를 삼킴: 카메라를 신전 전체로, 암무트가 가운데서 모든 것을 먹어 치움
        board.DetachNow(false, false);
        TakeBackRewards(); // 처음부터 다시 하도록 서브 보상도 사라짐
        if (ammit != null) Destroy(ammit.gameObject);
        Camera cam = Camera.main;
        Vector3 center = CineCamera.MapCenter(Vector3.zero);
        CineCamera.Focus(center);
        CineCamera.Zoom(CineCamera.WideSize(1f, 12f), 0.05f);
        CineCamera.SnapZoom();
        if (cam != null) cam.backgroundColor = Color.black;
        yield return new WaitForSecondsRealtime(0.3f);
        SpriteRenderer big = MakeAmmit(center);
        big.transform.localScale *= 2.4f;
        big.sortingOrder = 200;
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), 0.5f);
        hud.Caption("암무트가 신전을 삼킨다.", new Color(1f, 0.55f, 0.45f));
        StartCoroutine(OpenMouth(big, devourTime));
        yield return DevourMap(center, big);

        // 3) 어둠 속에 남은 것: 붕대에 감긴 미라
        yield return hud.FadeCover(Color.black, 0.6f);
        if (big != null) Destroy(big.gameObject);
        Vector3 tomb = center + new Vector3(0f, -400f, 0f); // 아무것도 없는 곳
        GameObject mummy = MakeMummy(playerSprite, playerScale, tomb);
        var follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.SetRoomBounds(new Bounds(tomb, new Vector3(2f, 2f, 1f)));
        CineCamera.Focus(tomb);
        CineCamera.Zoom(3f, 0.05f);
        CineCamera.SnapZoom();
        if (follow != null) follow.SnapToTarget();
        hud.Caption("", Color.white);
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), 1.0f);
        yield return WrapMummy(mummy, 2.2f);
        hud.Caption("심장이 깃털보다 무거웠다.\n당신은 미라가 되어 영원히 두아트를 떠돈다.", new Color(0.95f, 0.88f, 0.7f));
        yield return new WaitForSecondsRealtime(2.5f);
        hud.Caption("심장이 깃털보다 무거웠다.\n당신은 미라가 되어 영원히 두아트를 떠돈다.\n\n<size=70%>E: 아누비스의 방 처음부터</size>", new Color(0.95f, 0.88f, 0.7f));

        while (!Input.GetKeyDown(KeyCode.E) && !Input.GetKeyDown(KeyCode.Return)) yield return null;
        yield return hud.FadeCover(Color.black, 0.6f);
        Cine.End();
        Debug.Log("[AnubisTrialDirector] 미라 엔딩 -> 아누비스 방을 처음부터");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 타일과 그림을 가운데에서 바깥으로 지워 나감
    private IEnumerator DevourMap(Vector3 center, SpriteRenderer keep)
    {
        var tiles = new List<(Tilemap map, Vector3Int cell, float dist)>();
        foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            BoundsInt b = tm.cellBounds;
            foreach (Vector3Int c in b.allPositionsWithin)
            {
                if (!tm.HasTile(c)) continue;
                float d = Vector2.Distance(tm.GetCellCenterWorld(c), center);
                tiles.Add((tm, c, d));
            }
        }
        tiles.Sort((a, b) => a.dist.CompareTo(b.dist));

        var sprites = new List<(SpriteRenderer sr, float dist)>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr == keep || !sr.enabled) continue;
            sprites.Add((sr, Vector2.Distance(sr.transform.position, center)));
        }
        sprites.Sort((a, b) => a.dist.CompareTo(b.dist));
        var lights = new List<Light2D>(FindObjectsByType<Light2D>(FindObjectsSortMode.None));

        float maxD = 1f;
        if (tiles.Count > 0) maxD = Mathf.Max(maxD, tiles[tiles.Count - 1].dist);
        if (sprites.Count > 0) maxD = Mathf.Max(maxD, Mathf.Min(sprites[sprites.Count - 1].dist, maxD + 5f));

        int ti = 0, si = 0;
        float t = 0f;
        while (t < devourTime)
        {
            t += Time.deltaTime;
            float r = maxD * Mathf.SmoothStep(0f, 1f, t / devourTime) + 0.5f;
            while (ti < tiles.Count && tiles[ti].dist <= r) { if (tiles[ti].map != null) tiles[ti].map.SetTile(tiles[ti].cell, null); ti++; }
            while (si < sprites.Count && sprites[si].dist <= r) { if (sprites[si].sr != null) sprites[si].sr.enabled = false; si++; }
            foreach (Light2D l in lights)
                if (l != null && l.enabled && Vector2.Distance(l.transform.position, center) <= r) l.enabled = false;
            CineCamera.Shake(0.1f, 0.08f);
            yield return null;
        }
        for (; ti < tiles.Count; ti++) if (tiles[ti].map != null) tiles[ti].map.SetTile(tiles[ti].cell, null);
        for (; si < sprites.Count; si++) if (sprites[si].sr != null) sprites[si].sr.enabled = false;
    }

    // ================= 그림 도우미 =================
    private SpriteRenderer MakeAmmit(Vector3 pos)
    {
        var go = new GameObject("Ammit");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AnubisTrialArt.Pick(art != null ? art.ammitIdle : null, 0) ?? AnubisTrialArt.Circle;
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 20; // 어둠보다 위
        if (sr.sprite == AnubisTrialArt.Circle) sr.color = new Color(0.55f, 0.4f, 0.25f);
        Vector2 s = sr.sprite.bounds.size;
        float k = ammitSize / Mathf.Max(0.01f, s.x);
        go.transform.localScale = new Vector3(k, k, 1f);
        return sr;
    }

    private IEnumerator MoveAmmit(SpriteRenderer a, Vector3 to, float time)
    {
        if (a == null) yield break;
        Vector3 from = a.transform.position;
        a.flipX = to.x > from.x; // 그림이 왼쪽을 보고 있음 -> 오른쪽으로 갈 때 뒤집기
        float t = 0f;
        int frame = 0;
        float frameT = 0f;
        while (t < time && a != null)
        {
            t += Time.deltaTime;
            frameT += Time.deltaTime;
            a.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            if (frameT > 0.18f && art != null && art.ammitMove != null && art.ammitMove.Length > 0)
            {
                frameT = 0f;
                frame++;
                a.sprite = art.ammitMove[frame % art.ammitMove.Length];
            }
            yield return null;
        }
    }

    private IEnumerator OpenMouth(SpriteRenderer a, float time)
    {
        if (a == null) yield break;
        Sprite[] frames = art != null ? art.ammitOpen : null;
        if (frames == null || frames.Length == 0) { yield return new WaitForSeconds(time); yield break; }
        float t = 0f;
        int i = 0;
        while (t < time && a != null)
        {
            a.sprite = frames[Mathf.Min(i, frames.Length - 1)];
            i++;
            yield return new WaitForSeconds(0.2f);
            t += 0.2f;
        }
    }

    private SpriteRenderer MakeIcon(string itemId, Vector3 pos)
    {
        Sprite icon = null;
        if (ItemCatalog.Main != null && ItemCatalog.Main.TryGet(itemId, out ItemDefinition def)) icon = def.icon;
        var go = new GameObject("Amulet");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = icon != null ? icon : AnubisTrialArt.Circle;
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 30;
        if (icon == null) sr.color = new Color(1f, 0.85f, 0.4f);
        AnubisTrialArt.Fit(sr, 0.9f);
        return sr;
    }

    private static IEnumerator Pulse(SpriteRenderer sr, float time)
    {
        if (sr == null) yield break;
        Vector3 baseScale = sr.transform.localScale;
        float t = 0f;
        while (t < time && sr != null)
        {
            t += Time.deltaTime;
            float k = 1f + 0.25f * Mathf.Sin(t * 14f) * (t / time);
            sr.transform.localScale = baseScale * k;
            sr.transform.position += new Vector3(0f, Time.deltaTime * 0.3f, 0f);
            yield return null;
        }
    }

    private static Sprite CapturePlayerSprite(AnubisTrialBoard board, out Vector3 scale)
    {
        scale = Vector3.one;
        var pc = FindAnyObjectByType<PlayerController2D>();
        if (pc == null) return null;
        SpriteRenderer best = null;
        foreach (var sr in pc.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null) continue;
            if (best == null || sr.sprite.bounds.size.sqrMagnitude > best.sprite.bounds.size.sqrMagnitude) best = sr;
        }
        if (best == null) return null;
        scale = best.transform.lossyScale;
        return best.sprite;
    }

    // 플레이어 모양 그대로 + 붕대 줄무늬 (SpriteMask로 플레이어 윤곽 안에만 보임)
    private GameObject MakeMummy(Sprite body, Vector3 scale, Vector3 pos)
    {
        var root = new GameObject("Mummy");
        root.transform.position = pos;
        root.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 1f);
        Sprite s = body != null ? body : AnubisTrialArt.Circle;

        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (art != null && art.unlitMaterial != null) sr.sharedMaterial = art.unlitMaterial;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 40;
        sr.color = new Color(0.55f, 0.5f, 0.42f);

        var mask = root.AddComponent<SpriteMask>();
        mask.sprite = s;

        var wrap = new GameObject("Bandage");
        wrap.transform.SetParent(root.transform, false);
        var w = wrap.AddComponent<SpriteRenderer>();
        w.sprite = BandageSprite();
        if (art != null && art.unlitMaterial != null) w.sharedMaterial = art.unlitMaterial;
        w.sortingLayerName = "UI";
        w.sortingOrder = 41;
        w.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        Vector2 bs = s.bounds.size;
        Vector2 ws = w.sprite.bounds.size;
        wrap.transform.localScale = new Vector3(bs.x * 1.3f / ws.x, bs.y * 1.3f / ws.y, 1f);
        wrap.transform.localPosition = new Vector3(s.bounds.center.x, s.bounds.center.y - bs.y * 1.3f, 0f); // 발밑 아래에서 시작
        return root;
    }

    private IEnumerator WrapMummy(GameObject mummy, float time)
    {
        if (mummy == null) yield break;
        Transform wrap = mummy.transform.Find("Bandage");
        SpriteRenderer body = mummy.GetComponent<SpriteRenderer>();
        if (wrap == null || body == null) yield break;
        Vector3 from = wrap.localPosition;
        Vector3 to = new Vector3(from.x, body.sprite.bounds.center.y, 0f);
        float t = 0f;
        GameAudio.Play("sfx_wind_gust", 0.6f, 0.8f);
        while (t < time)
        {
            t += Time.deltaTime;
            wrap.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time)); // 붕대가 발끝부터 머리까지 감김
            yield return null;
        }
    }

    private static Sprite bandage;
    private static Sprite BandageSprite()
    {
        if (bandage != null) return bandage;
        const int w = 32, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int band = (y + x / 3) % 8; // 비스듬한 붕대 줄
                Color c = band == 0 ? new Color(0.55f, 0.46f, 0.33f) : (band < 4 ? new Color(0.93f, 0.87f, 0.72f) : new Color(0.86f, 0.79f, 0.63f));
                px[y * w + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply();
        bandage = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return bandage;
    }

    private static void MovePlayer(Vector3 pos)
    {
        var pc = FindAnyObjectByType<PlayerController2D>();
        if (pc == null) return;
        var rb = pc.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = pos;
        }
        pc.transform.position = new Vector3(pos.x, pos.y, pc.transform.position.z);
        Camera cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.SnapToTarget();
    }

    // ================= 테스트 =================
    [ContextMenu("테스트: 지금 부적 상태로 심판 실패 (Play 중, 메인 판 안에서)")]
    private void TestFail()
    {
        if (!Application.isPlaying || mainBoard == null || !mainBoard.IsActive) { Debug.Log("[AnubisTrialDirector] Play 중 메인 판에 들어간 뒤 눌러 주세요"); return; }
        HandleMainFailed(mainBoard, "테스트: 저울이 기울었다.");
    }

    [ContextMenu("테스트: 다음 세트로 (Play 중)")]
    private void TestNextSet()
    {
        if (Application.isPlaying) AnubisTrialState.NextAttempt();
    }

#if UNITY_EDITOR
    public void EditorSetup(AnubisTrialBoard main, AnubisTrialBoard[] subs, AnubisTrialArt artSet, Transform respawn)
    {
        mainBoard = main;
        subBoards = subs;
        art = artSet;
        hubRespawn = respawn;
    }
#endif
}
