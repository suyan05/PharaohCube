using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [추가] 신전을 끝내고 형판을 받기 직전에 그 신의 일러스트를 화면 가득 보여 주는 공용 연출
// - 그림: Assets/image/Illustration/{Ra, Bastet, Thoth, Horus, Sobek, Anubis}.png
//   -> 메뉴 PharaohCube -> Hall -> 신 일러스트 연결 이 Resources/GodIllustrations.asset에 묶어 둠
// - 번호: 0 라, 1 바스테트, 2 토트, 3 호루스, 4 소베크, 5 아누비스 (HallCubeInsert.GodNames와 같은 순서)
// - 쓰는 곳: 라(RaFinaleCut), 토트(ThothCutscenes -> GodRevealStage), 호루스(HorusCutscenes -> GodRevealStage)
// - 그림이 없으면 아무것도 안 하고 바로 끝남 (각 방의 예전 연출 그대로)
// - [수정] 화면 연출(빛줄기, 이름 띠 등)은 GodRevealStage가 맡음, 여기는 그림 묶음 + 간단 재생만
[CreateAssetMenu(fileName = "GodIllustrations", menuName = "PharaohCube/God Illustrations")]
public class GodIllustration : ScriptableObject
{
    public const int Count = 6;
    private const string ResourcePath = "GodIllustrations";
    private const int SortingOrder = 1500; // 각 방 엔딩 화면(900~1000)보다 위
    private static GodIllustration cached;

    [Tooltip("0 라, 1 바스테트, 2 토트, 3 호루스, 4 소베크, 5 아누비스")]
    public Sprite[] sprites = new Sprite[Count];

    public static GodIllustration Main
    {
        get
        {
            if (cached == null) cached = Resources.Load<GodIllustration>(ResourcePath);
            return cached;
        }
    }

    public static Sprite Get(int god)
    {
        GodIllustration set = Main;
        if (set == null || set.sprites == null || god < 0 || god >= set.sprites.Length) return null;
        return set.sprites[god];
    }

    // 일러스트 + 이름 + 신성한 효과 (GodRevealStage) -> E / Space / 클릭 (또는 holdSeconds가 지나면) -> 사라짐
    // [수정] 예전엔 검은 화면 + 그림 + 아래 이름만 -> 라 엔딩처럼 번쩍, 빛줄기, 빛 입자, 이름 띠까지
    // 대사를 그림 위에 띄우려면 Play 대신 GodRevealStage.Create -> Open -> (대사) -> Close 를 직접 부름
    public static IEnumerator Play(int god, float holdSeconds = 6f)
    {
        GodRevealStage cut = GodRevealStage.Create(god, null, SortingOrder);
        if (cut == null) yield break;
        yield return cut.Open();
        yield return WaitPress(holdSeconds);
        yield return cut.Close();
    }

    private static IEnumerator WaitPress(float holdSeconds)
    {
        yield return new WaitForSecondsRealtime(0.5f); // 바로 넘어가지 않게
        for (float t = 0f; t < holdSeconds && !Cine.Skipping; t += Time.unscaledDeltaTime)
        {
            if (Pressed()) yield break;
            yield return null;
        }
    }

    private static bool Pressed()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool key = kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        return key || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

#if UNITY_EDITOR
    public void EditorSetup(Sprite[] list) => sprites = list;
#endif
}
