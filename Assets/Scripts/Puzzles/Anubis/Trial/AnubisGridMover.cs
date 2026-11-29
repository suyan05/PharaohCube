using UnityEngine;
using UnityEngine.InputSystem;

// [추가] 아누비스 시험 판 위에서만 쓰는 칸 단위 이동 (판에 들어가면 AnubisTrialBoard가 플레이어에 자동으로 붙임)
// - 팀 PlayerController2D(자유 이동)와 InteractionSystem(E)은 판 위에서 꺼 둠 -> 나가면 다시 켬
// - 방향키/WASD: 처음 누르면 그쪽을 바라봄 (앞 칸 확인) -> 한 번 더 누르면 한 칸 (누르고 있으면 계속), E = 추 들기/놓기, Z = 되돌리기, R = 확인 지점부터 다시
//   Q = 우아스 지팡이(자칼 발자국 다시 보기, 메인), X = 시험에서 나가기 (Esc는 일시정지 메뉴라 피함)
// - 걷는 동안 Rigidbody2D 속도를 넣어서 팀 걷기 애니메이션(PlayerSpriteAnimator)이 그대로 돎
[DisallowMultipleComponent]
public class AnubisGridMover : MonoBehaviour
{
    [Tooltip("한 칸 걷는 시간 (초)")]
    [Range(0.05f, 0.5f)] [SerializeField] private float stepTime = 0.15f;

    private AnubisTrialBoard board;
    private Rigidbody2D body;
    private PlayerController2D controller;
    private InteractionSystem interaction;
    private RigidbodyType2D savedBodyType;
    private bool stepping;
    private Vector2 stepTarget;
    private Vector2 stepDir;
    private float stepSpeed;

    public bool IsStepping => stepping;
    public float StepTime => stepTime;
    public AnubisTrialBoard Board => board;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        controller = GetComponent<PlayerController2D>();
        interaction = GetComponent<InteractionSystem>();
        if (interaction == null) interaction = GetComponentInChildren<InteractionSystem>();
    }

    // ================= 판 붙이기 / 떼기 =================
    public void Attach(AnubisTrialBoard target, Vector2 worldPos)
    {
        bool wasFree = board == null;
        board = target;
        enabled = true;
        if (controller != null) controller.enabled = false;
        if (interaction != null) interaction.enabled = false;
        if (body != null)
        {
            if (wasFree) savedBodyType = body.bodyType;
            body.bodyType = RigidbodyType2D.Kinematic; // 판 위에서는 벽 충돌 없이 칸 규칙만 따름
            body.linearVelocity = Vector2.zero;
        }
        Teleport(worldPos);
    }

    public void Detach(Vector2 worldPos)
    {
        board = null;
        stepping = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = savedBodyType;
        }
        Teleport(worldPos);
        if (controller != null) controller.enabled = !PlayerLock.IsLocked;
        if (interaction != null) interaction.enabled = !PlayerLock.IsLocked;
        enabled = false;
    }

    public void Teleport(Vector2 worldPos)
    {
        stepping = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.position = worldPos;
        }
        transform.position = new Vector3(worldPos.x, worldPos.y, transform.position.z);
    }

    // 한 칸 걷기 시작 (AnubisTrialBoard가 규칙 검사 후 부름)
    public void StepTo(Vector2 worldPos)
    {
        Vector2 from = body != null ? body.position : (Vector2)transform.position;
        Vector2 delta = worldPos - from;
        if (delta.sqrMagnitude < 0.0001f) { Teleport(worldPos); return; }
        stepTarget = worldPos;
        stepDir = delta.normalized;
        stepSpeed = delta.magnitude / stepTime;
        stepping = true;
    }

    // ================= 입력 =================
    private void Update()
    {
        if (board == null) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (PlayerLock.IsLocked || stepping || board.IsBusy) return;

        if (AnubisTrialDevicePanel.IsOpen || AnubisTrialDevicePanel.ClosedFrame == Time.frameCount) return; // [추가] 장치 창을 닫은 그 키는 무시
        if (kb.xKey.wasPressedThisFrame) { board.LeaveByPlayer(); return; }
        if (kb.eKey.wasPressedThisFrame) { board.UseByPlayer(); return; }
        if (kb.rKey.wasPressedThisFrame) { board.ResetByPlayer(); return; }
        if (kb.zKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) { board.UndoByPlayer(); return; }
        if (kb.qKey.wasPressedThisFrame) { board.HowlByPlayer(); return; }

        // [수정] 새로 누른 방향 = 먼저 그쪽을 바라보기만 (앞 칸 글귀 확인), 같은 방향을 한 번 더 누르면 걸음
        //        걷기 시작한 뒤 계속 누르고 있으면 그대로 계속 걸음
        int pressed = -1;
        if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) pressed = 0;
        else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) pressed = 1;
        else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) pressed = 2;
        else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) pressed = 3;
        if (pressed >= 0) { board.RequestStep(pressed, true); return; }

        int held = -1;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) held = 0;
        else if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) held = 1;
        else if (kb.sKey.isPressed || kb.downArrowKey.isPressed) held = 2;
        else if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) held = 3;
        if (held >= 0) board.RequestStep(held, false);
        else board.StopHoldWalk();
    }

    // PlayerLock이 풀릴 때 팀 이동을 다시 켜므로, 판 위에 있는 동안은 계속 꺼 둠
    private void LateUpdate()
    {
        if (board == null) return;
        if (controller != null && controller.enabled) controller.enabled = false;
        if (interaction != null && interaction.enabled) interaction.enabled = false;
    }

    private void FixedUpdate()
    {
        if (!stepping) return;
        if (body == null)
        {
            // Rigidbody2D가 없는 플레이어용 예비 이동
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(stepTarget.x, stepTarget.y, transform.position.z), stepSpeed * Time.fixedDeltaTime);
            if (((Vector2)transform.position - stepTarget).sqrMagnitude < 0.0001f) stepping = false;
            return;
        }
        if (PlayerLock.IsLocked) { body.linearVelocity = Vector2.zero; return; } // 팝업 중엔 멈춤

        Vector2 pos = body.position;
        float remain = Vector2.Distance(pos, stepTarget);
        if (remain <= stepSpeed * Time.fixedDeltaTime + 0.001f)
        {
            body.linearVelocity = Vector2.zero;
            body.position = stepTarget;
            stepping = false;
            return;
        }
        body.linearVelocity = stepDir * stepSpeed;
    }
}
