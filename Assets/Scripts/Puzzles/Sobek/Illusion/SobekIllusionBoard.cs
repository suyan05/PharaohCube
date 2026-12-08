using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// 착시 퍼즐 판 하나 (2.5D: 3D 블록 + 직교 아이소메트릭 카메라)
// - 마우스 드래그(왼쪽/오른쪽 버튼) 또는 Q/E: 신전을 돌림 -> 손을 떼면 45°/135°/225°/315°에 붙음
// - 클릭: 그 칸까지 걸어감 (지금 각도에서 "화면에 이어져 보이는" 길만 걸을 수 있음)
// - 색 발판을 밟으면 같은 색 장치가 한 단계 움직임: 청록 = 도는 섬, 주황 = 악어 등 다리, 파랑 = 물높이(뗏목)
// - Z: 한 수 되돌리기, R: 처음으로
// 붙이는 곳: 퍼즐 씬의 Board 오브젝트 (Tools/Sobek/5 가 자동 배치). 여러 구역이면 SobekIllusionFlow가 하나씩 켬
// [추가] 그림: 블록 무늬(돌·통나무 뗏목·악어 등), 무늬 있는 물, 퍼즐마다 배경 그림 (Resources/Sobek/Illusion/)
// [추가] 플레이어 그림이 걸을 때 앞/뒤 모습으로 걸음 (Tools/Sobek/6 메뉴가 플레이어 그림을 넣어 줌)
// [추가] 섬이 돌거나 악어 다리가 움직일 때 화면 흔들림, 물이 차오르면 배경의 물도 같이 차오름
public class SobekIllusionBoard : MonoBehaviour, IAnimalHintSource // [수정] 악어 힌트
{
    [Header("데이터 · 연결")]
    [SerializeField] private SobekIllusionLevel level;
    [SerializeField] private SobekIllusionCamera cameraRig;
    [Tooltip("Sobek/IllusionUnlit 셰이더 머티리얼 (불투명)")]
    [SerializeField] private Material blockMaterial;
    [Tooltip("Sobek/IllusionUnlit 셰이더 머티리얼 (반투명: Src 5, Dst 10, ZWrite 0)")]
    [SerializeField] private Material markerMaterial;
    [Tooltip("걷는 캐릭터 그림 (카메라를 항상 바라봄)")]
    [SerializeField] private SpriteRenderer avatar;
    [Tooltip("목표 칸 위에 세울 그림 (제단 등, 비워도 됨)")]
    [SerializeField] private SpriteRenderer goalProp;
    [SerializeField] private TMP_FontAsset hudFont;
    [Tooltip("안내 패널 첫 줄 앞에 붙는 글 (예: 구역 2/3)")]
    [SerializeField] private string hudPrefix = "";

    [Header("조작")]
    [Tooltip("이만큼(픽셀) 끌어야 회전으로 인식 (그보다 짧으면 클릭)")]
    [Range(2f, 40f)] [SerializeField] private float dragThreshold = 8f;
    [Tooltip("1칸 걷는 시간")]
    [Range(0.05f, 1f)] [SerializeField] private float stepTime = 0.22f;
    [Tooltip("장치가 한 단계 움직이는 시간")]
    [Range(0.1f, 2f)] [SerializeField] private float mechTime = 0.55f;
    [Tooltip("캐릭터 키 (유닛)")]
    [Range(0.3f, 2f)] [SerializeField] private float avatarHeight = 0.95f;

    [Header("[추가] 플레이어 그림 (비우면 Avatar의 그림 한 장)")]
    [Tooltip("앞모습 걷기 (카메라 쪽으로 걸을 때 + 서 있을 때)")]
    [SerializeField] private Sprite[] avatarFront;
    [Tooltip("뒷모습 걷기 (카메라 반대쪽으로 걸을 때)")]
    [SerializeField] private Sprite[] avatarBack;
    [Tooltip("걷기 프레임 순서 (플레이어와 같게 0 1 0 2)")]
    [SerializeField] private int[] walkPattern = { 0, 1, 0, 2 };
    [Range(2f, 16f)] [SerializeField] private float walkFps = 8f;

    [Header("[추가] 블록 뒤로 가려질 때 실루엣")]
    [Tooltip("캐릭터가 블록 뒤에 가려지면 가려진 부분만 금빛 실루엣으로 보여 줌 (셰이더: Resources/Sobek/SobekSilhouette)")]
    [SerializeField] private bool showSilhouette = true;
    [SerializeField] private Color silhouetteColor = new Color(1f, 0.85f, 0.4f, 0.65f);
    private SpriteRenderer silhouette;

    [Header("[추가] 그림 (비우면 Resources/Sobek/Illusion/ 에서 자동으로)")]
    [Tooltip("블록 무늬 그림 (32x32 칸 8개: 돌 윗면/옆면, 통나무 윗면/옆면, 악어 윗면/옆면, 발판)")]
    [SerializeField] private Texture2D blockAtlas;
    [Tooltip("물결 그림 (반복)")]
    [SerializeField] private Texture2D waterTexture;
    [Tooltip("배경 그림 (비우면 Sobek_Backdrop_{퍼즐 키})")]
    [SerializeField] private Texture2D backdrop;
    [Tooltip("물결이 흐르는 속도 (초당 그림 비율)")]
    [SerializeField] private Vector2 waterScroll = new Vector2(0.025f, 0.012f);
    [Tooltip("물 연못 바깥 여백 (칸). 연못 바깥은 배경 그림이 보임")]
    [Range(1f, 12f)] [SerializeField] private float poolMargin = 4.5f;
    [Tooltip("물높이 뗏목 두께 (0.1~1, 1이면 정육면체)")]
    [Range(0.1f, 1f)] [SerializeField] private float raftThickness = 0.4f;

