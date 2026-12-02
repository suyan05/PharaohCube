using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// [추가] 아누비스 새 시험 (다른 방 메인 퍼즐 방식을 더 어렵게 + 아누비스 신화)
//   A1 Hours (라)      : 단서 비석 6개 -> 밤의 시간 원판(5)에 태양의 배가 만나는 여섯 신의 순서
//   A2 Rites (바스테트) : 의식의 종(Y) -> 낮: 의식 바닥판이 빛난 순서대로 밟기 (4 > 5 > 6개)
//                         밤: 자칼 사제 석상(W)의 눈이 빛난 순서를 거꾸로 E
//   A3 Name (토트)     : 카르투시(7)에서 이름을 읽음 (자칼이 바라보는 쪽부터) -> 상형문자 바닥을 이름 순서대로만 밟아 미로를 건넘
//   A4 Stars (호루스)  : 단서 비석 5개(규칙 + 가문 관계) -> 가문의 별(6)을 잇는 순서
//   A5 (소베크)        : 착시 시스템을 그대로 씀 (AnubisIllusionGate)
//   메인 Judgment      : 시간 원판 -> 의식 바닥 -> 이름 미로(8) -> 가문의 별 -> 회전 다리(O, 9) -> 판결 레버
//                         구간을 하나 통과할 때마다 심장이 1kg 가벼워짐. 다섯 구간을 다 지나야 심장 = 깃털
//                         틀린 답, 틀린 바닥은 암무트 각성 게이지 +1
public partial class AnubisTrialBoard
{
    public static readonly string[] HourNames = { "숫양 머리의 라", "메헨 뱀", "아펩", "케프리", "오시리스", "문지기 뱀" };
    public static readonly string[] RiteNames = { "물 항아리", "나트론 소금", "갈고리", "카노푸스 단지", "붕대", "황금 가면" };
    public static readonly string[] GlyphNames = { "앙크", "깃털", "자칼", "물결", "눈", "갈대" };
    public static readonly string[] StarNames = { "사흐(오시리스)", "소프데트(이시스)", "네프티스", "세트", "아누비스" };
    private static readonly string[] StationNames = { "밤의 시간 원판", "의식의 바닥", "이름의 미로", "가문의 별", "회전 다리" };
    private const string ArtPath = "Anubis/Trial2/";

    // ---- 지도에서 읽은 것 ----
    private int[,] symbol;        // 의식/상형문자 바닥판 번호 (없으면 -1)
    private int[,] statueIndex;   // 석상 번호 (없으면 -1)
    private int[,] steleIndex;    // 비석 번호 (없으면 -1)
    private int[,] markerId;      // 8 = 0(이름 미로 끝), 9 = 1(회전 다리 끝)
    private readonly List<Vector2Int> statues = new List<Vector2Int>();
    private Vector2Int rotCenter = new Vector2Int(-1, -1);
    private Cell[,] rotBase;      // 회전 블록 처음 모양 (3x3)
    private int[] answer = new int[0], answer2 = new int[0], answer3 = new int[0], answer4 = new int[0];
    private bool reverseRead;
    private string[] clueTexts = new string[0];

    // ---- 진행 ----
    private int riteLen;          // 이번 라운드에 밟을 개수
    private int riteInput;
    private bool ritesListening;  // 종을 쳐서 순서를 본 뒤 밟는 중
    private bool riteShowing;
    private bool sunDone;
    private bool moonListening;
    private int moonInput;
    private int glyphIdx;
    private int rotTurns;
    private readonly bool[] stationDone = new bool[5];

    private bool NightNow => data != null && data.Kind == AnubisTrialKind.Rites && sunDone; // [추가] A2 밤 (석상 차례)
    private bool NameKnown => data.IsMain || DeviceDone(DevCartouche);
    private int[] NameOrder => data.IsMain ? answer2 : answer;   // 메인은 order2에 이름
    private int[] HoursOrder => data.IsMain ? answer3 : answer;  // 메인은 order3에 시간 원판
    private int[] StarsOrder => data.IsMain ? answer4 : answer;  // 메인은 order4에 가문의 별

