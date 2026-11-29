using UnityEngine;

// [추가] 아누비스 방 제단 -> 걷는 시험으로 들어가는 입구 (예전 AnubisAltarStation 자리)
// - E: 제단에 손을 얹으면 두아트(저승)의 시험장으로 끌려감 (AnubisTrialBoard.Enter)
// - 같은 오브젝트의 AnubisAltarLock이 잠겨 있으면 들어가지 않음 (앞 시험 보상이 있어야 열림, 기존 규칙 그대로)
// - 이미 통과한 서브 시험은 안내만
[RequireComponent(typeof(Collider2D))]
public class AnubisTrialAltar : MonoBehaviour, IInteractable
{
    [Header("연결")]
    [Tooltip("이 제단이 여는 시험 판")]
    [SerializeField] private AnubisTrialBoard board;

    [Header("안내 문구")]
    [SerializeField] private string promptName = "시험의 제단";

    private AnubisAltarLock altarLock;

    public AnubisTrialBoard Board => board;
    private bool IsLocked => altarLock != null && altarLock.IsLocked;

    private void Start()
    {
        altarLock = GetComponent<AnubisAltarLock>();
        if (board == null) Debug.LogError($"[{name}] 시험 판(AnubisTrialBoard)이 연결되지 않음", this);
    }

    public string GetPrompt()
    {
        if (board == null) return $"E: {promptName}";
        if (IsLocked) return $"E: {promptName} (봉인됨)";
        if (board.IsSolved && !board.Data.IsMain) return $"E: {promptName} (통과함)";
        return $"E: {promptName} - {board.Data.DisplayName}";
    }

    public void Interact(GameObject player)
    {
        if (board == null) return;
        if (IsLocked)
        {
            altarLock.NotifyLocked();
            return;
        }
        if (board.Data.IsMain && board.IsSolved)
        {
            AnubisToast.Show("심판은 이미 끝났다. 영혼은 깃털처럼 가볍다.", 2.5f);
            return;
        }
        board.Enter(player);
    }

    private void OnDrawGizmos()
    {
        if (board == null) return;
        Gizmos.color = new Color(0.9f, 0.75f, 0.3f, 0.8f);
        Gizmos.DrawLine(transform.position, board.transform.position);
    }

#if UNITY_EDITOR
    public void EditorSetup(AnubisTrialBoard target, string prompt)
    {
        board = target;
        promptName = prompt;
    }
#endif
}
