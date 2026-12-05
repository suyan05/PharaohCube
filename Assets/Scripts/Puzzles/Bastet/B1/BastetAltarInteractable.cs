using UnityEngine;
using UnityEngine.InputSystem;

// 바스테트 제단: E -> 연결된 퍼즐 팝업 열기
// [추가] 잠금: 앞 퍼즐 보상(requiredItemId)이 없으면 안내만 띄우고 열지 않음 (B1 -> B2 -> B3 -> B4 -> B5 순서)
// [추가] 팝업이 열려 있는 동안 플레이어 이동 잠금 + Esc로 닫기 + 다른 시스템에 "퍼즐 열림" 알림
[RequireComponent(typeof(Collider2D))]
public class BastetAltarInteractable : MonoBehaviour, IInteractable
{
    [Header("안내 문구 및 대상 퍼즐")]
    [SerializeField] private string promptText = "고양이 발자국 제단 조사";
    [SerializeField] private PuzzleBase targetPuzzle;
    [SerializeField] private GameObject puzzleUIPanel;

    [Header("[추가] 잠금 (비우면 처음부터 열림)")]
    [Tooltip("이 아이템이 있어야 열림. 예: B2 제단 = ITEM_BASTET_PAW (B1 보상)")]
    [SerializeField] private string requiredItemId = "";
    [TextArea(1, 2)]
    [SerializeField] private string lockedMessage = "제단이 아직 잠들어 있다. 앞의 시험을 먼저 통과하자.";

    [Header("[추가] 열려 있는 동안")]
    [Tooltip("팝업이 열려 있는 동안 플레이어 이동 잠금")]
    [SerializeField] private bool lockPlayerWhileOpen = true;
    [Tooltip("Esc로 팝업 닫기")]
    [SerializeField] private bool closeWithEscape = true;

    [Header("[추가] 퍼즐을 풀면 바뀌는 그림 (비우면 그대로)")]
    [Tooltip("예: Bastet_Obj_NecklaceAltar_Open, Bastet_Obj_ClawWall_Open")]
    [SerializeField] private Sprite openSprite;
    [Tooltip("비우면 이 오브젝트의 SpriteRenderer")]
    [SerializeField] private SpriteRenderer bodyRenderer;

    private PlayerController2D player;
    private Rigidbody2D playerRb;
    private bool isOpen;
    private int closedFrame = -1; // [추가] 창을 닫은 E로 같은 제단이 바로 다시 열리지 않게

    public bool IsUnlocked => string.IsNullOrEmpty(requiredItemId)
                              || (ItemInventory.Instance != null && ItemInventory.Instance.Has(requiredItemId));
    public PuzzleBase TargetPuzzle => targetPuzzle;

