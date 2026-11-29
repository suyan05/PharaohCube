using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [추가] 방 동물의 단계별 힌트 (레이튼 교수 힌트 코인 방식)
// - 퍼즐을 푸는 중 H: 1단계(방향) -> 2단계(첫 수) -> 3단계(거의 정답). 3단계 뒤로는 3단계를 다시 보여 줌
// - 한동안 아무 입력이 없으면 "H: 힌트" 안내를 한 번 띄움
// - 실패가 쌓이면(autoOpenAfterFails) 다음 단계 힌트를 자동으로 보여 줌 (아누비스용)
// - 동물은 말하지 않음: 첫 줄은 동물의 행동, 둘째 줄부터 케프리의 해석
// 붙이는 곳: 없어도 됨. 씬에 힌트 줄 퍼즐이 있으면 실행 중에 스스로 생김 (방 이름으로 동물을 고름)
//           직접 붙이면(Managers 등) 그 설정을 그대로 씀
public class AnimalHint : MonoBehaviour
{
    private static event Action<string> OnFail;

    // 퍼즐이 실패했을 때 부름 (아누비스 아밋, 소베크 막힘, 바스테트 틀림 등)
    public static void ReportFail(string key)
    {
        Debug.Log($"[AnimalHint] 실패 보고: {key}");
        OnFail?.Invoke(key);
    }

    [Header("동물")]
    [Tooltip("힌트 상자 제목에 쓰는 이름 (예: 악어, 고양이, 자칼)")]
    [SerializeField] private string animalName = "악어";
    [Tooltip("힌트 첫 줄: 동물의 행동 (단계별 3줄, 비우면 생략)")]
    [SerializeField] private string[] animalActions =
    {
        "악어가 물 위로 눈만 내밀고 쳐다본다.",
        "악어가 꼬리로 한쪽 물을 철썩 친다.",
        "악어가 입을 벌려 한곳을 가리킨다.",
    };
    [Tooltip("힌트를 보여 줄 때 소리 (비우면 기본 소리)")]
    [SerializeField] private string sfx = "sfx_discover";

    [Header("타이밍")]
    [Tooltip("아무 입력이 없을 때 H 안내를 띄우기까지 (초, 0이면 안 띄움)")]
    [Range(0f, 180f)] [SerializeField] private float idleNudgeSeconds = 60f;
    [Tooltip("같은 퍼즐에서 실패가 이만큼 쌓이면 다음 힌트를 자동으로 보여 줌 (0이면 끔)")]
    [Range(0, 5)] [SerializeField] private int autoOpenAfterFails = 0;
    [Tooltip("힌트 상자가 떠 있는 시간 (초)")]
    [Range(3f, 20f)] [SerializeField] private float messageSeconds = 9f;

    [Header("UI")]
    [Tooltip("한글 TMP 폰트 (MonoplexKR-Regular SDF). 비우면 TMP 기본 폰트")]
    [SerializeField] private TMP_FontAsset font;

    // 상태
    private readonly List<IAnimalHintSource> sources = new List<IAnimalHintSource>();
    private IAnimalHintSource current;
    private string currentKey;
    private int nextStage;      // 다음에 H를 누르면 보여 줄 단계 (0~2)
    private int fails;
    private float idleTimer;
    private bool nudged;
    private float nextScan;

    // UI
    private GameObject box;
    private TextMeshProUGUI title, body;
    private GameObject nudgeBox;
    private Coroutine hideRoutine, nudgeRoutine;

    public int StageCount => 3;

