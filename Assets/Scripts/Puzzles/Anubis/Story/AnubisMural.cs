using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// [추가] 아누비스의 신전 벽화 복도 벽화 (4장) - 소베크 벽화(SobekMural)와 같은 방식, 아누비스 이야기로
// - 벽화 복도 위쪽 벽에 작은 도트 벽화 (Assets/image/Anubis/Story/Anubis_Mural{n}.png, 4x2칸), 플레이어보다 뒤에 그려짐
// - E: 카메라가 벽화로 다가감 -> (0) 벽화 그림 + 벽의 글 -> E -> (1) 올려다보기 -> (2) 이야기 연출 -> 다시 게임
//   (재생은 바스테트와 같은 BastetMuralViewer, 대본은 AnubisMuralScenes)
// - 처음 볼 때 고고학 수첩 메모 [노트 50~53] + "벽화 n/4" 알림
// - 4장을 다 보면 F_AN_MURALS_ALL + 케프리가 다음 할 일을 알려 줌
// - 안 본 벽화는 은은한 금빛 + "!" 말풍선
// 붙이는 곳: Mural_Anubis_1~4 (Tools/Anubis/걷는 시험/3. 신전 리모델링 메뉴가 만듦)
public class AnubisMural : MonoBehaviour, IInteractable
{
    public const string FlagAll = "F_AN_MURALS_ALL";
    public static string Flag(int i) => $"F_AN_MURAL_{i}";

    [Header("벽화 번호 (1~4) - 그림과 이야기가 이 번호로 정해짐")]
    [Range(1, 4)] [SerializeField] private int index = 1;

    [Header("연출")]
    [SerializeField] private bool playLook = true;
    [SerializeField] private bool playStory = true;
    [Tooltip("두 번째로 볼 때도 연출까지 (끄면 그림만)")]
    [SerializeField] private bool storyOnRevisit = false;
    [Tooltip("다가갈 때 카메라 크기 (작을수록 크게 확대)")]
    [Range(0.8f, 4f)] [SerializeField] private float zoomSize = 1.6f;
    [Range(0.2f, 1.5f)] [SerializeField] private float approachSeconds = 0.55f;
    [Tooltip("카메라가 볼 높이 (벽화 그림 가운데)")]
    [SerializeField] private float focusHeight = 1f;

    [Header("고고학 수첩 메모 (0이면 안 함)")]
    [SerializeField] private int noteNumber = 50;

    [Header("연결 (비우면 자동)")]
    [SerializeField] private SpriteRenderer slab;
    [SerializeField] private SpriteRenderer newBubble;

    [Header("안 본 벽화 빛")]
    [SerializeField] private Color glowColor = new Color(0.95f, 0.78f, 0.4f);
    [Range(0.5f, 5f)] [SerializeField] private float glowRadius = 2.6f;
    [Range(0f, 2f)] [SerializeField] private float glowIntensity = 0.6f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float bobSpeed = 3f;

    private Light2D glow;
    private Vector3 bubbleBasePos;
    private bool playing;

    public int Index => index;
    public string Title => AnubisMuralScenes.Title(index);
    public bool Seen => AnubisStory.HasFlag(Flag(index));

    public static int SeenCount()
    {
        int n = 0;
        for (int i = 1; i <= AnubisMuralScenes.Count; i++) if (AnubisStory.HasFlag(Flag(i))) n++;
        return n;
    }

    private void Start()
    {
        if (slab == null) slab = GetComponent<SpriteRenderer>();
        SortBehindPlayer();
        float h = slab != null && slab.sprite != null ? slab.sprite.bounds.size.y : 2f;
        glow = RaGlowFx.PointLight(transform, new Vector3(0f, h * 0.5f, 0f), glowColor, glowRadius, glowIntensity);
        if (newBubble != null) bubbleBasePos = newBubble.transform.localPosition;
    }

    // 플레이어와 같은 정렬 레이어에서 2칸 뒤, "!"는 플레이어 위
    private void SortBehindPlayer()
    {
        Transform p = CineActor.Player();
        SpriteRenderer psr = p != null ? p.GetComponentInChildren<SpriteRenderer>() : null;
        int layer = psr != null ? psr.sortingLayerID : SortingLayer.NameToID("Objects");
        int order = psr != null ? psr.sortingOrder : 0;
        if (slab != null) { slab.sortingLayerID = layer; slab.sortingOrder = order - 2; }
        if (newBubble != null)
        {
            // [수정] "!"가 벽 윗단(더 앞 레이어)에 가려지지 않게 맨 위 정렬 레이어로
            SortingLayer[] layers = SortingLayer.layers;
            newBubble.sortingLayerID = layers.Length > 0 ? layers[layers.Length - 1].id : layer;
            newBubble.sortingOrder = 500;
        }
    }

