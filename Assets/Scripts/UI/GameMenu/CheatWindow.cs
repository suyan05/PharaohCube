using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [추가] 치트키 창 (설정 창의 "치트키" 버튼 -> 이 창, 게임 중 일시 정지 메뉴에서 연 설정에서만 보임)
// [수정] 묶음 5개: 지금 방 퍼즐(서브 완료, 메인 완료, 신 공개 컷) / 이동(다음 스테이지, 이속 +5, 원래대로)
//        / 엔딩(게임 클리어, 클리어 실패) / 지급(횃불, 비석 해석, 수첩 카드) / 라 방(밤으로 바꾸기)
// - 서브, 메인 완료는 지금 방만 (다른 방 진행은 건드리지 않음). 모든 메인 완료, 아이템 전부 지급, 라 F10 버튼은 뺌
// - 방을 바꾸는 치트(서브 퍼즐 완료, 소베크 메인 완료, 모든 메인 완료, 다음 스테이지, 라 밤 전환): 창·설정·일시 정지를 모두 닫고 다음 프레임에 실행
// - 나머지: 창을 연 채로 바로 실행 (여러 개 연달아 누를 수 있음), 결과는 화면 위 알림
// 치트 내용은 GameCheats
// [추가] 최종 빌드: 개발자 키 조합(DevCheatKey)으로만 열림. 누를 때마다 열고 닫음 (Toggle)
//        게임 중에 열면 그동안 시간을 멈추고, 닫히면 원래대로
public class CheatWindow : MonoBehaviour
{
    private static CheatWindow current;
    private float restoreTimeScale = -1f; // [추가] Toggle로 열 때 멈춘 시간 (닫히면 되돌림, -1 = 건드리지 않음)

    // [추가] 개발자 키 조합: 열려 있으면 닫고, 닫혀 있으면 열기
    public static void Toggle()
    {
        if (current != null)
        {
            current.Close();
            return;
        }
        if (!GameCheats.Enabled) return;
        bool stopTime = !PauseMenu.IsPaused && Time.timeScale > 0f;
        float prev = Time.timeScale;
        if (stopTime) Time.timeScale = 0f;
        Open();
        if (current == null)
        {
            if (stopTime) Time.timeScale = prev;
            return;
        }
        current.restoreTimeScale = stopTime ? prev : -1f;
    }

    public static bool IsOpen => current != null;
    public static int ClosedFrame { get; private set; } = -1;

    private Action onClosed;
    private int openedFrame;
    private TextMeshProUGUI status;
    private Button first;

    public static void Open(Action closed = null)
    {
        if (current != null || !GameCheats.Enabled) return;
        Canvas canvas = MenuUI.NewCanvas("CheatWindow", 1250);
        current = canvas.gameObject.AddComponent<CheatWindow>();
        current.onClosed = closed;
        current.openedFrame = Time.frameCount;
        current.Build(canvas.transform);
        Debug.Log("[CheatWindow] 열림");
    }

    // ================= 만들기 =================
    // [수정] 버튼 15개 격자 -> 묶음 5개 (왼쪽: 지금 방 퍼즐, 이동, 엔딩 / 오른쪽: 지급, 라 방)
    private const float ColumnWidth = 470f;  // 한 줄(묶음) 너비
    private const float ButtonHeight = 52f;  // 버튼 높이
    private const float ButtonGap = 8f;      // 버튼 사이
    private const float GroupHeader = 34f;   // 묶음 제목 줄 높이

