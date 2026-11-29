using System.Collections.Generic;
using UnityEngine;

// [추가] 아누비스의 신전 벽화 복도 4장 대본 (바스테트, 소베크 벽화와 같은 방식: BastetMuralViewer + MuralStage 인형극)
// 벽화 하나를 보면
//   0) 그림 먼저: 깨끗한 벽화 + 제목 '벽화 n/4 - 이름' + 벽에 새겨진 글   (MU_AnubisP{n}_bg)
//   1) 올려다보기: 플레이어 등 뒤에서 낡은 벽화를 올려다보며 한마디        (MU_AnubisW{n}_*)
//   2) 이야기 연출: 벽화 속 인물이 움직이며 이야기를 보여 줌               (MU_AnubisS{n}_*)
// 그림: Tools/AnubisArt/anubis_murals.py / 위치표: AnubisMuralArt (같은 도구가 자동으로 만듦)
// 네 벽화가 곧 네 시험의 뿌리: 1 단지(A1) / 2 고백(A2) / 3 저울(A3, 메인) / 4 자칼의 길(A4)
public static class AnubisMuralScenes
{
    public const int Count = 4;
    public static readonly string[] Titles = { "미라를 만든 신", "마아트의 회랑", "심장의 저울", "자칼의 길" };

    // 벽에 새겨진 글 (수첩 메모에도 씀)
    public static readonly string[] WallLines =
    {
        "오시리스가 쓰러지자 자칼 머리의 신이 그 몸을 거두어 처음으로 미라를 만들었다. 몸속의 것은 네 단지에 나누어 담았다.",
        "망자는 42 심판관 앞을 지나며 하지 않은 죄를 하나씩 고백한다. 거짓을 밟은 발밑은 무너진다.",
        "토트가 적고 아누비스가 단다. 심장이 마아트의 깃털보다 무거우면, 저울 곁의 암무트가 그 심장을 삼킨다.",
        "두아트의 어둠에서는 자칼만이 길을 안다. 그 길 끝, 저울 너머에 큐브의 마지막 형판이 잠들어 있다."
    };

    // 올려다볼 때 '나'의 한마디
    private static readonly string[] LookLines =
    {
        "자칼 머리의 신이 누운 사람을 붕대로 감고 있어. 옆에 단지가 넷...",
        "앉아 있는 사람들이 끝도 없이 늘어서 있어. 바닥 한가운데가 꺼져 있고.",
        "저울이야. 한쪽엔 심장, 한쪽엔 깃털. 저 괴물이... 암무트구나.",
        "캄캄한 길 위에 빛나는 발자국. 저 문 위에서 빛나는 건... 형판?"
    };

    public const string Wall = "벽화";
    public const string Me = "나";
    public const string Anubis = "아누비스";
    public const string Khepri = "케프리";

    public static string Title(int index) => index >= 1 && index <= Count ? Titles[index - 1] : "벽화";
    public static string PictureTitle(int index, int number) => $"벽화 {number}/{Count}  -  {Title(index)}";
    public static string WallLine(int index) => index >= 1 && index <= Count ? WallLines[index - 1] : "";
    public static string PictureArt(int index) => $"AnubisP{index}";

    // 그림 다음에 이어질 연출. withLook = 올려다보기, withStory = 이야기 (둘 다 끄면 그림만)
    public static MuralShot[] For(int index, bool withLook, bool withStory)
    {
        if (index < 1 || index > Count)
        {
            Debug.LogWarning($"[아누비스 벽화] 모르는 벽화 번호: {index}");
            return new MuralShot[0];
        }
        var list = new List<MuralShot>();
        if (withLook) list.Add(Look(index).Say(Me, LookLines[index - 1]));
        if (withStory)
        {
            switch (index)
            {
                case 1: list.Add(FirstMummy()); break;
                case 2: list.Add(HallOfMaat()); break;
                case 3: list.Add(WeighingOfHeart()); break;
                default: list.Add(JackalRoad()); break;
            }
        }
        return list.ToArray();
    }

    // ================= 1) 올려다보기 =================
    private static MuralShot Look(int index)
    {
        string art = $"AnubisW{index}";
        float px = AnubisMuralArt.Pos(art, "player").x;
        return new MuralShot(art, art, 4.5f)
            .Camera(1.22f, 1f, new Vector2((px - 640f) * 0.45f, 50f), Vector2.zero)
            .Lay("rays").Lay("player", 1.2f, 1.1f)
            .Pulse("rays", 0.45f, 0.9f)
            .Move("player", new MuralPose(0f, 30f), MuralPose.Rest, 0f, 0.5f)
            .Dust(46);
    }

    // ================= 2) 이야기 연출 =================
    // 벽화 1: 사자 침상 위 오시리스 -> 아누비스가 나타나 붕대를 감음 -> 네 단지가 차례로 놓임
    private static MuralShot FirstMummy()
    {
        return new MuralShot("AnubisS1", "AnubisS1", 9f)
            .Camera(1.12f, 1f, new Vector2(-120f, 20f), new Vector2(40f, 0f))
            .Lay("glow").Lay("anubis").Lay("bier").Lay("jars")
            .Move("bier", new MuralPose(0f, 60f, 0f, 0f), MuralPose.Rest, 0f, 0.2f)
            .Move("anubis", MuralPose.Hidden, MuralPose.Rest, 0.2f, 0.4f)
            .Move("glow", MuralPose.Hidden, MuralPose.Rest, 0.4f, 0.55f)
            .Pulse("glow", 0.35f, 1.3f)
            .Move("jars", new MuralPose(-240f, 0f, 0f, 0f), MuralPose.Rest, 0.55f, 0.85f)
            .Say(Wall, "오시리스가 쓰러지자, 자칼 머리의 신이 그 몸을 거두었다.")
            .Say(Wall, "신은 몸을 붕대로 감아 처음으로 미라를 만들고, 몸속의 것은 네 단지에 나누어 담았다.")
            .Say(Me, "단지를 제자리에 두는 시험... 첫 번째 제단이 이 이야기구나.");
    }

