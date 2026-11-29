using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class BastetNecklacePuzzle : PuzzleBase, IAnimalHintSource // [수정] 고양이 힌트 + Z/R
{
    // ================= [추가] Z 되돌리기 / R 처음으로 / H 힌트 =================
    private readonly Stack<int> pressHistory = new Stack<int>(); // 누른 조각 번호
    private static readonly Color HintColor = new Color(0.55f, 1f, 0.6f, 1f);

    public bool HintActive => isActiveAndEnabled && !IsCleared && (puzzleUIRoot == null || puzzleUIRoot.activeInHierarchy);
    public string HintKey => "목걸이 대칭";

    public string GetHint(int stage)
    {
        if (stage == 0) return "케프리: 가운데 선을 거울로 생각해. 왼쪽 조각과 마주 보는 오른쪽 조각이 거울에 비친 모양이어야 해. 조각 하나를 누르면 이어진 조각도 같이 돌아.";
        int[] presses = SolvePresses();
        if (presses == null) return "케프리: 이상하네, 길이 안 보여. R로 처음부터 다시 해 보자.";
        int first = -1, total = 0;
        var sb = new System.Text.StringBuilder();
        for (int b = 0; b < presses.Length; b++)
        {
            if (presses[b] == 0) continue;
            if (first < 0) first = b;
            total += presses[b];
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(b + 1).Append("번 조각 ").Append(presses[b]).Append("번");
        }
        if (first < 0) return "케프리: 이미 대칭이야! 확인 버튼을 누르자.";
        StartCoroutine(BlinkPiece(first));
        return stage == 1
            ? $"케프리: 고양이가 {first + 1}번 조각을 앞발로 톡 건드렸어. 초록으로 깜빡인 조각부터 눌러 보자."
            : $"케프리: 남은 누르기 {total}번 - {sb}. 누르는 순서는 상관없어.";
    }

    // 지금 각도에서 대칭이 되는 가장 적은 누르기 (조각마다 0~3번, 4^8 = 65536가지)
    private int[] SolvePresses()
    {
        int n = pieces.Length;
        int[] best = null, c = new int[n], rot = new int[n];
        int bestSum = int.MaxValue, combos = 1;
        for (int i = 0; i < n; i++) combos *= 4;
        for (int code = 0; code < combos; code++)
        {
            int x = code, sum = 0;
            for (int b = 0; b < n; b++) { c[b] = x & 3; x >>= 2; sum += c[b]; }
            if (sum >= bestSum) continue;
            for (int i = 0; i < n; i++) rot[i] = pieces[i].currentRotStep;
            for (int b = 0; b < n; b++) if (c[b] > 0) foreach (int t in chainMatrix[b]) rot[t] = (rot[t] + c[b]) % 4;
            bool ok = true;
            for (int p = 0; p < 4 && ok; p++) ok = rot[symmetryPairs[p, 1]] == (4 - rot[symmetryPairs[p, 0]]) % 4;
            if (!ok) continue;
            bestSum = sum;
            best = (int[])c.Clone();
        }
        Debug.Log($"[{name}] 힌트 계산: 최소 {(best == null ? -1 : bestSum)}번", this);
        return best;
    }

    private IEnumerator BlinkPiece(int i)
    {
        Image img = pieces[i].pieceImage;
        if (img == null) yield break;
        for (int k = 0; k < 3; k++)
        {
            img.color = HintColor;
            yield return new WaitForSecondsRealtime(0.25f); // 시간 정지 중에도
            UpdatePieceVisual(pieces[i]);
            yield return new WaitForSecondsRealtime(0.2f);
        }
    }

    private void Update()
    {
        if (!HintActive || isChecking) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.zKey.wasPressedThisFrame) UndoPress();
        else if (kb.rKey.wasPressedThisFrame)
        {
            Reset();
            Debug.Log($"[{name}] R: 처음 배치로", this);
        }
    }

    // 마지막으로 누른 조각을 거꾸로 (+3 = -1)
    private void UndoPress()
    {
        if (pressHistory.Count == 0) { if (textStatusNotice != null) textStatusNotice.text = "더 되돌릴 수 없습니다."; return; }
        int idx = pressHistory.Pop();
        foreach (int t in chainMatrix[idx])
        {
            pieces[t].currentRotStep = (pieces[t].currentRotStep + 3) % 4;
            UpdatePieceVisual(pieces[t]);
        }
        BastetSfx.Press();
        Debug.Log($"[{name}] Z: {idx + 1}번 조각 되돌림 (남은 기록 {pressHistory.Count})", this);
    }

    [System.Serializable]
    public class NecklacePiece
    {
        public string pieceName = "문양 조각";
        public Button button;
        public RectTransform transform;
        public Image pieceImage;
        [Tooltip("현재 각도 (0: 0도 ▲, 1: 90도 ▶, 2: 180도 ▼, 3: 270도 ◀)")]
        public int currentRotStep = 0;
    }

    [Header("8대 목걸이 문양 조각 (0~3: 좌측 1~4번, 4~7: 우측 5~8번)")]
    [SerializeField] private NecklacePiece[] pieces = new NecklacePiece[8];

    [Header("중앙 대칭선 및 눈 보석")]
    [SerializeField] private Image centerLine;
    [SerializeField] private Image centerEyeGem;

    [Header("UI 안내 및 제어")]
    [SerializeField] private GameObject puzzleUIRoot;
    [SerializeField] private TMP_Text textStatusNotice;
    [SerializeField] private GameObject successNotice;
    [SerializeField] private Button btnCheckSymmetry;
    [SerializeField] private Button btnClose;

    // [추가] 한 조각을 누르면 같이 도는 조각 묶음 (Inspector에서 편집하려고 클래스로 감쌈)
    [System.Serializable]
    public class ChainLink
    {
        [Tooltip("이 조각을 누르면 같이 도는 조각 번호 (0~7, 자기 자신 포함)")]
        public int[] targets = { 0 };
        public ChainLink() { }
        public ChainLink(params int[] t) { targets = t; }
    }

    // [수정] 난이도를 Inspector에서 조절 (기본값은 기존과 같음)
    [Header("[추가] 난이도")]
    [Tooltip("조각별 연결 (0~7번 순서). 같이 도는 조각이 많을수록 어려움")]
    [SerializeField] private ChainLink[] chainLinks =
    {
        new ChainLink(0, 1, 3), new ChainLink(0, 1, 4), new ChainLink(2, 3, 5), new ChainLink(2, 3, 4, 6),
        new ChainLink(3, 4, 7), new ChainLink(2, 5, 6), new ChainLink(3, 5, 6, 7), new ChainLink(4, 6, 7)
    };
    [Tooltip("처음 방향 8개 (0 위, 1 오른쪽, 2 아래, 3 왼쪽). 섞기 전 기준")]
    [SerializeField] private int[] startRotations = { 0, 1, 2, 3, 0, 3, 2, 1 };
    [Tooltip("처음에 이 순서로 조각을 눌러 섞음. 길수록 정답에서 멀어짐 (빈 배열 = 섞지 않음)")]
    [SerializeField] private int[] scrambleSequence = { 0, 3, 6, 1, 4, 7, 2 };

    private int[][] chainMatrix; // chainLinks에서 만듦

    private readonly int[][] defaultChainMatrix = new int[][]
    {
        new int[] { 0, 1, 3 },          // 1번: 1, 2, 4
        new int[] { 0, 1, 4 },          // 2번: 1, 2, 5
        new int[] { 2, 3, 5 },          // 3번: 3, 4, 6
        new int[] { 2, 3, 4, 6 },       // 4번: 3, 4, 5, 7
        new int[] { 3, 4, 7 },          // 5번: 4, 5, 8
        new int[] { 2, 5, 6 },          // 6번: 3, 6, 7
        new int[] { 3, 5, 6, 7 },       // 7번: 4, 6, 7, 8
        new int[] { 4, 6, 7 }           // 8번: 5, 7, 8
    };

    private readonly int[,] symmetryPairs = new int[,]
    {
        { 0, 4 },
        { 1, 5 },
        { 2, 6 },
        { 3, 7 }
    };

    private bool isChecking = false;

    private readonly Color colNormal = new Color(0.22f, 0.17f, 0.28f, 1f);
    private readonly Color colWrong = new Color(0.9f, 0.22f, 0.22f, 1f);
    private readonly Color colGold = new Color(1f, 0.85f, 0.2f, 1f);

    // [추가] 그림(Sprite)이 들어간 조각은 그림 색을 살리는 색으로 (단색 네모일 때는 위 색 그대로)
    [Header("[추가] 그림이 있을 때 색 (Tools/Bastet/★ 오브젝트·퍼즐 그림 입히기가 그림을 넣음)")]
    [SerializeField] private Color artNormal = Color.white;
    [SerializeField] private Color artWrong = new Color(1f, 0.45f, 0.4f, 1f);
    [SerializeField] private Color artGold = new Color(1f, 0.93f, 0.55f, 1f);
    [SerializeField] private Color artGemIdle = new Color(0.75f, 0.75f, 0.8f, 1f);

    private static bool HasArt(Image img) => img != null && img.sprite != null;
    private Color Normal(Image img) => HasArt(img) ? artNormal : colNormal;
    private Color Wrong(Image img) => HasArt(img) ? artWrong : colWrong;
    private Color Gold(Image img) => HasArt(img) ? artGold : colGold;

    private void Awake()
    {
        // [추가] Inspector 연결 -> 배열 (비어 있으면 기존 기본값)
        if (chainLinks != null && chainLinks.Length == pieces.Length)
        {
            chainMatrix = new int[chainLinks.Length][];
            for (int i = 0; i < chainLinks.Length; i++)
                chainMatrix[i] = chainLinks[i] != null && chainLinks[i].targets != null ? chainLinks[i].targets : new[] { i };
        }
        else
        {
            if (chainLinks != null && chainLinks.Length > 0)
                Debug.LogWarning($"[{name}] Chain Links 수({chainLinks.Length})가 조각 수({pieces.Length})와 달라 기본값 사용", this);
            chainMatrix = defaultChainMatrix;
        }

        for (int i = 0; i < pieces.Length; i++)
        {
            int index = i;
            if (pieces[index].button != null)
            {
                pieces[index].button.onClick.AddListener(() => OnPieceClicked(index));
            }
        }

        if (btnCheckSymmetry != null) btnCheckSymmetry.onClick.AddListener(Submit);
        if (btnClose != null) btnClose.onClick.AddListener(ClosePuzzle);
    }

    public override void Open()
    {
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }

        base.Open();
        isChecking = false; // [수정] 틀림 연출 도중 창을 닫으면 잠긴 채로 남던 문제 (다시 열면 풀림)

        if (successNotice != null) successNotice.SetActive(false);

        if (!IsCleared)
        {
            Reset();
        }
    }

    private void OnPieceClicked(int clickedIdx)
    {
        if (IsCleared || isChecking) return;

        int[] linkedIndices = chainMatrix[clickedIdx];
        for (int i = 0; i < linkedIndices.Length; i++)
        {
            int targetIdx = linkedIndices[i];
            pieces[targetIdx].currentRotStep = (pieces[targetIdx].currentRotStep + 1) % 4;
            UpdatePieceVisual(pieces[targetIdx]);
        }
        pressHistory.Push(clickedIdx); // [추가] Z 되돌리기용
        BastetSfx.Press(); // [추가] 조각 도는 소리
    }

    private void UpdatePieceVisual(NecklacePiece piece)
    {
        if (piece.transform != null)
        {
            piece.transform.localRotation = Quaternion.Euler(0, 0, -piece.currentRotStep * 90f);
        }

        if (piece.pieceImage != null)
        {
            piece.pieceImage.color = Normal(piece.pieceImage); // [수정]
        }
    }

    public override void Submit()
    {
        if (IsCleared || isChecking) return;

        if (Validate())
        {
            OnSuccessInternal();
        }
        else
        {
            StartCoroutine(FailRoutine());
        }
    }

    protected override bool Validate()
    {
        for (int p = 0; p < 4; p++)
        {
            int leftIdx = symmetryPairs[p, 0];
            int rightIdx = symmetryPairs[p, 1];

            int leftStep = pieces[leftIdx].currentRotStep;
            int rightStep = pieces[rightIdx].currentRotStep;

            int requiredRightStep = (4 - leftStep) % 4;

            if (rightStep != requiredRightStep)
            {
                return false;
            }
        }
        return true;
    }

    protected override void OnSuccessInternal()
    {
        base.OnSuccessInternal();
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i].pieceImage != null)
                pieces[i].pieceImage.color = Gold(pieces[i].pieceImage); // [수정]
        }

        if (centerEyeGem != null) centerEyeGem.color = HasArt(centerEyeGem) ? Color.white : colGold; // [수정]
        if (centerLine != null) centerLine.color = HasArt(centerLine) ? Color.white : colGold;
        BastetSfx.RoundClear(); // [추가]
        RoomSolveFx.Play(0f, false); // [추가] 금빛 번쩍 (퍼즐 창이라 흔들지 않음)

        if (textStatusNotice != null)
            textStatusNotice.text = "<color=#FFD700>목걸이의 8개 문양이 완벽한 대칭을 이룹니다! (세 번째 패턴 기록)</color>";

        if (successNotice != null) successNotice.SetActive(true);
    }

    private IEnumerator FailRoutine()
    {
        isChecking = true;
        BastetSfx.Wrong(); // [추가]

        if (textStatusNotice != null)
            textStatusNotice.text = "<color=#FF4444>좌우 대칭이 맞지 않는 조각이 붉게 반응합니다!</color>";

        for (int p = 0; p < 4; p++)
        {
            int leftIdx = symmetryPairs[p, 0];
            int rightIdx = symmetryPairs[p, 1];

            int leftStep = pieces[leftIdx].currentRotStep;
            int rightStep = pieces[rightIdx].currentRotStep;
            int requiredRightStep = (4 - leftStep) % 4;

            if (rightStep != requiredRightStep)
            {
                if (pieces[leftIdx].pieceImage != null) pieces[leftIdx].pieceImage.color = Wrong(pieces[leftIdx].pieceImage); // [수정]
                if (pieces[rightIdx].pieceImage != null) pieces[rightIdx].pieceImage.color = Wrong(pieces[rightIdx].pieceImage);
            }
        }

        yield return new WaitForSecondsRealtime(0.7f); // [수정] 시간 정지(timeScale 0) 중에도 진행

        for (int i = 0; i < pieces.Length; i++)
        {
            UpdatePieceVisual(pieces[i]);
        }

        if (textStatusNotice != null)
            textStatusNotice.text = "조각을 회전시켜 중앙선을 기준으로 좌우 대칭을 만드십시오.";

        isChecking = false;
    }

    public override void Reset()
    {
        if (!Application.isPlaying) return; // [추가] 에디터 Reset 가드
        base.Reset();
        pressHistory.Clear(); // [추가]

        // [수정] 처음 방향과 섞는 순서를 Inspector 값으로
        for (int i = 0; i < pieces.Length; i++)
            pieces[i].currentRotStep = (startRotations != null && i < startRotations.Length) ? ((startRotations[i] % 4) + 4) % 4 : 0;

        for (int s = 0; s < scrambleSequence.Length; s++)
        {
            int btn = scrambleSequence[s];
            int[] targets = chainMatrix[btn];
            for (int t = 0; t < targets.Length; t++)
            {
                pieces[targets[t]].currentRotStep = (pieces[targets[t]].currentRotStep + 1) % 4;
            }
        }

        if (Validate())
        {
            int[] targets = chainMatrix[0];
            for (int t = 0; t < targets.Length; t++)
                pieces[targets[t]].currentRotStep = (pieces[targets[t]].currentRotStep + 1) % 4;
        }

        for (int i = 0; i < pieces.Length; i++)
        {
            UpdatePieceVisual(pieces[i]);
        }

        // [수정] 그림이 있으면 그림 색을 살림
        if (centerEyeGem != null) centerEyeGem.color = HasArt(centerEyeGem) ? artGemIdle : new Color(0.4f, 0.35f, 0.5f, 1f);
        if (centerLine != null) centerLine.color = HasArt(centerLine) ? artGemIdle : new Color(0.5f, 0.4f, 0.6f, 0.4f);

        if (textStatusNotice != null)
            textStatusNotice.text = "조각을 회전시켜 중앙선을 기준으로 좌우 대칭을 만드십시오. (Z 되돌리기, R 처음으로, H 힌트)"; // [수정] 키 안내
    }

    // [추가] 창이 꺼지면 틀림 연출이 멈추므로 잠금도 풀어 둠
    private void OnDisable() => isChecking = false;

    public void ClosePuzzle()
    {
        if (puzzleUIRoot != null)
            puzzleUIRoot.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}