    [Header("[추가] 화면 흔들림")]
    [Tooltip("섬이 돌거나 악어 다리가 움직일 때 흔들림 세기 (유닛, 0이면 안 흔들림)")]
    [Range(0f, 0.3f)] [SerializeField] private float mechShake = 0.07f;
    [Tooltip("물높이가 바뀔 때 흔들림 세기 (0이면 안 흔들림)")]
    [Range(0f, 0.3f)] [SerializeField] private float waterShake = 0.025f;

    [Header("안내")]
    [Tooltip("각도를 맞췄을 때 지금 갈 수 있게 된 착시 길 양 끝을 잠깐 빛냄")]
    [SerializeField] private bool flashNewLinks = true;
    [SerializeField] private Color linkFlashColor = new Color(0.45f, 1f, 1f, 0.75f);
    [SerializeField] private Color blockedFlashColor = new Color(1f, 0.35f, 0.3f, 0.6f);

    [Header("풀었을 때")]
    [TextArea(1, 3)] [SerializeField] private string clearMessage = "끊어진 길이 하나로 이어졌다.";
    [SerializeField] private UnityEvent onCleared;

    public event Action<SobekIllusionBoard> Cleared;

    private SobekIllusionModel model;
    private SobekIllusionGraph graph;
    private int[] mechStates;
    private Vector3Int cell;
    private Vector3 avatarPos;
    private bool walking, cleared, animating, initialized;
    private int yaw = -1;            // -1 = 도는 중 (길 없음)
    private int lastYaw = -1;
    private int steps, turns;
    private readonly HashSet<string> shownLinks = new HashSet<string>();
    private readonly Stack<(Vector3Int cell, int[] mechs)> undo = new Stack<(Vector3Int, int[])>();

    // 그림
    private Transform[] mechRoots;
    private Transform waterTr;
    private Material blockMatInst, waterMatInst;   // [추가] 무늬 그림을 넣은 복사본 (원본 머티리얼은 그대로)
    private SobekIllusionBackdrop backdropView;
    private float walkClock;
    private bool facingBack;

    // 입력 상태
    private bool pressing, dragging, pressRight;
    private Vector2 pressPos, lastPos;

    // 강조 표시
    private readonly List<MeshRenderer> markers = new List<MeshRenderer>();
    private MaterialPropertyBlock mpb;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public bool InputLocked { get; set; }
    public bool IsCleared => cleared;
    public SobekIllusionLevel Level => level;

    // ================= [추가] 악어 힌트 (H) =================
    public bool HintActive => graph != null && !cleared;
    public string HintKey => level != null ? level.DisplayName : name;

    public string GetHint(int stage)
    {
        if (model == null) return null;
        if (stage == 0)
            return "케프리: " + (string.IsNullOrEmpty(level.Intro) ? "끊어진 길도 신전을 돌려 화면에서 맞닿게 하면 이어져." : level.Intro);
        if (Busy || yaw < 0 || cameraRig.IsRotating) return "케프리: 신전이 멈출 때까지 잠깐 기다리자.";

        List<SobekIllusionModel.Step> path = model.SolveFrom(cell, yaw, mechStates, out int states, 200000);
        if (path == null || path.Count < 2) return "케프리: 지금 상태로는 길이 없어. Z로 되돌리거나 R로 처음부터 하자.";
        Debug.Log($"[SobekIllusionBoard] 힌트 계산: 남은 행동 {path.Count - 1}개 (상태 {states}개 탐색)", this);

        // 첫 행동이 회전이면 어느 쪽인지
        string turn = null;
        int i = 1;
        while (i < path.Count && path[i].action == "rotate")
        {
            if (turn == null) turn = path[i].yaw == ((path[i - 1].yaw + 1) & 3) ? "E" : "Q";
            i++;
        }
        // 회전 뒤 이어서 걷는 마지막 칸 (발판을 밟으면 거기서 멈추니까 그 칸까지)
        Vector3Int target = cell;
        for (; i < path.Count && path[i].action != "rotate"; i++)
        {
            target = path[i].cell;
            if (path[i].action.Contains("plate")) break;
        }

        if (stage == 1)
            return turn != null
                ? $"케프리: 먼저 신전을 <color=#FFD27A>{turn}</color> 쪽으로 돌려 보자. 새로 이어지는 길이 보일 거야."
                : "케프리: 이 각도 그대로 걸어갈 곳이 있어. 빛나는 길 끝을 살펴보자.";

        Flash(target, new Color(1f, 0.85f, 0.3f, 0.85f), 3f);
        return turn != null
            ? $"케프리: <color=#FFD27A>{turn}</color> 쪽으로 돌린 뒤, 악어가 가리킨 금빛 칸을 눌러 보자."
            : "케프리: 악어가 가리킨 금빛 칸을 눌러 보자.";
    }

    private void Start()
    {
        if (level == null) { Debug.LogError("[SobekIllusionBoard] level(SobekIllusionLevel)이 비어 있음", this); enabled = false; return; }
        if (cameraRig == null) cameraRig = FindFirstObjectByType<SobekIllusionCamera>();
        if (cameraRig == null) { Debug.LogError("[SobekIllusionBoard] SobekIllusionCamera를 못 찾음", this); enabled = false; return; }

        model = level.BuildModel();
        mechStates = model.StartStates();
        graph = model.GraphAt(mechStates);
        BuildVisuals();
        cameraRig.Snapped += OnSnapped;
        cameraRig.RotateStarted += OnRotateStarted;
        initialized = true;

        ApplyCamera();
        PlacePlayer(level.Start);
        yaw = lastYaw = level.StartYaw;
        UpdateHud();
        Debug.Log($"[SobekIllusionBoard] {level.DisplayName}: 블록 {graph.Blocks.Count}개, 장치 {model.Mechs.Count}개, 시작 각도 {SobekIllusionGraph.YawDegrees(yaw)}°", this);
    }

