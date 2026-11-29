using System.Collections.Generic;
using UnityEngine;

// [자동 생성] Tools/AnubisArt/anubis_murals.py 가 만든 아누비스 벽화 조각 위치표 (직접 고치지 말 것)
// 벽화 1280x720 픽셀, 왼쪽 위 0,0 / 조각 그림의 가운데. 그림을 다시 뽑으면 이 파일도 같이 바뀜
public static class AnubisMuralArt
{
    private static readonly Dictionary<string, Vector2> Table = new Dictionary<string, Vector2>
    {
        { "AnubisS1/anubis", new Vector2(613.5f, 367.0f) },
        { "AnubisS1/bier", new Vector2(561.5f, 528.5f) },
        { "AnubisS1/glow", new Vector2(560.5f, 420.5f) },
        { "AnubisS1/jars", new Vector2(248.0f, 540.5f) },
        { "AnubisS2/feather", new Vector2(1078.5f, 484.5f) },
        { "AnubisS2/floor", new Vector2(643.5f, 558.0f) },
        { "AnubisS2/judges", new Vector2(624.0f, 179.5f) },
        { "AnubisS2/soul", new Vector2(428.0f, 480.5f) },
        { "AnubisS3/ammit", new Vector2(1098.0f, 514.5f) },
        { "AnubisS3/anubis", new Vector2(402.5f, 400.0f) },
        { "AnubisS3/scale", new Vector2(640.0f, 427.0f) },
        { "AnubisS3/soul", new Vector2(158.0f, 484.0f) },
        { "AnubisS3/thoth", new Vector2(873.0f, 400.5f) },
        { "AnubisS4/gate", new Vector2(1140.5f, 418.0f) },
        { "AnubisS4/jackal", new Vector2(889.0f, 510.0f) },
        { "AnubisS4/light", new Vector2(1108.5f, 181.0f) },
        { "AnubisS4/plate", new Vector2(1140.0f, 160.0f) },
        { "AnubisS4/soul", new Vector2(228.0f, 484.0f) },
        { "AnubisS4/trail", new Vector2(542.5f, 582.0f) },
        { "AnubisW1/player", new Vector2(1140.0f, 474.5f) },
        { "AnubisW1/rays", new Vector2(807.0f, 360.0f) },
        { "AnubisW2/player", new Vector2(160.0f, 474.5f) },
        { "AnubisW2/rays", new Vector2(807.0f, 360.0f) },
        { "AnubisW3/player", new Vector2(160.0f, 474.5f) },
        { "AnubisW3/rays", new Vector2(807.0f, 360.0f) },
        { "AnubisW4/player", new Vector2(640.0f, 474.5f) },
        { "AnubisW4/rays", new Vector2(807.0f, 360.0f) },
    };

    public static Vector2 Pos(string art, string layer)
    {
        if (Table.TryGetValue($"{art}/{layer}", out Vector2 p)) return p;
        Debug.LogWarning($"[아누비스 벽화] 위치표에 없음: {art}/{layer}");
        return new Vector2(640f, 360f);
    }
}
