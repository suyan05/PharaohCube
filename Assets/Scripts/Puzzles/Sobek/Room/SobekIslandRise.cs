using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// [추가] 소베크 허브: 서브 퍼즐 섬이 물속에서 떠오름 (예전 통나무 + 어둠 잠금 대신)
// - 처음에는 섬 2~4가 없음: 그 자리는 어두운 물빛만 보이고, 다리 입구는 보이지 않는 벽이 막음
// - 앞 섬의 퍼즐을 풀고 허브로 돌아오면: 카메라가 그 섬 자리로 가고, 땅이 흔들리며 섬이 아래에서 위로 천천히 올라옴
//   S1 클리어 -> S2 섬 / S2 클리어 -> S3 섬 / S3 클리어 -> S4 섬
// - 한 번 떠오르면 저장 (F_SOBEK_ISLAND_{id}_UP), 다시 들어와도 그대로 있음. 메인을 깨서 물이 빠졌으면 항상 있음
// 붙이는 곳: IslandRise_S2 ~ S4 (Tools/Sobek/8 메뉴가 다리 안쪽 끝에 만들고, 섬·다리·문·비석 등을 members에 넣음)
[RequireComponent(typeof(BoxCollider2D))]
public class SobekIslandRise : MonoBehaviour
{
    private static bool anyRising; // 여러 섬이 한꺼번에 떠오를 때 하나씩

    [Header("이 섬")]
    [SerializeField] private string islandId = "S2";
    [SerializeField] private string islandName = "악어 등 다리";
    [Tooltip("이 플래그가 켜지면 떠오름 (앞 섬 클리어)")]
    [SerializeField] private string requiredClearFlag = SobekIds.FlagS1Clear;

    [Header("같이 떠오르는 것 (섬 땅, 다리, 문, 비석, 장식)")]
    [SerializeField] private Transform[] members;
    [Tooltip("섬이 없을 때 그 자리를 덮는 어두운 물빛")]
    [SerializeField] private SpriteRenderer darkWater;
    [Range(0f, 1f)] [SerializeField] private float darkWaterAlpha = 0.75f;

    [Header("떠오르는 연출")]
    [Tooltip("물속 깊이 (아래로 내려가 있는 거리, 유닛)")]
    [Range(0.2f, 4f)] [SerializeField] private float depth = 1.4f;
    [Range(0.5f, 8f)] [SerializeField] private float riseTime = 3f;
    [Tooltip("떠오르는 동안 섬이 좌우로 떨리는 세기")]
    [Range(0f, 0.3f)] [SerializeField] private float jitter = 0.08f;
    [Tooltip("화면 흔들림 세기")]
    [Range(0f, 0.5f)] [SerializeField] private float cameraShake = 0.14f;
    [Tooltip("물속에 있을 때의 색 (위로 올라오며 원래 색으로)")]
    [SerializeField] private Color underwaterColor = new Color(0.10f, 0.22f, 0.30f, 0f);
    [Range(0.8f, 6f)] [SerializeField] private float zoomSize = 4.5f;

    private BoxCollider2D blocker;
    private readonly List<Vector3> basePos = new List<Vector3>();
    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<Color> spriteColors = new List<Color>();
    private readonly List<TMP_Text> texts = new List<TMP_Text>();
    private readonly List<Color> textColors = new List<Color>();
    private readonly List<Collider2D> colliders = new List<Collider2D>();
    private readonly List<bool> colliderOn = new List<bool>();

    public string FlagUp => $"F_SOBEK_ISLAND_{islandId}_UP";
    public bool IsUp => SobekStory.HasFlag(FlagUp) || SobekStory.HasFlag(SobekIds.FlagMainDone);

    private void Awake()
    {
        blocker = GetComponent<BoxCollider2D>();
        if (members == null) members = new Transform[0];
        foreach (Transform m in members)
        {
            basePos.Add(m != null ? m.position : Vector3.zero);
            if (m == null) continue;
            foreach (SpriteRenderer sr in m.GetComponentsInChildren<SpriteRenderer>(true)) { sprites.Add(sr); spriteColors.Add(sr.color); }
            foreach (TMP_Text t in m.GetComponentsInChildren<TMP_Text>(true)) { texts.Add(t); textColors.Add(t.color); }
            foreach (Collider2D c in m.GetComponentsInChildren<Collider2D>(true)) { colliders.Add(c); colliderOn.Add(c.enabled); }
        }
    }

    private void OnEnable() => anyRising = false;

