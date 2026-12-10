using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [추가] 설정 창 "치트키"에서 누르는 치트 모음 (시연·테스트용)
// - 모든 서브 퍼즐 완료: 지금 방의 서브 퍼즐을 푼 상태로 -> 바로 메인 퍼즐
//     라·바스테트·호루스·아누비스 = 사랑님 DemoCheat(T 키)와 같은 처리를 그대로 부름 (그 파일은 안 고침)
//     소베크 허브 = 서브 4개 클리어 + 부적 4개 + 다리 통나무 모두 열림 / 소베크 퍼즐 씬 = 지금 구역 클리어
// - 소베크 메인 퍼즐 완료: 메인 퍼즐 씬이면 남은 구역을 모두 풀고 마무리 연출 / 허브면 메인을 깬 상태로 다시 불러와 물 빠짐 연출
// - 모든 메인 퍼즐 완료: 라(낮·밤)·바스테트·호루스·소베크·아누비스 메인을 모두 깬 상태 + 형판 6장 -> 지금 방을 다시 불러옴
// - 다음 스테이지로 이동: Build Profiles 씬 목록의 다음 씬 (F12와 같음)
// - 비석 모두 해석: 씬의 비석들을 읽음·해독한 것으로 + 볼록렌즈
// - 횃불 지급: 횃불 아이템 + 꺼졌거나 재가 된 횃불을 다시 켬
// - 아이템 전부 지급: 아이템 목록(ItemCatalog)에 있는 것 + 라·호루스·소베크·아누비스 아이템 전부
// - 라 방 F9 / F10: 밤으로 전환 / 지금 낮·밤 보기 (RaPhaseDebug를 잠깐 붙여서 부름)
// - 이동 속도 +5: 누를 때마다 +5, 씬이 바뀌어도 유지 ("원래대로"로 0)
// - 수첩 카드 모두 수집: 고고학 수첩의 유물 카드를 전부 해금 (획득 알림 없이 한꺼번에)
// - [추가] 모든 방 지원: 서브/메인 완료가 라, 바스테트, 토트, 호루스, 소베크(허브, S1~S4, 메인), 아누비스 모두에서 동작
//   메인 완료 = 다른 방 메인은 깬 상태 + 지금 방 메인은 실제로 푼 것처럼 그 방 엔딩 연출 (라 엔딩, 바스테트 엔딩, 토트 피날레 ...)
// - [추가] 신 공개 컷 보기: 지금 방 신의 공개 컷 (라 엔딩 모양: 일러스트 + 신 이름 + 대사창). 신이 없는 방이면 여섯 신 차례로
// - [추가] 게임 클리어 엔딩: 발굴 현장 에필로그 -> 끝 -> 타이틀 (GameEpilogue)
// - [추가] 클리어 실패 엔딩: 아누비스 심판 실패 (암무트 1인칭 삼킴 -> 신전 삼킴 -> 미라). 다른 방이면 아누비스 방을 불러와서
// [수정] 치트 다시 켬 (AllowInBuild = true): 단축키(F5, F6, F12, T 등)와 설정 창의 치트키 버튼이 항상 동작
// - 개발자 키 조합(DevCheatKey: K A N G 입력 후 Shift + Backspace)으로도 치트키 창을 열고 닫을 수 있음
// - 치트를 모두 끄려면 AllowInBuild = false (그때는 개발자 키 조합으로만 켜짐)
public static class GameCheats
{
    public const bool AllowInBuild = true;

    // 개발자 키 조합으로 켬 (게임을 다시 켜면 다시 꺼짐)
    public static bool DevUnlocked { get; private set; }
    public static bool Enabled => AllowInBuild || DevUnlocked;

    public static void UnlockDev()
    {
        if (DevUnlocked) return;
        DevUnlocked = true;
        Debug.Log("[GameCheats] 개발자 치트 켜짐 (이번 실행 동안)");
    }

    public const float SpeedStep = 5f;
    public static float SpeedBonus { get; private set; }

    // ================= [추가] 지금 방 =================
    public enum Room { None, Ra, Bastet, Thoth, Horus, Sobek, Anubis }

