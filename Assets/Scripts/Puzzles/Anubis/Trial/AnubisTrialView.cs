using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// [추가] 걷는 시험 판 그리기 (AnubisTrialBoard가 부름)
// - 칸마다 바닥/벽 그림 1장 + 물건(단지, 추, 심장, 깃털) + 저울대 + 무게 숫자
// - 가짜 바닥(x)과 진짜 바닥(,)은 똑같이 그림 -> 자칼 발자국으로만 구별
// - 거짓 고백 칸(f)과 참 칸(t)도 똑같이 그림 -> 글귀(안내 패널)로만 구별
// - 상태가 바뀔 때만 갱신 (매 프레임 생성 없음, 발자국은 미리 만들어 둔 그림을 켜고 끔)
public class AnubisTrialView : MonoBehaviour
{
    private const string GroundLayer = "Ground";
    private const string ObjectLayer = "Objects";
    private const string OverLayer = "UI"; // 어둠 위에 그릴 것 (자칼, 발자국)

    private AnubisTrialArt art;
    private Transform root;
    private int width, height;
    private SpriteRenderer facing;
    private SpriteRenderer jackal;
    private readonly Dictionary<Vector2Int, SpriteRenderer> paws = new Dictionary<Vector2Int, SpriteRenderer>();
    private readonly List<SpriteRenderer> leverGlow = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> pedestalGhosts = new List<SpriteRenderer>();
    private readonly Dictionary<Vector2Int, SpriteRenderer> devices = new Dictionary<Vector2Int, SpriteRenderer>();
    private Coroutine pawRoutine;

    public Material Mat => art != null ? art.unlitMaterial : null;
    public TMP_FontAsset Font => art != null ? art.font : null;

    // 칸(x, y: 위에서 0) -> 판 안 좌표 (칸 가운데)
    public Vector3 CellLocal(Vector2Int c) => new Vector3(c.x + 0.5f, height - 1 - c.y + 0.5f, 0f);
    public Vector3 CellWorld(Vector2Int c) => transform.TransformPoint(CellLocal(c));