    // 벽화 2: 42 심판관이 줄지어 앉음 -> 망자가 걸어 들어옴 -> 바닥 칸 일부가 꺼짐 -> 깃털이 빛남
    private static MuralShot HallOfMaat()
    {
        return new MuralShot("AnubisS2", "AnubisS2", 10f)
            .Camera(1.1f, 1f, new Vector2(0f, -60f), new Vector2(0f, 20f))
            .Lay("judges").Lay("floor").Lay("soul").Lay("feather", 2f, 0.8f)
            .Move("judges", new MuralPose(0f, -80f, 0f, 0f), MuralPose.Rest, 0f, 0.25f)
            .Move("floor", new MuralPose(0f, 40f, 0f, 0f), MuralPose.Rest, 0.15f, 0.35f)
            .Move("soul", new MuralPose(-300f, 0f, 0f, 1f), MuralPose.Rest, 0.3f, 0.6f)
            .Move("feather", MuralPose.Hidden, MuralPose.Rest, 0.65f, 0.85f)
            .Pulse("feather", 0.3f, 1.6f)
            .Say(Wall, "망자는 42 심판관 앞을 지나며 고백한다. 나는 훔치지 않았다. 나는 거짓말을 하지 않았다.")
            .Say(Wall, "참된 고백은 발을 받쳐 주고, 거짓을 밟은 발밑은 무너진다.")
            .Say(Me, "망자의 기록과 맞는 말만 밟으면 돼. 기록을 꼭 읽고 들어가자.");
    }

    // 벽화 3: 저울이 나타남 -> 아누비스와 토트 -> 망자 -> 암무트가 입을 벌린 채 기다림
    private static MuralShot WeighingOfHeart()
    {
        return new MuralShot("AnubisS3", "AnubisS3", 11f)
            .Camera(1.1f, 1.02f, new Vector2(-160f, 0f), new Vector2(80f, 10f))
            .Lay("scale").Lay("anubis").Lay("thoth").Lay("ammit", 1f, 1.2f).Lay("soul")
            .Move("scale", new MuralPose(0f, 60f, 0f, 0f), MuralPose.Rest, 0f, 0.2f)
            .Move("anubis", MuralPose.Hidden, MuralPose.Rest, 0.15f, 0.35f)
            .Move("thoth", MuralPose.Hidden, MuralPose.Rest, 0.3f, 0.5f)
            .Move("soul", new MuralPose(-200f, 0f, 0f, 1f), MuralPose.Rest, 0.45f, 0.65f)
            .Move("ammit", new MuralPose(200f, 0f, 0f, 0f), MuralPose.Rest, 0.65f, 0.85f)
            .Dust(16)
            .Say(Wall, "토트가 적고 아누비스가 단다. 심장은 왼쪽 접시에, 마아트의 깃털은 오른쪽 접시에.")
            .Say(Wall, "저울이 기울면, 곁에서 기다리던 암무트가 그 심장을 삼킨다. 삼켜진 자는 영원히 두아트를 떠돈다.")
            .Say(Me, "무게만이 아니라 받침에서 얼마나 떨어졌는지도 따져야 해. 저울추의 방에서 연습하자.");
    }

    // 벽화 4: 어둠 -> 자칼이 앞서 걸으며 발자국 -> 망자가 따라감 -> 문 위 형판이 빛남
    private static MuralShot JackalRoad()
    {
        return new MuralShot("AnubisS4", "AnubisS4", 10f)
            .Camera(1.1f, 1f, new Vector2(-200f, 20f), new Vector2(60f, 0f))
            .Lay("gate").Lay("light").Lay("plate", 2f, 0.9f).Lay("trail").Lay("jackal").Lay("soul")
            .Move("jackal", new MuralPose(-500f, 0f, 0f, 1f), MuralPose.Rest, 0f, 0.45f)
            .Move("trail", MuralPose.Hidden, MuralPose.Rest, 0.2f, 0.5f)
            .Move("soul", new MuralPose(-120f, 0f, 0f, 1f), MuralPose.Rest, 0.4f, 0.7f)
            .Move("light", MuralPose.Hidden, MuralPose.Rest, 0.7f, 0.85f)
            .Pulse("light", 0.4f, 1.2f)
            .Move("plate", MuralPose.Hidden, MuralPose.Rest, 0.72f, 0.9f)
            .Say(Wall, "두아트의 어둠에서는 자칼만이 길을 안다. 자칼이 밟지 않은 바닥은 망자를 삼킨다.")
            .Say(Wall, "길 끝, 저울 너머에 큐브의 마지막 형판이 잠들어 있다.")
            .Say(Me, "마지막 형판... 이것만 있으면 큐브가 완성돼.");
    }

    // 조각 추가 (위치는 AnubisMuralArt 표에서)
    private static MuralShot Lay(this MuralShot shot, string name, float bobAmp = 0f, float bobSpeed = 0f)
    {
        shot.layers.Add(new MuralLayer { name = name, pos = AnubisMuralArt.Pos(shot.art, name), bobAmp = bobAmp, bobSpeed = bobSpeed });
        return shot;
    }
}
