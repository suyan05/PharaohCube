using System;
using System.Collections.Generic;
using UnityEngine;

// [추가] 아누비스 걷는 시험 한 판의 데이터 (서브 A1~A4, 메인 "두 진리의 방")
// - 만들기: Tools > Anubis > 걷는 시험 설치 (AnubisTrialSetup)가 Assets/Scripts/Puzzles/Anubis/Data/Trial/ 에 자동 생성
// - 한 판에 문제 세트(변형) 3개: 가 / 나 / 다. 다시 도전할 때마다 다음 세트
// - 지도 글자 (위가 북쪽)
//   #  벽            (공백) 구덩이(못 감)     .  바닥
//   P  시작(밝음)      p  시작(어둠)          G  출구(밟으면 통과)
//   k  확인 지점(밝음)  ;  확인 지점(어둠, 자칼이 다음 길을 보여 줌) - 단지 c와 겹치지 않게 ; 를 씀
//   ,  어둠 속 진짜 바닥  x  어둠 속 가짜 바닥(밟으면 무너짐)
//   t  참 고백 칸       f  거짓 고백 칸(밟으면 무너짐)
//   a~d  밀 수 있는 단지  A~D  단지 받침(a는 A에)
//   =  저울대 칸(물건만 올림)  F  받침점  K  판결 레버(부딪히면 판결)
//   H  심장(고정)  M  마아트의 깃털(고정)  o  망자의 짐(고정)  w  들어 옮기는 토트의 추
//   [추가] 새 시험 (다른 방 메인 퍼즐 방식)
//   L  단서 비석(E로 읽음, 지도 순서대로 clues)   W  자칼 사제 석상(밤에 눈이 빛남, E로 누름)   Y  의식의 종(E: 순서 보여 주기)
//   Q R S T U V  의식 바닥판 0~5 (물, 나트론, 갈고리, 단지, 붕대, 가면)
//   g h i j l m  상형문자 바닥판 0~5 (앙크, 깃털, 자칼, 물결, 눈, 갈대)
//   5  밤의 시간 원판(라 방식)   6  가문의 별(호루스 방식)   7  카르투시(토트 방식, 이름 읽기)
//   O  회전 발판(소베크 방식, 밟으면 + 둘레 3x3이 90도 돎)   +  회전 블록 가운데   8 9  메인 구간 끝 표시(밟으면 그 구간 통과)
public enum AnubisTrialKind
{
    Canopic,     // A1 밀기
    Confession,  // A2 밟기
    Balance,     // A3 나르고 놓기
    JackalPath,  // A4 어둠 속 길 찾기
    Judgment,    // 메인
    // [추가] 다른 방 메인 퍼즐 방식 (값을 뒤에 붙여 예전 데이터 번호가 안 바뀌게)
    Hours,       // A1 라 방식: 단서 비석 + 6칸 원판 순서
    Rites,       // A2 바스테트 방식: 낮엔 빛난 바닥판 순서대로 밟기, 밤엔 석상 눈을 거꾸로
    Name,        // A3 토트 방식: 카르투시를 읽는 방향대로 상형문자 바닥을 밟기
    Stars        // A4 호루스 방식: 가문 관계 단서로 별 잇는 순서 추론
}

[Serializable]
public class AnubisTrialVariant
{
    [Tooltip("세트 이름 (가 / 나 / 다)")]
    public string label = "가";

    [Tooltip("지도. 한 줄 = 한 행 (위쪽이 북쪽). 글자 뜻은 스크립트 맨 위 설명 참고")]
    [TextArea(6, 30)] public string map = "";

    [Header("무게 (kg)")]
    [Tooltip("w(토트의 추) 무게. 지도에서 왼쪽 위부터 읽는 순서")]
    public int[] tabletWeights = { 1, 2, 3 };
    [Tooltip("o(망자의 짐) 무게. 지도 순서")]
    public int[] loadWeights = { 6 };
    [Tooltip("단지 a, b, c, d 무게 (황금 단지 3 / 흙의 단지 1 / 흑요석 추 2 / 청동 그릇 5)")]
    public int[] jarWeights = { 3, 1, 2, 5 };
    [Range(1, 9)] public int heartWeight = 4;
    [Range(1, 9)] public int featherWeight = 1;

    [Header("고백 (A2, 메인)")]
    [Tooltip("망자가 지은 죄 번호 (AnubisConfessions.Deeds 순서)")]
    public int[] sins = new int[0];

