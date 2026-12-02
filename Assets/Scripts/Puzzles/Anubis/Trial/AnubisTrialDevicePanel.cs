using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// [추가] 걷는 시험 판 안의 장치(마우스 퍼즐) 창 - 판 위에서 장치 칸을 보고 E (또는 부딪히기)
//   1 네 아들 원판 (A1)   : 방위마다 호루스의 네 아들을 맞춤 -> 받침 그림이 드러나고 단지를 밀 수 있게 됨
//   2 기록 조각 (A2, 메인) : 앞 조각과 뒤 조각을 눌러 짝을 맞춤 -> 망자의 기록(지은 죄)이 읽힘
//   3 토트의 저울 (A3, 메인): 추를 접시에 올려 달아 봄 (횟수 제한) -> 어느 추가 몇 kg인지 알아내는 단서
//   4 별자리 고리 (A4, 메인): 이어진 고리 셋을 돌려 별을 맞춤 -> 잠든 자칼이 깨어나 길을 보여 주기 시작
//   [추가] 5 밤의 시간 원판 (라 방식) : 단서 비석으로 추론한 순서대로 둘레의 그림 6개를 누름
//   [추가] 6 가문의 별 (호루스 방식)   : 가문 관계 단서로 추론한 순서대로 별 5개를 이음
//   [추가] 7 카르투시 (토트 방식)      : 망자의 이름(상형문자)을 보여 줌. 자칼 머리가 바라보는 쪽부터 읽음
// - 창은 실행 중 코드로 만듦 (Canvas Scaler 1920x1080, 가운데 고정). 열려 있는 동안 플레이어 이동 잠금
// - 닫기: 창의 "닫기" 버튼 또는 X 키 / 마우스 오른쪽 버튼
// - 특수 기호 없이 글자와 - , o 만 씀
public class AnubisTrialDevicePanel : MonoBehaviour
{
    private static AnubisTrialDevicePanel instance;

    private TMP_FontAsset font;
    private GameObject root;
    private TextMeshProUGUI title;
    private TextMeshProUGUI info;
    private TextMeshProUGUI status;
    private RectTransform body;
    private Action onClose;
    private bool open;

    public static bool IsOpen => instance != null && instance.open;
    // 창을 닫은 프레임 (그 X 키로 시험까지 나가지 않게)
    public static int ClosedFrame { get; private set; } = -1;

    public static AnubisTrialDevicePanel Get(TMP_FontAsset font)
    {
        if (instance != null) return instance;
        var go = new GameObject("AnubisTrialDevicePanel");
        instance = go.AddComponent<AnubisTrialDevicePanel>();
        instance.font = font;
        instance.Build();
        return instance;
    }

    // ================= 창 만들기 =================
    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<CanvasFitWhole>(); // [추가] 가로로 긴 화면에서도 창이 잘리지 않게
        gameObject.AddComponent<GraphicRaycaster>();

        root = new GameObject("Root");
        root.transform.SetParent(transform, false);
        var dim = root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        Stretch((RectTransform)root.transform);

