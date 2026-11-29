using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [추가] 아누비스 방 대사 도우미 (팀 DialogueBox: 초상화 + 이름 + 글) - 소베크 방 SobekStory와 같은 방식
// - 씬에 하나 (Managers/AnubisStory). 초상화만 연결 (신전 리모델링 메뉴가 자동으로 붙임)
// - AnubisStory.Say("케프리", "...", "나", "...") 처럼 "이름, 글" 짝으로 부름
// - 연출 안에서는 yield return AnubisStory.SayRoutine(...) 으로 끝날 때까지 기다림
public class AnubisStory : MonoBehaviour
{
    public const string Anubis = "아누비스";
    public const string Thoth = "토트";
    public const string Khepri = "케프리";
    public const string Me = "나";

    [Header("초상화 (비우면 글만)")]
    [SerializeField] private Sprite anubisPortrait;
    [SerializeField] private Sprite khepriPortrait;
    [SerializeField] private Sprite mePortrait;

    private static AnubisStory instance;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private static AnubisStory Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<AnubisStory>();
            return instance;
        }
    }

    public static DialogueLine[] Lines(params string[] speakerTextPairs)
    {
        var lines = new List<DialogueLine>();
        for (int i = 0; i + 1 < speakerTextPairs.Length; i += 2)
        {
            var line = new DialogueLine(speakerTextPairs[i], speakerTextPairs[i + 1]);
            line.portrait = PortraitOf(speakerTextPairs[i]);
            lines.Add(line);
        }
        return lines.ToArray();
    }

    public static void Say(Action finished, params string[] speakerTextPairs)
    {
        DialogueLine[] lines = Lines(speakerTextPairs);
        if (lines.Length == 0) { finished?.Invoke(); return; }
        DialogueBox.Play(lines, finished);
    }

    public static void Say(params string[] speakerTextPairs) => Say(null, speakerTextPairs);

    // 연출 코루틴 안에서 (Cine.Begin 뒤) 대사가 끝날 때까지 기다림
    public static IEnumerator SayRoutine(params string[] speakerTextPairs)
    {
        yield return Cine.Say(Lines(speakerTextPairs));
    }

    public static bool Busy => DialogueBox.IsOpen || DialogueBox.ClosedFrame == Time.frameCount;

    private static Sprite PortraitOf(string speaker)
    {
        AnubisStory s = Instance;
        if (s == null) return null;
        if (speaker == Anubis) return s.anubisPortrait;
        if (speaker == Khepri) return s.khepriPortrait;
        if (speaker == Me) return s.mePortrait;
        return null;
    }

    public static bool HasFlag(string f) => !string.IsNullOrEmpty(f) && GameManager.Instance != null && GameManager.Instance.HasFlag(f);

    public static void SetFlag(string f)
    {
        if (!string.IsNullOrEmpty(f) && GameManager.Instance != null && !GameManager.Instance.HasFlag(f)) GameManager.Instance.SetFlag(f);
    }

#if UNITY_EDITOR
    public void EditorSetup(Sprite anubis, Sprite khepri)
    {
        anubisPortrait = anubis;
        khepriPortrait = khepri;
    }
#endif
}