    [Header("[추가] 새 시험 정답 / 단서")]
    [Tooltip("A1: 원판 순서(시간 아이콘 0~5) / A2: 낮 의식 순서(바닥판 0~5) / A3: 이름(상형문자 0~5) / A4: 별 잇는 순서(0~4) / 메인: 의식 순서 (A2와 같음)")]
    public int[] order = new int[0];
    [Tooltip("A2: 밤 석상 눈이 빛나는 순서 (석상 번호, 지도 순서). 거꾸로 눌러야 함 / 메인: 이름 (A3과 같음)")]
    public int[] order2 = new int[0];
    [Tooltip("메인: 시간 원판 정답 (A1과 같음)")]
    public int[] order3 = new int[0];
    [Tooltip("메인: 가문의 별 정답 (A4와 같음)")]
    public int[] order4 = new int[0];
    [Tooltip("A3: 카르투시를 오른쪽부터 읽어야 하면 켬")]
    public bool reverseRead;
    [Tooltip("단서 비석(L) 글. 지도에서 왼쪽 위부터 읽는 순서")]
    [TextArea(1, 3)] public string[] clues = new string[0];

    [Header("양피지 글 (방에서 찾는 양피지, 비우면 그대로)")]
    [TextArea(2, 6)] public string scrollText = "";

    public string[] Rows()
    {
        if (string.IsNullOrEmpty(map)) return new string[0];
        string[] raw = map.Replace("\r", "").Split('\n');
        var list = new List<string>();
        foreach (string r in raw) if (r.Length > 0) list.Add(r);
        return list.ToArray();
    }
}

[CreateAssetMenu(fileName = "AnubisTrial", menuName = "PharaohCube/Anubis/Trial Data")]
public class AnubisTrialData : ScriptableObject
{
    [Header("기본")]
    [SerializeField] private AnubisTrialKind kind = AnubisTrialKind.Canopic;
    [Tooltip("로그, 플래그용 이름 (A1, A2, A3, A4, MAIN)")]
    [SerializeField] private string trialId = "A1";
    [SerializeField] private string displayName = "카노푸스 단지의 방";
    [TextArea(2, 5)] [SerializeField] private string intro = "";
    [TextArea(1, 3)] [SerializeField] private string controls = "";

    [Header("보상 / 진행")]
    [Tooltip("통과하면 받는 아이템 (방 제단 잠금, 석문이 이 아이템을 봄)")]
    [SerializeField] private string rewardItemId = "";
    [Tooltip("이 방 양피지 ID (SCROLL_ANUBIS_1 ~ 4, 비우면 안 바꿈)")]
    [SerializeField] private string scrollId = "";

    [Header("어둠 / 자칼")]
    [Tooltip("판 전체가 어두움 (A4)")]
    [SerializeField] private bool darkAll;
    [Tooltip("자칼 발자국이 남아 있는 시간 (초)")]
    [Range(1f, 10f)] [SerializeField] private float footprintSeconds = 4f;
    [Tooltip("우아스 지팡이(Q)로 발자국을 다시 부르는 횟수 (메인). 0이면 확인 지점을 다시 밟을 때마다 보여 줌")]
    [Range(0, 5)] [SerializeField] private int howlUses = 0;

    [Header("고백 (A2, 메인)")]
    [Tooltip("켜면 '했다'와 '하지 않았다' 고백이 섞임 (기록에 있는 죄를 '했다'고 하면 참)")]
    [SerializeField] private bool mixedLines;

    [Header("암무트 각성 (메인)")]
    [Tooltip("실수 몇 번이면 심판 실패인지. 0이면 게이지 없음 (서브)")]
    [Range(0, 10)] [SerializeField] private int maxMistakes = 0;

    [Header("문제 세트 (가 / 나 / 다)")]
    [SerializeField] private List<AnubisTrialVariant> variants = new List<AnubisTrialVariant>();

    public AnubisTrialKind Kind => kind;
    public string TrialId => trialId;
    public string DisplayName => displayName;
    public string Intro => intro;
    public string Controls => controls;
    public string RewardItemId => rewardItemId;
    public string ScrollId => scrollId;
    public bool DarkAll => darkAll;
    public float FootprintSeconds => footprintSeconds;
    public int HowlUses => howlUses;
    public int MaxMistakes => maxMistakes;
    public bool IsMain => kind == AnubisTrialKind.Judgment;
    public bool IsNewStyle => kind >= AnubisTrialKind.Judgment; // [추가] 새 시험 (메인 포함)
    public bool MixedLines => mixedLines || IsMain;
    public int VariantCount => variants != null ? variants.Count : 0;

    public AnubisTrialVariant GetVariant(int index)
    {
        if (VariantCount == 0) return null;
        int i = ((index % VariantCount) + VariantCount) % VariantCount;
        return variants[i];
    }

#if UNITY_EDITOR
    public void EditorFill(AnubisTrialKind k, string id, string title, string introText, string controlText,
        string reward, string scroll, bool dark, float footprint, int howl, int mistakes, bool mixed, List<AnubisTrialVariant> sets)
    {
        mixedLines = mixed;
        kind = k;
        trialId = id;
        displayName = title;
        intro = introText;
        controls = controlText;
        rewardItemId = reward;
        scrollId = scroll;
        darkAll = dark;
        footprintSeconds = footprint;
        howlUses = howl;
        maxMistakes = mistakes;
        variants = sets;
    }
#endif
}