    private void Update()
    {
        bool seen = Seen;
        if (glow != null)
        {
            float target = seen ? glowIntensity * 0.25f : glowIntensity * (0.8f + 0.2f * Mathf.Sin(Time.time * 2.2f));
            glow.intensity = Mathf.MoveTowards(glow.intensity, target, Time.deltaTime * 2f);
        }
        if (newBubble == null) return;
        bool show = !seen && !playing && !Cine.Running;
        newBubble.enabled = show;
        if (show) newBubble.transform.localPosition = bubbleBasePos + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);
    }

    public string GetPrompt()
    {
        if (playing || Cine.Running) return null;
        return $"E: 벽화 '{Title}' 보기";
    }

    public void Interact(GameObject who)
    {
        try
        {
            if (playing || AnubisStory.Busy || Cine.Running || BastetMuralViewer.IsPlaying) return;
            StartCoroutine(View());
        }
        catch (Exception e)
        {
            Debug.LogError($"[{name}] 벽화 오류: {e}", this);
        }
    }

    private IEnumerator View()
    {
        playing = true;
        bool first = !Seen;
        int number = SeenCount() + (first ? 1 : 0);
        bool more = first || storyOnRevisit;
        Debug.Log($"[AnubisMural] 벽화 {index} '{Title}' 보기 ({(first ? "처음" : "다시")})", this);

        Cine.Begin(true);
        CineCamera.Focus(transform.position + Vector3.up * focusHeight);
        CineCamera.Zoom(zoomSize, 0.7f);
        GameAudio.Play("sfx_dream_shimmer", 0.5f, 0.8f);
        yield return null; // 벽화를 연 그 E가 다가가기를 바로 끝내지 않게
        yield return Cine.Wait(approachSeconds);

        MuralShot[] shots = AnubisMuralScenes.For(index, playLook && more, playStory && more);
        yield return BastetMuralViewer.Get().Play(AnubisMuralScenes.PictureTitle(index, number), AnubisMuralScenes.WallLine(index),
            AnubisMuralScenes.PictureArt(index), shots);

        CineCamera.Release();
        Cine.End();
        playing = false;
        if (first) FirstView();
    }

    private void FirstView()
    {
        AnubisStory.SetFlag(Flag(index));
        int seen = SeenCount();
        if (noteNumber > 0)
            Debug.Log($"[노트 {noteNumber}] 벽화 '{Title}': {AnubisMuralScenes.WallLine(index)}"); // NotebookNotes가 이 로그를 받아 수첩에 저장
        AnubisToast.Show($"벽화 {seen}/{AnubisMuralScenes.Count}  -  고고학 수첩에 기록되었다 (J)", 2.5f);
        Debug.Log($"[AnubisMural] 벽화 {index} 처음 봄 ({seen}/{AnubisMuralScenes.Count})", this);

        if (seen >= AnubisMuralScenes.Count && !AnubisStory.HasFlag(FlagAll))
        {
            AnubisStory.SetFlag(FlagAll);
            Debug.Log("[AnubisMural] 벽화 4장 모두 봄 -> 케프리 안내", this);
            AnubisStory.Say(
                AnubisStory.Khepri, "네 벽화가 곧 네 시험이야. 단지, 고백, 저울, 그리고 자칼의 길.",
                AnubisStory.Khepri, "시험을 모두 지나면 심판의 문이 열려. 거기서는 네 가지를 한꺼번에 해내야 해.",
                AnubisStory.Me, "실수하면 암무트에게 먹힌다... 다른 신전에서 얻은 부적이 지켜 줄지도 몰라.");
        }
    }

    private void OnDisable()
    {
        if (playing && Cine.Running) Cine.End();
        playing = false;
    }

    [ContextMenu("테스트: 이 벽화 연출 보기")]
    private void TestView()
    {
        if (Application.isPlaying && !playing && !Cine.Running) StartCoroutine(View());
    }

    [ContextMenu("테스트: 이 벽화를 본 것으로 처리")]
    private void TestMarkSeen()
    {
        if (Application.isPlaying && !Seen) FirstView();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = glowColor;
        Gizmos.DrawWireSphere(transform.position + Vector3.up, glowRadius);
    }

#if UNITY_EDITOR
    public void EditorSetup(int i, int note, SpriteRenderer s, SpriteRenderer bubble)
    {
        index = i;
        noteNumber = note;
        slab = s;
        newBubble = bubble;
    }
#endif
}
