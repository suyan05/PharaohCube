using System;
using UnityEngine;

// [추가] 아누비스 걷는 시험의 "몇 번째 도전인지"와 문제 세트 번호 (씬 하나 동안만 유지)
// - 씬을 새로 열면 AnubisTrialDirector가 Begin()으로 처음 세트를 무작위로 고름
// - 심판 실패 후 부적으로 부활할 때마다 Attempt +1 -> 모든 판이 다음 세트(가 -> 나 -> 다 -> 가...)
// - 4번째 도전(부적 3개를 다 썼을 때)은 첫 세트로 돌아오지만 고백 글귀 배치가 섞여서 외운 답이 안 통함
public static class AnubisTrialState
{
    public const int SetCount = 3;

    public static int StartSet { get; private set; }
    public static int Attempt { get; private set; }
    public static bool Begun { get; private set; }

    // 판들이 구독: 세트가 바뀌면 다시 그림
    public static event Action Changed;

    public static int SetIndex => (StartSet + Attempt) % SetCount;
    public static string SetLabel => SetLabelOf(SetIndex);
    // 고백 글귀 배치용 씨앗 (같은 세트라도 도전 차수가 다르면 다르게 섞임)
    public static int Seed => 7919 * (Attempt + 1) + 131 * SetIndex;

    public static string SetLabelOf(int i) => i == 0 ? "가" : (i == 1 ? "나" : "다");

    public static void Begin(bool randomStart)
    {
        StartSet = randomStart ? UnityEngine.Random.Range(0, SetCount) : 0;
        Attempt = 0;
        Begun = true;
        Debug.Log($"[AnubisTrialState] 시작 세트 = {SetLabel}");
        Changed?.Invoke();
    }

    public static void NextAttempt()
    {
        Attempt++;
        Debug.Log($"[AnubisTrialState] {Attempt + 1}번째 도전 -> 세트 {SetLabel}");
        Changed?.Invoke();
    }

    // 에디터 Play를 다시 눌렀을 때 이전 값이 남지 않게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        StartSet = 0;
        Attempt = 0;
        Begun = false;
        Changed = null;
    }
}
