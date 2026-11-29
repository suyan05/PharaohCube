using System.Collections.Generic;
using System.Text;

// [추가] 42 심판관 앞의 "부정 고백" 글귀 모음 (A2 고백의 회랑, 메인 진실의 바닥)
// - 망자의 기록(지은 죄)에 없는 일을 "하지 않았다"고 하면 참
// - 메인은 "했다"는 고백도 섞임: 기록에 있는 일을 "했다"고 하면 참
public static class AnubisConfessions
{
    // { 한 일, 하지 않은 일 }
    public static readonly string[,] Deeds =
    {
        { "훔쳤다", "훔치지 않았다" },
        { "거짓말을 했다", "거짓말을 하지 않았다" },
        { "사람을 해쳤다", "사람을 해치지 않았다" },
        { "신전의 빵을 줄였다", "신전의 빵을 줄이지 않았다" },
        { "저울을 속였다", "저울을 속이지 않았다" },
        { "신을 모독했다", "신을 모독하지 않았다" },
        { "강물을 막았다", "강물을 막지 않았다" },
        { "성난 말을 퍼부었다", "성난 말을 퍼붓지 않았다" },
        { "남의 땅을 빼앗았다", "남의 땅을 빼앗지 않았다" },
        { "남의 말을 엿들었다", "남의 말을 엿듣지 않았다" },
        { "가축을 괴롭혔다", "가축을 괴롭히지 않았다" },
        { "남을 울게 했다", "남을 울게 하지 않았다" },
        { "제물을 빼돌렸다", "제물을 빼돌리지 않았다" },
        { "뇌물을 받았다", "뇌물을 받지 않았다" },
    };

    // [추가] 기록 조각 장치용: 죄 하나를 앞 조각 + 뒤 조각으로 나눈 것 (Deeds와 같은 순서)
    public static readonly string[,] Halves =
    {
        { "남의 물건을", "훔쳤다" },
        { "거짓말을", "했다" },
        { "사람을", "해쳤다" },
        { "신전의 빵을", "줄였다" },
        { "저울을", "속였다" },
        { "신을", "모독했다" },
        { "강물을", "막았다" },
        { "성난 말을", "퍼부었다" },
        { "남의 땅을", "빼앗았다" },
        { "남의 말을", "엿들었다" },
        { "가축을", "괴롭혔다" },
        { "남을", "울게 했다" },
        { "제물을", "빼돌렸다" },
        { "뇌물을", "받았다" },
    };

    public static int Count => Deeds.GetLength(0);

    public struct Line
    {
        public int Deed;
        public bool Positive; // true = "~했다", false = "~하지 않았다"
        public string Text => "나는 " + (Positive ? Deeds[Deed, 0] : Deeds[Deed, 1]);
    }

    // 칸 하나에 글귀를 정함 (참 칸이면 참인 글귀, 거짓 칸이면 거짓인 글귀)
    public static Line Pick(bool wantTrue, HashSet<int> sins, bool mixed, System.Random rnd)
    {
        var options = new List<Line>();
        for (int d = 0; d < Count; d++)
        {
            bool sinned = sins.Contains(d);
            // "하지 않았다"는 죄가 없을 때 참
            if (!sinned == wantTrue) options.Add(new Line { Deed = d, Positive = false });
            // "했다"는 죄가 있을 때 참 (메인만)
            if (mixed && sinned == wantTrue) options.Add(new Line { Deed = d, Positive = true });
        }
        if (options.Count == 0) return new Line { Deed = 0, Positive = false };
        return options[rnd.Next(options.Count)];
    }

    // 안내 패널용: "훔쳤다, 거짓말을 했다, ..."
    public static string RecordText(IEnumerable<int> sins)
    {
        var sb = new StringBuilder();
        foreach (int d in sins)
        {
            if (d < 0 || d >= Count) continue;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(Deeds[d, 0]);
        }
        return sb.Length > 0 ? sb.ToString() : "(없음)";
    }
}