    // 여러 구역을 번갈아 켤 때 카메라를 이 판에 맞춤
    private void OnEnable()
    {
        if (initialized) { ApplyCamera(); UpdateHud(); }
    }

    private void ApplyCamera()
    {
        cameraRig.transform.position = level.Center();
        if (cameraRig.Cam != null)
        {
            cameraRig.Cam.orthographicSize = Mathf.Max(level.CameraSize, FitSize(cameraRig.Cam.aspect));
            cameraRig.Cam.backgroundColor = level.BackgroundColor;
            cameraRig.Cam.clearFlags = CameraClearFlags.SolidColor;
            // [추가] 배경 그림 + 물띠 (구역이 바뀌면 그 구역 그림으로)
            backdropView = SobekIllusionBackdrop.For(cameraRig.Cam);
            if (backdropView != null && model != null)
                backdropView.Apply(LoadBackdrop(), level.WaterColor, model.WaterY(model.StartStates()), model.WaterY(mechStates));
        }
        cameraRig.SetYawImmediate(yaw < 0 ? level.StartYaw : yaw);
    }

    // [추가] 퍼즐 키 (에셋 이름 SobekIllusion_S1 -> S1)
    private string LevelKey => level != null ? level.name.Replace("SobekIllusion_", "") : "";

    private Texture2D LoadBackdrop()
    {
        if (backdrop != null) return backdrop;
        var t = Resources.Load<Texture2D>("Sobek/Illusion/Sobek_Backdrop_" + LevelKey);
        if (t == null) t = Resources.Load<Texture2D>("Sobek/Illusion/Sobek_Backdrop_S1");
        return t;
    }

    // 네 각도 어디서 봐도 판 전체가 화면에 들어오는 카메라 크기 (장치가 움직일 자리 포함)
    private float FitSize(float aspect)
    {
        if (model == null) return 0f;
        var pts = new List<Vector3Int>(model.Static);
        for (int m = 0; m < model.Mechs.Count; m++)
            for (int s = 0; s < Mathf.Max(1, model.Mechs[m].count); s++)
                foreach (Vector3Int c in model.Mechs[m].cells) pts.Add(model.MechCell(m, c, s));
        Vector3 center = level.Center();
        float need = 0f;
        for (int y = 0; y < 4; y++)
        {
            Quaternion q = Quaternion.Euler(SobekIllusionCamera.IsoPitch, SobekIllusionGraph.YawDegrees(y), 0f);
            Vector3 right = q * Vector3.right, up = q * Vector3.up;
            foreach (Vector3Int p in pts)
            {
                if (p.y < -1) continue; // 물 밑 기둥 끝은 빼고
                Vector3 d = (Vector3)p - center;
                need = Mathf.Max(need, Mathf.Abs(Vector3.Dot(d, up)) + 1.2f, (Mathf.Abs(Vector3.Dot(d, right)) + 1.2f) / Mathf.Max(0.3f, aspect));
            }
        }
        return need;
    }

    private void OnDestroy()
    {
        if (cameraRig != null) { cameraRig.Snapped -= OnSnapped; cameraRig.RotateStarted -= OnRotateStarted; }
        if (blockMatInst != null) Destroy(blockMatInst);
        if (waterMatInst != null) Destroy(waterMatInst);
    }

    // ================= 그림 만들기 =================
    private void BuildVisuals()
    {
        PrepareMaterials();

        // 발판 색 (고정 블록 윗면)
        var plateColor = new Dictionary<Vector3Int, Color>();
        foreach (SobekIllusionModel.Plate p in model.Plates)
            plateColor[p.cell] = SobekIllusionLevel.MechColor(model.Mechs[p.mech].kind);
        // [추가] 발판 칸은 새김 무늬 그림
        SobekIllusionMesh.Skin staticSkin = SobekIllusionMesh.Skin.Stone;
        staticSkin.topOf = c => plateColor.ContainsKey(c) ? SobekIllusionMesh.SlotPlate : -1;

        SobekIllusionMesh.TopStyle staticStyle = (Vector3Int c, ref Color inner, ref Color edge) =>
        {
            if (c == level.Start) inner = level.StartColor;
            else if (c == level.Goal) inner = level.GoalColor;
            if (plateColor.TryGetValue(c, out Color pc)) { inner = pc; edge = pc * 0.55f; edge.a = 1f; }
        };
        MakeMesh("Blocks", transform, model.Static, Vector3.zero, Color.white, 0f, staticStyle, staticSkin, -0.5f);

        // 장치마다 따로 (움직일 때 오브젝트째로 돌리거나 옮김)
        mechRoots = new Transform[model.Mechs.Count];
        for (int m = 0; m < model.Mechs.Count; m++)
        {
            SobekIllusionModel.Mech mech = model.Mechs[m];
            Color mc = SobekIllusionLevel.MechColor(mech.kind);
            var root = new GameObject($"Mech_{m}_{mech.kind}").transform;
            root.SetParent(transform, false);
            Vector3 origin = mech.kind == SobekIllusionModel.Kind.Rotate ? new Vector3(mech.pivot.x, 0f, mech.pivot.z) : Vector3.zero;
            root.localPosition = origin;
            SobekIllusionMesh.TopStyle groupStyle = (Vector3Int c, ref Color inner, ref Color edge) =>
            {
                if (c == level.Goal) inner = level.GoalColor;
                edge = mc * 0.8f; edge.a = 1f; // 움직이는 블록은 테두리가 장치 색
            };
            // [추가] 장치마다 무늬: 도는 섬 = 돌, 악어 등 다리 = 악어 비늘, 물높이 = 물에 뜬 통나무 뗏목(얇게)
            SobekIllusionMesh.Skin skin = SobekIllusionMesh.Skin.Stone;
            float bottom = -0.5f, tintAmt = 0.22f;
            if (mech.kind == SobekIllusionModel.Kind.Slide) { skin = new SobekIllusionMesh.Skin { top = SobekIllusionMesh.SlotCrocTop, side = SobekIllusionMesh.SlotCrocSide }; tintAmt = 0.08f; }
            else if (mech.kind == SobekIllusionModel.Kind.Water) { skin = new SobekIllusionMesh.Skin { top = SobekIllusionMesh.SlotLogTop, side = SobekIllusionMesh.SlotLogSide }; bottom = 0.5f - raftThickness; tintAmt = 0.06f; }
            MakeMesh("Mesh", root, mech.cells, origin, mc, tintAmt, groupStyle, skin, bottom);
            mechRoots[m] = root;
        }
        SnapMechVisuals();

        Vector3 center = level.Center();
        waterTr = new GameObject("Water").transform;
        waterTr.SetParent(transform, false);
        // [수정] 화면을 다 덮던 큰 물(40칸) -> 블록을 감싸는 연못 크기 (바깥은 배경 그림), 물결 무늬
        float poolSize = PoolHalfSize(center);
        waterTr.gameObject.AddComponent<MeshFilter>().sharedMesh = SobekIllusionMesh.Water(center, poolSize, WaterTint(), 6f);
        waterTr.gameObject.AddComponent<MeshRenderer>().sharedMaterial = waterMatInst != null ? waterMatInst : blockMaterial;
        waterTr.localPosition = new Vector3(0f, model.WaterY(mechStates), 0f);

        mpb = new MaterialPropertyBlock();
        Mesh markerMesh = SobekIllusionMesh.Marker();
        for (int i = 0; i < 12; i++)
        {
            var mk = new GameObject($"Marker_{i}");
            mk.transform.SetParent(transform, false);
            mk.AddComponent<MeshFilter>().sharedMesh = markerMesh;
            var r = mk.AddComponent<MeshRenderer>();
            r.sharedMaterial = markerMaterial;
            r.enabled = false;
            markers.Add(r);
        }

        if (avatar != null && avatarFront != null && avatarFront.Length > 0 && avatarFront[0] != null) avatar.sprite = avatarFront[0]; // [추가] 플레이어 그림
        if (avatar != null && avatar.sprite != null)
        {
            float h = avatar.sprite.bounds.size.y;
            if (h > 0.001f) avatar.transform.localScale = Vector3.one * (avatarHeight / h);
        }
        CreateSilhouette(); // [추가]
        if (goalProp != null && goalProp.sprite != null)
        {
            float h = goalProp.sprite.bounds.size.y;
            if (h > 0.001f) goalProp.transform.localScale = Vector3.one * (1.1f / h);
        }
    }