    // ================= 지도 읽기 =================
    private void BeginParseNew()
    {
        symbol = new int[width, height];
        statueIndex = new int[width, height];
        steleIndex = new int[width, height];
        markerId = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++) { symbol[x, y] = -1; statueIndex[x, y] = -1; steleIndex[x, y] = -1; markerId[x, y] = -1; }
        statues.Clear();
        rotCenter = new Vector2Int(-1, -1);
        steleCount = 0;
    }

    private int steleCount;

    private bool ParseNewCell(char ch, Vector2Int at, ref Cell c)
    {
        const string glyphChars = "ghijlm";
        switch (ch)
        {
            case 'L': c = Cell.Stele; steleIndex[at.x, at.y] = steleCount++; return true;
            case 'W': c = Cell.Statue; statueIndex[at.x, at.y] = statues.Count; statues.Add(at); return true;
            case 'Y': c = Cell.Bell; return true;
            case 'O': c = Cell.Rotator; return true;
            case '+': c = Cell.Floor; rotCenter = at; return true;
            case '8': case '9': c = Cell.Marker; markerId[at.x, at.y] = ch - '8'; return true;
        }
        if (ch >= 'Q' && ch <= 'V') { c = Cell.RitePlate; symbol[at.x, at.y] = ch - 'Q'; return true; }
        int g = glyphChars.IndexOf(ch);
        if (g >= 0) { c = Cell.GlyphPlate; symbol[at.x, at.y] = g; return true; }
        return false;
    }

    private void EndParseNew(AnubisTrialVariant v)
    {
        answer = v.order ?? new int[0];
        answer2 = v.order2 ?? new int[0];
        answer3 = v.order3 ?? new int[0];
        answer4 = v.order4 ?? new int[0];
        reverseRead = v.reverseRead;
        clueTexts = v.clues ?? new string[0];
        rotTurns = 0;
        if (rotCenter.x >= 0)
        {
            rotBase = new Cell[3, 3];
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    rotBase[dx + 1, dy + 1] = CellAt(rotCenter + new Vector2Int(dx, dy));
        }
        if (data.IsNewStyle && answer.Length == 0 && data.Kind != AnubisTrialKind.Judgment)
            Debug.LogWarning($"[AnubisTrialBoard] {data.TrialId}: 정답(order)이 비어 있음 -> Tools/Anubis/걷는 시험 2번 메뉴로 데이터 다시 만들기", this);
    }

    // ================= 들어올 때 / 처음으로 =================
    private void EnterNew()
    {
        if (!data.IsNewStyle) return;
        if (!data.IsMain) ResetNewProgress(true); // 서브는 들어올 때마다 처음부터
        else ResetNewProgress(false);             // 메인은 지난 구간 통과 기록 유지
        UpdateHeart();
    }

    // full = 구간 통과 기록, 회전 다리까지 모두 처음으로
    private void ResetNewProgress(bool full)
    {
        if (data == null || !data.IsNewStyle) return;
        StopCoroutine(nameof(ShowSunRoutine));
        StopCoroutine(nameof(ShowMoonRoutine));
        riteShowing = false;
        ritesListening = false;
        moonListening = false;
        moonInput = 0;
        glyphIdx = 0;
        riteInput = 0;
        if (!data.IsMain || !stationDone[1]) { sunDone = false; riteLen = FirstRoundLength(); }
        if (view != null) { view.SetAllPlates(false); view.SetAllStatues(false); }
        if (full)
        {
            for (int i = 0; i < stationDone.Length; i++) stationDone[i] = false;
            sunDone = false;
            riteLen = FirstRoundLength();
            RestoreRotation();
        }
        if (darkness != null && data.Kind == AnubisTrialKind.Rites) darkness.SetDark(false, true);
        UpdateHeart();
    }

    private int FirstRoundLength() => data.IsMain ? answer.Length : Mathf.Max(1, answer.Length - 2); // 서브: 6개면 4 > 5 > 6

    // ================= 살피기 (비석 / 석상 / 종) =================
    private void UseNew(Vector2Int at)
    {
        Cell t = CellAt(at);
        if (t == Cell.Stele)
        {
            int i = steleIndex[at.x, at.y];
            string text = i >= 0 && i < clueTexts.Length ? clueTexts[i] : "글자가 닳아 읽을 수 없다.";
            AnubisToast.Show($"비석 {i + 1}: {text}", 6f);
            GameAudio.Play("sfx_th_paper", 0.4f);
            Debug.Log($"[AnubisTrialBoard] {data.TrialId} 비석 {i + 1} 읽음", this);
            return;
        }
        if (t == Cell.Bell)
        {
            if (riteShowing) return;
            if (data.IsMain && stationDone[1]) { AnubisToast.Show("의식은 이미 받아들여졌다.", 1.6f); return; }
            if (sunDone && !data.IsMain) { StartCoroutine(nameof(ShowMoonRoutine)); return; } // 밤: 석상 눈 다시 보기
            StartCoroutine(nameof(ShowSunRoutine));
            return;
        }
        if (t == Cell.Statue)
        {
            int i = statueIndex[at.x, at.y];
            if (!moonListening) { AnubisToast.Show("차가운 돌 석상이다. 밤이 되면 눈이 빛난다.", 1.8f); return; }
            PressStatue(i);
        }
    }

    // ================= 바스테트 방식: 낮 (바닥판) =================
    private IEnumerator ShowSunRoutine()
    {
        riteShowing = true;
        ritesListening = false;
        riteInput = 0;
        view.SetAllPlates(false);
        GameAudio.Play("sfx_bastet_plate_show", 0.6f);
        AnubisToast.Show(data.IsMain ? "종이 울린다. 의식의 순서를 지켜보라." : $"종이 울린다. 바닥판 {riteLen}개가 차례로 빛난다.", 2f);
        yield return new WaitForSeconds(0.7f);
        float on = data.IsMain ? 0.45f : 0.6f; // 메인은 더 빠르게
        for (int i = 0; i < riteLen && i < answer.Length; i++)
        {
            view.GlowSymbol(answer[i], true, new Color(0.55f, 1f, 0.6f));
            GameAudio.Play("sfx_blip_mid", 0.5f, 0.9f + 0.08f * i);
            yield return new WaitForSeconds(on);
            view.GlowSymbol(answer[i], false, Color.white);
            yield return new WaitForSeconds(0.15f);
        }
        riteShowing = false;
        ritesListening = true;
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 의식 순서 보여 줌 ({riteLen}개)", this);
        UpdateHud();
    }

    private IEnumerator ArriveRitePlate(Vector2Int at, Action<bool> handled)
    {
        if (!ritesListening) { handled(false); yield break; } // 종을 치기 전에는 그냥 바닥
        int sym = symbol[at.x, at.y];
        if (riteInput < answer.Length && sym == answer[riteInput])
        {
            view.SetPlate(at, true, new Color(1f, 0.82f, 0.35f));
            GameAudio.Play("sfx_bastet_correct", 0.5f, 1f + 0.05f * riteInput);
            riteInput++;
            if (riteInput >= riteLen)
            {
                ritesListening = false;
                if (riteLen >= answer.Length) yield return SunComplete();
                else
                {
                    riteLen++;
                    AnubisToast.Show($"맞았다. 의식이 한 단계 길어진다 ({riteLen}개).", 1.8f);
                    yield return new WaitForSeconds(1f);
                    StartCoroutine(nameof(ShowSunRoutine));
                }
            }
            UpdateHud();
            handled(false);
            yield break;
        }
        // 틀림: 바닥이 꺼지고 처음 자리로 (메인은 게이지 +1)
        ritesListening = false;
        riteInput = 0;
        view.SetAllPlates(false);
        GameAudio.Play("sfx_bastet_wrong", 0.6f);
        handled(true);
        yield return Fall($"의식의 순서가 아니다: {RiteNames[Mathf.Clamp(sym, 0, 5)]}\n종을 다시 쳐서 순서를 보자.");
    }

    private IEnumerator SunComplete()
    {
        sunDone = true;
        if (data.IsMain)
        {
            MarkStation(1, "의식이 받아들여졌다. 심장이 조금 가벼워진다.");
            yield break;
        }
        AnubisToast.Show("낮의 의식이 끝났다. 이제 밤이 온다...", 2.2f);
        GameAudio.Play("sfx_bastet_night", 0.6f);
        yield return new WaitForSeconds(1.2f);
        if (darkness != null) darkness.SetDark(true);
        StartCoroutine(nameof(ShowMoonRoutine));
    }

    // ================= 바스테트 방식: 밤 (석상 눈, 거꾸로) =================
    private IEnumerator ShowMoonRoutine()
    {
        riteShowing = true;
        moonListening = false;
        moonInput = 0;
        view.SetAllStatues(false);
        AnubisToast.Show("자칼 사제들의 눈이 차례로 빛난다. 마지막에 빛난 눈부터 거꾸로 E.", 3f);
        yield return new WaitForSeconds(0.8f);
        foreach (int s in answer2)
        {
            view.SetStatue(s, true);
            GameAudio.Play("sfx_bastet_eye", 0.6f);
            yield return new WaitForSeconds(0.65f);
            view.SetStatue(s, false);
            yield return new WaitForSeconds(0.2f);
        }
        riteShowing = false;
        moonListening = true;
        UpdateHud();
    }

    private void PressStatue(int i)
    {
        int expect = answer2[answer2.Length - 1 - moonInput];
        if (i == expect)
        {
            view.SetStatue(i, true);
            GameAudio.Play("sfx_bastet_correct", 0.5f, 1f + 0.06f * moonInput);
            moonInput++;
            if (moonInput >= answer2.Length)
            {
                moonListening = false;
                if (darkness != null) darkness.SetDark(false);
                StartCoroutine(ClearRoutine());
            }
            UpdateHud();
            return;
        }
        moonListening = false;
        GameAudio.Play("sfx_bastet_wrong", 0.6f);
        Shake(0.3f, 0.1f);
        AnimalHint.ReportFail(HintKey);
        AnubisToast.Show("눈빛이 꺼졌다. 순서가 틀렸다. 다시 지켜보자.", 2f);
        StartCoroutine(nameof(ShowMoonRoutine));
    }

    // ================= 토트 방식: 이름의 미로 =================
    private IEnumerator ArriveGlyph(Vector2Int at, Action<bool> handled)
    {
        int sym = symbol[at.x, at.y];
        if (!NameKnown)
        {
            glyphIdx = 0;
            handled(true);
            yield return Fall("이름도 모른 채 글자를 밟았다. 먼저 카르투시를 읽자.");
            yield break;
        }
        int[] nameOrder = NameOrder;
        int n = Mathf.Max(1, nameOrder.Length);
        int expect = nameOrder.Length > 0 ? nameOrder[glyphIdx % n] : sym;
        if (sym == expect)
        {
            glyphIdx++;
            view.FlashPlate(at, new Color(1f, 0.85f, 0.4f));
            GameAudio.Play("sfx_th_chime", 0.35f, 0.9f + 0.04f * (glyphIdx % n));
            UpdateHud();
            handled(false);
            yield break;
        }
        string prev = glyphIdx > 0 ? GlyphNames[nameOrder[(glyphIdx - 1) % n]] : "처음";
        glyphIdx = 0;
        handled(true);
        yield return Fall($"이름이 틀렸다: {prev} 다음은 {GlyphNames[Mathf.Clamp(sym, 0, 5)]}가 아니다.");
    }

    // ================= 소베크 방식: 회전 다리 =================
    private void RotateBlock()
    {
        if (rotCenter.x < 0) return;
        if (Mathf.Abs(playerCell.x - rotCenter.x) <= 1 && Mathf.Abs(playerCell.y - rotCenter.y) <= 1) return;
        var tmp = new Cell[3, 3];
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                tmp[dx + 1, dy + 1] = CellAt(rotCenter + new Vector2Int(dx, dy));
        // 시계 방향 90도 (화면 기준, y는 아래가 +): 새 (dx, dy) = 옛 (dy, -dx) 자리에서 옴
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                Vector2Int c = rotCenter + new Vector2Int(dx, dy);
                cells[c.x, c.y] = tmp[dy + 1, -dx + 1];
                view.RefreshCell(c, cells[c.x, c.y]);
            }
        rotTurns = (rotTurns + 1) % 4;
        GameAudio.Play("sfx_rumble", 0.5f, 1.3f);
        Shake(0.3f, 0.08f);
        AnubisToast.Show("회전 발판을 밟자 돌다리가 90도 돌았다.", 1.6f);
        Debug.Log($"[AnubisTrialBoard] {data.TrialId} 회전 다리 {rotTurns * 90}도", this);
    }

    private void RestoreRotation()
    {
        if (rotCenter.x < 0 || rotBase == null || cells == null) return;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                Vector2Int c = rotCenter + new Vector2Int(dx, dy);
                cells[c.x, c.y] = rotBase[dx + 1, dy + 1];
                if (view != null) view.RefreshCell(c, cells[c.x, c.y]);
            }
        rotTurns = 0;
    }

    // ================= 도착 (Arrive에서 부름) =================
    private IEnumerator ArriveNew(Vector2Int at, Cell t, Action<bool> handled)
    {
        handled(false);
        if (data == null || !data.IsNewStyle) yield break;
        if (t != Cell.GlyphPlate) glyphIdx = 0; // 글자 바닥에서 내려오면 이름을 처음부터 다시 부름
        switch (t)
        {
            case Cell.RitePlate:
                yield return ArriveRitePlate(at, handled);
                break;
            case Cell.GlyphPlate:
                yield return ArriveGlyph(at, handled);
                break;
            case Cell.Rotator:
                RotateBlock();
                break;
            case Cell.Marker:
                checkpoint = at;
                history.Clear();
                int id = markerId[at.x, at.y];
                if (id == 0 && !stationDone[2]) MarkStation(2, "이름을 끝까지 불렀다. 심장이 조금 가벼워진다.");
                if (id == 1 && !stationDone[4]) MarkStation(4, "길을 여는 자의 다리를 건넜다. 심장이 조금 가벼워진다.");
                break;
        }
    }

    // ================= 장치 =================
    private void OpenNewDevice(int kind, Vector2Int at, AnubisTrialDevicePanel panel, Action closed)
    {
        switch (kind)
        {
            case DevHours:
                if (devicesSolved.Contains(kind)) { AnubisToast.Show("원판은 이미 새벽을 가리킨다.", 1.8f); return; }
                panel.OpenHours(HourNames, LoadIcons("Hour_", 6), HoursOrder, () => SolveDevice(kind, at), () => WrongDevice("시간의 순서가 틀렸다."), closed);
                break;
            case DevFamily:
                if (devicesSolved.Contains(kind)) { AnubisToast.Show("가문의 별은 이미 이어졌다.", 1.8f); return; }
                panel.OpenFamily(StarNames, AnubisTrialState.Seed + 41, StarsOrder, () => SolveDevice(kind, at), () => WrongDevice("별을 잇는 순서가 틀렸다."), closed);
                break;
            case DevCartouche:
                Sprite[] glyphs = LoadIcons("Glyph_", 6);
                panel.OpenCartouche(glyphs, GlyphNames, answer, reverseRead, glyphs.Length > 2 ? glyphs[2] : null, () => SolveDevice(kind, at), closed);
                break;
        }
    }

    private void SolvedNewDevice(int kind)
    {
        if (!data.IsNewStyle) return;
        if (data.IsMain)
        {
            if (kind == DevHours) MarkStation(0, "태양의 배가 새벽에 닿았다. 심장이 조금 가벼워진다.");
            if (kind == DevFamily) MarkStation(3, "가문의 별이 이어졌다. 심장이 조금 가벼워진다.");
            return;
        }
        if ((kind == DevHours && data.Kind == AnubisTrialKind.Hours) || (kind == DevFamily && data.Kind == AnubisTrialKind.Stars))
            StartCoroutine(ClearAfterPanel());
    }

    private IEnumerator ClearAfterPanel()
    {
        while (AnubisTrialDevicePanel.IsOpen) yield return null;
        yield return ClearRoutine();
    }

    private void WrongDevice(string msg)
    {
        AnimalHint.ReportFail(HintKey);
        Shake(0.3f, 0.1f);
        if (!data.IsMain) return; // 서브는 창 안에서 다시
        mistakes++;
        AnubisToast.Show(msg + "\n" + GaugeLine(), 2.5f);
        UpdateHud();
        if (MistakeLimit > 0 && mistakes >= MistakeLimit) StartCoroutine(FailAfterPanel("암무트가 완전히 깨어났다."));
    }

    private IEnumerator FailAfterPanel(string reason)
    {
        var panel = AnubisTrialDevicePanel.Get(art != null ? art.font : null);
        if (AnubisTrialDevicePanel.IsOpen) panel.Close();
        yield return null;
        BeginFail(reason);
    }

    private static Sprite[] LoadIcons(string prefix, int count)
    {
        var list = new Sprite[count];
        for (int i = 0; i < count; i++) list[i] = Resources.Load<Sprite>(ArtPath + prefix + i);
        return list;
    }

    // ================= 메인: 구간과 심장 =================
    private void MarkStation(int i, string msg)
    {
        if (stationDone[i]) return;
        stationDone[i] = true;
        GameAudio.Play("sfx_puzzle_solved", 0.5f, 1.1f);
        AnubisToast.Show($"{msg} ({StationsDone()}/5)", 2.5f);
        Debug.Log($"[AnubisTrialBoard] 메인 구간 통과: {StationNames[i]} ({StationsDone()}/5)", this);
        UpdateHeart();
        UpdateHud();
    }

    private int StationsDone()
    {
        int n = 0;
        foreach (bool b in stationDone) if (b) n++;
        return n;
    }

    // 심장 무게 = 깃털 + 남은 구간 수 (그림의 숫자도 바꿈)
    private void UpdateHeart()
    {
        if (data == null || !data.IsMain) return;
        TrialObj heart = null, feather = null;
        foreach (var o in objs) { if (o.Kind == ObjKind.Heart) heart = o; if (o.Kind == ObjKind.Feather) feather = o; }
        if (heart == null) return;
        int f = feather != null ? feather.Weight : 1;
        heart.Weight = f + (5 - StationsDone());
        if (heart.Label != null) heart.Label.text = heart.Weight.ToString();
    }

    private void JudgeHeart()
    {
        int done = StationsDone();
        Debug.Log($"[AnubisTrialBoard] 판결: 통과 구간 {done}/5", this);
        GameAudio.Play("sfx_th_stone", 0.6f, 0.7f);
        if (done >= 5)
        {
            StartCoroutine(ClearRoutine());
            return;
        }
        var miss = new List<string>();
        for (int i = 0; i < 5; i++) if (!stationDone[i]) miss.Add(StationNames[i]);
        mistakes++;
        Shake(0.4f, 0.12f);
        AnimalHint.ReportFail(HintKey);
        AnubisToast.Show($"저울이 심장 쪽으로 기운다! 아직 지나지 않은 곳: {string.Join(", ", miss)}\n{GaugeLine()}", 3.5f);
        UpdateHud();
        if (MistakeLimit > 0 && mistakes >= MistakeLimit) BeginFail("심장이 깃털보다 무거운 채로 판결을 받았다.");
    }

    // ================= 안내 =================
    private void AppendFacingNew(StringBuilder sb, Vector2Int f)
    {
        if (!InBounds(f) || symbol == null) return;
        switch (CellAt(f))
        {
            case Cell.Stele:
            {
                int i = steleIndex[f.x, f.y];
                sb.Append("<color=#FFE6A0>앞 비석 ").Append(i + 1).Append(": ").Append(i >= 0 && i < clueTexts.Length ? clueTexts[i] : "글자가 닳았다").Append("</color>\n");
                break;
            }
            case Cell.RitePlate: sb.Append("<size=85%>앞: 의식 바닥판 - ").Append(RiteNames[Mathf.Clamp(symbol[f.x, f.y], 0, 5)]).Append("</size>\n"); break;
            case Cell.GlyphPlate: sb.Append("<size=85%>앞: 상형문자 - ").Append(GlyphNames[Mathf.Clamp(symbol[f.x, f.y], 0, 5)]).Append("</size>\n"); break;
            case Cell.Statue: sb.Append("<size=85%>앞: 자칼 사제 석상 ").Append(statueIndex[f.x, f.y] + 1).Append(moonListening ? " - E로 누르기" : "").Append("</size>\n"); break;
            case Cell.Bell: sb.Append("<color=#9FE0FF>앞: 의식의 종 - E로 울리기 (순서를 보여 줌)</color>\n"); break;
            case Cell.Rotator: sb.Append("<size=85%>앞: 회전 발판 - 밟을 때마다 돌다리가 90도 돎</size>\n"); break;
        }
    }

    private void AppendKindNew(StringBuilder sb)
    {
        switch (data.Kind)
        {
            case AnubisTrialKind.Hours:
                sb.Append("<size=85%>단서 비석 ").Append(clueTexts.Length).Append("개를 읽고, 가운데 원판에 여섯 신의 순서를 넣자.</size>");
                break;
            case AnubisTrialKind.Rites:
                if (moonListening || (sunDone && riteShowing)) sb.Append("<size=85%>밤: 석상 ").Append(moonInput).Append('/').Append(answer2.Length).Append(" (마지막에 빛난 눈부터 거꾸로 E)</size>");
                else if (sunDone) sb.Append("<size=85%>밤: 종을 치면 석상의 눈을 다시 보여 준다.</size>");
                else sb.Append("<size=85%>낮: ").Append(ritesListening ? $"{riteInput}/{riteLen}개 밟음" : $"종(E)을 쳐서 {riteLen}개의 순서를 보자").Append("  (라운드 ").Append(riteLen - FirstRoundLength() + 1).Append("/3)</size>");
                break;
            case AnubisTrialKind.Name:
                sb.Append("<size=85%>카르투시: ").Append(NameKnown ? "읽음" : "아직 안 읽음 (먼저 읽자)").Append("   지금까지 부른 글자: ").Append(glyphIdx).Append("</size>");
                break;
            case AnubisTrialKind.Stars:
                sb.Append("<size=85%>단서 비석 ").Append(clueTexts.Length).Append("개 (첫 비석이 잇는 규칙), 가운데 가문의 별에 순서를 넣자.</size>");
                break;
        }
    }

    private void AppendMainNew(StringBuilder sb)
    {
        int done = StationsDone();
        sb.Append("<size=85%>심장의 무게: 깃털 + ").Append(5 - done).Append("kg (구간을 지날 때마다 가벼워짐)</size>\n<size=80%>");
        for (int i = 0; i < 5; i++)
        {
            if (i > 0) sb.Append("  ");
            sb.Append(stationDone[i] ? "<color=#9FE08A>" : "<color=#C9B48A>").Append(StationNames[i]).Append(stationDone[i] ? " 통과" : "").Append("</color>");
        }
        sb.Append("</size>");
        if (ritesListening) sb.Append("\n<size=85%>의식: ").Append(riteInput).Append('/').Append(riteLen).Append("</size>");
        if (glyphIdx > 0) sb.Append("\n<size=85%>이름: ").Append(glyphIdx).Append("글자 불렀음</size>");
    }

    // ================= 힌트 (H) =================
    private string AnswerText(string[] names, int[] order, int count)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < order.Length && i < count; i++)
        {
            if (i > 0) sb.Append(" > ");
            sb.Append(order[i] >= 0 && order[i] < names.Length ? names[order[i]] : "?");
        }
        return sb.ToString();
    }

    private string HintNew(int stage)
    {
        switch (data.Kind)
        {
            case AnubisTrialKind.Hours:
                if (stage == 0) return "케프리: 비석 다섯 개를 다 읽자. '바로 다음', '보다 뒤' 같은 말을 자리 표에 하나씩 적으면 순서가 하나로 정해져.";
                return "케프리: " + (stage == 1 ? "처음 둘은 " + AnswerText(HourNames, answer, 2) + "야." : "순서는 " + AnswerText(HourNames, answer, 6) + "야.");
            case AnubisTrialKind.Rites:
                if (stage == 0) return "케프리: 낮엔 종을 치고 빛난 바닥판을 같은 순서로 밟아. 라운드마다 하나씩 길어져. 밤엔 마지막에 빛난 석상부터 거꾸로 E.";
                if (moonListening)
                {
                    int left = answer2.Length - moonInput;
                    var order = new List<string>();
                    for (int k = 0; k < (stage == 1 ? 1 : left); k++) order.Add("석상 " + (answer2[answer2.Length - 1 - moonInput - k] + 1));
                    return "케프리: 다음은 " + string.Join(" > ", order) + "야. (석상 번호는 왼쪽 위부터)";
                }
                if (ritesListening && riteInput < answer.Length)
                {
                    view.GlowSymbol(answer[riteInput], true, new Color(0.55f, 1f, 0.6f));
                    StartCoroutine(UnglowLater(answer[riteInput], 0.8f));
                    return stage == 1 ? $"케프리: 다음은 {RiteNames[answer[riteInput]]}이야. 초록으로 빛났어."
                                      : "케프리: 이번 라운드 순서는 " + AnswerText(RiteNames, answer, riteLen) + "야.";
                }
                return "케프리: 먼저 종(E)을 쳐서 순서를 보자.";
            case AnubisTrialKind.Name:
                if (stage == 0) return "케프리: 카르투시의 자칼이 바라보는 쪽 끝에서부터 읽어. 바닥 글자를 그 순서대로만 밟고, 끝 글자 다음엔 다시 첫 글자야.";
                if (!NameKnown) return "케프리: 아래쪽의 카르투시(장치)부터 읽자.";
                if (answer.Length == 0) return null;
                return "케프리: " + (stage == 1 ? $"이름은 {GlyphNames[answer[0]]}부터야. 지금 밟을 글자는 {GlyphNames[answer[glyphIdx % answer.Length]]}."
                                                : "이름은 " + AnswerText(GlyphNames, answer, answer.Length) + "야. 이 순서를 계속 되풀이해.");
            case AnubisTrialKind.Stars:
                if (stage == 0) return "케프리: 첫 비석이 잇는 규칙이야. 나머지 비석으로 가문의 관계를 정리하면 순서가 나와.";
                return "케프리: " + (stage == 1 ? "처음 둘은 " + AnswerText(StarNames, answer, 2) + "야." : "순서는 " + AnswerText(StarNames, answer, 5) + "야.");
        }
        return null;
    }

    private IEnumerator UnglowLater(int sym, float t)
    {
        yield return new WaitForSeconds(t);
        view.GlowSymbol(sym, false, Color.white);
    }

    // 메인 힌트: 아직 지나지 않은 첫 구간의 답 (서브에서 풀었던 그 답)
    private string HintMainNew(int stage)
    {
        if (stage == 0) return "케프리: 서브 시험에서 풀었던 답을 그대로 써. 시간 원판 > 의식의 종 > 이름의 미로 > 가문의 별 > 회전 다리, 다섯을 다 지나야 심장이 깃털과 같아져. 그 전에 레버를 밀면 암무트가 깨어나.";
        for (int i = 0; i < 5; i++)
        {
            if (stationDone[i]) continue;
            bool full = stage >= 2;
            switch (i)
            {
                case 0: return "케프리: 시간 원판 - " + AnswerText(HourNames, answer3, full ? 6 : 2) + (full ? "" : " ...");
                case 1: return "케프리: 의식 - " + AnswerText(RiteNames, answer, full ? answer.Length : 2) + (full ? "" : " ...") + " (종을 먼저 치자)";
                case 2: return "케프리: 이름 - " + AnswerText(GlyphNames, answer2, full ? answer2.Length : 2) + (full ? " 를 되풀이" : " ...");
                case 3: return "케프리: 가문의 별 - " + AnswerText(StarNames, answer4, full ? 5 : 2) + (full ? "" : " ...");
                default: return "케프리: 회전 발판을 밟아 돌다리가 위아래로 이어지게 하자. 한 번 밟을 때마다 90도.";
            }
        }
        return "케프리: 다섯 구간을 모두 지났어. 이제 판결 레버를 밀자!";
    }

}
