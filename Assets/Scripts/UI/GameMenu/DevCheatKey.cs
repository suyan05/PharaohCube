using UnityEngine;
using UnityEngine.InputSystem;

// [추가] 개발자 치트 키 조합 (최종 빌드에서 치트키 창을 여는 유일한 방법)
// - 입력: K -> A -> N -> G 를 차례로 누른 뒤, 1.5초 안에 Shift + Backspace
//   (글자 사이 간격도 1.5초 안. 다른 글자를 끼워 누르면 처음부터)
// - 처음 성공하면 이번 실행 동안 치트가 켜지고(GameCheats.DevUnlocked) 치트키 창이 열림
// - 다시 입력하면 창이 닫힘 -> 누를 때마다 열고 닫음. Esc / 닫기 버튼으로도 닫힘
// - 게임을 다시 켜면 치트는 다시 꺼짐
// - Enter, Space는 쓰지 않음: 창의 선택된 버튼이 눌려 치트가 실행될 수 있음
// - 씬에 붙일 필요 없음: 게임 시작 때 자동으로 만들어지고 씬이 바뀌어도 유지
public class DevCheatKey : MonoBehaviour
{
    [Header("키 조합")]
    [Tooltip("차례로 누를 글자")]
    [SerializeField] private Key[] sequence = { Key.K, Key.A, Key.N, Key.G };
    [Tooltip("글자 사이, 마지막 글자와 Shift + Backspace 사이에 허용하는 시간 (초)")]
    [Range(0.5f, 5f)]
    [SerializeField] private float stepTime = 1.5f;

    private static DevCheatKey instance;
    private int step;          // 지금까지 맞게 누른 글자 수
    private float lastTime;    // 마지막으로 맞게 누른 시각 (시간이 멈춰도 동작하도록 unscaled)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("DevCheatKey");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DevCheatKey>();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || sequence == null || sequence.Length == 0) return;

        // 시간이 지나면 처음부터
        if (step > 0 && Time.unscaledTime - lastTime > stepTime) step = 0;

        // 글자를 다 눌렀으면 Shift + Backspace 대기
        if (step >= sequence.Length)
        {
            if (kb.backspaceKey.wasPressedThisFrame && kb.shiftKey.isPressed)
            {
                step = 0;
                Fire();
            }
            return;
        }

        if (kb[sequence[step]].wasPressedThisFrame)
        {
            step++;
            lastTime = Time.unscaledTime;
            return;
        }

        // 순서에 없는 다른 글자를 누르면 처음부터 (첫 글자면 1단계로)
        foreach (Key k in sequence)
        {
            if (!kb[k].wasPressedThisFrame) continue;
            step = k == sequence[0] ? 1 : 0;
            lastTime = Time.unscaledTime;
            break;
        }
    }

    private static void Fire()
    {
        bool first = !GameCheats.DevUnlocked;
        GameCheats.UnlockDev();
        CheatWindow.Toggle();
        if (first) CheatRunner.Toast("개발자 치트 켜짐 (게임을 끄면 다시 꺼짐)");
        Debug.Log($"[DevCheatKey] 치트키 창 {(CheatWindow.IsOpen ? "열림" : "닫힘")}");
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
