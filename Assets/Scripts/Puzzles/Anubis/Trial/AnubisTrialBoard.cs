using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// [추가] 아누비스 걷는 시험 한 판 (서브 A1~A4, 메인 "두 진리의 방" 모두 이 컴포넌트 하나)
// - 판의 왼쪽 아래 모서리 = 이 오브젝트 위치, 1칸 = 1유닛. 방 바깥(빈 공간)에 두고 제단(AnubisTrialAltar)에서 순간이동해 들어옴
// - 규칙
//   이동: 방향키를 처음 누르면 그쪽을 바라보기만 함 (앞 칸 확인), 한 번 더 누르면 걸음
//   A1 밀기: 단지(a~d)를 밀어 제 받침(A~D)에. 당길 수 없음 / Z 되돌리기 / R 처음으로
//   A2 밟기: 망자의 기록과 맞는 고백 칸(참)만 밟음. 거짓 칸은 무너져 확인 지점으로
//   A3 나르고 놓기: 토트의 추를 E로 들어 저울대에. 왼쪽(무게 x 거리) = 오른쪽이 되면 레버(K)
//   A4 어둠: 횃불 빛만큼만 보임. 확인 지점에서 자칼이 다음 길을 보여 주고 발자국은 몇 초 뒤 사라짐
//   메인: 어둠 -> 고백 바닥 -> 단지 밀어 올리기 + 추 놓기 -> 판결 레버. 실수마다 암무트 각성 게이지 +1
// - 메인 실패(게이지 가득 / 저울 기울어짐)는 Failed 이벤트 -> AnubisTrialDirector가 암무트 연출과 부활을 맡음
[DisallowMultipleComponent]
[RequireComponent(typeof(AnubisTrialView))]
public partial class AnubisTrialBoard : MonoBehaviour, IAnimalHintSource // [수정] 자칼 힌트, [수정] partial: 새 시험은 AnubisTrialBoard.NewTrials.cs
{
    public enum Cell { Wall, Void, Floor, Start, Goal, Check, DarkFloor, Fake, ConfTrue, ConfFalse, Beam, Fulcrum, Lever, Pedestal, Device,
        Stele, Statue, Bell, RitePlate, GlyphPlate, Rotator, Marker } // [추가] 새 시험 칸

    // [추가] 판 안의 장치 (마우스 퍼즐). 지도 글자 1~4
    public const int DevSons = 1, DevRecord = 2, DevWeigh = 3, DevStars = 4;
    public const int DevHours = 5, DevFamily = 6, DevCartouche = 7; // [추가] 라 / 호루스 / 토트 방식
    public static readonly string[] DeviceNames = { "", "네 아들의 원판", "망자의 기록 조각", "토트의 저울", "사흐의 별자리 고리", "밤의 시간 원판", "가문의 별", "망자의 카르투시" };
    private static readonly string[] TabletNames = { "앙크", "우제트", "깃털", "스카라베", "갈대", "태양" };
    public enum ObjKind { Jar, Tablet, Heart, Feather, Load }

    public class TrialObj
    {
        public ObjKind Kind;
        public int Index;
        public int Weight;
        public Vector2Int Cell;
        public Vector2Int StartCell;
        public bool Carried;
        public SpriteRenderer Sr;
        public TextMeshPro Label;
        public string Name = "";   // [추가] 무게를 숨긴 추의 이름 (앙크, 우제트...)
        public bool Hidden;        // [추가] true면 무게를 보여 주지 않음 (토트의 저울 장치가 있는 판)
    }

    private struct Snap
    {
        public Vector2Int Player;
        public int Facing;
        public Vector2Int[] Cells;
        public int Carried;
    }