    // ================= 자동 생성 =================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AutoCreate();
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode m) => AutoCreate();

    private static void AutoCreate()
    {
        if (FindFirstObjectByType<AnimalHint>(FindObjectsInactive.Include) != null) return;
        string room = null;
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(mb is IAnimalHintSource)) continue;
            string t = mb.GetType().Name;
            room = t.StartsWith("Sobek") ? "Sobek" : t.StartsWith("Bastet") ? "Bastet" : t.StartsWith("Anubis") ? "Anubis" : null;
            if (room != null) break;
        }
        if (room == null) return; // 힌트 줄 퍼즐이 없는 씬

        var go = new GameObject("AnimalHint (자동)");
        var h = go.AddComponent<AnimalHint>();
        switch (room)
        {
            case "Bastet":
                h.Configure("고양이", new[] { "고양이가 귀를 쫑긋 세우고 쳐다본다.", "고양이가 한곳으로 꼬리를 흔든다.", "고양이가 앞발로 바닥을 톡톡 친다." }, "sfx_cat_meow", 0);
                break;
            case "Anubis":
                h.Configure("자칼", new[] { "자칼이 고개를 들어 귀를 세운다.", "자칼이 코를 바닥에 대고 냄새를 맡는다.", "자칼이 몇 걸음 앞서 걷다가 돌아본다." }, "sfx_discover", 2);
                break;
            default:
                h.Configure("악어", null, "sfx_discover", 0); // 기본 문구 그대로
                break;
        }
        Debug.Log($"[AnimalHint] {room} 씬이라 힌트 동물을 자동으로 만듦 (직접 붙이면 그 설정을 씀)");
    }

    // 자동 생성 때 설정 (actions가 null이면 기본값 유지)
    public void Configure(string animal, string[] actions, string sound, int autoFails)
    {
        animalName = animal;
        if (actions != null) animalActions = actions;
        sfx = sound;
        autoOpenAfterFails = autoFails;
    }

    private void Start()
    {
        if (font == null) // 씬 안의 한글 글자에서 폰트를 빌려 씀
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != null && t.font.name.Contains("KR")) { font = t.font; break; }
        BuildUI();
    }

    private void OnEnable() => OnFail += HandleFail;
    private void OnDisable() => OnFail -= HandleFail;

    // ================= 퍼즐 찾기 =================
    private void Scan()
    {
        sources.Clear();
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (mb is IAnimalHintSource s) sources.Add(s);
        Debug.Log($"[AnimalHint] 힌트 줄 퍼즐 {sources.Count}개 찾음", this);
    }

    private IAnimalHintSource FindActive()
    {
        for (int i = 0; i < sources.Count; i++)
        {
            var mb = sources[i] as MonoBehaviour;
            if (mb == null) continue; // 지워진 오브젝트
            if (mb.isActiveAndEnabled && sources[i].HintActive) return sources[i];
        }
        return null;
    }

    // ================= 입력 =================
    private void Update()
    {
        // 처음 한 번 찾고, 하나도 없을 때만 5초마다 다시 찾음 (매 프레임 Find 하지 않게)
        if (Time.unscaledTime >= nextScan && (sources.Count == 0 || nextScan == 0f))
        {
            nextScan = Time.unscaledTime + 5f;
            Scan();
        }
        IAnimalHintSource active = FindActive();

        if (active != current || (active != null && active.HintKey != currentKey))
        {
            current = active;
            currentKey = active?.HintKey;
            nextStage = 0;
            fails = 0;
            idleTimer = 0f;
            nudged = false;
            Hide();
        }
        if (current == null || box == null) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool anyInput = (kb != null && kb.anyKey.wasPressedThisFrame) || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));

        if (kb != null && kb.hKey.wasPressedThisFrame && !Cine.Running) // 연출 중에는 막음
        {
            ShowNext("H 키");
            return;
        }

        if (anyInput) { idleTimer = 0f; return; }
        if (idleNudgeSeconds <= 0f || nudged) return;
        idleTimer += Time.unscaledDeltaTime;
        if (idleTimer >= idleNudgeSeconds)
        {
            nudged = true;
            ShowNudge();
        }
    }

    private void HandleFail(string key)
    {
        if (current == null || key != currentKey) return;
        fails++;
        if (autoOpenAfterFails > 0 && fails >= autoOpenAfterFails)
        {
            fails = 0;
            ShowNext($"실패 {autoOpenAfterFails}번");
        }
    }

    // ================= 보여 주기 =================
    private void ShowNext(string reason)
    {
        int stage = nextStage;
        string text = null;
        for (int s = stage; s >= 0 && string.IsNullOrEmpty(text); s--) text = current.GetHint(s); // 없는 단계면 앞 단계
        if (string.IsNullOrEmpty(text))
        {
            AnubisToast.Show($"{animalName}도 고개를 갸웃한다. 이번엔 스스로 찾아보자.", 2.5f);
            return;
        }

        string action = animalActions != null && stage < animalActions.Length ? animalActions[stage] : "";
        title.text = $"{animalName}의 힌트 {stage + 1}/{StageCount}";
        body.text = string.IsNullOrEmpty(action) ? text : $"<i><color=#C9B48A>{action}</color></i>\n{text}";
        box.SetActive(true);
        if (nudgeBox != null) nudgeBox.SetActive(false);
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideAfter(box, messageSeconds));
        GameAudio.Play(string.IsNullOrEmpty(sfx) ? "sfx_discover" : sfx, 0.6f);

        Debug.Log($"[AnimalHint] {currentKey} 힌트 {stage + 1}단계 ({reason}): {text}", this);
        nextStage = Mathf.Min(stage + 1, StageCount - 1);
        idleTimer = 0f;
    }

    private void ShowNudge()
    {
        if (nudgeBox == null || box.activeSelf) return;
        nudgeBox.SetActive(true);
        if (nudgeRoutine != null) StopCoroutine(nudgeRoutine);
        nudgeRoutine = StartCoroutine(HideAfter(nudgeBox, 5f));
        Debug.Log($"[AnimalHint] {currentKey}: {idleNudgeSeconds}초 동안 입력 없음 -> H 안내", this);
    }

    private void Hide()
    {
        if (box != null) box.SetActive(false);
        if (nudgeBox != null) nudgeBox.SetActive(false);
    }

    private IEnumerator HideAfter(GameObject go, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        go.SetActive(false);
    }

    // ================= UI (코드로 생성) =================
    private void BuildUI()
    {
        var canvasGo = new GameObject("AnimalHint_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.layer = 5;
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 57; // 안내(55) 위, 양피지 창(60) 아래
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 힌트 상자: 화면 아래 가운데
        box = Panel(canvasGo.transform, "HintBox", new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1100f, 190f), new Color(0.09f, 0.06f, 0.03f, 0.92f));
        title = Label(box.transform, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -52f), new Vector2(-28f, -12f), 26, new Color(1f, 0.82f, 0.45f));
        title.alignment = TextAlignmentOptions.Left;
        body = Label(box.transform, "Body", Vector2.zero, new Vector2(1f, 1f), new Vector2(28f, 14f), new Vector2(-28f, -56f), 25, new Color(0.96f, 0.91f, 0.78f));
        body.alignment = TextAlignmentOptions.TopLeft;
        box.SetActive(false);

        // 안내 꼬리표: 오른쪽 아래
        nudgeBox = Panel(canvasGo.transform, "HintNudge", new Vector2(1f, 0f), new Vector2(-190f, 70f), new Vector2(340f, 56f), new Color(0.09f, 0.06f, 0.03f, 0.85f));
        var n = Label(nudgeBox.transform, "Text", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24, new Color(1f, 0.82f, 0.45f));
        n.text = $"H - {animalName}에게 힌트 보기";
        n.alignment = TextAlignmentOptions.Center;
        nudgeBox.SetActive(false);
    }

    private static GameObject Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    private TextMeshProUGUI Label(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    // ================= 테스트 =================
    [ContextMenu("지금 퍼즐 힌트 다음 단계 보기 (Play 중)")]
    private void TestShow()
    {
        if (!Application.isPlaying) return;
        if (current == null) { Debug.Log("[AnimalHint] 지금 풀고 있는 퍼즐이 없음", this); return; }
        ShowNext("테스트");
    }
}
