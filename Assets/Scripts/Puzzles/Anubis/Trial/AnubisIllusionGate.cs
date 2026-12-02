using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// [추가] A5 "길을 여는 자의 갈림길" (소베크 메인 퍼즐 방식: 신전을 돌려 끊어진 길 잇기)
// - 소베크 착시 시스템(SobekIllusionBoard)을 아누비스 씬 안에서 그대로 씀 (씬을 바꾸지 않음 -> 아누비스 진행이 그대로 남음)
// - 제단(이 컴포넌트)에서 E -> 화면이 어두워지고 아누비스 신전 오브젝트를 잠시 끄고, 숨겨 둔 착시 퍼즐(illusionRoot)을 켬
// - 풀면 보상(ITEM_ANUBIS_PATH) -> 신전으로 돌아옴 / Esc: 그만두고 돌아옴 (진행은 남음)
// 붙이는 곳: Altar_A5_Sobek (Tools/Anubis/걷는 시험 1번 메뉴가 만듦)
[RequireComponent(typeof(Collider2D))]
public class AnubisIllusionGate : MonoBehaviour, IInteractable
{
    [Header("연결")]
    [Tooltip("숨겨 둔 착시 퍼즐 묶음 (AnubisA5_Illusion, 처음엔 꺼 둠)")]
    [SerializeField] private GameObject illusionRoot;
    [SerializeField] private SobekIllusionBoard board;
    [Tooltip("나오면 돌아갈 곳 (제단 앞)")]
    [SerializeField] private Transform returnPoint;

    [Header("보상 / 안내")]
    [SerializeField] private string rewardItemId = AnubisItemIds.PathKey;
    [SerializeField] private string promptName = "길을 여는 자의 제단";
    [TextArea(1, 3)]
    [SerializeField] private string intro = "두아트의 갈림길. 신전을 돌려(Q E, 드래그) 끊어진 길이 맞닿는 자리를 찾자. 세 장치가 모두 필요하다.";

    [Header("연출")]
    [Range(0.1f, 1f)] [SerializeField] private float fadeTime = 0.4f;

    private readonly List<GameObject> hidden = new List<GameObject>();
    private AnubisAltarLock altarLock;
    private GameObject player;
    private bool inside;
    private bool busy;

    public bool IsSolved => ItemInventory.Instance != null && !string.IsNullOrEmpty(rewardItemId) && ItemInventory.Instance.Has(rewardItemId);

    private void Start()
    {
        altarLock = GetComponent<AnubisAltarLock>();
        if (illusionRoot == null || board == null) Debug.LogError($"[{name}] 착시 퍼즐(illusionRoot, board)이 연결되지 않음 -> Tools/Anubis/걷는 시험 1번 메뉴", this);
        if (illusionRoot != null) illusionRoot.SetActive(false);
    }

    // ================= IInteractable =================
    public string GetPrompt()
    {
        if (altarLock != null && altarLock.IsLocked) return $"E: {promptName} (봉인됨)";
        if (IsSolved) return $"E: {promptName} (통과함)";
        return $"E: {promptName} - 길을 여는 자의 갈림길";
    }

    public void Interact(GameObject who)
    {
        if (busy || inside || illusionRoot == null || board == null) return;
        if (altarLock != null && altarLock.IsLocked) { altarLock.NotifyLocked(); return; }
        if (IsSolved) { AnubisToast.Show("이미 갈림길을 건넜다.", 2f); return; }
        player = who;
        // 이 제단은 곧 꺼지므로 연출은 퍼즐 쪽(켜져 있는 오브젝트)에서 돌림
        var runner = illusionRoot.GetComponent<AnubisIllusionRunner>();
        if (runner == null) runner = illusionRoot.AddComponent<AnubisIllusionRunner>();
        busy = true;
        StartCoroutine(EnterRoutine(runner));
    }

    // ================= 들어가기 =================
    private IEnumerator EnterRoutine(AnubisIllusionRunner runner)
    {
        PlayerLock.Lock(this);
        var hud = AnubisTrialHud.Get(null);
        yield return hud.FadeCover(Color.black, fadeTime);

        HideTemple();
        illusionRoot.SetActive(true);
        if (board.IsCleared) board.ResetForRetry(); // 보상을 잃은 뒤 다시 들어온 경우
        PuzzleOverlayFocus.Enter(this); // 일시정지 메뉴가 Esc를 가져가지 않게
        inside = true;
        board.Cleared -= OnCleared;
        board.Cleared += OnCleared;
        PlayerLock.Unlock(this);
        runner.Begin(this);
        Debug.Log($"[AnubisIllusionGate] A5 착시 퍼즐 들어감 (신전 오브젝트 {hidden.Count}개 잠시 끔)", this);
        // 이 오브젝트는 꺼졌으므로 나머지는 runner가 이어서 (밝히기, 안내)
    }

    // 신전 쪽 맨 위 오브젝트를 끔. 매니저, UI, 이벤트 시스템, 힌트는 남김
    private void HideTemple()
    {
        hidden.Clear();
        Scene s = gameObject.scene;
        foreach (GameObject r in s.GetRootGameObjects())
        {
            if (r == illusionRoot || !r.activeSelf) continue;
            if (KeepOn(r)) continue;
            r.SetActive(false);
            hidden.Add(r);
        }
    }

