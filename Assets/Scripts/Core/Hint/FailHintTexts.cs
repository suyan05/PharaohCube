using System;
using System.Collections.Generic;
using System.Text;

// [추가] 3번 틀리면 나오는 힌트 문구표 (퍼즐 이름 -> 1단계 방향 / 2단계 규칙 / 3단계 거의 정답)
// 키 = PuzzleBase 퍼즐의 클래스 이름, 또는 FailHint.Report에 넘기는 이름
// 3단계가 퍼즐마다 바뀌는 정답이면(라 P1/P4/P5) 퍼즐에서 지금 정답을 읽어서 만듦
public static class FailHintTexts
{
    private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        // ================= 라 =================
        { "ShadowClockPuzzle", new[] {
            "그림자는 해의 반대쪽으로 눕는다. 다이얼의 그림자가 어느 쪽을 향하는지 먼저 봐.",
            "그림자가 서쪽이면 해는 동쪽(새벽), 동쪽이면 해는 서쪽(황혼), 짧으면 정오. 밤엔 그림자가 해 쪽을 향해.",
            null } },
        { "DayCyclePuzzle", new[] {
            "해는 동쪽에서 떠서 서쪽으로 진다. 벽화를 하루가 흐르는 순서로 놓아 봐.",
            "카드의 그림자만 보고 시간을 읽어. 그림자 시계(P1)에서 배운 규칙 그대로야.",
            null } },
        { "SunCyclePuzzle", new[] {
            "해의 하루를 떠올려 봐. 떠오르고, 높이 뜨고, 지고... 그다음은?",
            "밤의 해는 죽지 않아. 태양의 배를 타고 저승의 강을 건너 다시 돌아와.",
            null } },

        // ================= 호루스 =================
        { "HorusSunMirrors", new[] {
            "세트의 붉은 돌에 빛이 닿으면 꺼져. 빛이 지나는 길을 한 칸씩 따라가 봐.",
            "거울은 E를 누를 때마다 / -> \\ -> 눕힘 순서. 눕힌 거울은 빛이 그냥 지나가.",
            "빛은 관측대 매의 눈까지 길게 돌아가야 해. 한 번은 자기가 지나온 길을 가로질러." } },
        { "MirrorWingPuzzle", new[] {
            "매의 날개는 좌우가 똑같아. 가운데 축을 기준으로 봐.",
            "한쪽 날개를 그리면 반대쪽은 거울처럼 같은 모양이야.",
            "붉게 빛나는 선은 틀린 선이야. 축 힌트에 맞춰 반대쪽을 따라 그려." } },
        { "ConstellationChartPuzzle", new[] {
            "도판 그림의 별자리 모양 그대로 별을 이어 봐.",
            "꺼진 별은 맞는 별 조각을 끼워야 켜져.",
            "성도판을 닫았다 다시 열면 흐린 길잡이 선이 잠깐 보여. 그 선을 기억해서 이어." } },
        { "WedjatRestorePuzzle", new[] {
            "토트는 부서진 눈을 아무렇게나 맞추지 않았어. 순서가 있었지.",
            "가장 큰 조각부터 작은 조각 순서로. 1/2 -> 1/4 -> 1/8 -> 1/16 -> 1/32 -> 1/64.",
            "모양이 같은 자리에, 큰 조각부터 하나씩. 작은 조각을 먼저 넣으면 전부 흩어져." } },
        { "HorusSealWalk", new[] {
            "벽화 '매의 비행' 첫 장면부터 순서를 다시 봐.",
            "동쪽 해 표시를 밟고 시작해. 걷는 동안 세트의 붉은 눈빛을 피해.",
            "벽화 순서대로 별 구멍 5개를 차례로 밟아. 눈빛이 다른 쪽을 볼 때 움직여." } },
        { "StarPathLockPuzzle", new[] {
            "벽화 '매의 비행' 첫 장면부터 순서를 다시 봐.",
            "매는 동쪽(해 뜨는 곳)에서 날아올라 하늘 한가운데 앉아.",
            "벽화에 그려진 순서대로 별을 하나씩 이어." } },
        { "HorusBoatRace", new[] {
            "세트의 붉은 돌배를 물에 밀어 넣으면 가라앉아서 다리가 돼.",
            "배는 밀기만 되고 당길 수 없어. 벽에 붙은 배는 못 빼니까 R로 한 수 되돌려.",
            "먼저 돌배로 강에 다리를 놓고, 그다음 나무배 두 척을 별 자리로 밀어." } },
        { "HorusSkyRings", new[] {
            "북쪽 금빛 선에 흐리게 보이는 그림이 정답이야. 안쪽부터 해, 달, 매, 왕관.",
            "레버 하나는 고리 두 겹을 같이 돌려 (1+2, 2+3, 3+4, 4+1). 하나만 돌릴 수는 없어.",
            "레버 4개를 다 써야 하고, 최소 5번이면 돼. 한 고리를 맞춘 뒤 그 고리를 안 건드리는 레버로 나머지를 맞춰." } },
        { "SkyAlignPuzzle", new[] {
            "제단의 글을 다시 읽어 봐. 별이 떠오르는 순서가 있어.",
            "세트의 붉은 별은 함정이야. 누르면 처음부터.",
            "흐리게 빛나는 별이 다음 차례야." } },

