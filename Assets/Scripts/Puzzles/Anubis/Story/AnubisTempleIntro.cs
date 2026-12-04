using System.Collections;
using UnityEngine;

// [추가] 아누비스의 신전에 처음 들어왔을 때 이야기 (벽화 복도 서쪽 끝에서 시작)
// - 처음 한 번만 (F_AN_INTRO_DONE). 끝나면 벽화 복도를 걸으며 벽화 4장을 볼 수 있음
// - 아누비스의 목소리 -> 케프리 -> 나 (지금 할 일: 입구 비석 -> 벽화 보기 -> 시험)
// 붙이는 곳: Managers/AnubisTempleIntro (신전 리모델링 메뉴가 만듦)
public class AnubisTempleIntro : MonoBehaviour
{
    public const string FlagDone = "F_AN_INTRO_DONE";

    [Header("연출")]
    [Tooltip("시작 전에 잠깐 기다림 (씬이 밝아지는 시간)")]
    [Range(0f, 4f)] [SerializeField] private float startDelay = 1.4f;
    [Tooltip("카메라가 처음 비출 곳 (벽화 복도 가운데, 비우면 플레이어)")]
    [SerializeField] private Transform lookAt;
    [Range(2f, 8f)] [SerializeField] private float lookZoom = 4.5f;

    private IEnumerator Start()
    {
        if (AnubisStory.HasFlag(FlagDone)) yield break;
        yield return new WaitForSeconds(startDelay);
        while (Cine.Running || AnubisStory.Busy) yield return null;

        Cine.Begin(true);
        if (lookAt != null)
        {
            CineCamera.Focus(lookAt.position);
            CineCamera.Zoom(lookZoom, 1.2f);
        }
        GameAudio.Play("sfx_wind_loop", 0.3f, 0.7f);
        yield return Cine.Wait(1.2f);
        yield return AnubisStory.SayRoutine(
            AnubisStory.Anubis, "...또 한 명의 망자가 두아트에 들어섰구나.",
            AnubisStory.Anubis, "나는 저울을 지키는 자. 이곳에서는 심장이 너를 대신하여 말한다.",
            AnubisStory.Khepri, "여기가 마지막 신전, 아누비스의 심판정이야. 큐브의 마지막 형판이 이 안에 있어.",
            AnubisStory.Khepri, "복도 벽에 벽화가 넷 있어. 이 신전이 무엇을 시험하는지 그려져 있을 거야.",
            AnubisStory.Me, "먼저 입구의 비석을 읽고, 벽화도 하나씩 살펴보자."); // [수정] 목표 안내(입구 비석)와 맞춤
        CineCamera.Release();
        Cine.End();
        AnubisStory.SetFlag(FlagDone);
        // [수정] 위쪽 목표 안내와 겹쳐 보여서 알림은 띄우지 않음 (목표: 입구의 비석을 읽어 보자)
        Debug.Log("[AnubisTempleIntro] 첫 이야기 끝");
    }

    [ContextMenu("테스트: 처음 이야기 다시 보기 (Play 중)")]
    private void TestReplay()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        if (GameManager.Instance != null && GameManager.Instance.HasFlag(FlagDone))
            Debug.Log("[AnubisTempleIntro] 플래그가 이미 켜져 있어 다시 보려면 새 게임에서 확인");
        StartCoroutine(Start());
    }

#if UNITY_EDITOR
    public void EditorSetup(Transform look) => lookAt = look;
#endif
}
