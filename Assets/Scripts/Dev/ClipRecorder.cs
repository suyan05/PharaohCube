#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.InputSystem;

// [추가] 소개 영상용 녹화 도구 (에디터 전용, 빌드에는 들어가지 않음)
// - 플레이 중 F8: 녹화 시작 / 다시 F8: 멈춤
// - 게임 화면을 1920x1080, 30fps MP4로 저장: 프로젝트 폴더/Builds/Recordings/clip_시간.mp4
// - 녹화 중에는 Time.captureFramerate = 30 이라 화면이 느려도 영상은 부드럽게 나옴
public class ClipRecorder : MonoBehaviour
{
    private const int Width = 1920, Height = 1080, Fps = 30;

    private MediaEncoder encoder;
    private Texture2D frame;
    private RenderTexture scaled;
    private bool recording;
    private int frames;
    private string path;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (FindFirstObjectByType<ClipRecorder>() != null) return;
        var go = new GameObject("ClipRecorder (에디터 전용)");
        DontDestroyOnLoad(go);
        go.AddComponent<ClipRecorder>();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.f8Key.wasPressedThisFrame) return;
        if (recording) StopRec(); else StartRec();
    }

    private void StartRec()
    {
        string dir = Path.Combine(Application.dataPath, "..", "Builds", "Recordings");
        Directory.CreateDirectory(dir);
        path = Path.GetFullPath(Path.Combine(dir, $"clip_{DateTime.Now:HHmmss}.mp4"));
        var attr = new VideoTrackAttributes
        {
            frameRate = new MediaRational(Fps),
            width = Width,
            height = Height,
            includeAlpha = false,
            bitRateMode = UnityEditor.VideoBitrateMode.High // [수정] 고화질 (기본값은 화질이 낮음)
        };
        encoder = new MediaEncoder(path, attr);
        frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        scaled = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); // [수정] 색이 하얗게 뜨지 않게 (감마 두 번 적용 방지)
        frames = 0;
        recording = true;
        Time.captureFramerate = Fps; // 게임 시간을 영상 프레임에 맞춤
        StartCoroutine(CaptureLoop());
        Debug.Log($"[ClipRecorder] 녹화 시작: {path} (화면 {Screen.width}x{Screen.height})");
    }

    private IEnumerator CaptureLoop()
    {
        var wait = new WaitForEndOfFrame();
        while (recording)
        {
            yield return wait;
            if (!recording) break;
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            Graphics.Blit(shot, scaled); // 화면 크기와 상관없이 1920x1080으로 맞춤
            Destroy(shot);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = scaled;
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            frame.Apply(false);
            RenderTexture.active = prev;
            encoder.AddFrame(frame);
            frames++;
        }
    }

    private void StopRec()
    {
        recording = false;
        Time.captureFramerate = 0;
        encoder?.Dispose();
        encoder = null;
        if (scaled != null) scaled.Release();
        Debug.Log($"[ClipRecorder] 녹화 끝: {frames}프레임 ({frames / (float)Fps:0.0}초) -> {path}");
    }

    private void OnDisable()
    {
        if (recording) StopRec(); // 플레이를 멈춰도 파일이 닫히게
    }
}
#endif