    private static readonly Vector2Int[] Dirs = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };
    private static readonly string[] JarNames = { "황금 단지", "흙의 단지", "흑요석 추", "청동 그릇" };

    // ================= Inspector =================
    [Header("시험 데이터 / 그림")]
    [SerializeField] private AnubisTrialData data;
    [SerializeField] private AnubisTrialArt art;

    [Header("나가면 돌아갈 곳 (제단 앞)")]
    [SerializeField] private Transform returnPoint;

    [Header("플레이어 위치 보정")]
    [Tooltip("플레이어 그림 기준점이 발밑이면 칸 가운데보다 조금 아래로 (예: y -0.3)")]
    [SerializeField] private Vector2 playerOffset = Vector2.zero;

    [Header("횃불 시야 (칸)")]
    [Range(1f, 4f)] [SerializeField] private float baseTorch = 2f;
    [Tooltip("라의 불씨, 바스테트의 그릇 하나마다 늘어나는 칸")]
    [Range(0f, 2f)] [SerializeField] private float torchPerItem = 1f;
    [SerializeField] private string emberItem = "ITEM_RA_EMBER";
    [SerializeField] private string vesselItem = "ITEM_BASTET_VESSEL";

    [Header("연출")]
    [Range(0.1f, 1f)] [SerializeField] private float fadeTime = 0.35f;
    [Tooltip("자칼이 달리는 속도 (칸/초)")]
    [Range(2f, 12f)] [SerializeField] private float jackalSpeed = 6f;
    [Tooltip("비우면 Main Camera에서 찾음")]
    [SerializeField] private CameraFollow2D cameraFollow;

    // ================= 이벤트 =================
    public event Action<AnubisTrialBoard> Cleared;
    public event Action<AnubisTrialBoard, string> Failed; // 메인만 (이유 문장)
    public event Action<AnubisTrialBoard> Entered;
    public event Action<AnubisTrialBoard> Exited;

    // ================= 상태 =================
    private AnubisTrialView view;
    private AnubisTrialDarkness darkness;
    private AnubisTrialHud hud;
    private AnubisGridMover mover;
    private GameObject player;

    private Cell[,] cells;
    private bool[,] dark;
    private int[,] pedestal;
    private int width, height;
    private int beamY = -1, fulcrumX = -1;
    private Vector2Int startCell;
    private readonly List<TrialObj> objs = new List<TrialObj>();
    private readonly Dictionary<Vector2Int, AnubisConfessions.Line> lines = new Dictionary<Vector2Int, AnubisConfessions.Line>();
    private readonly HashSet<int> sins = new HashSet<int>();
    private readonly List<Vector2Int> chain = new List<Vector2Int>();
    private readonly Dictionary<Vector2Int, int> chainIndex = new Dictionary<Vector2Int, int>();
    private readonly HashSet<Vector2Int> seenCheckpoints = new HashSet<Vector2Int>();
    private readonly List<Snap> history = new List<Snap>();

    private Vector2Int playerCell;
    private Vector2Int checkpoint;
    private int facingDir = 0;
    private TrialObj carried;
    private bool active;
    private bool busy;
    private bool failing;
    private bool dirty = true;
    private int builtSet = -1;
    private int mistakes;
    private int howlLeft;
    private int wrongJudges;
    // [추가] 장치
    private int[,] device;
    private readonly HashSet<int> devicesIn = new HashSet<int>();
    private readonly HashSet<int> devicesSolved = new HashSet<int>();
    private int weighLeft;
    [Header("[추가] 장치")]
    [Tooltip("토트의 저울 장치로 달아 볼 수 있는 횟수 (판에 들어올 때마다 다시 채움)")]
    [Range(1, 10)] [SerializeField] private int weighUses = 5; // 추 4개 순서를 다 알려면 비교 5번이면 충분

    private bool HasDevice(int k) => devicesIn.Contains(k);
    private bool DeviceDone(int k) => !devicesIn.Contains(k) || devicesSolved.Contains(k);
    private bool PedestalsShown => DeviceDone(DevSons);
    private bool RecordShown => DeviceDone(DevRecord);
    private bool JackalAwake => DeviceDone(DevStars);
    private string lastStepLine;

    public AnubisTrialData Data => data;
    public bool IsActive => active;

    // ================= [추가] 자칼 힌트 (H) =================
    private static readonly string[] DirWords = { "위", "오른쪽", "아래", "왼쪽" }; // Dirs 순서와 같음
    public bool HintActive => active && !failing && data != null && !IsSolved;
    public string HintKey => data != null ? data.TrialId : name;

    public string GetHint(int stage)
    {
        if (data == null) return null;
        switch (data.Kind)
        {
            case AnubisTrialKind.Canopic: return HintCanopic(stage);
            case AnubisTrialKind.Confession: return HintConfession(stage);
            case AnubisTrialKind.Balance: return HintBalance(stage);
            case AnubisTrialKind.JackalPath: return HintJackal(stage);
            case AnubisTrialKind.Judgment: return HintMainNew(stage); // [수정]
            default: return HintNew(stage); // [추가] 새 시험
        }
    }

    private const string SonsRule = "나일은 남에서 북으로 흘러. 개코원숭이는 흘러가는 쪽, 사람은 흘러오는 쪽, 자칼은 해 뜨는 쪽, 매는 해 지는 쪽을 지켜.";
    private const string SonsAnswer = "원판은 북 하피, 동 두아무테프, 남 임세티, 서 케베세누에프야.";

    private string HintCanopic(int stage)
    {
        if (stage == 0) return "케프리: 단지는 밀 수만 있고 당길 수 없어. 벽에 붙이면 다시 못 떼니까, 밀기 전에 길을 먼저 그려 보자.";
        if (!PedestalsShown) return "케프리: 받침이 잠들어 있어. 입구 옆 네 아들의 원판부터 맞추자. " + (stage == 1 ? SonsRule : SonsAnswer);
        if (stage == 1) return "케프리: 받침에 새겨진 그림과 같은 단지를 찾아. 받침에서 먼 단지부터, 다른 단지의 길을 막지 않게 밀자.";
        TrialObj stuck = FindCorneredJar();
        if (stuck != null) return "케프리: 구석에 박힌 단지가 있어. 그 단지는 이제 못 움직여. Z로 몇 걸음 되돌리자.";
        return $"케프리: 지금 제자리에 놓인 단지는 {JarsHomeCount()}개야. 받침 바로 옆 칸까지 단지를 밀고 간 다음, 받침 반대편에 서서 밀어 넣자.";
    }

    private string HintConfession(int stage)
    {
        if (stage == 0) return "케프리: 참된 고백만 밟아야 해. 기록에 있는 죄는 '했다', 없는 죄는 '하지 않았다'가 참이야. 방향키를 한 번만 누르면 앞 칸 글귀를 먼저 볼 수 있어.";
        if (!RecordShown) return "케프리: 입구 옆 기록 조각 장치에서 앞 조각과 뒤 조각을 맞춰 망자의 기록부터 완성하자.";
        if (stage == 1) return "케프리: 망자의 기록: " + AnubisConfessions.RecordText(sins);
        return "케프리: " + SafeDirections(c => c == Cell.ConfTrue, "참된 고백");
    }

    private string HintBalance(int stage)
    {
        if (stage == 0) return "케프리: 무게 x 받침점에서 떨어진 칸 수가 양쪽 같아야 수평이야. 추는 모두 올려야 하고 한 칸에 하나씩만 놓여.";
        if (stage == 1) return "케프리: 입구 옆 토트의 저울로 추 두 개씩 달아 보자. 가벼운 쪽과 무거운 쪽을 이어 가면 순서가 나와. 다는 횟수는 정해져 있어.";
        Torque(out int l, out int r);
        string side = l == r ? "지금은 양쪽이 같아. 추가 모두 올라갔다면 레버를 밀자." : (l > r ? $"왼쪽이 {l - r}만큼 무거워." : $"오른쪽이 {r - l}만큼 무거워.");
        return $"케프리: 지금 저울대는 왼쪽 {l}, 오른쪽 {r}. {side}";
    }

    private string HintJackal(int stage)
    {
        if (stage == 0) return "케프리: 자칼이 달린 발자국만 밟아야 해. 발자국은 곧 사라지니까 갈림길의 방향만 말로 외워 두자. Q로 자칼을 다시 부를 수 있어.";
        if (!JackalAwake) return stage == 1
            ? "케프리: 입구 옆 사흐의 별자리 고리부터 맞춰 자칼을 깨우자. 고리 하나를 돌리면 이어진 고리도 같이 돌아."
            : "케프리: 별자리 고리는 가장 덜 엮인 고리를 마지막에 맞추면 쉬워. 먼저 많이 엮인 고리부터 맞추자.";
        if (stage == 1) return "케프리: 확인 지점에 서면 자칼이 다음 길을 보여 줘. 놓쳤다면 Q로 다시 부르거나, R로 확인 지점에 돌아가자.";
        return "케프리: " + SafeDirections(c => c == Cell.DarkFloor || c == Cell.Check || c == Cell.Goal, "자칼이 밟은 바닥");
    }

    private string HintMain(int stage)
    {
        if (stage == 0) return "케프리: 어둠은 자칼, 고백 바닥은 기록, 심장의 저울은 토트의 저울로 풀어. 실수가 다섯 번이면 암무트가 깨어나.";
        if (devicesIn.Contains(DevStars) && !JackalAwake) return HintJackal(stage);
        if (devicesIn.Contains(DevRecord) && !RecordShown) return HintConfession(stage);
        if (IsDarkAt(playerCell)) return HintJackal(stage);
        foreach (Vector2Int d in Dirs)
        {
            Cell n = CellAt(playerCell + d);
            if (n == Cell.ConfTrue || n == Cell.ConfFalse) return HintConfession(stage);
        }
        return HintBalance(stage);
    }

    // 앞뒤좌우 중 조건에 맞는 칸의 방향
    private string SafeDirections(Func<Cell, bool> ok, string what)
    {
        var sb = new StringBuilder();
        for (int d = 0; d < 4; d++)
        {
            if (!ok(CellAt(playerCell + Dirs[d]))) continue;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(DirWords[d]);
        }
        return sb.Length > 0 ? $"바로 옆에서 {what}은 {sb} 쪽이야." : $"바로 옆에는 {what}이 없어. 확인 지점으로 돌아가 다시 보자.";
    }

    // [추가] 단지 막힘: 제 받침이 아닌 구석(위아래 하나 + 좌우 하나가 막힘)에 박힌 단지
    private TrialObj FindCorneredJar()
    {
        if (data == null || data.Kind != AnubisTrialKind.Canopic) return null;
        foreach (var o in objs)
        {
            if (o.Kind != ObjKind.Jar || o.Carried) continue;
            if (CellAt(o.Cell) == Cell.Pedestal && pedestal[o.Cell.x, o.Cell.y] == o.Index) continue;
            bool v = JarBlock(o.Cell + Dirs[0]) || JarBlock(o.Cell + Dirs[2]);
            bool h = JarBlock(o.Cell + Dirs[1]) || JarBlock(o.Cell + Dirs[3]);
            if (v && h) return o;
        }
        return null;
    }

    private bool JarBlock(Vector2Int c)
    {
        Cell t = CellAt(c);
        return t == Cell.Wall || t == Cell.Void || t == Cell.Device || t == Cell.Lever;
    }
    public bool IsBusy => busy || failing || (mover != null && mover.IsStepping);
    public int Mistakes => mistakes;
    public int MistakeLimit => data != null ? data.MaxMistakes + (AnubisSecondChance.Has(AnubisSecondChance.SobekTooth) ? 1 : 0) : 0;
    public Transform ReturnPoint => returnPoint;

    public bool IsSolved
    {
        get
        {
            if (data == null) return false;
            if (data.IsMain) return GameManager.Instance != null && GameManager.Instance.HasFlag(AnubisObjectiveGuide.FlagMainDone);
            return !string.IsNullOrEmpty(data.RewardItemId) && ItemInventory.Instance != null && ItemInventory.Instance.Has(data.RewardItemId);
        }
    }

    // ================= 초기화 =================
    private void Awake()
    {
        view = GetComponent<AnubisTrialView>();
        if (data == null)
        {
            Debug.LogError($"[AnubisTrialBoard] {name}: Trial Data가 비어 있음", this);
            enabled = false;
            return;
        }
        var dgo = new GameObject("Darkness");
        dgo.transform.SetParent(transform, false);
        darkness = dgo.AddComponent<AnubisTrialDarkness>();
        darkness.Build(art != null ? art.unlitMaterial : null, "UI", 0);
        AnubisTrialState.Changed += HandleSetChanged;
    }

    private void Start()
    {
        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow2D>();
        if (dirty) Rebuild();
    }

    private void OnDestroy()
    {
        AnubisTrialState.Changed -= HandleSetChanged;
    }

    private void HandleSetChanged()
    {
        dirty = true;
        if (!active) Rebuild();
    }

    // ================= 지도 읽기 / 그리기 =================
    public void Rebuild()
    {
        if (data == null) return;
        AnubisTrialVariant v = data.GetVariant(AnubisTrialState.SetIndex);
        if (v == null) { Debug.LogError($"[AnubisTrialBoard] {data.TrialId}: 문제 세트가 없음", this); return; }
        Parse(v);
        devicesSolved.Clear(); // [추가] 세트가 바뀌면 장치도 처음부터
        view.Build(art, cells, dark, pedestal, width, height, objs, beamY, fulcrumX, chain, device);
        view.SetPedestalHints(PedestalsShown);
        view.BuildNew(cells, symbol, statueIndex); // [추가] 의식/상형문자 바닥, 석상 등
        builtSet = AnubisTrialState.SetIndex;
        dirty = false;
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 세트 {AnubisTrialState.SetLabel} 그림 ({width}x{height}, 물건 {objs.Count}, 자칼 길 {chain.Count}칸)", this);
    }

    private void Parse(AnubisTrialVariant v)
    {
        string[] rows = v.Rows();
        height = rows.Length;
        width = 0;
        foreach (string r in rows) width = Mathf.Max(width, r.Length);
        cells = new Cell[width, height];
        dark = new bool[width, height];
        BeginParseNew(); // [추가]
        pedestal = new int[width, height];
        device = new int[width, height];
        devicesIn.Clear();
        objs.Clear();
        lines.Clear();
        sins.Clear();
        if (v.sins != null) foreach (int s in v.sins) sins.Add(s);
        beamY = -1;
        fulcrumX = -1;
        startCell = Vector2Int.zero;
        int tablet = 0, load = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                char ch = x < rows[y].Length ? rows[y][x] : '#';
                Cell c = Cell.Floor;
                pedestal[x, y] = -1;
                var at = new Vector2Int(x, y);
                switch (ch)
                {
                    case '#': c = Cell.Wall; break;
                    case ' ': c = Cell.Void; break;
                    case 'P': case 'p': c = Cell.Start; startCell = at; break;
                    case 'G': c = Cell.Goal; break;
                    case 'k': case ';': c = Cell.Check; break; // ; = 어둠 속 확인 지점 (c는 단지)
                    case ',': c = Cell.DarkFloor; break;
                    case 'x': c = Cell.Fake; break;
                    case 't': c = Cell.ConfTrue; break;
                    case 'f': c = Cell.ConfFalse; break;
                    case '=': c = Cell.Beam; break;
                    case 'F': c = Cell.Fulcrum; fulcrumX = x; beamY = y; break;
                    case 'K': c = Cell.Lever; break;
                    case '1': case '2': case '3': case '4': case '5': case '6': case '7':
                        c = Cell.Device; device[x, y] = ch - '0'; devicesIn.Add(ch - '0'); break; // [추가] 장치 (5~7 새 시험)
                    case 'H': c = Cell.Beam; AddObj(ObjKind.Heart, 0, v.heartWeight, at); break;
                    case 'M': c = Cell.Beam; AddObj(ObjKind.Feather, 0, v.featherWeight, at); break;
                    case 'o': c = Cell.Beam; AddObj(ObjKind.Load, load, Weight(v.loadWeights, load, 5), at); load++; break;
                    case 'w': c = Cell.Floor; AddObj(ObjKind.Tablet, tablet, Weight(v.tabletWeights, tablet, 1), at); tablet++; break;
                    default:
                        if (ParseNewCell(ch, at, ref c)) break; // [추가] 새 시험 칸 (L W Y O + 8 9 Q~V g~m)
                        if (ch >= 'A' && ch <= 'D') { c = Cell.Pedestal; pedestal[x, y] = ch - 'A'; }
                        else if (ch >= 'a' && ch <= 'd') { c = Cell.Floor; int j = ch - 'a'; AddObj(ObjKind.Jar, j, Weight(v.jarWeights, j, 1), at); }
                        break;
                }
                cells[x, y] = c;
                dark[x, y] = data.DarkAll || ch == ',' || ch == 'x' || ch == ';' || ch == 'p';
            }
        }

        // 고백 칸 글귀 (참 칸 = 참인 글귀, 거짓 칸 = 거짓 글귀). 도전 차수마다 배치가 섞임
        var rnd = new System.Random(AnubisTrialState.Seed + data.TrialId.GetHashCode());
        bool mixed = data.MixedLines;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (cells[x, y] == Cell.ConfTrue || cells[x, y] == Cell.ConfFalse)
                    lines[new Vector2Int(x, y)] = AnubisConfessions.Pick(cells[x, y] == Cell.ConfTrue, sins, mixed, rnd);

        // [추가] 토트의 저울 장치가 있으면 추의 무게를 숨기고, 어느 추가 몇 kg인지 섞음 (도전마다 다름)
        if (devicesIn.Contains(DevWeigh))
        {
            var tabs = new List<TrialObj>();
            foreach (var o in objs) if (o.Kind == ObjKind.Tablet) tabs.Add(o);
            var w = new List<int>();
            foreach (var o in tabs) w.Add(o.Weight);
            var wr = new System.Random(AnubisTrialState.Seed * 31 + data.TrialId.GetHashCode());
            for (int i = w.Count - 1; i > 0; i--) { int j = wr.Next(i + 1); (w[i], w[j]) = (w[j], w[i]); }
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].Weight = w[i];
                tabs[i].Hidden = true;
                tabs[i].Name = TabletNames[i % TabletNames.Length];
            }
        }

        BuildChain();
        EndParseNew(v); // [추가]
    }

    private static int Weight(int[] list, int i, int fallback)
    {
        if (list == null || i < 0 || i >= list.Length) return fallback;
        return list[i];
    }

    private void AddObj(ObjKind k, int index, int weight, Vector2Int at)
    {
        objs.Add(new TrialObj { Kind = k, Index = index, Weight = weight, Cell = at, StartCell = at });
    }

    // 자칼 길: 시작 칸에서 어둠 속 진짜 바닥만 따라 첫 출구(G 또는 밝은 확인 지점)까지
    private void BuildChain()
    {
        chain.Clear();
        chainIndex.Clear();
        if (!dark[startCell.x, startCell.y]) return;

        var prev = new Dictionary<Vector2Int, Vector2Int>();
        var q = new Queue<Vector2Int>();
        q.Enqueue(startCell);
        prev[startCell] = startCell;
        Vector2Int end = startCell;
        bool found = false;
        while (q.Count > 0 && !found)
        {
            Vector2Int c = q.Dequeue();
            foreach (Vector2Int d in Dirs)
            {
                Vector2Int n = c + d;
                if (!InBounds(n) || prev.ContainsKey(n)) continue;
                Cell t = cells[n.x, n.y];
                bool isEnd = t == Cell.Goal || (t == Cell.Check && !dark[n.x, n.y]);
                bool safe = t == Cell.DarkFloor || (t == Cell.Check && dark[n.x, n.y]) || t == Cell.Start;
                if (!isEnd && !safe) continue;
                prev[n] = c;
                if (isEnd) { end = n; found = true; break; }
                q.Enqueue(n);
            }
        }
        if (!found) { Debug.LogWarning($"[AnubisTrialBoard] {data.TrialId}: 자칼 길의 끝을 못 찾음 (지도 확인)", this); return; }
        var back = new List<Vector2Int>();
        for (Vector2Int c = end; ; c = prev[c])
        {
            back.Add(c);
            if (c == startCell) break;
        }
        back.Reverse();
        chain.AddRange(back);
        for (int i = 0; i < chain.Count; i++) chainIndex[chain[i]] = i;
    }

    private bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;
    private Cell CellAt(Vector2Int c) => InBounds(c) ? cells[c.x, c.y] : Cell.Wall;
    private bool IsDarkAt(Vector2Int c) => InBounds(c) && (dark[c.x, c.y] || NightNow); // [수정] A2 밤에는 어디든 어두움

    private TrialObj ObjAt(Vector2Int c)
    {
        foreach (var o in objs) if (!o.Carried && o.Cell == c) return o;
        return null;
    }

    private Vector2 CellToWorld(Vector2Int c) => (Vector2)view.CellWorld(c) + playerOffset;

    // ================= 들어가기 / 나가기 =================
    public bool Enter(GameObject who)
    {
        if (data == null || who == null || busy || active) return false;
        if (IsSolved && !data.IsMain)
        {
            AnubisToast.Show($"{data.DisplayName}: 이미 통과한 시험이다.", 2f);
            return false;
        }
        player = who;
        StartCoroutine(EnterRoutine());
        return true;
    }

    private IEnumerator EnterRoutine()
    {
        busy = true;
        PlayerLock.Lock(this);
        hud = AnubisTrialHud.Get(art != null ? art.font : null);
        yield return hud.FadeCover(Color.black, fadeTime);

        if (dirty || builtSet != AnubisTrialState.SetIndex) Rebuild();
        ResetObjects();
        mover = player.GetComponent<AnubisGridMover>();
        if (mover == null) mover = player.AddComponent<AnubisGridMover>();
        playerCell = startCell;
        checkpoint = startCell;
        facingDir = 0;
        seenCheckpoints.Clear();
        weighLeft = weighUses; // [추가]
        EnterNew(); // [추가] 새 시험 진행 상태
        if (!data.IsMain || (howlLeft <= 0 && mistakes == 0)) howlLeft = data.HowlUses; // 서브는 들어올 때마다 다시 채움
        mover.Attach(this, CellToWorld(playerCell));
        active = true;

        if (cameraFollow != null)
        {
            Vector3 c = transform.TransformPoint(new Vector3(width * 0.5f, height * 0.5f, 0f));
            cameraFollow.SetRoomBounds(new Bounds(c, new Vector3(width + 2f, height + 2f, 1f)));
            cameraFollow.SnapToTarget();
        }
        darkness.SetFollow(player.transform);
        darkness.SetRadius(TorchRadius);
        darkness.SetDark(IsDarkAt(playerCell), true);
        UpdateHud();
        UpdateFacing();

        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), fadeTime);
        PlayerLock.Unlock(this);
        busy = false;

        if (!string.IsNullOrEmpty(data.Intro)) AnubisToast.Show(data.Intro, 6f);
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 들어감 (세트 {AnubisTrialState.SetLabel})", this);
        Entered?.Invoke(this);
        ArriveCheckpoint(playerCell, true);
    }

    public void LeaveByPlayer()
    {
        if (!active || IsBusy) return;
        StartCoroutine(ExitRoutine(true));
    }

    // 판에서 나가 제단 앞으로 (toReturn = false면 위치는 그대로 두고 판만 끔: 감독이 옮김)
    public IEnumerator ExitRoutine(bool toReturn)
    {
        if (!active) yield break;
        busy = true;
        PlayerLock.Lock(this);
        if (hud == null) hud = AnubisTrialHud.Get(art != null ? art.font : null);
        yield return hud.FadeCover(Color.black, fadeTime);
        DetachNow(toReturn, false);
        PlayerLock.Lock(this); // 화면이 밝아지는 동안은 계속 잠금
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), fadeTime);
        PlayerLock.Unlock(this);
    }

    // 화면 효과 없이 바로 판에서 빠짐 (감독 연출용)
    public void DetachNow(bool toReturn, bool clearCover = true)
    {
        if (!active) return;
        active = false;
        busy = false;
        failing = false;
        DropCarriedBack();
        Vector2 back = returnPoint != null ? (Vector2)returnPoint.position : (Vector2)(player != null ? player.transform.position : transform.position);
        if (mover != null)
        {
            if (toReturn) mover.Detach(back);
            else mover.Detach(player != null ? (Vector2)player.transform.position : back);
        }
        if (cameraFollow != null)
        {
            cameraFollow.ClearRoomBounds();
            cameraFollow.SnapToTarget();
        }
        darkness.SetDark(false, true);
        view.ShowFacing(null);
        if (hud != null)
        {
            hud.Hide();
            if (clearCover) hud.SetCover(new Color(0f, 0f, 0f, 0f));
        }
        PlayerLock.Unlock(this);
        history.Clear();
        if (dirty) Rebuild();
        else ResetObjects();
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 나옴", this);
        Exited?.Invoke(this);
    }

    // ================= 걷기 =================
    // [수정] fresh = 이번 프레임에 새로 누름 / false = 누르고 있는 중
    // 다른 방향을 새로 누르면 바라보기만 함 -> 앞 칸 글귀, 물건, 장치를 확인한 뒤 같은 방향을 한 번 더 눌러야 움직임
    private bool holdWalk;

    public void StopHoldWalk() => holdWalk = false;

    public void RequestStep(int dir, bool fresh = true)
    {
        if (!active || IsBusy) return;
        if (dir != facingDir)
        {
            if (!fresh) return;
            facingDir = dir;
            holdWalk = false;
            UpdateFacing();
            GameAudio.PlayThrottled("sfx_step_stone_1", 0.1f, 0.15f);
            return;
        }
        if (!fresh && !holdWalk) return; // 돌아본 뒤 손을 떼지 않고 누르고만 있으면 움직이지 않음
        holdWalk = true;
        Vector2Int next = playerCell + Dirs[dir];
        Cell t = CellAt(next);

        if (t == Cell.Lever) { UpdateFacing(); Judge(); return; }
        if (t == Cell.Device) { UpdateFacing(); OpenDevice(next); return; } // [추가]
        if (t == Cell.Stele || t == Cell.Statue || t == Cell.Bell) { UpdateFacing(); UseNew(next); return; } // [추가] 부딪히면 살피기

        TrialObj o = ObjAt(next);
        if (o != null)
        {
            UpdateFacing();
            if (o.Kind == ObjKind.Jar && !PedestalsShown)
            {
                // [추가] 네 아들의 원판을 풀기 전에는 단지가 바닥에 붙어 있음
                AnubisToast.Show("단지가 바닥에 붙은 듯 꿈쩍하지 않는다. 먼저 네 아들의 원판을 풀자.", 2f);
                return;
            }
            if (o.Kind == ObjKind.Jar && CellAt(o.Cell) != Cell.Beam)
            {
                Vector2Int beyond = next + Dirs[dir];
                if (JarCanEnter(beyond, dir) && ObjAt(beyond) == null)
                {
                    PushHistory();
                    StartCoroutine(StepRoutine(next, o, beyond));
                }
                else GameAudio.PlayThrottled("sfx_th_stone", 0.4f, 0.25f);
            }
            return;
        }

        if (!Walkable(t)) { UpdateFacing(); return; }
        PushHistory();
        StartCoroutine(StepRoutine(next, null, Vector2Int.zero));
    }

    private static bool Walkable(Cell t)
    {
        switch (t)
        {
            case Cell.Floor: case Cell.Start: case Cell.Goal: case Cell.Check: case Cell.DarkFloor:
            case Cell.Fake: case Cell.ConfTrue: case Cell.ConfFalse: case Cell.Pedestal:
            case Cell.RitePlate: case Cell.GlyphPlate: case Cell.Rotator: case Cell.Marker: // [추가]
                return true;
            default: return false;
        }
    }

    // 단지는 바닥, 받침, 밝은 시작/확인 칸, 그리고 저울대(위아래로 밀 때만)에 들어갈 수 있음
    private bool JarCanEnter(Vector2Int c, int dir)
    {
        Cell t = CellAt(c);
        if (t == Cell.Floor || t == Cell.Pedestal) return true;
        if ((t == Cell.Start || t == Cell.Check) && !IsDarkAt(c)) return true; // 밝은 시작, 확인 칸 (정답 확인 때와 같은 규칙)
        if (t == Cell.Beam) return dir == 0 || dir == 2;
        return false;
    }

    private IEnumerator StepRoutine(Vector2Int to, TrialObj pushed, Vector2Int pushTo)
    {
        busy = true;
        float stepTime = mover != null ? mover.StepTime : 0.15f;
        playerCell = to;
        if (mover != null) mover.StepTo(CellToWorld(to));
        if (pushed != null)
        {
            pushed.Cell = pushTo;
            GameAudio.Play("sfx_th_stone", 0.35f, 0.9f + 0.05f * pushed.Index);
            StartCoroutine(view.MoveObj(pushed, pushTo, stepTime));
        }
        yield return new WaitForSeconds(stepTime);
        while (mover != null && mover.IsStepping) yield return null;
        busy = false;
        UpdateFacing();
        yield return Arrive(to, pushed);
    }

    private IEnumerator Arrive(Vector2Int at, TrialObj pushed)
    {
        Cell t = CellAt(at);
        darkness.SetDark(IsDarkAt(at));

        if (t == Cell.ConfTrue && lines.TryGetValue(at, out AnubisConfessions.Line ok)) lastStepLine = ok.Text;

        // [추가] 새 시험 칸 (의식/상형문자 바닥, 회전 발판, 구간 끝)
        bool handled = false;
        yield return ArriveNew(at, t, r => handled = r);
        if (handled) yield break;

        if (t == Cell.Fake)
        {
            yield return Fall("발밑의 바닥이 무너졌다. 자칼이 밟지 않은 길이었다.");
            yield break;
        }
        if (t == Cell.ConfFalse)
        {
            string said = lines.TryGetValue(at, out AnubisConfessions.Line bad) ? bad.Text : "";
            yield return Fall($"거짓 고백이었다: \"{said}\"\n바닥이 꺼진다.");
            yield break;
        }
        if (t == Cell.Start || t == Cell.Check) ArriveCheckpoint(at, false);
        if (t == Cell.Goal) { yield return ClearRoutine(); yield break; }

        if (pushed != null && pushed.Kind == ObjKind.Jar)
        {
            if (CellAt(pushed.Cell) == Cell.Beam) AnubisToast.Show($"{JarNames[Mathf.Clamp(pushed.Index, 0, 3)]}({pushed.Weight}kg)이 저울대 {Mathf.Abs(pushed.Cell.x - fulcrumX)}칸에 놓였다.", 2.5f);
            if (data.Kind == AnubisTrialKind.Canopic && AllJarsHome()) { yield return ClearRoutine(); yield break; }
            // [추가] 단지가 구석에 박히면 바로 알려 줌 (소코반 막힘)
            if (FindCorneredJar() == pushed)
            {
                AnubisToast.Show("단지가 구석에 박혔다. 이제 움직이지 않는다. Z로 되돌리거나 R로 처음부터.", 3f);
                AnimalHint.ReportFail(HintKey);
                Debug.Log($"[AnubisTrialBoard] {data.TrialId} 단지 막힘 {pushed.Cell}", this);
            }
        }
        UpdateHud();
    }

    private void ArriveCheckpoint(Vector2Int at, bool entering)
    {
        if (CellAt(at) != Cell.Start && CellAt(at) != Cell.Check) return;
        bool first = seenCheckpoints.Add(at);
        if (first || at != checkpoint) history.Clear(); // 확인 지점을 넘으면 되돌리기 기록을 새로
        checkpoint = at;

        if (!chainIndex.ContainsKey(at)) return;
        // 서브: 확인 지점에 설 때마다 / 메인: 처음 설 때만 (다시 보려면 Q = 우아스 지팡이)
        if (first || data.HowlUses == 0) ShowSegmentFrom(at);
        if (entering && data.DarkAll && JackalAwake) AnubisToast.Show("자칼이 어둠 속으로 달려간다. 발자국을 기억하라.", 3f);
    }

    private void ShowSegmentFrom(Vector2Int at)
    {
        if (!chainIndex.TryGetValue(at, out int i)) return;
        if (!JackalAwake)
        {
            // [추가] 별자리 고리를 풀기 전에는 자칼이 잠들어 있음
            AnubisToast.Show("자칼이 잠들어 있다. 옆 벽의 별자리 고리를 맞춰 깨우자.", 2.5f);
            return;
        }
        if (i >= chain.Count - 1) return; // 자칼 길의 끝 (밝은 곳)
        var seg = new List<Vector2Int> { chain[i] };
        for (int k = i + 1; k < chain.Count; k++)
        {
            seg.Add(chain[k]);
            Cell t = CellAt(chain[k]);
            if (t == Cell.Check || t == Cell.Goal) break;
        }
        view.PlayFootprints(seg, data.FootprintSeconds, jackalSpeed);
    }

    // ================= 실수 / 빠지기 =================
    private IEnumerator Fall(string message)
    {
        busy = true;
        holdWalk = false; // [추가] 떨어진 뒤에는 다시 눌러야 걸음
        history.Clear();
        GameAudio.Play("sfx_sand_collapse", 0.7f);
        Shake(0.35f, 0.12f);
        if (data.IsMain) mistakes++;
        AnimalHint.ReportFail(HintKey); // [추가] 실패가 쌓이면 자칼 힌트 자동
        AnubisToast.Show(data.IsMain ? message + "\n" + GaugeLine() : message, 3f);
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 실수 -> 확인 지점으로 ({mistakes}/{MistakeLimit})", this);

        yield return hud.FadeCover(Color.black, 0.25f);
        DropCarriedBack();
        playerCell = checkpoint;
        if (mover != null) mover.Teleport(CellToWorld(playerCell));
        if (cameraFollow != null) cameraFollow.SnapToTarget();
        darkness.SetDark(IsDarkAt(playerCell), true);
        UpdateFacing();
        UpdateHud();
        yield return new WaitForSeconds(0.15f);
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), 0.3f);
        busy = false;

        if (data.IsMain && MistakeLimit > 0 && mistakes >= MistakeLimit)
        {
            BeginFail("암무트가 완전히 깨어났다.");
            yield break;
        }
        // 서브 어둠: 다시 서면 자칼이 다시 보여 줌
        if (data.HowlUses == 0 && chainIndex.ContainsKey(playerCell)) ShowSegmentFrom(playerCell);
    }

    private string GaugeLine()
    {
        int max = Mathf.Max(1, MistakeLimit);
        var sb = new StringBuilder("암무트 각성 [");
        for (int i = 0; i < max; i++) sb.Append(i < mistakes ? '#' : '-');
        sb.Append("] ").Append(mistakes).Append('/').Append(max);
        return sb.ToString();
    }

    private void BeginFail(string reason)
    {
        if (failing) return;
        failing = true;
        busy = true;
        darkness.SetDark(false);
        Debug.Log($"[AnubisTrialBoard] 심판 실패: {reason}", this);
        if (Failed != null) Failed.Invoke(this, reason);
        else
        {
            // 감독이 없으면 그냥 처음으로
            AnubisToast.Show(reason + " (AnubisTrialDirector 없음 -> 처음으로)", 3f);
            failing = false;
            busy = false;
            ResetAttempt();
            ResetByPlayerForce();
        }
    }

    // ================= 판결 (레버) =================
    private void Judge()
    {
        if (data.Kind == AnubisTrialKind.Judgment) { JudgeHeart(); return; } // [수정] 메인: 다섯 구간을 통과했는지
        if (data.Kind != AnubisTrialKind.Balance && data.Kind != AnubisTrialKind.Judgment)
        {
            AnubisToast.Show("레버가 움직이지 않는다.", 1.5f);
            return;
        }
        int jarsOff = 0, tabletsOff = 0;
        foreach (var o in objs)
        {
            bool onBeam = !o.Carried && CellAt(o.Cell) == Cell.Beam;
            if (o.Kind == ObjKind.Jar && !onBeam) jarsOff++;
            if (o.Kind == ObjKind.Tablet && !onBeam) tabletsOff++;
        }
        if (jarsOff > 0 || tabletsOff > 0)
        {
            var sb = new StringBuilder("아직 저울에 올리지 않은 것이 있다.");
            if (jarsOff > 0) sb.Append($" 단지 {jarsOff}개");
            if (tabletsOff > 0) sb.Append($" 토트의 추 {tabletsOff}개");
            AnubisToast.Show(sb.ToString(), 2.5f);
            return;
        }

        Torque(out int left, out int right);
        Debug.Log($"[AnubisTrialBoard] 판결: 왼쪽 {left} / 오른쪽 {right}", this);
        GameAudio.Play("sfx_th_stone", 0.6f, 0.7f);
        if (left == right)
        {
            StartCoroutine(ClearRoutine());
            return;
        }
        Shake(0.4f, 0.1f);
        if (data.IsMain)
        {
            BeginFail(left > right ? "저울이 심장 쪽으로 기울었다. 심장이 깃털보다 무겁다." : "저울이 깃털 쪽으로 기울었다. 마아트의 균형이 깨졌다.");
            return;
        }
        // 서브: 어느 쪽이 무거운지 알려 주지 않고 추를 처음 자리로 (직접 계산해야 풀림)
        GameAudio.Play("sfx_th_wrong", 0.6f);
        wrongJudges++;
        AnubisToast.Show("저울이 기울었다. 토트의 추가 모두 처음 자리로 굴러간다.", 3f);
        AnimalHint.ReportFail(HintKey); // [추가]
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 판결 틀림 {wrongJudges}번 (왼쪽 {left} / 오른쪽 {right})", this);
        ResetObjects();
        history.Clear();
        UpdateHud();
    }

    // 오른쪽 + / 왼쪽 - (무게 x 받침점에서 칸 수)
    private void Torque(out int left, out int right)
    {
        left = 0;
        right = 0;
        if (fulcrumX < 0) return;
        foreach (var o in objs)
        {
            if (o.Carried || CellAt(o.Cell) != Cell.Beam) continue;
            int d = o.Cell.x - fulcrumX;
            if (d < 0) left += o.Weight * -d;
            else right += o.Weight * d;
        }
    }

    private bool AllJarsHome()
    {
        if (!PedestalsShown) return false;
        bool any = false;
        foreach (var o in objs)
        {
            if (o.Kind != ObjKind.Jar) continue;
            any = true;
            if (CellAt(o.Cell) != Cell.Pedestal || pedestal[o.Cell.x, o.Cell.y] != o.Index) return false;
        }
        return any;
    }

    // ================= E: 들기 / 놓기 =================
    public void UseByPlayer()
    {
        if (!active || IsBusy) return;
        Vector2Int f = playerCell + Dirs[facingDir];
        Cell t = CellAt(f);

        if (carried != null)
        {
            bool can = (t == Cell.Floor || t == Cell.Beam || t == Cell.Pedestal) && ObjAt(f) == null;
            if (!can) { AnubisToast.Show("여기에는 놓을 수 없다.", 1.2f); return; }
            PushHistory();
            carried.Carried = false;
            carried.Cell = f;
            view.PlaceObj(carried);
            GameAudio.Play("sfx_th_stone", 0.45f, 1.1f);
            if (t == Cell.Beam) AnubisToast.Show($"{ObjName(carried)}를 저울대 {Mathf.Abs(f.x - fulcrumX)}칸에 놓았다.", 2f);
            carried = null;
            UpdateHud();
            return;
        }

        if (t == Cell.Lever) { Judge(); return; }
        if (t == Cell.Device) { OpenDevice(f); return; } // [추가]
        if (t == Cell.Stele || t == Cell.Statue || t == Cell.Bell) { UseNew(f); return; } // [추가]
        TrialObj o = ObjAt(f);
        if (o == null) return;
        if (o.Kind == ObjKind.Tablet)
        {
            PushHistory();
            carried = o;
            o.Carried = true;
            view.Carry(o, player.transform);
            GameAudio.Play("sfx_th_stone", 0.4f, 1.3f);
            UpdateHud();
            return;
        }
        AnubisToast.Show($"{ObjName(o)}: {o.Weight}kg" + (o.Kind == ObjKind.Jar ? " (밀어서 옮김)" : " (움직일 수 없음)"), 2f);
    }

    private static string ObjName(TrialObj o)
    {
        switch (o.Kind)
        {
            case ObjKind.Jar: return JarNames[Mathf.Clamp(o.Index, 0, 3)];
            case ObjKind.Tablet: return o.Hidden ? $"토트의 추 '{o.Name}'" : "토트의 추";
            case ObjKind.Heart: return "망자의 심장";
            case ObjKind.Feather: return "마아트의 깃털";
            default: return "망자의 짐";
        }
    }

    private void DropCarriedBack()
    {
        if (carried == null) return;
        carried.Carried = false;
        carried.Cell = carried.StartCell;
        if (ObjAt(carried.StartCell) != null && ObjAt(carried.StartCell) != carried)
        {
            // 원래 자리가 막혔으면 빈 바닥 아무 데나 (드문 경우)
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (cells[x, y] == Cell.Floor && ObjAt(c) == null && c != playerCell) { carried.Cell = c; y = height; break; }
                }
        }
        view.PlaceObj(carried);
        carried = null;
    }

    // ================= Z 되돌리기 / R 처음으로 / Q 자칼 =================
    private void PushHistory()
    {
        var s = new Snap { Player = playerCell, Facing = facingDir, Cells = new Vector2Int[objs.Count], Carried = -1 };
        for (int i = 0; i < objs.Count; i++)
        {
            s.Cells[i] = objs[i].Cell;
            if (objs[i] == carried) s.Carried = i;
        }
        history.Add(s);
        if (history.Count > 400) history.RemoveAt(0);
    }

    public void UndoByPlayer()
    {
        if (!active || IsBusy) return;
        if (data.IsNewStyle) { AnubisToast.Show("이 시험은 되돌릴 수 없다. R로 처음부터 다시 하자.", 1.6f); return; } // [추가]
        if (history.Count == 0) { AnubisToast.Show("더 되돌릴 수 없다.", 1f); return; }
        Snap s = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        if (carried != null) { carried.Carried = false; carried = null; }
        for (int i = 0; i < objs.Count; i++)
        {
            objs[i].Cell = s.Cells[i];
            objs[i].Carried = false;
            view.PlaceObj(objs[i]);
        }
        if (s.Carried >= 0)
        {
            carried = objs[s.Carried];
            carried.Carried = true;
            view.Carry(carried, player.transform);
        }
        playerCell = s.Player;
        facingDir = s.Facing;
        if (mover != null) mover.Teleport(CellToWorld(playerCell));
        darkness.SetDark(IsDarkAt(playerCell), true);
        UpdateFacing();
        UpdateHud();
    }

    public void ResetByPlayer()
    {
        if (!active || IsBusy) return;
        AnubisToast.Show("물건을 처음 자리로 돌리고 확인 지점으로 돌아간다.", 1.6f);
        ResetByPlayerForce();
    }

    private void ResetByPlayerForce()
    {
        ResetNewProgress(false); // [추가]
        ResetObjects();
        history.Clear();
        playerCell = checkpoint;
        if (mover != null) mover.Teleport(CellToWorld(playerCell));
        if (cameraFollow != null) cameraFollow.SnapToTarget();
        darkness.SetDark(IsDarkAt(playerCell), true);
        UpdateFacing();
        UpdateHud();
    }

    private void ResetObjects()
    {
        carried = null;
        foreach (var o in objs)
        {
            o.Carried = false;
            o.Cell = o.StartCell;
            view.PlaceObj(o);
        }
    }

    public void HowlByPlayer()
    {
        if (!active || IsBusy) return;
        if (chain.Count == 0) return;
        if (!chainIndex.ContainsKey(checkpoint)) { AnubisToast.Show("이곳에서는 자칼을 부를 수 없다.", 1.5f); return; }
        if (!JackalAwake) { AnubisToast.Show("자칼이 잠들어 있다. 별자리 고리를 먼저 맞추자.", 2f); return; } // [추가]
        if (data.HowlUses > 0)
        {
            if (howlLeft <= 0) { AnubisToast.Show(data.IsMain ? "우아스 지팡이의 힘이 다했다." : "자칼이 더는 대답하지 않는다. (다시 들어오면 3번)", 1.8f); return; }
            howlLeft--;
            AnubisToast.Show(data.IsMain ? $"우아스 지팡이를 들자 자칼이 다시 길을 보여 준다. (남은 횟수 {howlLeft})" : $"자칼을 불렀다. (남은 횟수 {howlLeft})", 2.5f);
        }
        ShowSegmentFrom(checkpoint);
        UpdateHud();
    }

    // ================= 통과 =================
    private IEnumerator ClearRoutine()
    {
        busy = true;
        Shake(0.4f, 0.08f);
        RoomSolveFx.Play(0f); // [수정] 종소리 + 금빛 번쩍 (흔들림은 위에서)
        view.SetLeverGlow(0.8f);
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 통과 (세트 {AnubisTrialState.SetLabel})", this);

        if (data.IsMain)
        {
            Cleared?.Invoke(this); // 감독이 이어서 (형판, 이야기, 나가기)
            yield break;
        }

        AnubisToast.Show($"{data.DisplayName}을(를) 통과했다!", 2.5f);
        yield return new WaitForSeconds(0.6f);
        if (!string.IsNullOrEmpty(data.RewardItemId) && ItemInventory.Instance != null && !ItemInventory.Instance.Has(data.RewardItemId))
        {
            bool closed = false;
            ItemPopup.Grant(data.RewardItemId, () => closed = true);
            float guard = 0f;
            while (!closed && guard < 60f) { guard += Time.unscaledDeltaTime; yield return null; }
        }
        Cleared?.Invoke(this);
        busy = false;
        view.SetLeverGlow(0.25f);
        yield return ExitRoutine(true);
    }

    // ================= [추가] 장치 (마우스 퍼즐) =================
    private static string WeightText(TrialObj o) => o.Hidden ? "(무게 모름)" : o.Weight + "kg";

    private string TabletWeightSet()
    {
        var w = new List<int>();
        foreach (var o in objs) if (o.Kind == ObjKind.Tablet) w.Add(o.Weight);
        w.Sort();
        return string.Join(", ", w) + "kg";
    }

    private void OpenDevice(Vector2Int at)
    {
        if (!active || IsBusy || AnubisTrialDevicePanel.IsOpen) return;
        int kind = device[at.x, at.y];
        var panel = AnubisTrialDevicePanel.Get(art != null ? art.font : null);
        int seed = AnubisTrialState.Seed + kind * 977 + data.TrialId.GetHashCode();
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 장치 열기: {DeviceNames[kind]}", this);
        Action closed = () => { UpdateHud(); };
        switch (kind)
        {
            case DevSons:
                if (devicesSolved.Contains(kind)) { AnubisToast.Show("원판은 이미 풀렸다. 받침의 그림을 보고 단지를 밀자.", 2f); return; }
                panel.OpenSons(seed, () => SolveDevice(kind, at), closed);
                break;
            case DevRecord:
                if (devicesSolved.Contains(kind)) { AnubisToast.Show("기록은 이미 맞춰졌다: " + AnubisConfessions.RecordText(sins), 3f); return; }
                var list = new List<int>(sins);
                panel.OpenRecord(list.ToArray(), seed, null, () => SolveDevice(kind, at), closed);
                break;
            case DevWeigh:
            {
                var tabs = new List<TrialObj>();
                foreach (var o in objs) if (o.Kind == ObjKind.Tablet) tabs.Add(o);
                var names = new string[tabs.Count];
                var weights = new int[tabs.Count];
                for (int i = 0; i < tabs.Count; i++) { names[i] = tabs[i].Name; weights[i] = tabs[i].Weight; }
                panel.OpenWeigh(names, weights, () => weighLeft, () => weighLeft--, closed);
                break;
            }
            case DevStars:
                if (devicesSolved.Contains(kind)) { AnubisToast.Show("별자리는 이미 맞춰졌다. 자칼이 깨어 있다.", 2f); return; }
                panel.OpenStars(seed, () => SolveDevice(kind, at), closed);
                break;
            default:
                OpenNewDevice(kind, at, panel, closed); // [추가] 5 시간 / 6 별 / 7 카르투시
                break;
        }
    }

    private void SolveDevice(int kind, Vector2Int at)
    {
        devicesSolved.Add(kind);
        view.SetDeviceLit(at, true);
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 장치 풀림: {DeviceNames[kind]}", this);
        if (kind == DevSons) view.SetPedestalHints(true);
        if (kind == DevStars && chainIndex.ContainsKey(checkpoint)) StartCoroutine(WakeJackal());
        SolvedNewDevice(kind); // [추가]
        UpdateHud();
    }

    private IEnumerator WakeJackal()
    {
        while (AnubisTrialDevicePanel.IsOpen) yield return null; // 창이 닫힌 뒤 달려 나감
        ShowSegmentFrom(checkpoint);
    }

    // ================= 감독(부활)용 =================
    public void ResetAttempt()
    {
        ResetNewProgress(true); // [추가]
        mistakes = 0;
        howlLeft = data != null ? data.HowlUses : 0;
        failing = false;
    }

    // 부활 후: 판에 그대로 남아 처음 칸부터 (토트의 석판 -> 서브 유지)
    public void RestartInPlace()
    {
        if (!active) return;
        DropCarriedBack();
        if (dirty || builtSet != AnubisTrialState.SetIndex) Rebuild();
        ResetObjects();
        history.Clear();
        seenCheckpoints.Clear();
        playerCell = startCell;
        checkpoint = startCell;
        facingDir = 0;
        busy = false;
        failing = false;
        if (mover != null) mover.Attach(this, CellToWorld(playerCell));
        if (cameraFollow != null) cameraFollow.SnapToTarget();
        darkness.SetRadius(TorchRadius);
        darkness.SetDark(IsDarkAt(playerCell), true);
        UpdateFacing();
        UpdateHud();
        ArriveCheckpoint(playerCell, true);
    }

    public void SetPlayerVisible(bool on)
    {
        if (player == null) return;
        foreach (var sr in player.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (carried != null && sr == carried.Sr) continue;
            sr.enabled = on;
        }
    }

    public Vector3 PlayerWorld => player != null ? player.transform.position : transform.position;
    public Vector3 BoardCenter => transform.TransformPoint(new Vector3(width * 0.5f, height * 0.5f, 0f));
    public Vector3 LeverWorld
    {
        get
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (cells[x, y] == Cell.Lever) return view.CellWorld(new Vector2Int(x, y));
            return BoardCenter;
        }
    }

    // ================= 안내 패널 =================
    private float TorchRadius
    {
        get
        {
            float r = baseTorch;
            if (AnubisSecondChance.Has(emberItem)) r += torchPerItem;
            if (AnubisSecondChance.Has(vesselItem)) r += torchPerItem;
            return r;
        }
    }

    private void UpdateFacing()
    {
        if (!active) { view.ShowFacing(null); return; }
        Vector2Int f = playerCell + Dirs[facingDir];
        Cell t = CellAt(f);
        bool show = t != Cell.Wall && t != Cell.Void;
        view.ShowFacing(show ? (Vector2Int?)f : null);
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (hud == null || !active || data == null) return;
        var sb = new StringBuilder();
        sb.Append("<b>").Append(data.DisplayName).Append("</b>  <size=80%>세트 ").Append(AnubisTrialState.SetLabel).Append("</size>\n");
        sb.Append(data.IsNewStyle
            ? "<size=78%>방향키: 처음 누르면 바라보기, 한 번 더 누르면 이동 - E 살피기 - R 다시 - H 힌트 - X 나가기" // [수정] 새 시험은 되돌리기 없음
            : "<size=78%>방향키: 처음 누르면 바라보기, 한 번 더 누르면 이동 - E 들기/놓기/살피기 - Z 되돌리기 - R 다시 - H 힌트 - X 나가기");
        if (chain.Count > 0) sb.Append(data.HowlUses > 0 ? (data.IsMain ? $" - Q 우아스 지팡이({howlLeft})" : $" - Q 자칼 부르기({howlLeft})") : " - Q 자칼 다시 부르기");
        sb.Append("</size>\n");

        // 바라보는 칸 / 밟고 있는 칸
        Vector2Int f = playerCell + Dirs[facingDir];
        if (lines.TryGetValue(f, out var fl)) sb.Append("<color=#FFE6A0>앞 칸 글귀: ").Append(fl.Text).Append("</color>\n");
        if (lines.TryGetValue(playerCell, out var here)) sb.Append("<size=85%>밟고 있는 칸: ").Append(here.Text).Append("</size>\n");
        TrialObj fo = ObjAt(f);
        if (fo != null) sb.Append("<size=85%>앞: ").Append(ObjName(fo)).Append(' ').Append(WeightText(fo)).Append("</size>\n");
        if (carried != null) sb.Append("<size=85%>들고 있음: ").Append(ObjName(carried)).Append(' ').Append(WeightText(carried)).Append("</size>\n");
        if (CellAt(f) == Cell.Device) sb.Append("<color=#9FE0FF>앞: ").Append(DeviceNames[device[f.x, f.y]]).Append(devicesSolved.Contains(device[f.x, f.y]) ? " (풀림)" : " - E로 살피기").Append("</color>\n");
        AppendFacingNew(sb, f); // [추가]

        switch (data.Kind)
        {
            case AnubisTrialKind.Canopic:
                sb.Append("<size=85%>제자리에 놓인 단지: ").Append(JarsHomeCount()).Append('/').Append(JarCount()).Append("</size>");
                break;
            case AnubisTrialKind.Confession:
                sb.Append("<size=85%>망자의 기록(지은 죄): ").Append(RecordShown ? AnubisConfessions.RecordText(sins) : "??? (기록 조각 장치를 맞추자)").Append("</size>");
                break;
            case AnubisTrialKind.Balance:
                AppendScale(sb);
                break;
            case AnubisTrialKind.JackalPath:
                sb.Append("<size=85%>횃불 빛: ").Append(TorchRadius.ToString("0")).Append("칸").Append(TorchNote()).Append("</size>");
                break;
            case AnubisTrialKind.Judgment:
                sb.Append("<color=#FF9C8A>").Append(GaugeLine()).Append("</color>\n");
                AppendMainNew(sb); // [수정] 다섯 구간과 심장 무게
                sb.Append("\n<size=80%>").Append(AmuletLine()).Append("</size>");
                break;
            default:
                AppendKindNew(sb); // [추가] 새 시험 안내
                break;
        }
        hud.Show(sb.ToString());
    }

    private void AppendScale(StringBuilder sb)
    {
        int tablets = 0, placed = 0;
        foreach (var o in objs) if (o.Kind == ObjKind.Tablet) { tablets++; if (!o.Carried && CellAt(o.Cell) == Cell.Beam) placed++; }
        sb.Append("<size=85%>저울대 위 토트의 추: ").Append(placed).Append('/').Append(tablets);
        if (HasDevice(DevWeigh)) sb.Append("   (추 무게 ").Append(TabletWeightSet()).Append(", 어느 추인지는 토트의 저울로)");
        if (data.IsMain) sb.Append("   저울대 위 단지: ").Append(JarsOnBeam()).Append('/').Append(JarCount());
        sb.Append("</size>");
        if (AnubisSecondChance.Has(AnubisSecondChance.HorusBlessing))
        {
            Torque(out int l, out int r);
            sb.Append("\n<color=#7FD4FF><size=85%>호루스의 눈: 왼쪽 ").Append(l).Append(" / 오른쪽 ").Append(r).Append(" (무게 x 칸)</size></color>");
        }
    }

    private string TorchNote()
    {
        bool e = AnubisSecondChance.Has(emberItem), v = AnubisSecondChance.Has(vesselItem);
        if (e && v) return " (라의 불씨 + 바스테트의 그릇)";
        if (e) return " (라의 불씨)";
        if (v) return " (바스테트의 그릇)";
        return " (히든 횃불 아이템 없음)";
    }

    private static string AmuletLine()
    {
        var sb = new StringBuilder("부적: ");
        int n = 0;
        if (AnubisSecondChance.Has(AnubisSecondChance.ThothTablet)) { sb.Append("토트의 석판 "); n++; }
        if (AnubisSecondChance.Has(AnubisSecondChance.HorusBlessing)) { sb.Append("호루스의 축복 "); n++; }
        if (AnubisSecondChance.Has(AnubisSecondChance.SobekTooth)) { sb.Append("소베크의 이빨 "); n++; }
        if (n == 0) return "부적 없음 - 심판에 실패하면 되돌릴 수 없다";
        sb.Append("(부활 ").Append(n).Append("번)");
        return sb.ToString();
    }

    private int JarCount() { int n = 0; foreach (var o in objs) if (o.Kind == ObjKind.Jar) n++; return n; }
    private int JarsOnBeam() { int n = 0; foreach (var o in objs) if (o.Kind == ObjKind.Jar && CellAt(o.Cell) == Cell.Beam) n++; return n; }
    private int JarsHomeCount()
    {
        int n = 0;
        foreach (var o in objs)
            if (o.Kind == ObjKind.Jar && CellAt(o.Cell) == Cell.Pedestal && pedestal[o.Cell.x, o.Cell.y] == o.Index) n++;
        return n;
    }

    private void Shake(float duration, float strength)
    {
        if (cameraFollow != null) cameraFollow.Shake(duration, strength);
    }

    // ================= 테스트 =================
    [ContextMenu("테스트: 지금 판 바로 통과 (Play 중, 판 안에서)")]
    public void CheatClear()
    {
        if (!Application.isPlaying || !active || busy) { Debug.Log("[AnubisTrialBoard] Play 중에 판에 들어간 뒤 눌러 주세요", this); return; }
        StartCoroutine(ClearRoutine());
    }

    [ContextMenu("테스트: 판결 실패 (Play 중, 메인 판 안에서)")]
    private void CheatFail()
    {
        if (!Application.isPlaying || !active || !data.IsMain) return;
        BeginFail("테스트: 저울이 기울었다.");
    }

    [ContextMenu("다시 그리기 (지금 세트)")]
    private void TestRebuild()
    {
        if (Application.isPlaying) Rebuild();
    }

    // ================= Scene 뷰 표시 =================
    private void OnDrawGizmos()
    {
        if (data == null) return;
        AnubisTrialVariant v = data.GetVariant(Application.isPlaying ? AnubisTrialState.SetIndex : 0);
        if (v == null) return;
        string[] rows = v.Rows();
        int h = rows.Length;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                Gizmos.color = GizmoColor(rows[y][x]);
                if (Gizmos.color.a <= 0f) continue;
                Vector3 c = transform.TransformPoint(new Vector3(x + 0.5f, h - 1 - y + 0.5f, 0f));
                Gizmos.DrawCube(c, new Vector3(0.9f, 0.9f, 0f));
            }
        }
        if (returnPoint != null)
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f);
            Gizmos.DrawWireSphere(returnPoint.position, 0.4f);
            Gizmos.DrawLine(returnPoint.position, transform.position);
        }
    }

    private static Color GizmoColor(char t)
    {
        switch (t)
        {
            case '#': return new Color(0.3f, 0.3f, 0.3f, 0.4f);
            case ' ': return new Color(0f, 0f, 0f, 0f);
            case 't': return new Color(0.4f, 0.9f, 0.4f, 0.45f);
            case 'f': return new Color(0.9f, 0.3f, 0.3f, 0.45f);
            case 'x': return new Color(0.8f, 0.2f, 0.6f, 0.45f);
            case ',': case ';': case 'p': return new Color(0.3f, 0.3f, 0.6f, 0.45f);
            case '=': case 'F': case 'H': case 'M': case 'o': return new Color(0.9f, 0.7f, 0.2f, 0.5f);
            case 'K': case 'G': return new Color(1f, 0.85f, 0.3f, 0.7f);
            default:
                if (t >= 'a' && t <= 'd') return new Color(0.9f, 0.6f, 0.2f, 0.7f);
                if (t >= 'A' && t <= 'D') return new Color(0.6f, 0.4f, 0.1f, 0.5f);
                return new Color(0.9f, 0.8f, 0.6f, 0.25f);
        }
    }

#if UNITY_EDITOR
    public void EditorSetup(AnubisTrialData trialData, AnubisTrialArt artSet, Transform back)
    {
        data = trialData;
        art = artSet;
        returnPoint = back;
    }
#endif
}
