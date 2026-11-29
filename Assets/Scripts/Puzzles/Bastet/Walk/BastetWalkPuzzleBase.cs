using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// 바스테트 걷는 퍼즐 공용 부품
// ================= 퍼즐 공통 =================
public abstract class BastetWalkPuzzleBase : PuzzleBase, IAnimalHintSource // [수정] 고양이 힌트
{
    // [추가] 가장 최근에 시작한 걷는 퍼즐 (힌트와 R 키는 이 퍼즐에만)
    private static BastetWalkPuzzleBase current;

    [Header("횃불 처벌")]
    [Tooltip("틀리면 플레이어 횃불을 끔")]
    [SerializeField] protected bool extinguishOnFail = true;

    [Header("[추가] 난이도 완화 (난이도 검토 권장값)")]
    [Tooltip("이 퍼즐에서 처음 틀렸을 때는 횃불을 끄지 않고 경고만")]
    [SerializeField] protected bool firstFailWarningOnly = false; // [수정] 기본은 틀리면 바로 꺼짐
    [TextArea(1, 2)]
    [SerializeField] protected string firstFailWarning = "석상이 하악거린다! 다음에 틀리면 횃불을 빼앗길 것 같다.";
    [Tooltip("순서를 보고 입력하는 동안 횃불이 타는 시간을 멈춤")]
    [SerializeField] protected bool pauseTorchBurnWhileSolving = true;

    private int punishCount;   // 이 퍼즐에서 처벌받은 횟수

    [Header("알림")]
    [Range(1f, 6f)] [SerializeField] protected float toastTime = 3f;

    [Header("[추가] 고양이 힌트 / R 다시 보기")]
    [Tooltip("힌트 상자 제목에 쓰는 퍼즐 이름")]
    [SerializeField] protected string hintTitle = "";
    [Tooltip("R 키로 순서를 다시 보여 줌 (큰 석상까지 걸어가지 않아도 됨)")]
    [SerializeField] protected bool replayWithR = true;
    [Tooltip("힌트로 깜빡이는 색")]
    [SerializeField] protected Color hintColor = new Color(0.55f, 1f, 0.6f);
    [Range(0.2f, 2f)] [SerializeField] protected float hintBlinkTime = 0.7f;

    // ================= [추가] IAnimalHintSource =================
    public bool HintActive => current == this && !IsCleared;
    public string HintKey => string.IsNullOrEmpty(hintTitle) ? name : hintTitle;
    public string GetHint(int stage) => HintText(stage);

    // 단계별 힌트 (0 규칙, 1 다음 하나, 2 다음 여러 개). 퍼즐마다 덮어씀
    protected virtual string HintText(int stage) => null;

    // 순서를 보여 주는 중인지 (R, 힌트를 막음)
    protected virtual bool IsShowing => false;

    // R: 다시 보기 (Begin과 같음, 처벌 없음)
    protected virtual void LateUpdate()
    {
        if (!replayWithR || current != this || IsCleared || IsShowing) return;
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.rKey.wasPressedThisFrame) return;
        if (PlayerLock.IsLocked || DialogueBox.IsOpen) return;
        Debug.Log($"[{name}] R: 순서 다시 보기", this);
        Begin();
    }

    // 힌트 깜빡임: 차례로 켰다 끈 뒤 restore로 원래 모습
    protected IEnumerator HintBlink(Action<int, bool> set, int[] order, Action restore)
    {
        var wait = new WaitForSeconds(hintBlinkTime);
        var gap = new WaitForSeconds(0.15f);
        foreach (int i in order)
        {
            set(i, true);
            yield return wait;
            set(i, false);
            yield return gap;
        }
        restore?.Invoke();
    }

    // 큰 석상(시작) 안내 문구
    public abstract string StarterPrompt { get; }

    // 큰 석상에서 E: 순서 보여 주기 (처음 또는 다시)
    public abstract void Begin();

    // PuzzleBase.Open은 시작과 같게
    public override void Open() => Begin();

    protected void Toast(string msg)
    {
        if (!string.IsNullOrEmpty(msg)) AnubisToast.Show(msg, toastTime);
    }

    // 틀렸을 때 처벌 (횃불 끄기)
    protected void PunishTorch(string reason)
    {
        punishCount++;
        AnimalHint.ReportFail(HintKey); // [추가]
        // [추가] 첫 실수는 경고만
        if (firstFailWarningOnly && punishCount == 1)
        {
            Toast(firstFailWarning);
            Debug.Log($"[{name}] 첫 실수: 경고만 (횃불 유지)", this);
            return;
        }
        if (!extinguishOnFail) { Toast(reason); return; }
        if (!TorchLink.Extinguish(reason)) Toast(reason); // 이미 꺼져 있으면 문구만
    }

    // [추가] 퍼즐 진행 중 표시: 켜져 있는 동안 횃불 타는 시간 멈춤
    protected void SetSolving(bool solving)
    {
        if (solving && current != this) // [추가] 시작한 퍼즐을 힌트 대상으로
        {
            current = this;
            Debug.Log($"[{name}] 힌트 대상 퍼즐로 지정 (H 힌트, R 다시 보기)", this);
        }
        TorchLink.SetBurnPaused(this, solving && pauseTorchBurnWhileSolving);
    }

    // [추가] 오브젝트가 꺼지거나 씬이 바뀌면 멈춤 요청 해제
    protected virtual void OnDisable() => SetSolving(false);
}
