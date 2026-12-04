using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 대사 한 줄 (말하는 사람 이름 + 내용 + 초상화는 선택)
[Serializable]
public class DialogueLine
{
    [Tooltip("비우면 이름 칸 숨김 (예: 발굴 일지 내용, 혼잣말)")]
    public string speaker = "";
    [TextArea(2, 4)] public string text = "";
    [Tooltip("비우면 초상화 없이 글만")]
    public Sprite portrait;

    public DialogueLine() { }

    public DialogueLine(string speaker, string text)
    {
        this.speaker = speaker;
        this.text = text;
    }
}

// 범용 대사창 (프롤로그, 조사 오브젝트, 중앙 홀이 같이 씀. 라의 성소는 기존 RaDialogue 그대로)
// - DialogueBox.Play(대사들, 끝나면 할 일)
// - DialogueBox.Ask(질문 대사, 선택지들, 고른 번호 받을 함수)  -> 스핑크스 수수께끼 같은 선택지
// - DialogueBox.ForceClose()  -> 연출 스킵 때 강제로 닫기 (끝나면 할 일은 부르지 않음)
// - 글자가 한 글자씩. E / Space / Enter / 클릭 = 다음 (나오는 중이면 한 번에 표시)
// - 선택지: W/S 또는 위/아래 화살표로 고르고 E / Enter로 확정, 마우스 클릭도 됨
// - 씬에 안 놓아도 처음 부를 때 자동으로 생김
public class DialogueBox : MonoBehaviour
{
    // [수정] 화면 아래를 덜 가리게 조금 작게 (1600x240 -> 1440x210)
    private static readonly Vector2 BoxPos = new Vector2(0f, -392f);
    private static readonly Vector2 BoxSize = new Vector2(1440f, 210f);
    private static readonly Vector2 PortraitSize = new Vector2(180f, 180f);

    private static DialogueBox instance;

    [Header("아트 (비우면 코드로 그린 틀)")]
    [SerializeField] private Sprite boxSprite;   // UI_Dialog_Box (9-slice)
    [SerializeField] private Sprite nextSprite;  // UI_Dialog_Next

    [Header("글자")]
    [SerializeField, Min(1f)] private float charsPerSecond = 30f;
    [SerializeField] private int sortingOrder = 100;

    private readonly List<Text> choiceTexts = new List<Text>();
    private GameObject canvasGo;
    private Canvas contentCanvas;
    private RectTransform contentRoot; // [추가] 대사창 전체 (검은 바가 있으면 위로 올림)
    private RectTransform choicePanel;
    private Image portraitImage, nextImage;
    private Text speakerText, bodyText;
    private Font font;

    private DialogueLine[] lines;
    private int index;
    private string fullText = "";
    private float visibleChars;
    private int openedFrame;
    private Action onFinished;

    private string[] choices;
    private int choiceIndex;
    private Action<int> onChosen;

    public static bool IsOpen => instance != null && instance.canvasGo != null && instance.canvasGo.activeSelf;

    // 닫힌 프레임 (닫을 때 누른 E로 바로 다시 조사되는 것 방지)
    public static int ClosedFrame { get; private set; } = -1;