    private static bool KeepOn(GameObject r)
    {
        if (r.GetComponentInChildren<GameManager>(true) != null) return true;
        if (r.GetComponentInChildren<ItemInventory>(true) != null) return true;
        if (r.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null) return true;
        if (r.GetComponent<AnimalHint>() != null || r.GetComponent<AnubisTrialHud>() != null) return true;
        if (r.GetComponent<Canvas>() != null && r.GetComponentInChildren<Camera>(true) == null) return true; // 화면 UI (토스트, 획득 팝업)
        return false;
    }

    private void OnCleared(SobekIllusionBoard b)
    {
        Debug.Log("[AnubisIllusionGate] A5 풀림 -> 보상 후 신전으로", this);
        var runner = illusionRoot.GetComponent<AnubisIllusionRunner>();
        if (runner != null) runner.Finish(true);
    }

    // runner가 부름: 퍼즐을 끄고 신전을 다시 켬
    public IEnumerator ExitRoutine(bool solved)
    {
        var hud = AnubisTrialHud.Get(null);
        yield return hud.FadeCover(Color.black, fadeTime);
        board.Cleared -= OnCleared;
        GameAudio.StopMusic(1.2f); // [추가] 신전으로 돌아오면 음악 끄기 (신전은 원래 음악 없음)
        SobekHud.Get(null).Hide(); // 착시 판 안내창 닫기
        PuzzleOverlayFocus.Exit(this);
        // 퍼즐 카메라(MainCamera)를 먼저 꺼야 신전 카메라가 Camera.main이 됨
        // (이 줄 뒤로는 yield가 없으므로 runner가 꺼져도 끝까지 실행됨)
        illusionRoot.SetActive(false);
        foreach (GameObject g in hidden) if (g != null) g.SetActive(true);
        hidden.Clear();
        inside = false;
        busy = false;
        if (player != null && returnPoint != null)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.linearVelocity = Vector2.zero; rb.position = returnPoint.position; }
            player.transform.position = new Vector3(returnPoint.position.x, returnPoint.position.y, player.transform.position.z);
            var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : null;
            if (follow != null) follow.SnapToTarget();
        }
        if (hud != null) hud.StartCoroutine(hud.FadeCover(new Color(0f, 0f, 0f, 0f), fadeTime));
        // 보상: 획득 팝업 (팝업이 아이템 지급까지 함)
        if (solved && ItemInventory.Instance != null && !ItemInventory.Instance.Has(rewardItemId))
            ItemPopup.Grant(rewardItemId);
    }

    public string Intro => intro;
    public bool Inside => inside;

#if UNITY_EDITOR
    public void EditorSetup(GameObject rootObj, SobekIllusionBoard b, Transform back)
    {
        illusionRoot = rootObj;
        board = b;
        returnPoint = back;
    }
#endif
}

// [추가] 착시 퍼즐 묶음에 붙어 돌아가는 연출 (제단 쪽 오브젝트가 꺼져 있어도 계속 돎)
public class AnubisIllusionRunner : MonoBehaviour
{
    public const string MusicName = "bgm_anubis_duat"; // [추가] Resources/Audio (Tools/AnubisArt/anubis_duat_bgm.py)

    private AnubisIllusionGate gate;
    private bool leaving;

    public void Begin(AnubisIllusionGate g)
    {
        gate = g;
        leaving = false;
        // [추가] 신전 카메라(소리 듣는 귀 AudioListener)가 꺼져 있으므로 퍼즐 카메라에 귀를 달아 줌 -> 음악, 효과음이 들림
        Camera cam = GetComponentInChildren<Camera>(true);
        if (cam != null && cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        StartCoroutine(BeginRoutine());
    }

    private IEnumerator BeginRoutine()
    {
        var hud = AnubisTrialHud.Get(null);
        hud.Hide();
        GameAudio.Music(MusicName, 1.5f); // [추가] 두아트의 갈림길 배경음악
        yield return hud.FadeCover(new Color(0f, 0f, 0f, 0f), 0.4f);
        if (gate != null) AnubisToast.Show(gate.Intro + "\nEsc: 신전으로 돌아가기 (진행은 남음)", 6f);
    }

    public void Finish(bool solved)
    {
        if (leaving || gate == null) return;
        leaving = true;
        StartCoroutine(FinishRoutine(solved));
    }

    private IEnumerator FinishRoutine(bool solved)
    {
        if (solved)
        {
            AnubisToast.Show("갈림길이 하나의 길로 이어졌다. 길을 여는 자가 문을 열어 준다.", 3f);
            yield return new WaitForSeconds(2f);
        }
        AnubisIllusionGate g = gate;
        yield return g.ExitRoutine(solved); // 마지막에 이 오브젝트가 꺼짐
    }

    private void Update()
    {
        if (leaving || gate == null || !gate.Inside) return;
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Debug.Log("[AnubisIllusionGate] Esc -> 신전으로");
            Finish(false);
        }
    }
}