    // [추가] 퍼즐을 풀었으면(이어하기 포함) 열린 그림으로
    private void Start()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        if (targetPuzzle == null || openSprite == null) return;
        if (targetPuzzle.IsCleared) ShowOpen();
        else targetPuzzle.OnSuccess += ShowOpen;
    }

    private void OnDestroy()
    {
        if (targetPuzzle != null) targetPuzzle.OnSuccess -= ShowOpen;
    }

    private void ShowOpen()
    {
        if (bodyRenderer != null && openSprite != null) bodyRenderer.sprite = openSprite;
        Debug.Log($"[BastetAltar] {name}: 퍼즐 완료 -> 열린 그림", this);
    }

    public string GetPrompt()
    {
        if (targetPuzzle != null && targetPuzzle.IsCleared) return $"E: {promptText} (완료)";
        return IsUnlocked ? $"E: {promptText}" : $"E: {promptText} (잠김)";
    }

    public void Interact(GameObject player)
    {
        if (isOpen || PuzzleOverlayFocus.IsActive || Time.frameCount == closedFrame) return; // 이미 다른 화면이 열려 있거나 방금 닫았으면 무시

        // [추가] 잠금
        if (!IsUnlocked)
        {
            AnubisToast.Show(lockedMessage);
            Debug.Log($"[BastetAltar] {name} 잠김: {requiredItemId} 필요", this);
            return;
        }

        if (puzzleUIPanel != null)
        {
            puzzleUIPanel.SetActive(true);
        }

        if (targetPuzzle != null)
        {
            targetPuzzle.Open();
        }

        SetOpen(true);

        // [추가] 팝업이 실제로 보이는지 확인 (부모 Canvas가 꺼져 있으면 열리자마자 닫힘)
        if (puzzleUIPanel == null)
            Debug.LogWarning($"[BastetAltar] {name}: Puzzle UI Panel이 비어 있음", this);
        else if (!puzzleUIPanel.activeInHierarchy)
            Debug.LogWarning($"[BastetAltar] {name}: {puzzleUIPanel.name}의 부모({OffParent(puzzleUIPanel.transform)})가 꺼져 있어 팝업이 안 보임", this);
        else
            Debug.Log($"[BastetAltar] {name}: {puzzleUIPanel.name} 열림", this);
    }

    // [추가] 꺼져 있는 가장 위 부모 이름 찾기
    private static string OffParent(Transform t)
    {
        string off = "?";
        for (Transform p = t.parent; p != null; p = p.parent)
            if (!p.gameObject.activeSelf) off = p.name;
        return off;
    }

    // [추가] 팝업이 닫혔는지는 이벤트가 없어서 열려 있는 동안만 bool 하나 확인 (할당 없음)
    private void Update()
    {
        if (!isOpen) return;

        Keyboard kb = Keyboard.current;
        if (closeWithEscape && kb != null && kb.escapeKey.wasPressedThisFrame && puzzleUIPanel != null)
            puzzleUIPanel.SetActive(false);

        // [추가] 정답을 맞춘 뒤: E, Esc, WASD, 방향키로 창 닫기 (예전에는 창이 떠 있는 채로 걸어 다닐 수 있었음)
        if (targetPuzzle != null && targetPuzzle.IsCleared && puzzleUIPanel != null && puzzleUIPanel.activeSelf)
        {
            bool busy = ItemPopup.IsShowing || Cine.Running || DialogueBox.IsOpen; // 보상 팝업, 연출, 대사가 먼저
            if (!busy && kb != null && AnyCloseKey(kb)) puzzleUIPanel.SetActive(false);
            else if (busy == false && lockPlayerWhileOpen && player != null && player.enabled) player.enabled = false; // 다시 풀린 이동을 막음
        }

        if (puzzleUIPanel == null || !puzzleUIPanel.activeInHierarchy) SetOpen(false);
    }

    private static bool AnyCloseKey(Keyboard kb)
    {
        return kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame
            || kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame
            || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame
            || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
    }

    private void OnDisable()
    {
        if (isOpen) SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        if (isOpen == open) return;
        isOpen = open;

        if (open) PuzzleOverlayFocus.Enter(this);
        else { PuzzleOverlayFocus.Exit(this); closedFrame = Time.frameCount; }

        if (!lockPlayerWhileOpen) return;
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController2D>();
            if (player != null) playerRb = player.GetComponent<Rigidbody2D>();
        }
        if (player == null) return;

        player.enabled = !open;
        if (open && playerRb != null) playerRb.linearVelocity = Vector2.zero;
    }

#if UNITY_EDITOR
    // 에디터 세팅 메뉴용
    public void EditorSetup(string prompt, PuzzleBase puzzle, GameObject panel, string requiredItem, string lockedMsg)
    {
        promptText = prompt;
        targetPuzzle = puzzle;
        puzzleUIPanel = panel;
        requiredItemId = requiredItem;
        if (!string.IsNullOrEmpty(lockedMsg)) lockedMessage = lockedMsg;
    }

    // [추가] 아트 그림 교체 메뉴용
    public void EditorSetOpenArt(SpriteRenderer body, Sprite open) { bodyRenderer = body; openSprite = open; }
#endif
}