        var panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.09f, 0.07f, 0.97f);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); // 가운데 고정
        prt.sizeDelta = new Vector2(1180f, 720f);

        title = Text(panel.transform, "Title", 40f, TextAlignmentOptions.Center, new Vector2(0f, 310f), new Vector2(1100f, 60f));
        title.color = new Color(1f, 0.85f, 0.45f);
        info = Text(panel.transform, "Info", 24f, TextAlignmentOptions.Center, new Vector2(0f, 245f), new Vector2(1100f, 70f));
        status = Text(panel.transform, "Status", 26f, TextAlignmentOptions.Center, new Vector2(0f, -255f), new Vector2(1100f, 60f));
        status.color = new Color(1f, 0.9f, 0.7f);

        var b = new GameObject("Body");
        b.transform.SetParent(panel.transform, false);
        body = b.AddComponent<RectTransform>();
        body.anchorMin = body.anchorMax = new Vector2(0.5f, 0.5f);
        body.sizeDelta = new Vector2(1100f, 420f);
        body.anchoredPosition = new Vector2(0f, 0f);

        Button(panel.transform, "닫기 (X)", new Vector2(470f, -315f), new Vector2(190f, 56f), Close);
        root.SetActive(false);
        EnsureEventSystem();
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (시험 장치)");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private TextMeshProUGUI Text(Transform parent, string n, float size, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = new Color(1f, 0.95f, 0.85f);
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return t;
    }

    private Button Button(Transform parent, string label, Vector2 pos, Vector2 size, Action click)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.36f, 0.26f, 0.14f);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.55f, 0.42f, 0.22f);
        colors.pressedColor = new Color(0.75f, 0.58f, 0.3f);
        colors.disabledColor = new Color(0.2f, 0.18f, 0.16f);
        btn.colors = colors;
        btn.onClick.AddListener(() => { GameAudio.Play("sfx_th_paper", 0.4f); click?.Invoke(); });
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = Text(go.transform, "Label", 24f, TextAlignmentOptions.Center, Vector2.zero, size);
        t.text = label;
        return btn;
    }

    private static void SetLabel(Button b, string text, Color? col = null)
    {
        var t = b.GetComponentInChildren<TextMeshProUGUI>();
        if (t != null) t.text = text;
        if (col.HasValue) b.GetComponent<Image>().color = col.Value;
    }

    private void Begin(string head, string desc, Action closed)
    {
        foreach (Transform c in body) Destroy(c.gameObject);
        title.text = head;
        info.text = desc;
        status.text = "";
        onClose = closed;
        open = true;
        root.SetActive(true);
        PlayerLock.Lock(this);
        GameAudio.Play("sfx_th_chime", 0.5f, 1.1f);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        ClosedFrame = Time.frameCount;
        root.SetActive(false);
        PlayerLock.Unlock(this);
        Action c = onClose;
        onClose = null;
        c?.Invoke();
    }

    private void Update()
    {
        if (!open) return;
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if ((kb != null && kb.xKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)) Close();
    }

    private void OnDestroy()
    {
        if (open) PlayerLock.Unlock(this);
        if (instance == this) instance = null;
    }

    // ================= 1) 네 아들 원판 =================
    private static readonly string[] Sons = { "하피\n개코원숭이", "두아무테프\n자칼", "임세티\n사람", "케베세누에프\n매" };
    private static readonly string[] Dirs = { "북", "동", "남", "서" };

    // 정답: 북 하피, 동 두아무테프, 남 임세티, 서 케베세누에프
    public void OpenSons(int seed, Action solved, Action closed)
    {
        Begin("네 아들의 원판", "카노푸스 단지를 지키는 호루스의 네 아들. 방위마다 맞는 아들을 놓아 원판의 봉인을 풀어라.\n(양피지와 비석에 단서가 있다 - 눌러서 바꾸기)", closed);
        var rnd = new System.Random(seed);
        int[] pick = { 0, 1, 2, 3 };
        do
        {
            for (int i = 3; i > 0; i--) { int j = rnd.Next(i + 1); (pick[i], pick[j]) = (pick[j], pick[i]); }
        } while (pick[0] == 0 && pick[1] == 1 && pick[2] == 2 && pick[3] == 3);

        Vector2[] spots = { new Vector2(0f, 150f), new Vector2(300f, 0f), new Vector2(0f, -150f), new Vector2(-300f, 0f) };
        var buttons = new Button[4];
        for (int d = 0; d < 4; d++)
        {
            int dir = d;
            Text(body, "Dir" + d, 26f, TextAlignmentOptions.Center, spots[d] + new Vector2(0f, 70f), new Vector2(200f, 36f)).text = Dirs[d];
            buttons[d] = Button(body, Sons[pick[d]], spots[d], new Vector2(250f, 90f), () =>
            {
                pick[dir] = (pick[dir] + 1) % 4;
                SetLabel(buttons[dir], Sons[pick[dir]]);
            });
        }
        Text(body, "Center", 30f, TextAlignmentOptions.Center, Vector2.zero, new Vector2(200f, 60f)).text = "원판";
        Button(body, "봉인 풀기", new Vector2(0f, -230f), new Vector2(260f, 60f), () =>
        {
            int ok = 0;
            for (int i = 0; i < 4; i++) if (pick[i] == i) ok++;
            if (ok == 4)
            {
                status.text = "원판이 돌아가며 받침에 단지의 그림이 떠오른다!";
                GameAudio.Play("sfx_puzzle_solved", 0.7f);
                Debug.Log("[AnubisTrialDevice] 네 아들 원판 풀림");
                solved?.Invoke();
                Invoke(nameof(Close), 1.2f);
            }
            else
            {
                status.text = "원판이 꿈쩍하지 않는다.";
                GameAudio.Play("sfx_th_wrong", 0.5f);
                Debug.Log($"[AnubisTrialDevice] 네 아들 원판 틀림 (맞은 방위 {ok}/4)");
            }
        });
    }

    // ================= 2) 기록 조각 =================
    public void OpenRecord(int[] sins, int seed, Action<int> joined, Action solved, Action closed)
    {
        Begin("망자의 기록 조각", "찢어진 기록의 앞 조각과 뒤 조각을 차례로 눌러 짝을 맞춰라.\n맞춘 죄가 망자의 기록이 된다. 기록에 없는 죄도 섞여 있다.", closed);
        var rnd = new System.Random(seed);
        var sinSet = new HashSet<int>(sins);
        var decoys = new List<int>();
        for (int d = 0; d < AnubisConfessions.Count; d++) if (!sinSet.Contains(d)) decoys.Add(d);
        for (int i = decoys.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (decoys[i], decoys[j]) = (decoys[j], decoys[i]); }
        var deeds = new List<int>(sins);
        deeds.Add(decoys[0]);
        deeds.Add(decoys[1]);
        var lefts = new List<int>(deeds);
        var rights = new List<int>(deeds);
        Shuffle(lefts, rnd);
        Shuffle(rights, rnd);

        int selected = -1;
        Button selectedBtn = null;
        int found = 0;
        var foundSet = new HashSet<int>();
        var record = Text(body, "Record", 24f, TextAlignmentOptions.TopLeft, new Vector2(390f, 0f), new Vector2(300f, 400f));
        Action refresh = () =>
        {
            var sb = new StringBuilder("<b>기록</b>\n");
            foreach (int d in sins) if (foundSet.Contains(d)) sb.Append("- ").Append(AnubisConfessions.Deeds[d, 0]).Append('\n');
            sb.Append($"\n{found} / {sins.Length}");
            record.text = sb.ToString();
        };
        refresh();

        var leftBtns = new Dictionary<int, Button>();
        var rightBtns = new Dictionary<int, Button>();
        for (int i = 0; i < lefts.Count; i++)
        {
            int deed = lefts[i];
            Button b = null;
            b = Button(body, AnubisConfessions.Halves[deed, 0], new Vector2(-360f, 165f - i * 56f), new Vector2(260f, 48f), () =>
            {
                if (selectedBtn != null) selectedBtn.GetComponent<Image>().color = new Color(0.36f, 0.26f, 0.14f);
                selected = deed;
                selectedBtn = b;
                b.GetComponent<Image>().color = new Color(0.7f, 0.5f, 0.2f);
            });
            leftBtns[deed] = b;
        }
        for (int i = 0; i < rights.Count; i++)
        {
            int deed = rights[i];
            Button b = null;
            b = Button(body, AnubisConfessions.Halves[deed, 1], new Vector2(-40f, 165f - i * 56f), new Vector2(260f, 48f), () =>
            {
                if (selected < 0) { status.text = "먼저 왼쪽 앞 조각을 눌러라."; return; }
                if (selected != deed)
                {
                    status.text = "조각의 찢어진 자리가 맞지 않는다.";
                    GameAudio.Play("sfx_th_wrong", 0.4f);
                    return;
                }
                leftBtns[deed].interactable = false;
                b.interactable = false;
                selectedBtn = null;
                selected = -1;
                if (sinSet.Contains(deed))
                {
                    foundSet.Add(deed);
                    found++;
                    status.text = $"\"{AnubisConfessions.Halves[deed, 0]} {AnubisConfessions.Halves[deed, 1]}\" - 기록에 새겨졌다.";
                    joined?.Invoke(deed);
                    refresh();
                    if (found >= sins.Length)
                    {
                        status.text = "기록이 모두 맞춰졌다. 이제 바닥의 고백을 읽을 수 있다.";
                        GameAudio.Play("sfx_puzzle_solved", 0.7f);
                        Debug.Log("[AnubisTrialDevice] 기록 조각 모두 맞춤");
                        solved?.Invoke();
                        Invoke(nameof(Close), 1.4f);
                    }
                }
                else
                {
                    status.text = $"\"{AnubisConfessions.Halves[deed, 0]} {AnubisConfessions.Halves[deed, 1]}\" - 이 죄는 망자의 기록이 아니다. 조각이 재가 되어 흩어진다.";
                    GameAudio.Play("sfx_sand_collapse", 0.4f);
                }
            });
            rightBtns[deed] = b;
        }
        Text(body, "HL", 22f, TextAlignmentOptions.Center, new Vector2(-360f, 205f), new Vector2(260f, 30f)).text = "앞 조각";
        Text(body, "HR", 22f, TextAlignmentOptions.Center, new Vector2(-40f, 205f), new Vector2(260f, 30f)).text = "뒤 조각";
    }

    private static void Shuffle<T>(List<T> list, System.Random rnd)
    {
        for (int i = list.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
    }

    // ================= 3) 토트의 저울 =================
    // names = 추 이름, weights = 실제 무게(숨김), uses = 남은 횟수 (달 때마다 useOne 호출)
    public void OpenWeigh(string[] names, int[] weights, Func<int> usesLeft, Action useOne, Action closed)
    {
        Begin("토트의 저울", "추를 왼쪽, 오른쪽 접시에 올리고 '달기'. 어느 쪽이 무거운지만 알려 준다.\n추의 무게는 모두 다르다. 남은 횟수를 아껴 써라.", closed);
        int n = names.Length;
        var side = new int[n]; // 0 없음, 1 왼쪽, 2 오른쪽
        var btns = new Button[n];
        var log = Text(body, "Log", 22f, TextAlignmentOptions.TopLeft, new Vector2(330f, -10f), new Vector2(420f, 380f));
        var logLines = new List<string>();
        Action refresh = () =>
        {
            var sb = new StringBuilder($"<b>남은 횟수: {usesLeft()}</b>\n");
            foreach (string l in logLines) sb.Append(l).Append('\n');
            log.text = sb.ToString();
        };
        for (int i = 0; i < n; i++)
        {
            int k = i;
            btns[i] = Button(body, names[i] + "\n(접시 밖)", new Vector2(-380f + (i % 2) * 230f, 120f - (i / 2) * 110f), new Vector2(210f, 90f), () =>
            {
                side[k] = (side[k] + 1) % 3;
                string where = side[k] == 0 ? "(접시 밖)" : (side[k] == 1 ? "(왼쪽 접시)" : "(오른쪽 접시)");
                Color col = side[k] == 0 ? new Color(0.36f, 0.26f, 0.14f) : (side[k] == 1 ? new Color(0.25f, 0.4f, 0.6f) : new Color(0.6f, 0.3f, 0.25f));
                SetLabel(btns[k], names[k] + "\n" + where, col);
            });
        }
        Button(body, "달기", new Vector2(-265f, -150f), new Vector2(260f, 60f), () =>
        {
            if (usesLeft() <= 0) { status.text = "저울이 더 움직이지 않는다. (다시 들어오면 횟수가 채워진다)"; return; }
            int l = 0, r = 0;
            var ln = new List<string>();
            var rn = new List<string>();
            for (int i = 0; i < n; i++)
            {
                if (side[i] == 1) { l += weights[i]; ln.Add(names[i]); }
                if (side[i] == 2) { r += weights[i]; rn.Add(names[i]); }
            }
            if (ln.Count == 0 || rn.Count == 0) { status.text = "양쪽 접시에 추를 하나 이상 올려라."; return; }
            useOne?.Invoke();
            string res = l > r ? "왼쪽이 무겁다" : (l < r ? "오른쪽이 무겁다" : "수평");
            logLines.Add($"- {string.Join("+", ln)}  vs  {string.Join("+", rn)} : {res}");
            status.text = res;
            GameAudio.Play("sfx_th_stone", 0.5f, l == r ? 1f : 0.8f);
            Debug.Log($"[AnubisTrialDevice] 토트의 저울: {string.Join("+", ln)}({l}) vs {string.Join("+", rn)}({r}) -> {res}");
            refresh();
        });
        refresh();
    }

    // ================= 4) 별자리 고리 =================
    // 첫째 버튼 = 고리 1, 2를 함께 / 둘째 = 고리 2, 3을 함께 / 셋째 = 고리 3만 한 칸씩 돌림. 세 별이 모두 맨 앞 [ ] 칸에 오면 풀림
    public void OpenStars(int seed, Action solved, Action closed)
    {
        Begin("사흐의 별자리 고리", "오시리스의 별 사흐가 길잡이 자칼을 깨운다. 고리 셋의 별(o)을 모두 맨 앞 칸 [ ]으로 돌려라.\n고리는 서로 이어져 있어 함께 돈다.", closed);
        var rnd = new System.Random(seed);
        int[] p = new int[3];
        do { for (int i = 0; i < 3; i++) p[i] = rnd.Next(8); } while (p[0] == 0 && p[1] == 0 && p[2] == 0);
        var rows = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            rows[i] = Text(body, "Ring" + i, 34f, TextAlignmentOptions.Left, new Vector2(-120f, 130f - i * 80f), new Vector2(760f, 60f));
            rows[i].raycastTarget = false;
        }
        bool done = false;
        Action draw = () =>
        {
            string[] names = { "첫째 고리", "둘째 고리", "셋째 고리" };
            for (int i = 0; i < 3; i++)
            {
                var sb = new StringBuilder(names[i]).Append("   ");
                for (int c = 0; c < 8; c++)
                {
                    string mark = p[i] == c ? "o" : "-";
                    sb.Append(c == 0 ? $"<color=#FFD27A>[{mark}]</color>" : $" {mark} ").Append(' ');
                }
                rows[i].text = sb.ToString();
            }
        };
        Action check = () =>
        {
            if (done || p[0] != 0 || p[1] != 0 || p[2] != 0) return;
            done = true;
            status.text = "별이 한 줄로 섰다. 어둠 속에서 자칼이 눈을 뜬다!";
            GameAudio.Play("sfx_puzzle_solved", 0.7f);
            Debug.Log("[AnubisTrialDevice] 별자리 고리 풀림");
            solved?.Invoke();
            Invoke(nameof(Close), 1.2f);
        };
        Button(body, "첫째 + 둘째 돌리기", new Vector2(-330f, -150f), new Vector2(300f, 60f), () => { if (done) return; p[0] = (p[0] + 1) % 8; p[1] = (p[1] + 1) % 8; draw(); check(); });
        Button(body, "둘째 + 셋째 돌리기", new Vector2(0f, -150f), new Vector2(300f, 60f), () => { if (done) return; p[1] = (p[1] + 1) % 8; p[2] = (p[2] + 1) % 8; draw(); check(); });
        Button(body, "셋째 돌리기", new Vector2(330f, -150f), new Vector2(300f, 60f), () => { if (done) return; p[2] = (p[2] + 1) % 8; draw(); check(); });
        draw();
    }

    // ================= [추가] 그림 칸 (아이콘 + 이름) =================
    private Image Icon(Transform parent, Sprite sprite, Vector2 pos, float size)
    {
        var go = new GameObject("Icon");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (sprite == null) img.color = new Color(0.6f, 0.5f, 0.3f);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
        return img;
    }

    // 순서 입력 공통: 누른 순서를 아래 칸에 쌓고, 다 차면 정답 확인
    private void OrderInput(string[] names, Sprite[] icons, Vector2[] pos, float iconSize, int[] answer, string okText, Action solved, Action wrong)
    {
        int n = answer != null ? answer.Length : 0;
        var picked = new List<int>();
        var slots = new Image[n];
        for (int i = 0; i < n; i++)
        {
            var slotBg = Icon(body, null, new Vector2((i - (n - 1) * 0.5f) * 92f, -205f), 80f);
            slotBg.color = new Color(0.25f, 0.2f, 0.15f);
            slots[i] = Icon(body, null, new Vector2((i - (n - 1) * 0.5f) * 92f, -205f), 70f);
            slots[i].enabled = false;
        }
        bool done = false;
        var buttons = new List<Button>();
        Action redraw = () =>
        {
            for (int i = 0; i < n; i++)
            {
                slots[i].enabled = i < picked.Count;
                if (i < picked.Count) { slots[i].sprite = icons != null && picked[i] < icons.Length ? icons[picked[i]] : null; slots[i].color = Color.white; }
            }
            for (int b = 0; b < buttons.Count; b++) buttons[b].interactable = !done && !picked.Contains(b);
            status.text = picked.Count == 0 ? $"{n}개를 순서대로 누르자. 잘못 눌렀으면 '처음부터'." : $"{picked.Count} / {n}";
        };
        for (int i = 0; i < names.Length; i++)
        {
            int k = i;
            Vector2 p = pos[i];
            if (icons != null && k < icons.Length) Icon(body, icons[k], p + new Vector2(0f, 28f), iconSize);
            var btn = Button(body, names[k], p + new Vector2(0f, -iconSize * 0.5f), new Vector2(190f, 44f), () =>
            {
                if (done || picked.Contains(k) || picked.Count >= n) return;
                picked.Add(k);
                GameAudio.Play("sfx_blip_mid", 0.5f, 0.9f + 0.05f * picked.Count);
                if (picked.Count == n)
                {
                    bool ok = true;
                    for (int j = 0; j < n; j++) if (picked[j] != answer[j]) { ok = false; break; }
                    Debug.Log($"[AnubisTrialDevice] 입력 {string.Join(",", picked)} / 정답 {string.Join(",", answer)} -> {(ok ? "맞음" : "틀림")}");
                    if (ok)
                    {
                        done = true;
                        redraw();
                        status.text = okText;
                        GameAudio.Play("sfx_puzzle_solved", 0.7f);
                        solved?.Invoke();
                        Invoke(nameof(Close), 1.4f);
                        return;
                    }
                    GameAudio.Play("sfx_th_wrong", 0.6f);
                    picked.Clear();
                    redraw();
                    status.text = "<color=#FF8A7A>순서가 틀렸다. 처음부터 다시.</color>";
                    wrong?.Invoke();
                    return;
                }
                redraw();
            });
            buttons.Add(btn);
        }
        Button(body, "처음부터", new Vector2(-470f, -205f), new Vector2(150f, 50f), () => { if (done) return; picked.Clear(); redraw(); });
        redraw();
    }

    // ================= [추가] 5) 밤의 시간 원판 (라 방식) =================
    public void OpenHours(string[] names, Sprite[] icons, int[] answer, Action solved, Action wrong, Action closed)
    {
        Begin("밤의 시간 원판", "태양의 배가 두아트의 문을 하나씩 지난다. 비석의 단서로 배에 오르는 순서를 알아내\n첫째 시간부터 차례로 누르자. 여섯을 다 누르면 원판이 판단한다.", closed);
        var pos = new Vector2[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / names.Length; // 위에서 시계 방향으로 둘레에 놓음
            pos[i] = new Vector2(Mathf.Cos(a) * 330f, Mathf.Sin(a) * 120f + 20f);
        }
        OrderInput(names, icons, pos, 64f, answer, "배가 여섯 문을 모두 지났다. 새벽이 온다!", solved, wrong);
    }

    // ================= [추가] 6) 가문의 별 (호루스 방식) =================
    public void OpenFamily(string[] names, int seed, int[] answer, Action solved, Action wrong, Action closed)
    {
        Begin("가문의 별", "밤하늘에 오시리스 가문의 별 다섯이 떠 있다. 비석의 규칙과 가문 관계로 잇는 순서를 찾아\n차례로 누르자. 다섯을 다 이으면 하늘이 판단한다.", closed);
        var rnd = new System.Random(seed);
        var pos = new Vector2[names.Length];
        for (int i = 0; i < names.Length; i++) pos[i] = new Vector2(-400f + i * 200f, (float)(rnd.NextDouble() * 140.0 - 40.0)); // 별 자리 (도전마다 높이가 다름)
        Sprite star = AnubisTrialArt.Circle;
        var icons = new Sprite[names.Length];
        for (int i = 0; i < icons.Length; i++) icons[i] = star;
        OrderInput(names, icons, pos, 40f, answer, "다섯 별이 하나의 선으로 이어졌다. 가문의 별이 빛난다!", solved, wrong);
    }

    // ================= [추가] 7) 망자의 카르투시 (토트 방식) =================
    // 이름 글자를 카르투시 안에 보여 줌. reverse면 거꾸로 적고 자칼 머리를 왼쪽(끝)에 둠 -> 오른쪽부터 읽어야 함
    public void OpenCartouche(Sprite[] glyphs, string[] glyphNames, int[] name, bool reverse, Sprite jackal, Action read, Action closed)
    {
        Begin("망자의 카르투시", "망자의 이름이 적혀 있다. 이름은 자칼이 바라보는 쪽 끝에서부터 읽는다.\n바닥의 상형문자를 이름 순서대로 밟고, 끝까지 부르면 다시 첫 글자부터 부른다.", closed);
        int n = name != null ? name.Length : 0;
        var frame = Icon(body, null, new Vector2(0f, 40f), 10f);
        frame.color = new Color(0.85f, 0.7f, 0.35f);
        ((RectTransform)frame.transform).sizeDelta = new Vector2(n * 120f + 160f, 150f);
        var inner = Icon(body, null, new Vector2(0f, 40f), 10f);
        inner.color = new Color(0.93f, 0.86f, 0.68f);
        ((RectTransform)inner.transform).sizeDelta = new Vector2(n * 120f + 140f, 130f);
        for (int i = 0; i < n; i++)
        {
            int g = reverse ? name[n - 1 - i] : name[i];
            float x = (i - (n - 1) * 0.5f) * 120f;
            Icon(body, glyphs != null && g < glyphs.Length ? glyphs[g] : null, new Vector2(x, 40f), 100f);
        }
        // 자칼 머리: 읽기 시작하는 쪽 끝에 두고 그 바깥쪽(시작 쪽)을 바라봄 (이집트 글처럼 얼굴이 글의 시작을 봄)
        float jx = (reverse ? 1f : -1f) * (n * 60f + 50f);
        var head = Icon(body, jackal, new Vector2(jx, 40f), 70f);
        head.transform.localScale = new Vector3(reverse ? 1f : -1f, 1f, 1f); // 그림은 오른쪽을 봄 -> 앞으로 읽으면 왼쪽을 보게 뒤집음
        status.text = "이름을 읽었다. 이제 바닥의 상형문자를 밟자.";
        Debug.Log($"[AnubisTrialDevice] 카르투시 (거꾸로={reverse})");
        read?.Invoke();
    }
}