    private static DialogueBox Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<DialogueBox>();
            if (instance == null) instance = new GameObject("DialogueBox").AddComponent<DialogueBox>();
            return instance;
        }
    }

    // ================= 밖에서 부르는 함수 =================
    public static void Play(DialogueLine[] newLines, Action finished = null)
    {
        if (newLines == null || newLines.Length == 0)
        {
            finished?.Invoke();
            return;
        }
        Instance.Open(newLines, finished, null, null);
    }

    public static void Ask(DialogueLine question, string[] options, Action<int> chosen)
    {
        if (options == null || options.Length == 0)
        {
            Debug.LogWarning("[DialogueBox] 선택지가 비어 있음");
            return;
        }
        Instance.Open(new[] { question }, null, options, chosen);
    }

    public static void ForceClose()
    {
        if (IsOpen) instance.Close(false);
    }

    // 시연용 T 키 (DemoCheat): 남은 대사를 건너뛰고 끝난 것으로 처리 (끝나면 할 일은 부름)
    // - 선택지가 있는 대화(스핑크스 수수께끼 등)는 건너뛰지 않음 -> false
    public static bool SkipToEnd()
    {
        if (!IsOpen || instance.choices != null) return false;
        if (Time.frameCount == instance.openedFrame) return false;
        instance.Close(true);
        return true;
    }

    private void Open(DialogueLine[] newLines, Action finished, string[] newChoices, Action<int> chosen)
    {
        try
        {
            EnsureBuilt();
            lines = newLines;
            index = 0;
            onFinished = finished;
            choices = newChoices;
            onChosen = chosen;
            openedFrame = Time.frameCount;
            atTop = newChoices == null && PlayerNearBottom(); // [추가] 플레이어가 화면 아래쪽이면 대사창을 위로 (선택지가 있으면 그대로)

            PlayerLock.Lock(this);
            canvasGo.SetActive(true);
            ShowLine();
        }
        catch (Exception e)
        {
            Debug.LogError($"[DialogueBox] 대사 열기 오류: {e}");
            Close(false);
        }
    }

    // ================= 진행 =================
    private void Update()
    {
        if (!IsOpen) return;
        LiftAboveLetterbox(); // [추가]

        try
        {
            TypeText();
            if (Time.frameCount == openedFrame) return; // 대화를 연 E키가 바로 넘어가지 않게

            if (choicePanel.gameObject.activeSelf) UpdateChoice();
            else if (PressedNext()) Advance();
        }
        catch (Exception e)
        {
            Debug.LogError($"[DialogueBox] 대사 진행 오류: {e}");
            Close(false);
        }
    }

    private static bool PressedNext()
    {
        return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetMouseButtonDown(0);
    }

    private void Advance()
    {
        if (!TextDone)
        {
            visibleChars = fullText.Length;
            bodyText.text = fullText;
            return;
        }

        bool last = index >= lines.Length - 1;
        if (last && choices != null)
        {
            OpenChoices();
            return;
        }

        index++;
        if (index >= lines.Length) Close(true);
        else ShowLine();
    }

    private bool TextDone => visibleChars >= fullText.Length;

    private void ShowLine()
    {
        DialogueLine line = lines[index] ?? new DialogueLine();
        fullText = line.text ?? "";
        visibleChars = 0f;
        bodyText.text = "";
        nextImage.enabled = false;
        choicePanel.gameObject.SetActive(false);

        speakerText.text = line.speaker;
        speakerText.enabled = !string.IsNullOrEmpty(line.speaker);
        SetPortrait(line.portrait);
    }

    // 초상화가 있으면 왼쪽에 두고 글을 오른쪽으로 밀어냄
    private void SetPortrait(Sprite sprite)
    {
        bool has = sprite != null;
        portraitImage.enabled = has;
        portraitImage.sprite = sprite;

        float left = has ? PortraitSize.x + 60f : 60f;
        // [수정] 이름이 파피루스 위쪽 테두리에 걸리던 것 -> 테두리 안쪽, 본문과 같은 왼쪽 줄에 맞춤
        bodyText.rectTransform.anchoredPosition = BoxPos + new Vector2(left * 0.5f, -32f);
        bodyText.rectTransform.sizeDelta = new Vector2(BoxSize.x - left - 80f, BoxSize.y - 114f);
        speakerText.rectTransform.anchoredPosition = BoxPos + new Vector2(-BoxSize.x * 0.5f + left + 40f + 200f, 50f);
    }

    private void TypeText()
    {
        if (TextDone)
        {
            bool waitingChoice = choices != null && index >= lines.Length - 1;
            nextImage.enabled = !waitingChoice && !choicePanel.gameObject.activeSelf;
            if (waitingChoice && !choicePanel.gameObject.activeSelf) OpenChoices();
            return;
        }

        int before = Mathf.FloorToInt(visibleChars);
        visibleChars += charsPerSecond * Time.unscaledDeltaTime;
        int count = Mathf.Min(fullText.Length, Mathf.FloorToInt(visibleChars));
        bodyText.text = fullText.Substring(0, count);
        if (count > before && count > 0 && !char.IsWhiteSpace(fullText[count - 1])) GameAudio.Blip(VoiceOf(speakerText.text)); // [추가] 대사 삐리리
    }

    // [추가] 말하는 사람마다 목소리 높이 (나 = 중간, 스핑크스 = 낮게, 라 / ??? = 신비롭게, 그 밖 = 높게)
    private static string VoiceOf(string speaker)
    {
        if (string.IsNullOrEmpty(speaker)) return "sfx_blip_low";
        if (speaker == "나") return "sfx_blip_mid";
        if (speaker.Contains("스핑크스")) return "sfx_blip_low";
        if (speaker == "이시스") return "sfx_blip_isis";   // [추가] 몽환적인 여신 목소리 (높은 종소리 + 긴 울림)
        if (speaker == "호루스") return "sfx_blip_horus";  // [추가] 낮고 울리는 신의 목소리
        if (speaker == "라" || speaker == "???") return "sfx_blip_ra";
        return "sfx_blip_high";
    }

    // ================= 선택지 =================
    private void OpenChoices()
    {
        BuildChoiceButtons();
        choiceIndex = 0;
        choicePanel.gameObject.SetActive(true);
        RefreshChoices();
    }

    private void UpdateChoice()
    {
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) MoveChoice(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) MoveChoice(1);
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Choose(choiceIndex);
    }

    private void MoveChoice(int delta)
    {
        choiceIndex = (choiceIndex + delta + choices.Length) % choices.Length;
        RefreshChoices();
    }

    private void RefreshChoices()
    {
        for (int i = 0; i < choiceTexts.Count; i++)
        {
            bool sel = i == choiceIndex;
            choiceTexts[i].text = (sel ? "> " : "   ") + choices[i];
            choiceTexts[i].color = sel ? Hex("#E07A3F") : Hex("#4A3423");
        }
    }

    private void Choose(int picked)
    {
        Action<int> callback = onChosen;
        onChosen = null;
        Close(false);
        callback?.Invoke(picked);
    }

    // 선택지 개수만큼 버튼 (말풍선 오른쪽 위)
    private void BuildChoiceButtons()
    {
        foreach (Text t in choiceTexts) Destroy(t.transform.parent.gameObject);
        choiceTexts.Clear();

        float h = 60f;
        choicePanel.sizeDelta = new Vector2(320f, choices.Length * h + 24f);
        for (int i = 0; i < choices.Length; i++)
        {
            float y = (choices.Length - 1) * h * 0.5f - i * h;
            choiceTexts.Add(BuildChoiceButton(i, y, h));
        }
    }

    private Text BuildChoiceButton(int i, float y, float h)
    {
        Image bg = UIBuild.Image(choicePanel, $"Choice_{i}", new Vector2(0f, y), new Vector2(300f, h - 8f), null, new Color(1f, 1f, 1f, 0.01f));
        bg.raycastTarget = true;
        int picked = i;
        bg.gameObject.AddComponent<Button>().onClick.AddListener(() => Choose(picked));

        // [추가] 마우스를 올리면 그 선택지로 표시 이동 (키보드 W/S와 같은 표시)
        var trigger = bg.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (choices == null || choiceIndex == picked) return;
            choiceIndex = picked;
            RefreshChoices();
        });
        trigger.triggers.Add(enter);

        Text t = UIBuild.Text(bg.rectTransform, "Label", font, 28, Vector2.zero, new Vector2(280f, h - 8f), Hex("#4A3423"));
        t.alignment = TextAnchor.MiddleLeft;
        return t;
    }

    // ================= 닫기 =================
    private void Close(bool invokeFinished)
    {
        if (canvasGo != null) canvasGo.SetActive(false);
        ClosedFrame = Time.frameCount;
        PlayerLock.Unlock(this);

        Action callback = onFinished;
        onFinished = null;
        lines = null;
        choices = null;
        if (invokeFinished) callback?.Invoke();
    }

    private void OnDisable()
    {
        if (IsOpen) Close(false);
    }

    // ================= 화면 만들기 =================
    private void EnsureBuilt()
    {
        if (canvasGo != null) return;

        font = PuzzleUITheme.GetBodyFont();
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        RectTransform root = UIBuild.CreateCanvas(transform, "DialogueCanvas", sortingOrder, out canvasGo);
        // [추가] 화면 비율이 넓거나 Game 창이 낮아도 대화창이 아래로 잘리지 않게 세로 기준으로 맞춤
        var dialogueScaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        if (dialogueScaler != null) dialogueScaler.matchWidthOrHeight = 1f;
        contentRoot = UIBuild.Stretch(root, "Content"); // [추가] 검은 바만큼 통째로 올리려고 한 겹 감쌈
        BuildBox(contentRoot);
        BuildChoicePanel(contentRoot);
        canvasGo.SetActive(false);
    }

    // [추가] 연출 중 아래 검은 바(LetterboxUI)가 내려와 있으면 그 높이만큼 대사창을 올려 잘리지 않게
    private void LiftAboveLetterbox()
    {
        if (contentRoot == null) return;
        if (contentCanvas == null) contentCanvas = canvasGo.GetComponent<Canvas>(); // 한 번만 찾음
        float scale = contentCanvas != null && contentCanvas.scaleFactor > 0f ? contentCanvas.scaleFactor : 1f;
        float lift = LetterboxUI.BottomPixels / scale; // 화면 픽셀 -> 이 캔버스 단위
        // [추가] 위쪽에 둘 때는 아래 자리와 위아래 대칭 (위 검은 바만큼 내림)
        float y = atTop ? -BoxPos.y * 2f - lift : lift;
        if (Mathf.Abs(contentRoot.anchoredPosition.y - y) > 0.5f)
            contentRoot.anchoredPosition = new Vector2(0f, y);
    }

    // [추가] 대사창이 플레이어를 가리는지 (대사를 열 때 한 번만 확인 -> 대사 도중에 위아래로 튀지 않음)
    private bool atTop;
    private PlayerController2D player; // 한 번만 찾아 둠
    [Tooltip("플레이어가 화면 아래 이 비율 안에 있으면 대사창을 위쪽에 띄움 (0이면 끔)")]
    [Range(0f, 0.5f)] [SerializeField] private float topWhenPlayerBelow = 0.36f;

    private bool PlayerNearBottom()
    {
        if (topWhenPlayerBelow <= 0f || Camera.main == null) return false;
        if (player == null) player = FindFirstObjectByType<PlayerController2D>();
        if (player == null || !player.gameObject.activeInHierarchy) return false;
        SpriteRenderer body = player.GetComponentInChildren<SpriteRenderer>();
        if (body != null && !body.enabled) return false; // 연출에서 숨긴 플레이어는 무시
        Vector3 v = Camera.main.WorldToViewportPoint(player.transform.position);
        return v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < topWhenPlayerBelow;
    }

    private void BuildBox(RectTransform root)
    {
        Image box = UIBuild.Image(root, "Box", BoxPos, BoxSize, boxSprite, Hex("#E8B23A"));
        box.preserveAspect = false;
        if (boxSprite != null && boxSprite.border != Vector4.zero) box.type = Image.Type.Sliced;
        // [수정] 아트 칸이 비어 있으면 도트 파피루스 판을 씀 (예전: 노란 테두리 + 흰 상자)
        bool papyrus = boxSprite == null && UIFrames.Papyrus != null;
        if (papyrus) UIFrames.Apply(box, UIFrames.Papyrus);
        // [수정] 파피루스 판 가운데 결 무늬가 길게 늘어나 글자 뒤에 줄무늬가 생겨서, 안쪽은 단색으로 덮음 (테두리 14px만 남김)
        Vector2 innerSize = papyrus ? BoxSize - new Vector2(28f, 28f) : BoxSize - new Vector2(12f, 12f);
        Color innerColor = papyrus ? new Color32(244, 236, 214, 255) : Hex("#F6F1E7");
        UIBuild.Image(root, "Inner", BoxPos, innerSize, null, innerColor).enabled = boxSprite == null;

        Vector2 portraitPos = BoxPos + new Vector2(-BoxSize.x * 0.5f + 30f + PortraitSize.x * 0.5f, 0f);
        portraitImage = UIBuild.Image(root, "Portrait", portraitPos, PortraitSize, null, Color.white);

        speakerText = UIBuild.Text(root, "Speaker", font, 28, Vector2.zero, new Vector2(400f, 40f), Hex("#C0602A"));
        speakerText.alignment = TextAnchor.MiddleLeft;
        speakerText.fontStyle = FontStyle.Bold;

        bodyText = UIBuild.Text(root, "Body", font, 30, BoxPos, BoxSize, Hex("#4A3423"));
        bodyText.alignment = TextAnchor.UpperLeft;
        bodyText.lineSpacing = 1.2f;

        Vector2 nextPos = BoxPos + new Vector2(BoxSize.x * 0.5f - 44f, -BoxSize.y * 0.5f + 34f);
        // [수정] 넘김 표시 그림이 비어 있으면 네모 대신 아래 화살표(삼각형)를 씀
        Sprite next = nextSprite != null ? nextSprite : FallbackNextArrow();
        nextImage = UIBuild.Image(root, "Next", nextPos, new Vector2(24f, 24f), next, nextSprite != null ? Color.white : Hex("#C0602A"));
        nextImage.preserveAspect = true;
    }

    private static Sprite fallbackArrow; // 한 번만 만들어 모든 대사창이 같이 씀

    // 12x12 도트 아래 화살표 (흰색, Image 색으로 물들임)
    private static Sprite FallbackNextArrow()
    {
        if (fallbackArrow != null) return fallbackArrow;
        const int n = 12;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            // 위쪽(y 큰 쪽)이 넓고 아래로 갈수록 좁아짐
            int half = (y - 2) / 2 + 1;
            for (int x = 0; x < n; x++)
            {
                bool on = y >= 2 && y <= 11 && Mathf.Abs(x * 2 + 1 - n) <= half * 2 - 1;
                px[y * n + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        fallbackArrow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return fallbackArrow;
    }

    private void BuildChoicePanel(RectTransform root)
    {
        Image bg = UIBuild.Image(root, "Choices", new Vector2(620f, -140f), new Vector2(320f, 200f), null, Hex("#F6F1E7"));
        choicePanel = bg.rectTransform;
        choicePanel.gameObject.SetActive(false);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