    public static Room CurrentRoom()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n.Contains("Ra_Tilemap") || n.Contains("Test_Ra")) return Room.Ra;
        if (n.Contains("Bastet")) return Room.Bastet;
        if (n.Contains("Thoth")) return Room.Thoth;
        if (n.Contains("Horus")) return Room.Horus;
        if (n.StartsWith("Sobek_")) return Room.Sobek;
        if (n.Contains("Anubis_Tilemap")) return Room.Anubis;
        return Room.None;
    }

    // 방마다 "메인을 깼다" 플래그와 형판 (다른 방을 깬 상태로 만들 때)
    private static string[] RoomFlags(Room r)
    {
        switch (r)
        {
            case Room.Ra: return new[] { "F_RA_P5_DONE", RaPhaseState.NightFlag, "F_RA_NIGHT_P5_DONE", "F_RA_PLATE_GIVEN" };
            case Room.Bastet: return new[] { "F_BASTET_MAIN_DONE", "F_BASTET_PLATE_GIVEN" };
            case Room.Thoth: return new[] { ThothIds.SpellDone, ThothIds.Done };
            case Room.Horus: return new[] { "F_HO_H5_DONE", "F_HO_FINALE" };
            case Room.Sobek: return new[] { SobekIds.FlagDoorOpen, SobekIds.FlagMainADone, SobekIds.FlagMainDone, SobekIds.FlagTabletReady, "F_SOBEK_MAIN_STAGE_0", "F_SOBEK_MAIN_STAGE_1", "F_SOBEK_MAIN_STAGE_2" };
            case Room.Anubis: return new[] { AnubisObjectiveGuide.FlagMainDone };
        }
        return new string[0];
    }

    private static string RoomPlate(Room r)
    {
        switch (r)
        {
            case Room.Ra: return "PLATE_RA";
            case Room.Bastet: return "PLATE_BASTET";
            case Room.Thoth: return "PLATE_THOTH";
            case Room.Horus: return "PLATE_HORUS";
            case Room.Sobek: return "PLATE_SOBEK";
            case Room.Anubis: return "PLATE_ANUBIS";
        }
        return null;
    }

    private static readonly Room[] AllRooms = { Room.Ra, Room.Bastet, Room.Thoth, Room.Horus, Room.Sobek, Room.Anubis };

    // 지금 방을 뺀 나머지 방 메인 + 형판
    private static void ClearOtherRooms(Room except)
    {
        foreach (Room r in AllRooms)
        {
            if (r == except) continue;
            foreach (string f in RoomFlags(r)) SetFlag(f);
            Grant(RoomPlate(r));
        }
    }

    // 토트의 방 서브 (책상, 달 시계 + 달빛 연출, 벽화 3개)
    private static readonly string[] ThothSubFlags =
    {
        ThothIds.Intro, ThothIds.DeskDone, ThothIds.RevealDone, ThothIds.DialDone,
        ThothIds.FrescoDone("A"), ThothIds.FrescoDone("B"), ThothIds.FrescoDone("C")
    };

    private static void ThothSubs()
    {
        foreach (string f in ThothSubFlags) SetFlag(f);
        Grant(ThothIds.Notes);
        CheatRunner.Toast("[치트] 토트의 방 서브 퍼즐 완료 (책상, 달 시계, 벽화 3개) -> 마지막 주문으로");
        ReloadScene();
    }

    // ================= 1) 이 방 서브 퍼즐 모두 완료 (지금 방만) =================
    public static void ClearSubPuzzles()
    {
        string scene = SceneManager.GetActiveScene().name;
        Debug.Log($"[GameCheats] 모든 서브 퍼즐 완료 ({scene})");
        try
        {
            if (scene == SobekIds.HubScene) { SobekHub(); return; }
            if (scene.StartsWith("Sobek_")) { SobekPuzzleScene(); return; }
            if (CurrentRoom() == Room.Thoth) { ThothSubs(); return; } // [추가]
            if (scene.Contains("Ra_Tilemap") || scene.Contains("Bastet_Tliemap") || scene.Contains("Bastet_Tilemap")
                || scene.Contains("Horus") || scene.Contains("Anubis_Tilemap"))
            {
                CallDemoCheat(scene);
                if (scene.Contains("Anubis_Tilemap") && Grant(AnubisItemIds.PathKey)) CheatRunner.Toast("[치트] 아누비스 A5 길을 여는 열쇠도 지급"); // [추가] 새 시험 A5
                return;
            }
            CheatRunner.Toast("이 방에는 서브 퍼즐 치트가 없습니다");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameCheats] 서브 퍼즐 완료 오류: {e}");
        }
    }

    // 사랑님 DemoCheat의 방별 처리(T 키)를 그대로 부름. 빌드에서 DemoCheat가 꺼져 있어도 여기서 하나 만듦
    private static void CallDemoCheat(string scene)
    {
        DemoCheat demo = UnityEngine.Object.FindFirstObjectByType<DemoCheat>();
        if (demo == null)
        {
            var go = new GameObject("DemoCheat (치트키 메뉴)");
            UnityEngine.Object.DontDestroyOnLoad(go);
            demo = go.AddComponent<DemoCheat>();
        }
        MethodInfo m = typeof(DemoCheat).GetMethod("HandleCheat", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (m == null) { CheatRunner.Toast("DemoCheat.HandleCheat를 찾지 못함"); return; }
        m.Invoke(demo, new object[] { scene });
    }

    private static void SobekHub()
    {
        foreach (string f in SobekIds.AmuletClearFlags) SetFlag(f);
        foreach (string id in new[] { "S2", "S3", "S4" }) { SetFlag($"F_SOBEK_LOCK_{id}_OPEN"); SetFlag($"F_SOBEK_ISLAND_{id}_UP"); } // 통나무(예전) + 떠오른 섬
        foreach (string id in SobekIds.Amulets) Grant(id);
        CheatRunner.Toast("[치트] 소베크 서브 퍼즐 4개 완료 + 부적 4개 -> 큰 문(소베크의 입)으로");
        ReloadScene();
    }

    private static void SobekPuzzleScene()
    {
        SobekIllusionFlow flow = UnityEngine.Object.FindFirstObjectByType<SobekIllusionFlow>();
        if (flow == null) { CheatRunner.Toast("착시 퍼즐을 찾지 못했습니다"); return; }
        flow.CheatClearCurrent();
        CheatRunner.Toast("[치트] 지금 구역 클리어");
    }

    // ================= 1-2) 소베크 메인 퍼즐 완료 =================
    public static void ClearSobekMain()
    {
        string scene = SceneManager.GetActiveScene().name;
        Debug.Log($"[GameCheats] 소베크 메인 퍼즐 완료 ({scene})");
        if (scene == SobekIds.MainScene)
        {
            SobekIllusionFlow flow = UnityEngine.Object.FindFirstObjectByType<SobekIllusionFlow>();
            if (flow == null) { CheatRunner.Toast("메인 퍼즐을 찾지 못했습니다"); return; }
            flow.CheatClearAll(); // 소베크 대사 -> 형판 공개·큐브 -> 허브 (물 빠짐)
            CheatRunner.Toast("[치트] 소베크 메인 퍼즐 완료");
            return;
        }
        if (scene == SobekIds.HubScene)
        {
            if (GameManager.Instance != null && GameManager.Instance.HasFlag(SobekIds.FlagMainDone)) { CheatRunner.Toast("소베크 메인 퍼즐은 이미 끝났습니다"); return; }
            // 서브 4개 + 통나무 + 큰 문에 부적을 넣은 것까지 -> 메인 클리어
            foreach (string f in SobekIds.AmuletClearFlags) SetFlag(f);
            foreach (string id in new[] { "S2", "S3", "S4" }) { SetFlag($"F_SOBEK_LOCK_{id}_OPEN"); SetFlag($"F_SOBEK_ISLAND_{id}_UP"); } // 통나무(예전) + 떠오른 섬
            SetFlag(SobekIds.FlagDoorOpen);
            SetFlag(SobekIds.FlagMainADone);
            for (int i = 0; i < 3; i++) SetFlag("F_SOBEK_MAIN_STAGE_" + i);
            SetFlag(SobekIds.FlagMainDone);
            SetFlag(SobekIds.FlagTabletReady);
            CheatRunner.Toast("[치트] 소베크 메인 퍼즐 완료 -> 소베크 등장 연출 -> 악어 형판");
            CheatRunner.Get().StartCoroutine(SobekHubCheatEnding()); // [수정] 허브에서 깨도 메인 엔딩(신 등장 연출)이 나오게
            return;
        }
        CheatRunner.Toast("소베크의 방(허브 또는 메인 퍼즐)에서만 쓸 수 있습니다");
    }

    // [추가] 허브에서 치트로 메인을 깼을 때: 메인 퍼즐 씬과 같은 소베크 등장 연출 -> 형판 팝업 -> 허브 다시 열기 (물 빠짐)
    private static IEnumerator SobekHubCheatEnding(string loadScene = null)
    {
        yield return GodRevealCut.Play(4, "나일의 물이 너를 받아들였다. 범람과 건기를 모두 건넌 자여, 나의 형판을 가져가라.");
        bool closed = ItemInventory.Instance == null || ItemInventory.Instance.Has(SobekIds.Plate);
        if (!closed) ItemPopup.Grant(SobekIds.Plate, () => closed = true);
        while (!closed) yield return null;
        if (string.IsNullOrEmpty(loadScene)) ReloadScene(); // 허브가 메인 클리어 상태로 다시 열리며 물 빠짐 연출
        else SceneManager.LoadScene(loadScene);
    }

    // ================= 1-3) 모든 메인 퍼즐 완료 =================
    // [수정] 치트 창 버튼에서는 뺌 (다른 방까지 깬 상태가 됨). 함수는 테스트용으로 남겨 둠
    // 방마다 "메인을 깼다"로 보는 플래그 (중앙 홀 HallRoute, 각 방 진행 코드 기준)
    private static readonly string[] MainDoneFlags =
    {
        "F_RA_P5_DONE", RaPhaseState.NightFlag, "F_RA_NIGHT_P5_DONE", "F_RA_PLATE_GIVEN", // 라: 낮 메인 -> 밤 -> 밤 메인 -> 태양 형판
        "F_BASTET_MAIN_DONE", "F_BASTET_PLATE_GIVEN",                                     // 바스테트
        "F_HO_H5_DONE", "F_HO_FINALE",                                                    // 호루스 (H5 호루스의 하늘 + 엔딩)
        ThothIds.SpellDone, ThothIds.Done,                                                // [추가] 토트 (마지막 주문 + 형판)
        SobekIds.FlagDoorOpen, SobekIds.FlagMainADone, SobekIds.FlagMainDone, SobekIds.FlagTabletReady, // 소베크
        "F_ANUBIS_MAIN_DONE",                                                             // 아누비스 (심판의 저울)
    };
    private static readonly string[] AllPlates = { "PLATE_RA", "PLATE_BASTET", "PLATE_THOTH", "PLATE_HORUS", "PLATE_SOBEK", "PLATE_ANUBIS" };

    public static void ClearAllMains()
    {
        string scene = SceneManager.GetActiveScene().name;
        Room room = CurrentRoom();
        Debug.Log($"[GameCheats] 모든 메인 퍼즐 완료 ({scene}, {room})");
        try
        {
            // [추가] 방 안이면: 다른 방은 깬 상태로, 지금 방은 실제로 푼 것처럼 그 방 엔딩 연출
            if (room != Room.None && ClearRoomMain(room, scene)) return;
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameCheats] {room} 메인 엔딩 오류 -> 플래그만 켜고 다시 불러옴: {e}");
        }
        int set = 0;
        foreach (string f in MainDoneFlags) if (SetFlagNew(f)) set++;
        for (int i = 0; i < 3; i++) SetFlag("F_SOBEK_MAIN_STAGE_" + i);
        int plates = 0;
        foreach (string id in AllPlates) if (Grant(id)) plates++;

        // 소베크 메인 퍼즐 씬이면 그 자리에서 마무리 연출까지 (형판 공개 -> 허브 물 빠짐)
        if (scene == SobekIds.MainScene)
        {
            SobekIllusionFlow flow = UnityEngine.Object.FindFirstObjectByType<SobekIllusionFlow>();
            if (flow != null) { flow.CheatClearAll(); CheatRunner.Toast($"[치트] 모든 메인 퍼즐 완료 (플래그 {set}개, 형판 {plates}장)"); return; }
        }
        CheatRunner.Toast($"[치트] 모든 메인 퍼즐 완료 (플래그 {set}개, 형판 {plates}장) -> 방을 다시 불러옴");
        ReloadScene(); // 방이 깬 상태로 다시 정리되게 (중앙 홀이면 큐브·문 상태도)
    }

    // [추가] 이 방 메인 퍼즐 완료: 지금 방만 메인을 깬 것처럼 그 방 엔딩 연출 (방이 아니면 안내만)
    public static void ClearThisRoomMain()
    {
        string scene = SceneManager.GetActiveScene().name;
        Room room = CurrentRoom();
        Debug.Log($"[GameCheats] 이 방 메인 퍼즐 완료 ({scene}, {room})");
        if (room == Room.None) { CheatRunner.Toast("신의 방(라~아누비스) 안에서만 쓸 수 있습니다"); return; }
        try
        {
            if (!ClearRoomMain(room, scene)) CheatRunner.Toast("이 방의 메인 퍼즐을 찾지 못했습니다");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameCheats] {room} 메인 완료 오류: {e}");
        }
    }

    // [추가] 버튼 글자용 방 이름
    public static string RoomLabel(Room r)
    {
        switch (r)
        {
            case Room.Ra: return "라";
            case Room.Bastet: return "바스테트";
            case Room.Thoth: return "토트";
            case Room.Horus: return "호루스";
            case Room.Sobek: return "소베크";
            case Room.Anubis: return "아누비스";
        }
        return "";
    }

    // [추가] 방별 메인 엔딩. 처리했으면 true
    // [수정] 지금 방만 완료 (예전에는 다른 방 메인, 형판까지 같이 켜져서 "이 방 메인 완료"가 모든 방을 깬 상태로 만듦)
    private static bool ClearRoomMain(Room room, string scene)
    {
        switch (room)
        {
            case Room.Ra:
            {
                if (GameManager.Instance != null && GameManager.Instance.HasFlag("F_RA_PLATE_GIVEN")) { CheatRunner.Toast("라의 엔딩은 이미 봤습니다"); return true; }
                SetFlag("F_RA_P5_DONE");
                bool night = RaPhaseState.IsNight;
                if (!night) SetFlag(RaPhaseState.NightFlag);
                SetFlag("F_RA_NIGHT_P5_DONE"); // 밤이면 이 순간 라 엔딩(RaFinale)이 시작됨
                CheatRunner.Toast("[치트] 라 메인 완료 -> 라의 엔딩");
                if (!night) ReloadScene(); // 낮이면 밤 상태로 다시 열리며 엔딩
                return true;
            }
            case Room.Bastet:
            {
                SetFlag("F_BASTET_MAIN_DONE");
                BastetEnding ending = UnityEngine.Object.FindFirstObjectByType<BastetEnding>(FindObjectsInactive.Include);
                if (ending == null) ending = BastetEnding.CreateRuntime();
                if (!ending.gameObject.activeSelf) ending.gameObject.SetActive(true);
                ending.Play(); // 바스테트 공개 컷 -> 형판 -> 중앙 홀
                CheatRunner.Toast("[치트] 바스테트 메인 완료 -> 바스테트 엔딩");
                return true;
            }
            case Room.Thoth:
            {
                foreach (string f in ThothSubFlags) SetFlag(f);
                Grant(ThothIds.Notes);
                SetFlag(ThothIds.SpellDone); // 다시 열리면 토트 피날레 (공개 컷 -> 형판)
                CheatRunner.Toast("[치트] 토트 메인 완료 -> 토트의 피날레");
                ReloadScene();
                return true;
            }
            case Room.Horus:
            {
                foreach (string f in HorusSubFlags) SetFlag(f);
                SetFlag("F_HO_H5_DONE"); // 이 순간 호루스 엔딩 (하늘이 돌아옴 -> 공개 컷 -> 형판)
                CheatRunner.Toast("[치트] 호루스 메인 완료 -> 호루스 엔딩");
                return true;
            }
            case Room.Sobek:
            {
                if (scene == SobekIds.MainScene || scene == SobekIds.HubScene)
                {
                    ClearSobekMain(); // 메인 씬 = 마무리 연출, 허브 = 물 빠짐 연출
                    return true;
                }
                // S1~S4: 허브로 가서 물 빠짐 연출
                foreach (string f in SobekIds.AmuletClearFlags) SetFlag(f);
                foreach (string f in RoomFlags(Room.Sobek)) SetFlag(f);
                CheatRunner.Toast("[치트] 소베크 메인 완료 -> 소베크 등장 연출 -> 소베크 신전(허브)");
                CheatRunner.Get().StartCoroutine(SobekHubCheatEnding(SobekIds.HubScene)); // [수정] 신 등장 연출 후 허브로
                return true;
            }
            case Room.Anubis:
            {
                var director = UnityEngine.Object.FindFirstObjectByType<AnubisTrialDirector>();
                if (director == null) return false;
                CheatRunner.Toast("[치트] 아누비스 메인 통과 연출");
                director.CheatClearMain(); // 공개 컷 -> 형판 -> 발굴 현장 엔딩
                return true;
            }
        }
        return false;
    }

    private static readonly string[] HorusSubFlags =
    {
        "F_HO_CHART_1", "F_HO_CHART_2", "F_HO_CHART_3", "F_HO_CHART_4",
        "F_HO_H1_DONE", "F_HO_H3_DONE", "F_HO_H4_DONE", "F_HO_NOTE_4", "F_HO_MOON_EYE"
    };

    // ================= [추가] 신 공개 컷 보기 =================
    private static readonly string[][] GodLines =
    {
        new[] { "나는 라. 새벽에는 케프리, 한낮에는 라, 해 질 녘에는 아툼이다.", "태양의 형판을 가져가라." },
        new[] { "고양이의 눈은 어둠 속에서도 길을 본다.", "집을 지키는 나의 형판을 가져가라." },
        new[] { "기록하노라. 그대는 달의 시간을 읽고 잃어버린 주문을 되찾았다.", "지혜의 형판을 가져가라." },
        new[] { "별들이 제자리로 돌아왔다. 하늘의 눈이 다시 너를 지켜본다.", "나의 형판을 가져가라." },
        new[] { "나일의 물이 너를 받아들였다.", "범람과 건기를 모두 건넌 자여, 나의 형판을 가져가라." },
        new[] { "그대의 심장은 깃털처럼 가볍다.", "마지막 형판을 가져가라. 아알루의 갈대밭이 그대를 기다린다." },
    };

    public static void ShowGodCut()
    {
        Room room = CurrentRoom();
        int god = room == Room.None ? -1 : (int)room - 1; // Ra=0 ... Anubis=5 (GodIllustration 순서와 같음)
        CheatRunner.Get().StartCoroutine(GodCutRoutine(god));
    }

    private static IEnumerator GodCutRoutine(int god)
    {
        PlayerLock.Lock(typeof(GameCheats));
        if (god >= 0)
        {
            CheatRunner.Toast("[치트] " + GodRevealCut.SpeakerOf(god) + " 공개 컷");
            yield return GodRevealCut.Play(god, GodLines[god]);
        }
        else
        {
            CheatRunner.Toast("[치트] 여섯 신 공개 컷 차례로");
            for (int i = 0; i < GodLines.Length; i++) yield return GodRevealCut.Play(i, GodLines[i]);
        }
        PlayerLock.Unlock(typeof(GameCheats));
    }

    // ================= [추가] 게임 클리어 / 실패 엔딩 =================
    public static void GameClearEnding()
    {
        foreach (Room r in AllRooms)
        {
            foreach (string f in RoomFlags(r)) SetFlag(f);
            Grant(RoomPlate(r));
        }
        CheatRunner.Toast("[치트] 게임 클리어 엔딩 -> 발굴 현장");
        GameEpilogue.Begin(null);
    }

    public const string AnubisScene = "Puzzle_Test_Anubis_Tilemap";

    public static void GameFailEnding()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<AnubisTrialDirector>();
        if (director != null)
        {
            CheatRunner.Toast("[치트] 클리어 실패 엔딩 (암무트)");
            director.CheatFailEnding();
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(AnubisScene)) { CheatRunner.Toast(AnubisScene + " 씬이 씬 목록에 없습니다"); return; }
        CheatRunner.Toast("[치트] 아누비스 방으로 가서 실패 엔딩");
        AnubisTrialDirector.PendingFailCheat = true;
        SceneManager.LoadScene(AnubisScene);
    }

    // ================= 2) 다음 스테이지 =================
    public static void NextStage()
    {
        Debug.Log("[GameCheats] 다음 스테이지로 이동");
        // [수정] Build Profiles 번호 순서는 토트가 아누비스 뒤에 있어서 건너뛰어짐 -> 게임 진행 순서표로 이동
        string next = NextInStory(SceneManager.GetActiveScene().name);
        if (next != null)
        {
            Debug.Log($"[GameCheats] 진행 순서 -> {next}");
            SceneManager.LoadScene(next);
            return;
        }
        if (!SceneFlow.LoadNext()) CheatRunner.Toast("다음 씬이 없습니다 (Build Profiles 씬 목록 확인)");
    }

    // 게임 진행 순서: 발굴 현장 > 스핑크스 > 중앙 홀 > 라 > 바스테트 > 토트 > 호루스 > 소베크 > 아누비스
    private static readonly string[] StoryOrder =
    {
        "Prologue_Dig", "Prologue_Sphinx", HallScenes.Main,
        "Puzzle_Test_Ra_Tilemap", "Puzzle_Test_Bastet_Tliemap", ThothIds.Scene,
        "Puzzle_Horus_Tilemap", SobekIds.HubScene, "Puzzle_Test_Anubis_Tilemap"
    };

    // 지금 씬 다음 순서의 씬 이름 (순서표에 없는 씬이면 null -> 예전처럼 번호 순서)
    private static string NextInStory(string scene)
    {
        int at = Array.IndexOf(StoryOrder, scene);
        if (at < 0)
        {
            // 방 안의 다른 씬(소베크 S1~S4·메인, 테스트 씬 등)은 그 방 자리로 봄
            Room room = CurrentRoom();
            int[] roomAt = { -1, 3, 4, 5, 6, 7, 8 }; // None, Ra, Bastet, Thoth, Horus, Sobek, Anubis
            at = roomAt[(int)room];
            if (at < 0) return null;
        }
        for (int i = at + 1; i < StoryOrder.Length; i++)
        {
            if (Application.CanStreamedLevelBeLoaded(StoryOrder[i])) return StoryOrder[i];
            Debug.LogWarning($"[GameCheats] '{StoryOrder[i]}' 씬이 Scene List에 없어 건너뜀");
        }
        return null; // 아누비스가 마지막
    }

    // ================= 3) 비석 모두 해석 =================
    // 방마다 비석 스크립트가 달라서, 이름에 Stele가 들어간 스크립트의 읽음/해독 플래그를 이름으로 찾아 켬
    private static readonly string[] FlagProps = { "ReadFlag", "DecodedFlag" };
    private static readonly string[] FlagFields = { "readFlag", "flagOnRead" };

    public static void DecodeAllSteles()
    {
        Grant("TOOL_LENS");
        int count = 0;
        const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            Type t = mb.GetType();
            if (!t.Name.Contains("Stele") && t.Name != "NoteStone") continue;
            bool any = false;
            try
            {
                if (mb is BastetClueStele bastet) { bastet.TestMarkDecoded(); any = true; }
                foreach (string p in FlagProps)
                {
                    PropertyInfo pi = t.GetProperty(p, bf);
                    if (pi != null && pi.PropertyType == typeof(string) && SetFlag(pi.GetValue(mb) as string)) any = true;
                }
                foreach (string f in FlagFields)
                {
                    FieldInfo fi = t.GetField(f, bf);
                    if (fi != null && fi.FieldType == typeof(string) && SetFlag(fi.GetValue(mb) as string)) any = true;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameCheats] 비석 {mb.name} ({t.Name}) 건너뜀: {e.Message}");
            }
            if (any) { count++; Debug.Log($"[GameCheats] 비석 해석: {mb.name} ({t.Name})", mb); }
        }
        CheatRunner.Toast(count > 0 ? $"[치트] 비석 {count}개를 해석한 것으로 처리 + 볼록렌즈" : "이 방에서 비석을 찾지 못했습니다");
    }

    // ================= 4) 횃불 =================
    public static void GiveTorch()
    {
        Grant("ITEM_TORCH");
        ITorchLight torch = TorchLink.Current;
        if (torch != null) torch.Relight("");
        CheatRunner.Toast(torch != null ? "[치트] 횃불 지급 + 불 붙임" : "[치트] 횃불 아이템 지급 (이 방에는 플레이어 횃불이 없음)");
        Debug.Log($"[GameCheats] 횃불 지급 (플레이어 횃불 {(torch != null ? "다시 켬" : "없음")})");
    }

    // ================= 5) 아이템 전부 =================
    public static void GiveAllItems()
    {
        if (ItemInventory.Instance == null) { CheatRunner.Toast("이 씬에는 인벤토리가 없습니다"); return; }
        var ids = new HashSet<string>();
        try
        {
            // 아이템 목록 (ItemCatalog의 items는 private -> 이름으로 읽음)
            ItemCatalog cat = ItemCatalog.Main;
            FieldInfo fi = cat != null ? typeof(ItemCatalog).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic) : null;
            if (fi != null && fi.GetValue(cat) is List<ItemDefinition> list)
                foreach (ItemDefinition d in list) if (d != null && !string.IsNullOrEmpty(d.id)) ids.Add(d.id);
        }
        catch (Exception e) { Debug.LogWarning($"[GameCheats] 아이템 목록 읽기 실패: {e.Message}"); }
        foreach (string id in ItemIds.All) ids.Add(id);
        foreach (string id in HorusItemIds.All) ids.Add(id);
        foreach (string id in SobekIds.Amulets) ids.Add(id);
        ids.Add(SobekIds.Plate); ids.Add(SobekIds.Tooth);
        foreach (string id in new[] { AnubisItemIds.Heart, AnubisItemIds.GoldJar, AnubisItemIds.ClayPot, AnubisItemIds.Obsidian, AnubisItemIds.BronzeBowl }) ids.Add(id);

        int added = 0;
        foreach (string id in ids) if (Grant(id)) added++;
        CheatRunner.Toast($"[치트] 아이템 {added}개 새로 지급 (전체 {ids.Count}개)");
        Debug.Log($"[GameCheats] 아이템 전부 지급: 새로 {added}개 / 목록 {ids.Count}개");
    }

    // ================= 6) 라 방 F9 / F10 =================
    private static bool InRaRoom => SceneManager.GetActiveScene().name.Contains("Ra_Tilemap") || SceneManager.GetActiveScene().name.Contains("Test_Ra");

    public static void RaNight()
    {
        if (!InRaRoom) { CheatRunner.Toast("라의 방에서만 쓸 수 있습니다"); return; }
        if (RaPhaseState.IsNight) { CheatRunner.Toast("이미 밤입니다"); return; }
        RaPhaseDebug dbg = UnityEngine.Object.FindFirstObjectByType<RaPhaseDebug>();
        if (dbg == null) dbg = new GameObject("RaPhaseDebug (치트키 메뉴)").AddComponent<RaPhaseDebug>();
        MethodInfo m = typeof(RaPhaseDebug).GetMethod("SwitchToNight", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (m == null) { CheatRunner.Toast("RaPhaseDebug.SwitchToNight를 찾지 못함"); return; }
        m.Invoke(dbg, null);
        CheatRunner.Toast("[치트] 라의 방: 낮을 끝내고 밤으로");
        ReloadScene(); // 방 전체가 밤 상태로 다시 정리되게
    }

    public static void RaPhase()
    {
        string now = RaPhaseState.IsNight ? "밤" : "낮";
        CheatRunner.Toast($"라의 방은 지금 {now}입니다");
        Debug.Log($"[GameCheats] 라의 방 지금: {RaPhaseState.Current}");
    }

    // ================= 7) 이동 속도 =================
    public static void SpeedUp()
    {
        SpeedBonus += SpeedStep;
        int n = ApplySpeed();
        CheatRunner.Toast(n > 0 ? $"[치트] 이동 속도 +{SpeedBonus:0}" : $"[치트] 이동 속도 +{SpeedBonus:0} (이 씬에는 플레이어 없음)");
    }

    public static void SpeedReset()
    {
        SpeedBonus = 0f;
        ApplySpeed();
        CheatRunner.Toast("[치트] 이동 속도 원래대로");
    }

    // 플레이어 원래 속도(처음 본 값)는 표시 컴포넌트에 기억 -> 원래 + 보너스
    public static int ApplySpeed()
    {
        FieldInfo fi = typeof(PlayerController2D).GetField("moveSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (fi == null) return 0;
        int n = 0;
        foreach (PlayerController2D p in UnityEngine.Object.FindObjectsByType<PlayerController2D>(FindObjectsSortMode.None))
        {
            var mark = p.GetComponent<CheatSpeedMark>();
            if (mark == null)
            {
                if (SpeedBonus <= 0f) continue; // 한 번도 안 바꿨으면 손대지 않음
                mark = p.gameObject.AddComponent<CheatSpeedMark>();
                mark.baseSpeed = (float)fi.GetValue(p);
            }
            fi.SetValue(p, mark.baseSpeed + SpeedBonus);
            n++;
            Debug.Log($"[GameCheats] 이동 속도 {mark.baseSpeed} + {SpeedBonus} = {mark.baseSpeed + SpeedBonus}", p);
        }
        return n;
    }

    // ================= 8) 수첩 카드 모두 수집 =================
    public static void UnlockAllCards()
    {
        int n = AchievementSystem.UnlockAllSilently();
        if (n < 0) { CheatRunner.Toast("이 씬에는 고고학 수첩(업적)이 없습니다"); return; }
        CheatRunner.Toast(n > 0 ? $"[치트] 수첩 카드 {n}장 해금 -> J로 확인 (전체 {AchievementData.All.Count}장)" : "수첩 카드는 이미 모두 모았습니다");
    }

    // ================= 도우미 =================
    private static bool SetFlag(string f)
    {
        if (string.IsNullOrEmpty(f) || GameManager.Instance == null) return false;
        if (!GameManager.Instance.HasFlag(f)) GameManager.Instance.SetFlag(f);
        return true;
    }

    // 새로 켠 플래그만 true (몇 개 바뀌었는지 알림용)
    private static bool SetFlagNew(string f)
    {
        if (string.IsNullOrEmpty(f) || GameManager.Instance == null || GameManager.Instance.HasFlag(f)) return false;
        GameManager.Instance.SetFlag(f);
        return true;
    }

    private static bool Grant(string id)
    {
        if (string.IsNullOrEmpty(id) || ItemInventory.Instance == null || ItemInventory.Instance.Has(id)) return false;
        ItemInventory.Instance.Grant(id);
        return true;
    }

    private static void ReloadScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}

// [추가] 치트 이동 속도: 플레이어의 원래 속도를 기억해 둠 (씬마다 플레이어에 붙음)
public class CheatSpeedMark : MonoBehaviour
{
    public float baseSpeed;
}

// [추가] 치트 도우미: 메뉴를 닫은 다음 프레임에 치트 실행 + 화면 위 짧은 알림 + 씬이 바뀌면 이동 속도 다시 적용
public class CheatRunner : MonoBehaviour
{
    private static CheatRunner instance;
    private TextMeshProUGUI text;
    private CanvasGroup group;
    private float showUntil;

    public static CheatRunner Get()
    {
        if (instance != null) return instance;
        var go = new GameObject("CheatRunner");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CheatRunner>();
        return instance;
    }

    public static void Run(Action action, bool nextFrame)
    {
        CheatRunner r = Get();
        if (!nextFrame) { Safe(action); return; }
        r.StartCoroutine(r.Later(action));
    }

    private IEnumerator Later(Action action)
    {
        yield return null; // 메뉴가 닫히고 일시 정지가 풀린 다음
        Safe(action);
    }

    private static void Safe(Action action)
    {
        try { action?.Invoke(); }
        catch (Exception e) { Debug.LogError($"[GameCheats] 치트 오류: {e}"); }
    }

    public static void Toast(string msg)
    {
        Debug.Log($"[GameCheats] {msg}");
        Get().Show(msg);
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (GameCheats.SpeedBonus > 0f) StartCoroutine(ApplyLater());
    }

    private IEnumerator ApplyLater()
    {
        yield return null; // 플레이어 Start 뒤
        GameCheats.ApplySpeed();
    }

    // 화면 위쪽 가운데 알림 (일시 정지 중에도 보이게 맨 위 캔버스, 시간 정지와 상관없이 사라짐)
    private void Show(string msg)
    {
        if (text == null)
        {
            Canvas c = MenuUI.NewCanvas("CheatToast", 1400, true);
            c.transform.SetParent(transform, false);
            group = c.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            RectTransform bg = MenuUI.Rect("Bg", c.transform);
            bg.anchorMin = bg.anchorMax = new Vector2(0.5f, 1f);
            bg.pivot = new Vector2(0.5f, 1f);
            bg.anchoredPosition = new Vector2(0f, -40f);
            bg.sizeDelta = new Vector2(1200f, 70f);
            var img = bg.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.75f);
            img.raycastTarget = false;
            text = MenuUI.Text("Text", bg, null, 30f, MenuUI.Theme.accentColor, TextAlignmentOptions.Center);
            MenuUI.Stretch(text.rectTransform, 10f);
        }
        text.text = msg;
        group.alpha = 1f;
        showUntil = Time.unscaledTime + 2.8f;
    }

    private void Update()
    {
        if (group == null || group.alpha <= 0f) return;
        if (Time.unscaledTime > showUntil) group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 2f);
    }
}