    private void Build(Transform root)
    {
        MenuTheme th = MenuUI.Theme;
        MenuUI.FullScreen("Dim", root, th.dimColor);
        Image panel = MenuUI.Panel("Panel", root, new Vector2(1080f, 960f));
        MenuUI.Column(panel.transform, 14f, new RectOffset(50, 50, 30, 30));

        TextMeshProUGUI title = MenuUI.Text("Title", panel.transform, "cheat.title", 46f, th.accentColor);
        MenuUI.Size(title, 0f, 64f);

        // 두 줄 (왼쪽, 오른쪽)
        RectTransform body = MenuUI.Rect("Body", panel.transform);
        MenuUI.Size(body, 0f, 650f);
        var h2 = body.gameObject.AddComponent<HorizontalLayoutGroup>();
        h2.spacing = 40f;
        h2.childAlignment = TextAnchor.UpperCenter;
        h2.childControlWidth = true; h2.childControlHeight = true;
        h2.childForceExpandWidth = false; h2.childForceExpandHeight = false;
        Transform left = ColumnOf(body, "Left");
        Transform right = ColumnOf(body, "Right");

        // 왼쪽 1) 지금 방 퍼즐: 서브, 메인은 지금 방만 (다른 방은 건드리지 않음)
        Transform g1 = Group(left, "cheat.group.room", 3);
        first = Add(g1, "Subs", "cheat.subs", GameCheats.ClearSubPuzzles, true);
        Add(g1, "RoomMain", "cheat.roommain", GameCheats.ClearThisRoomMain, true);
        Add(g1, "GodCut", "cheat.godcut", GameCheats.ShowGodCut, true);

        // 왼쪽 2) 이동
        Transform g2 = Group(left, "cheat.group.move", 3);
        Add(g2, "Next", "cheat.next", GameCheats.NextStage, true);
        Add(g2, "Speed", "cheat.speed", GameCheats.SpeedUp, false);
        Add(g2, "SpeedReset", "cheat.speedreset", GameCheats.SpeedReset, false);

        // 왼쪽 3) 엔딩
        Transform g3 = Group(left, "cheat.group.ending", 2);
        Add(g3, "GameClear", "cheat.gameclear", GameCheats.GameClearEnding, true);
        Add(g3, "GameFail", "cheat.gamefail", GameCheats.GameFailEnding, true);

        // 오른쪽 1) 지급, 해석 (아이템 전부 지급은 뺌: 아누비스 힌트 비석 아이템이 없어져 쓸 데가 없음)
        Transform g4 = Group(right, "cheat.group.give", 3);
        Add(g4, "Torch", "cheat.torch", GameCheats.GiveTorch, false);
        Add(g4, "Steles", "cheat.steles", GameCheats.DecodeAllSteles, false);
        Add(g4, "Cards", "cheat.cards", GameCheats.UnlockAllCards, false);

        // 오른쪽 2) 라 방 (밤 전환 하나로 정리, 지금 낮/밤은 아래 상태 줄에 표시)
        Transform g5 = Group(right, "cheat.group.ra", 1);
        Add(g5, "RaNight", "cheat.ranight", GameCheats.RaNight, true);

        // [추가] 오른쪽 3) 지금 퍼즐 하나만 바로 풀기 (퍼즐 화면이 열려 있을 때는 F6)
        Transform g6 = Group(right, "cheat.group.puzzle", 1);
        Add(g6, "SolveNow", "cheat.solvenow", CheatSolvePuzzle.SolveCurrent, true);

        status = MenuUI.Text("Status", panel.transform, null, 26f, th.textColor, TextAlignmentOptions.Center);
        MenuUI.Size(status, 0f, 40f);
        TextMeshProUGUI note = MenuUI.Text("Note", panel.transform, "cheat.note", 24f, th.disabledText, TextAlignmentOptions.Center);
        MenuUI.Size(note, 0f, 34f);

        // 아래: Esc 안내 + 닫기
        RectTransform bottom = MenuUI.Rect("Bottom", panel.transform);
        MenuUI.Size(bottom, 0f, 70f);
        var h = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 30f;
        h.childAlignment = TextAnchor.MiddleRight;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;
        TextMeshProUGUI hint = MenuUI.Text("Hint", bottom, "hint.back", 24f, th.disabledText, TextAlignmentOptions.Left);
        MenuUI.Size(hint, 650f, 0f);
        Button close = MenuUI.Button("Close", bottom, "settings.close", 30f, Close);
        MenuUI.Size(close, 220f, 0f);

        RefreshStatus();
        MenuUI.Select(first);
    }

