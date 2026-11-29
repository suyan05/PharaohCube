using System;
using System.Collections;
using UnityEngine;

// [추가] 세 방(바스테트, 소베크, 아누비스) 공통 퍼즐 성공 연출
// - 종소리 + 금빛 번쩍 (PuzzleSolvedFx) + 짧은 화면 흔들림
// - 보여 줄 곳(문, 제단)이 있으면 카메라가 잠깐 그쪽을 비췄다가 돌아옴
// 사용: RoomSolveFx.Play(); 또는 RoomSolveFx.Play(문Transform.position);
public static class RoomSolveFx
{
    public const float ShakeSeconds = 0.25f;
    public const float ShakeStrength = 0.06f;
    public const float LookSeconds = 1.4f;

    public static void Play() => PlayInternal(null, ShakeStrength, true);

    public static void Play(Vector3 lookAt) => PlayInternal(lookAt, ShakeStrength, true);

    // 흔들림 세기를 직접 정할 때 (0이면 안 흔들림), sound = false면 번쩍만 (퍼즐이 자기 소리를 낼 때)
    public static void Play(float shake, bool sound = true) => PlayInternal(null, shake, sound);

    private static void PlayInternal(Vector3? lookAt, float shake, bool sound)
    {
        try
        {
            if (sound) PuzzleSolvedFx.Play();
            else Cine.Run(ScreenTintUI.Flash(new Color(1f, 0.86f, 0.45f, 0.35f), 0.08f, 0.1f, 0.6f)); // PuzzleSolvedFx와 같은 번쩍
            if (shake > 0f) CineCamera.Shake(ShakeSeconds, shake);
            if (lookAt.HasValue) Cine.Run(LookRoutine(lookAt.Value));
            Debug.Log($"[RoomSolveFx] 성공 연출 (흔들림 {shake:0.##}{(lookAt.HasValue ? ", 카메라 " + lookAt.Value : "")})");
        }
        catch (Exception e)
        {
            Debug.LogError($"[RoomSolveFx] 연출 오류: {e.Message}");
        }
    }

    private static IEnumerator LookRoutine(Vector3 at)
    {
        CineCamera.Focus(at);
        yield return new WaitForSeconds(LookSeconds);
        CineCamera.Release();
    }
}