    private void Start()
    {
        if (IsUp) { Apply(1f, 0f); return; }
        Apply(0f, 0f);
        bool ready = SobekStory.HasFlag(requiredClearFlag);
        Debug.Log($"[SobekIslandRise] {islandId} 물속 ({(ready ? "앞 섬 클리어 -> 지금 떠오름" : $"{requiredClearFlag} 기다림")})", this);
        if (ready) StartCoroutine(RiseWhenFree());
    }

    // t: 0 = 물속(안 보임), 1 = 원래 자리. shake: 좌우 떨림
    private void Apply(float t, float shake)
    {
        float e = Mathf.Clamp01(t);
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i] == null) continue;
            Vector3 off = new Vector3(shake * Mathf.Sin(Time.time * 47f + i), -depth * (1f - e), 0f);
            members[i].position = basePos[i] + off;
        }
        for (int i = 0; i < sprites.Count; i++)
        {
            if (sprites[i] == null) continue;
            Color c = spriteColors[i];
            Color under = new Color(underwaterColor.r, underwaterColor.g, underwaterColor.b, c.a * underwaterColor.a);
            sprites[i].color = Color.Lerp(under, c, e);
            sprites[i].enabled = e > 0.001f;
        }
        for (int i = 0; i < texts.Count; i++)
        {
            if (texts[i] == null) continue;
            Color c = textColors[i];
            texts[i].color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01((e - 0.7f) / 0.3f)); // 이름은 다 올라올 때쯤
        }
        bool up = e >= 1f;
        for (int i = 0; i < colliders.Count; i++) if (colliders[i] != null) colliders[i].enabled = up && colliderOn[i];
        if (blocker != null) blocker.enabled = !up;
        if (darkWater != null)
        {
            darkWater.enabled = e < 1f;
            Color d = darkWater.color; d.a = darkWaterAlpha * (1f - e); darkWater.color = d;
        }
    }

    private IEnumerator RiseWhenFree()
    {
        yield return new WaitForSeconds(0.8f);
        while (anyRising || SobekStory.Busy || Cine.Running || DialogueBox.IsOpen) yield return null;
        anyRising = true;
        yield return Rise();
        anyRising = false;
    }

    private IEnumerator Rise()
    {
        Debug.Log($"[SobekIslandRise] {islandId} '{islandName}' 섬이 떠오름", this);
        Cine.Begin(true);
        CineCamera.Focus(Center());
        CineCamera.Zoom(zoomSize, 0.8f);
        yield return Cine.Wait(0.9f);
        AnubisToast.Show("물이 흔들린다...", 2f);
        GameAudio.Play("sfx_rumble", 0.6f);
        CineCamera.Shake(riseTime + 0.4f, cameraShake);

        for (float t = 0f; t < riseTime; t += Time.deltaTime)
        {
            float k = t / riseTime;
            float e = 1f - Mathf.Pow(1f - k, 3f);                 // 처음엔 빨리, 끝에서 천천히
            Apply(e, jitter * (1f - k));
            yield return null;
        }
        Apply(1f, 0f);
        SobekStory.SetFlag(FlagUp);
        yield return Cine.Wait(0.5f);
        AnubisToast.Show($"물속에서 '{islandName}' 섬이 떠올랐다.", 3f);
        yield return Cine.Wait(0.6f);
        CineCamera.Release();
        Cine.End();
    }

    private Vector3 Center()
    {
        if (darkWater != null) return darkWater.bounds.center;
        Vector3 sum = Vector3.zero; int n = 0;
        foreach (Vector3 p in basePos) { sum += p; n++; }
        return n > 0 ? sum / n : transform.position;
    }

    private void OnDisable()
    {
        if (anyRising) anyRising = false;
    }

    [ContextMenu("테스트: 지금 떠오르기")]
    private void TestRise()
    {
        if (Application.isPlaying && !IsUp) StartCoroutine(Rise());
    }

    [ContextMenu("테스트: 다시 물속으로 (이번 실행만)")]
    private void TestSink()
    {
        if (Application.isPlaying) Apply(0f, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.8f);
        if (darkWater != null) Gizmos.DrawWireCube(darkWater.bounds.center, darkWater.bounds.size);
        var b = GetComponent<BoxCollider2D>();
        Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.9f);
        if (b != null) Gizmos.DrawWireCube(transform.position + (Vector3)b.offset, b.size);
    }

#if UNITY_EDITOR
    public void EditorSetup(string id, string island, string clearFlag, Transform[] parts, SpriteRenderer dark)
    {
        islandId = id; islandName = island; requiredClearFlag = clearFlag; members = parts; darkWater = dark;
    }
#endif
}