        // ================= 토트 =================
        { "ThothFresco", new[] {
            "조각 가장자리 그림이 이어지는 자리를 찾아봐.",
            "뒤집힌 조각은 붙지 않아. 오른쪽 클릭으로 똑바로 돌려.",
            "모서리 조각(가장자리가 반듯한 것)부터 놓으면 나머지가 쉬워져." } },
        { "ThothDesk", new[] {
            "벽화 '달과의 내기'에서 그 밤의 달 모양을 떠올려.",
            "그 밤 달은 왼쪽 절반만 빛났어. 달 모양을 말하는 기록이 수상해.",
            "'달은 둥근 보름달이었다'는 기록이 거짓이야." } },
        { "ThothMoonDial", new[] {
            "비석: 달은 오른쪽부터 차서, 둥글어진 뒤, 오른쪽부터 닳는다. 맨 위는 빛 없는 밤.",
            "맨 위에서 시계 방향으로 달이 점점 차올라. 초승 -> 오른쪽 반달 -> 차오름 -> 보름...",
            "...보름 -> 기욺 -> 왼쪽 반달 -> 그믐달. 바늘은 '내기의 밤' 왼쪽 반달 (> 6번)." } },
        { "ThothGlyphSpell", new[] {
            "벽화 '되찾은 눈' 맨 아래 다섯 글자를 다시 봐. 따오기는 어느 쪽을 보고 있어?",
            "글은 새가 바라보는 쪽에서 시작돼. 따오기가 오른쪽을 보니 오른쪽부터 읽어.",
            "달 -> 눈 -> 갈대 펜 -> 저울 -> 따오기." } },
    };

    public static bool Has(string key) => key != null && Table.ContainsKey(key);

    public static string Get(string key, int stage, PuzzleBase puzzle)
    {
        string[] lines;
        if (key == null || !Table.TryGetValue(key, out lines)) return "벽에 새겨진 단서를 다시 읽어 보자.";
        stage = Math.Max(0, Math.Min(stage, lines.Length - 1));
        string live = stage == 2 ? LiveAnswer(key, puzzle) : null;
        if (live != null) return live;
        for (int s = stage; s >= 0; s--) if (!string.IsNullOrEmpty(lines[s])) return lines[s];
        return lines[0];
    }

    // 라 P1/P4/P5: 낮/밤마다 정답이 달라서 퍼즐에서 지금 정답을 읽음
    private static string LiveAnswer(string key, PuzzleBase puzzle)
    {
        try
        {
            if (puzzle is ShadowClockPuzzle p1) return $"지금 다이얼의 그림자는 '{ShadowClockPuzzle.ToKorean(p1.CurrentTime)}'를 가리켜.";
            if (puzzle is DayCyclePuzzle p4) return "왼쪽부터: " + Join(p4.SlotCount, i => ShadowClockPuzzle.ToKorean(p4.SolutionAt(i)));
            if (puzzle is SunCyclePuzzle p5) return "순서: " + Join(p5.AnswerLength, i => SunCyclePuzzle.ToKorean(SunCyclePuzzle.AnswerAt(i)));
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning($"[FailHint] 정답 읽기 실패 ({key}): {e.Message}");
        }
        return null;
    }

    private static string Join(int count, Func<int, string> at)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < count; i++)
        {
            if (i > 0) sb.Append(" -> ");
            sb.Append(at(i));
        }
        return sb.ToString();
    }
}