    // ================= 만들기 =================
    public void Build(AnubisTrialArt artSet, AnubisTrialBoard.Cell[,] cells, bool[,] dark, int[,] pedestal, int w, int h,
        List<AnubisTrialBoard.TrialObj> objs, int beamY, int fulcrumX, List<Vector2Int> chain, int[,] device)
    {
        art = artSet;
        width = w;
        height = h;
        Clear();
        root = new GameObject("Visual").transform;
        root.SetParent(transform, false);

        // ---- 바닥 / 벽 ----
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var c = new Vector2Int(x, y);
                AnubisTrialBoard.Cell t = cells[x, y];
                if (t == AnubisTrialBoard.Cell.Device)
                {
                    // [추가] 장치: 벽 자리에 바닥 + 장치 그림 + 은은한 빛
                    Make(root, "Floor", FloorSprite(x, y), c, GroundLayer, -30, 1f, Color.white);
                    Make(root, "DeviceGlow", AnubisTrialArt.Circle, c, GroundLayer, -29, 1.4f, new Color(0.5f, 0.85f, 1f, 0.3f));
                    Sprite ds = art != null && art.device != null ? art.device : AnubisTrialArt.Square;
                    devices[c] = Make(root, "Device_" + device[x, y], ds, c, ObjectLayer, -2, 0.95f, art != null && art.device != null ? Color.white : new Color(0.4f, 0.7f, 0.9f));
                    var lab = MakeLabel(root, device[x, y].ToString(), c);
                    if (lab != null) { lab.transform.localPosition = CellLocal(c) + new Vector3(0f, 0.55f, 0f); lab.color = new Color(0.6f, 0.9f, 1f); }
                    continue;
                }
                if (t == AnubisTrialBoard.Cell.Beam || t == AnubisTrialBoard.Cell.Fulcrum)
                {
                    // 저울대 아래도 바닥을 깔아 둠
                    Make(root, "Floor", FloorSprite(x, y), c, GroundLayer, -30, 1f, Color.white);
                    continue;
                }
                // 어둠 속 확인 지점은 보통 바닥과 같은 색 (길을 미리 알려 주지 않게)
                AnubisTrialBoard.Cell look = (t == AnubisTrialBoard.Cell.Check && dark[x, y]) ? AnubisTrialBoard.Cell.Floor : t;
                Make(root, $"C{x}_{y}", CellSprite(look, x, y), c, GroundLayer, -30, 1f, CellTint(look));
                if (t == AnubisTrialBoard.Cell.Pedestal) DrawPedestal(c, pedestal[x, y]);
                if (t == AnubisTrialBoard.Cell.Goal) Make(root, "GoalMark", AnubisTrialArt.Outline, c, GroundLayer, -28, 0.9f, new Color(1f, 0.82f, 0.35f, 0.9f));
                if (t == AnubisTrialBoard.Cell.Lever)
                {
                    leverGlow.Add(Make(root, "LeverGlow", AnubisTrialArt.Circle, c, GroundLayer, -29, 1.3f, new Color(1f, 0.8f, 0.3f, 0.25f)));
                    Make(root, "Lever", art != null && art.lever != null ? art.lever : AnubisTrialArt.Square, c, ObjectLayer, -2, 0.95f, art != null && art.lever != null ? Color.white : new Color(0.9f, 0.7f, 0.3f));
                }
            }
        }

        // ---- 저울대 ----
        if (beamY >= 0) DrawBeam(cells, w, beamY, fulcrumX);

        // ---- 물건 ----
        foreach (var o in objs)
        {
            o.Sr = Make(root, $"{o.Kind}_{o.Index}", ObjSprite(o), o.Cell, ObjectLayer, -1, ObjSize(o), ObjTint(o));
            o.Label = MakeLabel(o.Sr.transform.parent, o.Hidden ? o.Name : o.Weight.ToString(), o.Cell); // [수정] 숨긴 추는 이름만
        }

        // ---- 발자국 (미리 만들어 두고 꺼 둠) ----
        paws.Clear();
        if (chain != null)
        {
            for (int i = 0; i < chain.Count; i++)
            {
                var sr = Make(root, "Paw", AnubisTrialArt.Paw, chain[i], OverLayer, 5, 0.42f, new Color(1f, 0.85f, 0.35f, 0f));
                // 다음 칸 방향으로 발끝이 향하게
                Vector2Int next = i + 1 < chain.Count ? chain[i + 1] : chain[i];
                Vector2Int prev = i > 0 ? chain[i - 1] : chain[i];
                Vector2Int d = next - prev;
                float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg - 90f; // y는 아래가 +라서 뒤집음
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                sr.transform.localPosition += new Vector3(i % 2 == 0 ? -0.12f : 0.12f, 0f, 0f);
                paws[chain[i]] = sr;
            }
            jackal = Make(root, "Jackal", AnubisTrialArt.Pick(art != null ? art.jackalRun : null, 0) ?? AnubisTrialArt.Circle,
                chain.Count > 0 ? chain[0] : Vector2Int.zero, OverLayer, 6, 1.3f, new Color(1f, 1f, 1f, 0f));
        }

        // ---- 바라보는 칸 표시 ----
        facing = Make(root, "Facing", AnubisTrialArt.Outline, Vector2Int.zero, GroundLayer, -27, 1f, new Color(1f, 0.9f, 0.5f, 0.45f));
        facing.enabled = false;
    }

    public void Clear()
    {
        if (pawRoutine != null) { StopCoroutine(pawRoutine); pawRoutine = null; }
        Transform old = transform.Find("Visual");
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
        paws.Clear();
        leverGlow.Clear();
        pedestalGhosts.Clear();
        devices.Clear();
        ClearNew(); // [추가]
        jackal = null;
        facing = null;
    }

    // ================= 그림 고르기 =================
    private Sprite FloorSprite(int x, int y)
    {
        Sprite s = AnubisTrialArt.Pick(art != null ? art.floors : null, (x * 7 + y * 13) % Mathf.Max(1, art != null && art.floors != null ? art.floors.Length : 1));
        return s != null ? s : AnubisTrialArt.Square;
    }

    private Sprite CellSprite(AnubisTrialBoard.Cell t, int x, int y)
    {
        switch (t)
        {
            case AnubisTrialBoard.Cell.Wall: return art != null && art.wall != null ? art.wall : AnubisTrialArt.Square;
            case AnubisTrialBoard.Cell.Void: return art != null && art.voidTile != null ? art.voidTile : AnubisTrialArt.Square;
            default: return FloorSprite(x, y);
        }
    }

    private Color CellTint(AnubisTrialBoard.Cell t)
    {
        bool hasArt = art != null && art.floors != null && art.floors.Length > 0;
        switch (t)
        {
            case AnubisTrialBoard.Cell.Wall: return art != null && art.wall != null ? Color.white : new Color(0.22f, 0.18f, 0.2f);
            case AnubisTrialBoard.Cell.Void: return art != null && art.voidTile != null ? new Color(0.35f, 0.35f, 0.4f) : new Color(0.02f, 0.02f, 0.03f);
            case AnubisTrialBoard.Cell.ConfTrue:
            case AnubisTrialBoard.Cell.ConfFalse: return new Color(0.95f, 0.8f, 0.55f); // 모래빛 고백 칸 (참, 거짓 같은 색)
            case AnubisTrialBoard.Cell.Goal: return new Color(1f, 0.9f, 0.6f);
            case AnubisTrialBoard.Cell.Check: return hasArt ? new Color(0.9f, 0.9f, 1f) : new Color(0.45f, 0.42f, 0.5f);
            default: return hasArt ? Color.white : new Color(0.42f, 0.38f, 0.45f);
        }
    }

    private Sprite ObjSprite(AnubisTrialBoard.TrialObj o)
    {
        Sprite s = null;
        if (art != null)
        {
            switch (o.Kind)
            {
                case AnubisTrialBoard.ObjKind.Jar: s = AnubisTrialArt.Pick(art.jars, o.Index); break;
                case AnubisTrialBoard.ObjKind.Tablet: s = o.Hidden ? (art.load != null ? art.load : null) : AnubisTrialArt.Pick(art.tablets, o.Weight - 1); break;
                case AnubisTrialBoard.ObjKind.Heart: s = art.heart; break;
                case AnubisTrialBoard.ObjKind.Feather: s = art.feather; break;
                case AnubisTrialBoard.ObjKind.Load: s = art.load; break;
            }
        }
        if (s != null) return s;
        return o.Kind == AnubisTrialBoard.ObjKind.Jar || o.Kind == AnubisTrialBoard.ObjKind.Heart ? AnubisTrialArt.Circle : AnubisTrialArt.Square;
    }

    private Color ObjTint(AnubisTrialBoard.TrialObj o)
    {
        if (o.Kind == AnubisTrialBoard.ObjKind.Tablet && o.Hidden) return new Color(0.95f, 0.82f, 0.55f); // [추가] 숨긴 추는 금빛 (고정 짐과 구별)
        if (ObjSprite(o) != AnubisTrialArt.Circle && ObjSprite(o) != AnubisTrialArt.Square) return Color.white;
        switch (o.Kind)
        {
            case AnubisTrialBoard.ObjKind.Jar: return JarColor(o.Index);
            case AnubisTrialBoard.ObjKind.Heart: return new Color(0.85f, 0.2f, 0.2f);
            case AnubisTrialBoard.ObjKind.Feather: return Color.white;
            case AnubisTrialBoard.ObjKind.Load: return new Color(0.2f, 0.2f, 0.25f);
            default: return new Color(0.8f, 0.65f, 0.4f);
        }
    }

    public static Color JarColor(int i)
    {
        switch (i)
        {
            case 0: return new Color(1f, 0.8f, 0.25f);   // 황금
            case 1: return new Color(0.85f, 0.7f, 0.5f); // 흙
            case 2: return new Color(0.25f, 0.22f, 0.3f); // 흑요석
            default: return new Color(0.3f, 0.7f, 0.65f); // 청동
        }
    }

    private static float ObjSize(AnubisTrialBoard.TrialObj o)
    {
        switch (o.Kind)
        {
            case AnubisTrialBoard.ObjKind.Tablet: return 0.78f;
            case AnubisTrialBoard.ObjKind.Feather: return 0.95f;
            default: return 0.88f;
        }
    }

    private void DrawPedestal(Vector2Int c, int jarIndex)
    {
        Sprite stand = art != null ? art.pedestal : null;
        Make(root, "Stand", stand != null ? stand : AnubisTrialArt.Outline, c, GroundLayer, -29, 0.95f,
            stand != null ? Color.white : JarColor(jarIndex));
        // 어떤 단지 자리인지 흐린 그림으로 표시
        Sprite ghost = art != null ? AnubisTrialArt.Pick(art.jars, jarIndex) : null;
        var g = Make(root, "Ghost", ghost != null ? ghost : AnubisTrialArt.Circle, c, GroundLayer, -28, 0.6f,
            ghost != null ? new Color(1f, 1f, 1f, 0.35f) : new Color(JarColor(jarIndex).r, JarColor(jarIndex).g, JarColor(jarIndex).b, 0.35f));
        g.transform.localPosition += new Vector3(0f, 0.05f, 0f);
        pedestalGhosts.Add(g);
    }

    // [추가] 받침의 단지 그림 보이기 (네 아들의 원판을 풀면)
    public void SetPedestalHints(bool on)
    {
        foreach (var g in pedestalGhosts) if (g != null) g.enabled = on;
    }

    // [추가] 장치를 풀면 켜진 그림으로
    public void SetDeviceLit(Vector2Int c, bool lit)
    {
        if (!devices.TryGetValue(c, out SpriteRenderer sr) || sr == null) return;
        if (lit && art != null && art.deviceOn != null) { sr.sprite = art.deviceOn; AnubisTrialArt.Fit(sr, 0.95f); }
        sr.color = lit ? Color.white : sr.color;
    }

    private void DrawBeam(AnubisTrialBoard.Cell[,] cells, int w, int beamY, int fulcrumX)
    {
        int minX = int.MaxValue, maxX = int.MinValue;
        for (int x = 0; x < w; x++)
        {
            if (cells[x, beamY] != AnubisTrialBoard.Cell.Beam) continue;
            minX = Mathf.Min(minX, x);
            maxX = Mathf.Max(maxX, x);
            // 거리 숫자 (받침점에서 몇 칸)
            int d = Mathf.Abs(x - fulcrumX);
            var lab = MakeLabel(root, d.ToString(), new Vector2Int(x, beamY));
            if (lab != null)
            {
                lab.transform.localPosition = CellLocal(new Vector2Int(x, beamY)) + new Vector3(0f, -0.42f, 0f);
                lab.color = new Color(1f, 0.85f, 0.45f, 0.85f);
                lab.fontSize = 2.4f;
            }
        }
        if (minX <= maxX)
        {
            Sprite b = art != null ? art.beam : null;
            var go = new GameObject("Beam");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = b != null ? b : AnubisTrialArt.Square;
            if (Mat != null) sr.sharedMaterial = Mat;
            sr.sortingLayerName = GroundLayer;
            sr.sortingOrder = -26;
            sr.color = b != null ? Color.white : new Color(0.55f, 0.4f, 0.2f);
            Vector3 a = CellLocal(new Vector2Int(minX, beamY));
            Vector3 z = CellLocal(new Vector2Int(maxX, beamY));
            go.transform.localPosition = (a + z) * 0.5f + new Vector3(0f, -0.1f, 0f);
            Vector2 sz = sr.sprite.bounds.size;
            float len = (maxX - minX + 1) * 1f;
            go.transform.localScale = new Vector3(len / Mathf.Max(0.01f, sz.x), (b != null ? 0.35f : 0.25f) / Mathf.Max(0.01f, sz.y), 1f);
        }
        if (fulcrumX >= 0)
        {
            Sprite f = art != null ? art.fulcrum : null;
            Make(root, "Fulcrum", f != null ? f : AnubisTrialArt.Square, new Vector2Int(fulcrumX, beamY), ObjectLayer, -2, 1.1f,
                f != null ? Color.white : new Color(0.7f, 0.55f, 0.25f));
        }
    }

    // ================= 공용 =================
    private SpriteRenderer Make(Transform parent, string n, Sprite s, Vector2Int c, string layer, int order, float size, Color col)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = CellLocal(c);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (Mat != null) sr.sharedMaterial = Mat;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.color = col;
        AnubisTrialArt.Fit(sr, size);
        return sr;
    }

    private TextMeshPro MakeLabel(Transform parent, string text, Vector2Int c)
    {
        if (Font == null) return null;
        var go = new GameObject("Label");
        go.transform.SetParent(root, false);
        go.transform.localPosition = CellLocal(c) + new Vector3(0.3f, 0.3f, 0f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = Font;
        tmp.text = text;
        tmp.fontSize = 3f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = new Color(1f, 0.95f, 0.75f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(20, 12, 6, 255);
        tmp.rectTransform.sizeDelta = new Vector2(1f, 0.6f);
        tmp.sortingLayerID = SortingLayer.NameToID(ObjectLayer);
        tmp.sortingOrder = 3;
        return tmp;
    }

    // ================= 물건 움직이기 =================
    public void PlaceObj(AnubisTrialBoard.TrialObj o)
    {
        if (o.Sr == null) return;
        o.Sr.transform.SetParent(root, false);
        o.Sr.transform.localPosition = CellLocal(o.Cell);
        o.Sr.sortingOrder = -1;
        if (o.Label != null)
        {
            o.Label.gameObject.SetActive(true);
            o.Label.transform.localPosition = CellLocal(o.Cell) + new Vector3(0.3f, 0.3f, 0f);
        }
    }

    public IEnumerator MoveObj(AnubisTrialBoard.TrialObj o, Vector2Int to, float time)
    {
        if (o.Sr == null) yield break;
        Vector3 a = o.Sr.transform.localPosition;
        Vector3 b = CellLocal(to);
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            Vector3 p = Vector3.Lerp(a, b, Mathf.Clamp01(t / time));
            o.Sr.transform.localPosition = p;
            if (o.Label != null) o.Label.transform.localPosition = p + new Vector3(0.3f, 0.3f, 0f);
            yield return null;
        }
        PlaceObj(o);
    }

    // 들고 있는 추: 플레이어 머리 위에 붙임
    public void Carry(AnubisTrialBoard.TrialObj o, Transform player)
    {
        if (o.Sr == null || player == null) return;
        o.Sr.transform.SetParent(player, true);
        o.Sr.transform.position = player.position + new Vector3(0f, 0.95f, 0f);
        o.Sr.sortingOrder = 8;
        if (o.Label != null) o.Label.gameObject.SetActive(false);
    }

    public void ShowFacing(Vector2Int? c)
    {
        if (facing == null) return;
        facing.enabled = c.HasValue;
        if (c.HasValue) facing.transform.localPosition = CellLocal(c.Value);
    }

    public void SetLeverGlow(float a)
    {
        foreach (var g in leverGlow) if (g != null) g.color = new Color(1f, 0.8f, 0.3f, a);
    }

    // ================= 자칼 발자국 =================
    // 자칼이 segment를 따라 달리며 발자국을 남기고, hold초 뒤 발자국이 사라짐
    public void PlayFootprints(List<Vector2Int> segment, float hold, float cellsPerSecond)
    {
        if (pawRoutine != null) StopCoroutine(pawRoutine);
        HideAllPaws();
        pawRoutine = StartCoroutine(FootprintRoutine(segment, hold, cellsPerSecond));
    }

    private void HideAllPaws()
    {
        foreach (var p in paws.Values) if (p != null) p.color = new Color(1f, 0.85f, 0.35f, 0f);
        if (jackal != null) jackal.color = new Color(1f, 1f, 1f, 0f);
    }

    private IEnumerator FootprintRoutine(List<Vector2Int> seg, float hold, float speed)
    {
        if (seg == null || seg.Count == 0 || jackal == null) yield break;
        GameAudio.Play("sfx_discover", 0.5f, 0.8f);
        jackal.transform.localPosition = CellLocal(seg[0]);
        jackal.color = Color.white;
        float stepT = 1f / Mathf.Max(1f, speed);
        int frame = 0;
        for (int i = 0; i < seg.Count; i++)
        {
            if (paws.TryGetValue(seg[i], out SpriteRenderer p)) p.color = new Color(1f, 0.85f, 0.35f, 0.95f);
            if (i + 1 >= seg.Count) break;
            Vector3 a = CellLocal(seg[i]), b = CellLocal(seg[i + 1]);
            jackal.flipX = b.x < a.x;
            float t = 0f;
            while (t < stepT)
            {
                t += Time.deltaTime;
                jackal.transform.localPosition = Vector3.Lerp(a, b, t / stepT);
                yield return null;
            }
            frame++;
            Sprite run = AnubisTrialArt.Pick(art != null ? art.jackalRun : null, frame % 2);
            if (run != null) jackal.sprite = run;
        }
        // 끝에서 한 번 짖고 사라짐
        if (art != null && art.jackalSignal != null) jackal.sprite = art.jackalSignal;
        yield return new WaitForSeconds(0.5f);
        float f = 0f;
        while (f < 0.4f) { f += Time.deltaTime; jackal.color = new Color(1f, 1f, 1f, 1f - f / 0.4f); yield return null; }
        jackal.color = new Color(1f, 1f, 1f, 0f);

        yield return new WaitForSeconds(Mathf.Max(0f, hold - 0.9f));
        // 발자국이 천천히 흐려짐
        f = 0f;
        while (f < 0.8f)
        {
            f += Time.deltaTime;
            float a = 0.95f * (1f - f / 0.8f);
            foreach (Vector2Int c in seg) if (paws.TryGetValue(c, out SpriteRenderer p)) p.color = new Color(1f, 0.85f, 0.35f, a);
            yield return null;
        }
        HideAllPaws();
        pawRoutine = null;
    }

    public bool FootprintsPlaying => pawRoutine != null;

    // ================= [추가] 새 시험 칸 그리기 =================
    // 의식 바닥판(Rite_0~5), 상형문자 바닥판(Glyph_0~5), 비석, 자칼 사제 석상(꺼짐/켜짐), 종, 회전 발판, 구간 끝 표시
    // 그림은 Resources/Anubis/Trial2 (Tools/AnubisArt/anubis_trial2_art.py가 만듦)
    private const string NewArt = "Anubis/Trial2/";
    private readonly Dictionary<Vector2Int, SpriteRenderer> plateGlow = new Dictionary<Vector2Int, SpriteRenderer>();
    private readonly Dictionary<Vector2Int, int> plateSym = new Dictionary<Vector2Int, int>();
    private readonly List<SpriteRenderer> statueSr = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> statueGlow = new List<SpriteRenderer>();
    private Sprite priestOff, priestOn, priestEye; // [수정] priestEye: 눈빛만 (어둠 위에 그림)

    private void ClearNew()
    {
        plateGlow.Clear();
        plateSym.Clear();
        statueSr.Clear();
        statueGlow.Clear();
    }

    private static Sprite LoadNew(string name) => Resources.Load<Sprite>(NewArt + name);

    public void BuildNew(AnubisTrialBoard.Cell[,] cells, int[,] symbol, int[,] statueIdx)
    {
        if (root == null || cells == null || symbol == null) return;
        priestOff = LoadNew("Priest_Off");
        priestOn = LoadNew("Priest_On");
        priestEye = LoadNew("Priest_Eye");
        var statueList = new SortedDictionary<int, Vector2Int>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = new Vector2Int(x, y);
                switch (cells[x, y])
                {
                    case AnubisTrialBoard.Cell.RitePlate:
                    case AnubisTrialBoard.Cell.GlyphPlate:
                    {
                        bool rite = cells[x, y] == AnubisTrialBoard.Cell.RitePlate;
                        Sprite sp = LoadNew((rite ? "Rite_" : "Glyph_") + symbol[x, y]);
                        Make(root, rite ? "Rite" : "Glyph", sp != null ? sp : AnubisTrialArt.Square, c, GroundLayer, -28, 0.96f,
                            sp != null ? Color.white : Color.HSVToRGB(symbol[x, y] / 6f, 0.5f, 0.8f));
                        // 빛 (위에 겹쳐 그림, 평소엔 투명) - 어둠 위에도 보이게 OverLayer
                        plateGlow[c] = Make(root, "PlateGlow", AnubisTrialArt.Outline, c, OverLayer, 2, 1f, new Color(1f, 1f, 1f, 0f));
                        plateSym[c] = symbol[x, y];
                        break;
                    }
                    case AnubisTrialBoard.Cell.Stele:
                        Make(root, "Floor", FloorSprite(x, y), c, GroundLayer, -30, 1f, Color.white);
                        Upright(Make(root, "Stele", LoadNew("Stele") ?? AnubisTrialArt.Square, c, ObjectLayer, -2, 1.25f, Color.white));
                        break;
                    case AnubisTrialBoard.Cell.Statue:
                        Make(root, "Floor", FloorSprite(x, y), c, GroundLayer, -30, 1f, Color.white);
                        statueList[statueIdx[x, y]] = c;
                        break;
                    case AnubisTrialBoard.Cell.Bell:
                        Make(root, "Floor", FloorSprite(x, y), c, GroundLayer, -30, 1f, Color.white);
                        Make(root, "Bell", LoadNew("Bell") ?? AnubisTrialArt.Circle, c, ObjectLayer, -2, 0.95f, Color.white);
                        break;
                    case AnubisTrialBoard.Cell.Rotator:
                        Make(root, "Rotator", LoadNew("Rotator") ?? AnubisTrialArt.Outline, c, GroundLayer, -28, 0.96f, Color.white);
                        break;
                    case AnubisTrialBoard.Cell.Marker:
                        Make(root, "MarkerGlow", AnubisTrialArt.Outline, c, GroundLayer, -28, 0.9f, new Color(0.5f, 0.9f, 1f, 0.8f));
                        break;
                }
            }
        foreach (var kv in statueList)
        {
            Vector2Int c = kv.Value;
            var sr = Make(root, "Statue_" + kv.Key, priestOff != null ? priestOff : AnubisTrialArt.Square, c, ObjectLayer, -2, 1.6f, Color.white);
            Upright(sr);
            statueSr.Add(sr);
            // [수정] 둥근 빛 -> 석상 눈에서 나오는 빛줄기 (석상 그림과 같은 크기, 같은 자리에 겹쳐 눈 위치가 딱 맞음)
            var glow = Make(root, "StatueEyes", priestEye != null ? priestEye : AnubisTrialArt.Circle, c, OverLayer, 4, 1.6f, new Color(1f, 1f, 1f, 0f));
            Upright(glow);
            statueGlow.Add(glow);
        }
    }

    // 아래가 기준인 그림(비석, 석상)은 칸 아래쪽에 세움
    private void Upright(SpriteRenderer sr)
    {
        if (sr == null || sr.sprite == null) return;
        float pivotY = sr.sprite.pivot.y / Mathf.Max(1f, sr.sprite.rect.height);
        if (pivotY < 0.25f) sr.transform.localPosition += new Vector3(0f, -0.45f, 0f);
    }

    // 회전 블록 칸이 바뀌면 그 칸 그림만 다시
    public void RefreshCell(Vector2Int c, AnubisTrialBoard.Cell t)
    {
        if (root == null) return;
        Transform tr = root.Find($"C{c.x}_{c.y}");
        if (tr == null) return;
        var sr = tr.GetComponent<SpriteRenderer>();
        if (sr == null) return;
        sr.sprite = CellSprite(t, c.x, c.y);
        sr.color = CellTint(t);
        AnubisTrialArt.Fit(sr, 1f);
    }

    public void SetAllPlates(bool on)
    {
        foreach (var g in plateGlow.Values) if (g != null) g.color = new Color(1f, 1f, 1f, on ? 0.9f : 0f);
    }

    public void SetPlate(Vector2Int c, bool on, Color col)
    {
        if (plateGlow.TryGetValue(c, out var g) && g != null) g.color = on ? new Color(col.r, col.g, col.b, 0.95f) : new Color(1f, 1f, 1f, 0f);
    }

    // 같은 그림의 바닥판을 모두 켜고 끔 (의식 순서 보여 주기)
    public void GlowSymbol(int sym, bool on, Color col)
    {
        foreach (var kv in plateSym)
            if (kv.Value == sym) SetPlate(kv.Key, on, col);
    }

    public void FlashPlate(Vector2Int c, Color col)
    {
        if (!plateGlow.ContainsKey(c)) return;
        StartCoroutine(FlashRoutine(c, col));
    }

    private IEnumerator FlashRoutine(Vector2Int c, Color col)
    {
        SetPlate(c, true, col);
        yield return new WaitForSeconds(0.35f);
        SetPlate(c, false, col);
    }

    public void SetAllStatues(bool on)
    {
        for (int i = 0; i < statueSr.Count; i++) SetStatue(i, on);
    }

    public void SetStatue(int i, bool on)
    {
        if (i < 0 || i >= statueSr.Count) return;
        if (statueSr[i] != null && priestOn != null && priestOff != null) statueSr[i].sprite = on ? priestOn : priestOff;
        if (statueGlow[i] != null) statueGlow[i].color = new Color(1f, 1f, 1f, on ? 1f : 0f);
    }
}