    // 세로 줄 하나 (묶음을 위에서부터 쌓음)
    private static Transform ColumnOf(Transform parent, string name)
    {
        RectTransform col = MenuUI.Rect(name, parent);
        MenuUI.Size(col, ColumnWidth, 0f);
        var v = MenuUI.Column(col, 14f, new RectOffset(0, 0, 0, 0));
        v.childForceExpandHeight = false;
        return col;
    }

    // 묶음 상자: 제목 + 버튼 n개 자리
    private static Transform Group(Transform column, string titleKey, int buttons)
    {
        MenuTheme th = MenuUI.Theme;
        RectTransform box = MenuUI.Rect("Group_" + titleKey, column);
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.25f);
        bg.raycastTarget = false;
        var line = box.gameObject.AddComponent<Outline>();
        line.effectColor = th.accentColor * new Color(1f, 1f, 1f, 0.45f);
        line.effectDistance = new Vector2(2f, -2f);
        float height = GroupHeader + buttons * ButtonHeight + (buttons - 1) * ButtonGap + 22f;
        MenuUI.Size(box, ColumnWidth, height);
        MenuUI.Column(box, ButtonGap, new RectOffset(14, 14, 6, 14));

        TextMeshProUGUI head = MenuUI.Text("Head", box, titleKey, 24f, th.accentColor, TextAlignmentOptions.Left);
        MenuUI.Size(head, 0f, GroupHeader - ButtonGap);
        return box;
    }

    // closesMenus: 방이 바뀌는 치트 -> 메뉴를 모두 닫고 일시 정지를 푼 뒤 실행
    private Button Add(Transform parent, string objName, string key, Action action, bool closesMenus)
    {
        Button btn = MenuUI.Button(objName, parent, key, 26f, () =>
        {
            if (closesMenus)
            {
                CloseAll();
                CheatRunner.Run(action, true);
            }
            else
            {
                CheatRunner.Run(action, false);
                RefreshStatus();
            }
        });
        MenuUI.Size(btn, 0f, ButtonHeight);
        return btn;
    }

    private void RefreshStatus()
    {
        if (status == null) return;
        string room = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        string god = GameCheats.RoomLabel(GameCheats.CurrentRoom()); // [추가] 신의 방이면 이름도 표시
        string where = string.IsNullOrEmpty(god) ? room : $"{god}의 방"; // 씬 이름까지 붙이면 두 줄로 넘어가서 방 이름만
        string ra = GameCheats.CurrentRoom() == GameCheats.Room.Ra ? (RaPhaseState.IsNight ? " (밤)" : " (낮)") : ""; // [추가] 라 방이면 지금 낮/밤
        status.text = $"지금 방: {where}{ra}   |   이동 속도 보너스: +{GameCheats.SpeedBonus:0}";
    }

    // ================= 닫기 =================
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || Time.frameCount == openedFrame) return;
        if (kb.escapeKey.wasPressedThisFrame) Close();
    }

    private void Close()
    {
        if (current != this) return;
        ClosedFrame = Time.frameCount;
        current = null;
        Action a = onClosed;
        Destroy(gameObject);
        Debug.Log("[CheatWindow] 닫힘");
        a?.Invoke();
    }

    // 치트 창 + 설정 창 + 일시 정지 메뉴를 모두 닫음
    private void CloseAll()
    {
        if (current == this) { ClosedFrame = Time.frameCount; current = null; }
        Destroy(gameObject);
        SettingsWindow.CloseIfOpen();
        PauseMenu.ResumeIfPaused();
        Debug.Log("[CheatWindow] 치트 실행 -> 메뉴 모두 닫음");
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        // [추가] Toggle로 열면서 멈춘 시간을 되돌림 (일시 정지 메뉴가 열려 있으면 그쪽이 관리)
        if (restoreTimeScale >= 0f && !PauseMenu.IsPaused) Time.timeScale = restoreTimeScale;
        restoreTimeScale = -1f;
    }
}
