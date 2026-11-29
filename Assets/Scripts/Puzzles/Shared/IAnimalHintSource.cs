// [추가] 동물 힌트(AnimalHint)에 지금 퍼즐 상태를 알려 주는 통로
// 퍼즐 판 스크립트가 구현함 (SobekBoard, SobekIllusionBoard, AnubisTrialBoard, 바스테트 퍼즐 등)
public interface IAnimalHintSource
{
    // 지금 이 퍼즐을 풀고 있는지 (판 안에 있고, 아직 안 풂)
    bool HintActive { get; }

    // 퍼즐 이름. 바뀌면 힌트 단계가 1단계로 돌아감
    string HintKey { get; }

    // stage 0 = 방향만, 1 = 첫 수, 2 = 거의 정답. null이면 그 단계 없음 (앞 단계를 다시 보여 줌)
    string GetHint(int stage);
}