    private void MakeMesh(string objName, Transform parent, ICollection<Vector3Int> cells, Vector3 origin, Color tint, float tintAmount, SobekIllusionMesh.TopStyle style,
        SobekIllusionMesh.Skin skin, float bottom)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = SobekIllusionMesh.Build(cells, origin, level, tint, tintAmount, style, skin, bottom);
        go.AddComponent<MeshRenderer>().sharedMaterial = blockMatInst != null ? blockMatInst : blockMaterial;
    }

    // [추가] 원본 머티리얼을 복사해 무늬 그림을 넣음 (그림이 없으면 예전처럼 색만)
    private void PrepareMaterials()
    {
        if (blockMaterial == null) return;
        if (blockAtlas == null) blockAtlas = Resources.Load<Texture2D>("Sobek/Illusion/Sobek_Illusion_Atlas");
        if (waterTexture == null) waterTexture = Resources.Load<Texture2D>("Sobek/Illusion/Sobek_Illusion_Water");
        if (blockAtlas != null)
        {
            blockMatInst = new Material(blockMaterial) { name = blockMaterial.name + " (무늬)" };
            blockMatInst.SetTexture("_MainTex", blockAtlas);
        }
        else Debug.LogWarning("[SobekIllusionBoard] 블록 무늬 그림 없음 (Resources/Sobek/Illusion/Sobek_Illusion_Atlas) -> 색만", this);
        if (waterTexture != null)
        {
            waterMatInst = new Material(blockMaterial) { name = blockMaterial.name + " (물)" };
            waterMatInst.SetTexture("_MainTex", waterTexture);
            waterMatInst.SetVector("_Scroll", new Vector4(waterScroll.x, waterScroll.y, 0f, 0f));
        }
        Debug.Log($"[SobekIllusionBoard] {level.DisplayName}: 블록 무늬 {(blockAtlas != null ? blockAtlas.name : "없음")}, 물결 {(waterTexture != null ? waterTexture.name : "없음")}", this);
    }

    // [추가] 물 색: 물결 그림(밝은 회색)과 곱해지면 조금 어두워지므로 그만큼 밝게
    private Color WaterTint()
    {
        Color c = level.WaterColor;
        if (waterTexture == null) return c;
        Color lit = c * 1.25f;
        lit.a = 1f;
        return lit;
    }

    // [추가] 둥근 연못 반지름: 모든 블록(장치가 움직일 자리 포함)을 덮고 여백만큼 더
    private float PoolHalfSize(Vector3 center)
    {
        float need = 6f;
        var pts = new List<Vector3Int>(model.Static);
        for (int m = 0; m < model.Mechs.Count; m++)
            for (int s = 0; s < Mathf.Max(1, model.Mechs[m].count); s++)
                foreach (Vector3Int c in model.Mechs[m].cells) pts.Add(model.MechCell(m, c, s));
        foreach (Vector3Int p in pts) need = Mathf.Max(need, new Vector2(p.x - center.x, p.z - center.z).magnitude + 0.75f); // 블록 모서리까지
        return Mathf.Clamp(need + poolMargin, 8f, 40f);
    }


    // 장치 오브젝트를 지금 상태 자리에 바로 놓음
    private void SnapMechVisuals()
    {
        for (int m = 0; m < mechRoots.Length; m++) SetMechVisual(m, mechStates[m], mechStates[m], 1f);
        if (waterTr != null) waterTr.localPosition = new Vector3(0f, model.WaterY(mechStates), 0f);
        if (backdropView != null && isActiveAndEnabled) backdropView.SetWater(model.WaterY(mechStates));
    }

    // from -> to 상태 사이를 t(0~1)만큼
    private void SetMechVisual(int m, int from, int to, float t)
    {
        SobekIllusionModel.Mech mech = model.Mechs[m];
        Transform r = mechRoots[m];
        switch (mech.kind)
        {
            case SobekIllusionModel.Kind.Rotate:
                // 마지막 -> 0 으로 돌아올 때도 같은 방향으로 계속 돎
                float a0 = 90f * from, a1 = 90f * to;
                if (mech.count == 4 && to < from) a1 = 90f * (to + 4); // 4단계는 같은 방향으로 한 바퀴 (그 외는 되돌아감)
                r.localRotation = Quaternion.Euler(0f, Mathf.Lerp(a0, a1, t), 0f);
                break;
            case SobekIllusionModel.Kind.Slide:
                Vector3 o0 = Offset(mech, from), o1 = Offset(mech, to);
                r.localPosition = Vector3.Lerp(o0, o1, t);
                break;
            default:
                r.localPosition = new Vector3(0f, Mathf.Lerp(from, to, t), 0f);
                break;
        }
    }

    private static Vector3 Offset(SobekIllusionModel.Mech mech, int s) =>
        mech.offsets.Count > 0 ? (Vector3)mech.offsets[Mathf.Clamp(s, 0, mech.offsets.Count - 1)] : Vector3.zero;

    private static Vector3 Top(Vector3Int c) => new Vector3(c.x, c.y + 0.5f, c.z);

    private void PlacePlayer(Vector3Int c)
    {
        cell = c;
        avatarPos = Top(c);
    }

    // 그림이 항상 카메라를 보게 + 발이 칸 위에 오게
    private void LateUpdate()
    {
        if (cameraRig == null || cameraRig.Cam == null || level == null) return;
        Transform camT = cameraRig.Cam.transform;
        Vector3 toCam = -camT.forward;
        if (avatar != null)
        {
            AnimateAvatar();
            avatar.transform.rotation = camT.rotation;
            // 그림의 발(아래 끝)이 칸 위에 오게 + 카메라 쪽으로 조금 당겨서 자기 발판에 묻히지 않게
            avatar.transform.position = avatarPos + camT.up * FootOffset(avatar) + toCam * 0.35f;
            if (silhouette != null && silhouette.sprite != avatar.sprite) silhouette.sprite = avatar.sprite; // [추가] 걷기 프레임 따라가기
            if (silhouette != null) silhouette.flipX = avatar.flipX;
        }
        if (goalProp != null)
        {
            goalProp.transform.rotation = camT.rotation;
            goalProp.transform.position = GoalTop() + camT.up * FootOffset(goalProp) + toCam * 0.35f;
        }
    }

    // 목표가 움직이는 장치 위에 있어도 따라가게
    private Vector3 GoalTop()
    {
        if (model == null) return Top(level.Goal);
        for (int m = 0; m < model.Mechs.Count; m++)
            if (model.Mechs[m].cells.Contains(level.Goal) && mechRoots != null && mechRoots[m] != null)
            {
                Vector3 origin = model.Mechs[m].kind == SobekIllusionModel.Kind.Rotate ? new Vector3(model.Mechs[m].pivot.x, 0f, model.Mechs[m].pivot.z) : Vector3.zero;
                return mechRoots[m].TransformPoint(Top(level.Goal) - origin);
            }
        return Top(level.Goal);
    }

    // [추가] 걷는 동안 프레임 넘김, 멈추면 첫 프레임 (앞/뒤 모습)
    private void AnimateAvatar()
    {
        Sprite[] frames = facingBack && avatarBack != null && avatarBack.Length > 0 ? avatarBack : avatarFront;
        if (frames == null || frames.Length == 0) return;
        int idx = 0;
        if (walking)
        {
            walkClock += Time.deltaTime * walkFps;
            int step = Mathf.FloorToInt(walkClock);
            idx = walkPattern != null && walkPattern.Length > 0 ? walkPattern[step % walkPattern.Length] : step;
        }
        else walkClock = 0f;
        Sprite s = frames[Mathf.Clamp(idx, 0, frames.Length - 1)];
        if (s != null && avatar.sprite != s) avatar.sprite = s;
    }

    // [추가] 블록 뒤(깊이가 더 먼 곳)에서만 그려지는 실루엣 (ZTest Greater)
    private void CreateSilhouette()
    {
        if (!showSilhouette || avatar == null || silhouette != null) return;
        Shader sh = Resources.Load<Shader>("Sobek/SobekSilhouette");
        if (sh == null)
        {
            Debug.LogWarning("[SobekIllusionBoard] 실루엣 셰이더가 없음: Resources/Sobek/SobekSilhouette", this);
            return;
        }
        var go = new GameObject("AvatarSilhouette");
        go.transform.SetParent(avatar.transform, false);
        // 카메라 쪽으로 조금 당김 -> 자기 발판과 살짝 겹친 정도로는 실루엣이 안 뜸
        float s = Mathf.Max(0.01f, avatar.transform.localScale.z);
        go.transform.localPosition = new Vector3(0f, 0f, -0.25f / s);
        silhouette = go.AddComponent<SpriteRenderer>();
        var mat = new Material(sh);
        mat.SetColor("_Color", silhouetteColor);
        silhouette.sharedMaterial = mat;
        silhouette.sortingLayerID = avatar.sortingLayerID;
        silhouette.sortingOrder = avatar.sortingOrder + 1;
        silhouette.sprite = avatar.sprite;
    }

    // 피벗이 가운데든 아래든 그림 아래 끝이 발판에 닿도록 올릴 거리
    private static float FootOffset(SpriteRenderer sr)
    {
        if (sr.sprite == null) return 0.5f;
        return -sr.sprite.bounds.min.y * sr.transform.localScale.y;
    }

    // ================= 입력 (New Input System) =================
    private bool Busy => walking || animating || cleared || InputLocked || SobekStory.Busy;

    private void Update()
    {
        if (graph == null) return;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && !Busy)
        {
            if (kb.qKey.wasPressedThisFrame) cameraRig.Step(-1);
            if (kb.eKey.wasPressedThisFrame) cameraRig.Step(1);
            if (kb.rKey.wasPressedThisFrame) ResetBoard();
            if (kb.zKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) Undo();
        }

        if (mouse == null) return;
        Vector2 pos = mouse.position.ReadValue();
        bool leftDown = mouse.leftButton.wasPressedThisFrame, rightDown = mouse.rightButton.wasPressedThisFrame;
        if (leftDown || rightDown)
        {
            pressing = true; dragging = false; pressRight = rightDown;
            pressPos = lastPos = pos;
        }
        if (pressing)
        {
            if (!dragging && !Busy && Mathf.Abs(pos.x - pressPos.x) > dragThreshold)
            {
                dragging = true;
                cameraRig.BeginDrag();
            }
            if (dragging) cameraRig.Drag(-(pos.x - lastPos.x)); // 끄는 방향으로 신전이 돎
            lastPos = pos;

            bool released = pressRight ? mouse.rightButton.wasReleasedThisFrame : mouse.leftButton.wasReleasedThisFrame;
            if (released)
            {
                pressing = false;
                if (dragging) { dragging = false; cameraRig.EndDrag(); }
                else if (!pressRight) Click(pos);
            }
        }
    }

    private void OnRotateStarted()
    {
        if (!isActiveAndEnabled) return;
        yaw = -1;
        UpdateHud();
    }

    private void OnSnapped(int index)
    {
        if (!isActiveAndEnabled) return;
        if (index != lastYaw) turns++; // 같은 각도로 돌아오면 회전으로 안 셈
        lastYaw = index;
        yaw = index;
        UpdateHud();
        if (flashNewLinks && !Busy) FlashReachableLinks();
    }

    // ================= 클릭 -> 걷기 =================
    private void Click(Vector2 screen)
    {
        if (Busy || yaw < 0 || cameraRig.IsRotating) return;
        if (!Pick(screen, out Vector3Int target, out bool topFace)) return;
        if (!topFace || !graph.IsWalkable(target)) return;
        if (target == cell) return;

        List<SobekIllusionGraph.Edge> path = graph.FindPath(cell, target, yaw);
        if (path == null)
        {
            Flash(target, blockedFlashColor, 0.35f);
            Debug.Log($"[SobekIllusionBoard] {target}까지 길 없음 (각도 {SobekIllusionGraph.YawDegrees(yaw)}°)", this);
            return;
        }
        StartCoroutine(Walk(path));
    }

    // 화면 한 점에서 카메라 방향으로 광선을 쏴 처음 닿는 (보이는) 블록 (물리 없이 격자로 계산)
    private bool Pick(Vector2 screen, out Vector3Int hit, out bool topFace)
    {
        hit = default; topFace = false;
        Ray ray = cameraRig.Cam.ScreenPointToRay(screen);
        for (float t = 0f; t < 150f; t += 0.02f)
        {
            Vector3 p = ray.origin + ray.direction * t;
            var c = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (!graph.IsBlock(c)) continue;
            hit = c;
            topFace = p.y > c.y + 0.5f - 0.05f;
            return true;
        }
        return false;
    }

    private IEnumerator Walk(List<SobekIllusionGraph.Edge> path)
    {
        walking = true;
        foreach (SobekIllusionGraph.Edge e in path)
        {
            undo.Push((cell, (int[])mechStates.Clone()));
            Vector3 a = Top(cell), b = Top(e.To);
            if (!e.IsIllusion)
            {
                yield return Move(a, b, stepTime);
            }
            else
            {
                // 착시 길: 내 칸의 가장자리까지 간 다음, 화면에서 같은 자리인 상대 칸의 가장자리로 순간 이동
                // (직교 카메라에서 보는 방향으로 옮기면 화면 위치가 그대로라 끊김 없이 보임)
                Vector3 half = (Vector3)e.Dir * 0.5f;
                yield return Move(a, a + half, stepTime * 0.5f);
                Debug.Log($"[SobekIllusionBoard] 착시 길 건넘 {cell} -> {e.To} (각도 {SobekIllusionGraph.YawDegrees(yaw)}°)", this);
                yield return Move(b - half, b, stepTime * 0.5f);
            }
            cell = e.To;
            steps++;
            UpdateHud();
            if (cell == level.Goal) { walking = false; StartCoroutine(Clear()); yield break; }

            // 발판: 장치 작동 -> 길이 바뀌므로 여기서 멈춤
            int pm = model.PlateMechAt(cell);
            if (pm >= 0)
            {
                walking = false;
                yield return Trigger(pm);
                yield break;
            }
        }
        walking = false;
    }

    private IEnumerator Move(Vector3 from, Vector3 to, float time)
    {
        // [추가] 화면에서 위로(카메라 반대쪽) 걸으면 뒷모습, 아래로 걸으면 앞모습
        if (cameraRig != null && cameraRig.Cam != null && (to - from).sqrMagnitude > 0.0001f)
        {
            float dy = Vector3.Dot(to - from, cameraRig.Cam.transform.up);
            if (Mathf.Abs(dy) > 0.01f) facingBack = dy > 0f;
        }
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            avatarPos = Vector3.Lerp(from, to, t / time);
            yield return null;
        }
        avatarPos = to;
    }

    // 발판을 밟음 -> 장치 한 단계
    private IEnumerator Trigger(int m)
    {
        SobekIllusionModel.Mech mech = model.Mechs[m];
        if (!model.TryAdvance(mechStates, m, cell, out int[] next, out string reason))
        {
            AnubisToast.Show(reason, 2f);
            Flash(cell, blockedFlashColor, 0.5f);
            Debug.Log($"[SobekIllusionBoard] 장치 {m}({mech.kind}) 못 움직임: {reason}", this);
            yield break;
        }
        animating = true;
        Flash(cell, SobekIllusionLevel.MechColor(mech.kind), 0.6f);
        int from = mechStates[m], to = next[m];
        float w0 = model.WaterY(mechStates), w1 = model.WaterY(next);
        if (cameraRig.Cam != null && mech.kind != SobekIllusionModel.Kind.Slide) AnubisToast.Show(MechToast(mech.kind, from, to), 1.6f);
        // [추가] 화면 흔들림: 섬이 돌 때·악어 다리가 움직일 때 (물높이는 약하게)
        float shake = mech.kind == SobekIllusionModel.Kind.Water ? waterShake : mechShake;
        if (shake > 0f) cameraRig.Shake(mechTime + 0.15f, shake);
        if (backdropView != null) backdropView.SetWater(w1); // [추가] 배경의 물도 같이 차오름/빠짐
        for (float t = 0f; t < mechTime; t += Time.deltaTime)
        {
            float e = Mathf.SmoothStep(0f, 1f, t / mechTime);
            SetMechVisual(m, from, to, e);
            if (waterTr != null) waterTr.localPosition = new Vector3(0f, Mathf.Lerp(w0, w1, e), 0f);
            yield return null;
        }
        mechStates = next;
        graph = model.GraphAt(mechStates);
        SnapMechVisuals();
        animating = false;
        Debug.Log($"[SobekIllusionBoard] 장치 {m}({mech.kind}) {from} -> {to}", this);
        UpdateHud();
        if (flashNewLinks && yaw >= 0) FlashReachableLinks();
    }

    private static string MechToast(SobekIllusionModel.Kind k, int from, int to)
    {
        if (k == SobekIllusionModel.Kind.Water) return to > from ? "물이 차오른다…" : "물이 빠진다…";
        return "섬이 돌아간다…";
    }

    private void Undo()
    {
        if (undo.Count == 0) { AnubisToast.Show("더 되돌릴 수 없다.", 1f); return; }
        var (c, st) = undo.Pop();
        mechStates = st;
        graph = model.GraphAt(mechStates);
        SnapMechVisuals();
        PlacePlayer(c);
        steps = Mathf.Max(0, steps - 1);
        UpdateHud();
    }

    // [추가] 밖에서 처음 상태로 되돌림 (아누비스 A5: 보상을 잃고 다시 들어올 때, 이미 풀린 판도 다시 풀 수 있게)
    public void ResetForRetry()
    {
        if (!initialized) return;
        walking = animating = false;
        ResetBoard();
    }

    private void ResetBoard()
    {
        cleared = false;
        mechStates = model.StartStates();
        graph = model.GraphAt(mechStates);
        SnapMechVisuals();
        PlacePlayer(level.Start);
        cameraRig.SetYawImmediate(level.StartYaw);
        yaw = lastYaw = level.StartYaw;
        facingBack = false;
        steps = turns = 0;
        undo.Clear();
        shownLinks.Clear();
        UpdateHud();
        AnubisToast.Show("처음으로 돌아간다.", 1.2f);
    }

    private IEnumerator Clear()
    {
        cleared = true;
        Flash(level.Goal, new Color(1f, 0.9f, 0.4f, 0.8f), 1.2f);
        RoomSolveFx.Play(0f); // [추가] 공통 성공 소리 + 번쩍 (카메라는 착시 카메라라 흔들지 않음)
        Debug.Log($"[SobekIllusionBoard] {level.DisplayName} 클리어! 걸음 {steps} · 회전 {turns}", this);
        if (!string.IsNullOrEmpty(clearMessage)) AnubisToast.Show(clearMessage, 3f);
        UpdateHud();
        yield return new WaitForSeconds(0.6f);
        onCleared?.Invoke();
        Cleared?.Invoke(this);
    }

    // ================= 강조 표시 =================
    private void FlashReachableLinks()
    {
        HashSet<Vector3Int> reach = graph.Reachable(cell, yaw);
        string stKey = SobekIllusionModel.Key(mechStates).ToString();
        foreach (Vector3Int n in reach)
            foreach (SobekIllusionGraph.Edge e in graph.Neighbors(n, yaw))
            {
                if (!e.IsIllusion) continue;
                string key = $"{stKey}:{yaw}:{Min(n, e.To)}:{Max(n, e.To)}";
                if (!shownLinks.Add(key)) continue;
                Flash(n, linkFlashColor, 0.9f);
                Flash(e.To, linkFlashColor, 0.9f);
            }
    }

    private static Vector3Int Min(Vector3Int a, Vector3Int b) => a.x * 10000 + a.y * 100 + a.z < b.x * 10000 + b.y * 100 + b.z ? a : b;
    private static Vector3Int Max(Vector3Int a, Vector3Int b) => Min(a, b) == a ? b : a;

    private void Flash(Vector3Int c, Color color, float time)
    {
        MeshRenderer r = markers.Find(m => !m.enabled);
        if (r == null) return;
        StartCoroutine(FlashRoutine(r, Top(c) + Vector3.up * 0.01f, color, time));
    }

    private IEnumerator FlashRoutine(MeshRenderer r, Vector3 pos, Color color, float time)
    {
        r.transform.position = pos;
        r.enabled = true;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            Color c = color;
            c.a *= Mathf.Sin(Mathf.Clamp01(t / time) * Mathf.PI); // 켜졌다 꺼짐
            mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(mpb);
            yield return null;
        }
        r.enabled = false;
    }

    // ================= 안내 패널 =================
    private void UpdateHud()
    {
        if (level == null || !isActiveAndEnabled) return;
        var sb = new System.Text.StringBuilder();
        sb.Append("<b>").Append(Plain(hudPrefix)).Append(Plain(level.DisplayName)).Append("</b>\n");
        sb.Append("<size=80%>드래그 / <color=#FFD27A>Q E</color> 신전 돌리기 - <color=#FFD27A>클릭</color> 이동 - <color=#FFD27A>Z</color> 되돌리기 - <color=#FFD27A>R</color> 처음으로 - <color=#FFD27A>H</color> 힌트 - <color=#FFD27A>Esc</color> 나가기</size>\n"); // [수정] H 안내
        if (model != null && model.Mechs.Count > 0)
        {
            sb.Append("<size=75%>발판: ");
            var seen = new HashSet<SobekIllusionModel.Kind>();
            foreach (SobekIllusionModel.Mech m in model.Mechs)
            {
                if (!seen.Add(m.kind)) continue;
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(SobekIllusionLevel.MechColor(m.kind))).Append(">■ ")
                  .Append(SobekIllusionLevel.MechName(m.kind)).Append("</color>  ");
            }
            sb.Append("</size>\n");
        }
        sb.Append("<size=80%>각도 ").Append(yaw < 0 ? "도는 중…" : SobekIllusionGraph.YawDegrees(yaw) + "°");
        sb.Append(" - 걸음 ").Append(steps).Append(" - 회전 ").Append(turns);
        if (cleared) sb.Append(" - <color=#FFD27A>완료!</color>");
        sb.Append("</size>");
        SobekHud.Get(hudFont).Show(sb.ToString());
    }

    // [추가] 게임 글자에는 가운뎃점 대신 "-" (씬에 저장된 접두어·레벨 이름도 같이 바꿈)
    private static string Plain(string s) => string.IsNullOrEmpty(s) ? s : s.Replace(" · ", " - ").Replace("·", "-");

    // ================= 테스트 · 디버그 =================
    [ContextMenu("정답 확인 (BFS)")]
    private void CheckSolution()
    {
        if (level == null) return;
        SobekIllusionModel m = level.BuildModel();
        var sol = m.Solve(level.StartYaw, out int states);
        if (sol == null) { Debug.LogWarning($"[SobekIllusionBoard] {level.DisplayName}: 정답 없음! (상태 {states}개)", this); return; }
        var sb = new System.Text.StringBuilder();
        for (int i = 1; i < sol.Count; i++)
        {
            SobekIllusionModel.Step s = sol[i];
            sb.Append(s.action == "rotate" ? $"\n  회전 -> {SobekIllusionGraph.YawDegrees(s.yaw)}°" : $"\n  {s.cell} {s.action}");
        }
        Debug.Log($"[SobekIllusionBoard] {level.DisplayName}: 정답 {sol.Count - 1}수 (상태 {states}개){sb}", this);
    }

    [ContextMenu("테스트: 목표 칸으로 순간 이동")]
    private void TestTeleportGoal()
    {
        if (!Application.isPlaying || graph == null || cleared) return;
        PlacePlayer(level.Goal);
        StartCoroutine(Clear());
    }

    [Header("기즈모")]
    [Tooltip("씬 뷰에 표시할 착시 길 각도 (0=45° 1=135° 2=225° 3=315°)")]
    [Range(0, 3)] [SerializeField] private int gizmoYaw = 2;

    // 씬 뷰: 블록 테두리, 걸을 수 있는 칸(초록 점), 고른 각도의 착시 길(하늘색 선), 발판(장치 색), 시작/목표
    private void OnDrawGizmos()
    {
        if (level == null) return;
        SobekIllusionGraph g = Application.isPlaying && graph != null ? graph : level.BuildGraph();
        Gizmos.color = new Color(1f, 0.85f, 0.5f, 0.35f);
        foreach (Vector3Int b in g.Blocks) Gizmos.DrawWireCube(b, Vector3.one);
        Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.8f);
        foreach (Vector3Int w in g.Walkable) Gizmos.DrawSphere(Top(w), 0.07f);
        Gizmos.color = Color.cyan;
        foreach (Vector3Int w in g.Walkable)
            foreach (SobekIllusionGraph.Edge e in g.Neighbors(w, gizmoYaw))
                if (e.IsIllusion) Gizmos.DrawLine(Top(w), Top(e.To));
        foreach (SobekIllusionLevel.PlateDef p in level.Plates)
        {
            if (p.mech < 0 || p.mech >= level.Mechs.Count) continue;
            Gizmos.color = SobekIllusionLevel.MechColor(level.Mechs[p.mech].kind);
            Gizmos.DrawWireCube(Top(p.cell), new Vector3(0.8f, 0.05f, 0.8f));
        }
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(Top(level.Start), 0.3f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Top(level.Goal), 0.3f);
    }

#if UNITY_EDITOR
    public void EditorSetup(SobekIllusionLevel lv, SobekIllusionCamera rig, Material block, Material marker, SpriteRenderer avatarRenderer, SpriteRenderer goalRenderer, TMP_FontAsset font, string prefix, string clearText)
    {
        level = lv; cameraRig = rig; blockMaterial = block; markerMaterial = marker; avatar = avatarRenderer; goalProp = goalRenderer; hudFont = font;
        hudPrefix = prefix; clearMessage = clearText;
        gizmoYaw = lv != null ? lv.StartYaw : 2;
    }

    // [추가] 플레이어 그림 (앞/뒤 걷기 프레임, 프레임 순서)
    public void EditorSetAvatarFrames(Sprite[] front, Sprite[] back, int[] pattern)
    {
        avatarFront = front; avatarBack = back;
        if (pattern != null && pattern.Length > 0) walkPattern = pattern;
        if (avatar != null && front != null && front.Length > 0 && front[0] != null) avatar.sprite = front[0];
    }
    public SpriteRenderer EditorAvatar => avatar;
#endif
}
