using System.Collections.Generic;
using TMPro;
using UnityEngine;

// [추가] 메뉴 글자 번역 (한국어 / English)
// - 시작 화면, 설정 창, 일시 정지 메뉴 글자만 바뀜. 게임 대사·안내는 한국어 그대로
// - 새 문구: Table에 키 한 줄 추가 -> Loc.Get("키") 또는 LocalizedText 컴포넌트의 Key에 입력
public static class Loc
{
    // 키, 한국어, English
    private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "title.continue", new[] { "이어하기", "Continue" } },
        { "title.newgame", new[] { "새 게임", "New Game" } },
        { "title.settings", new[] { "설정", "Settings" } },
        { "title.quit", new[] { "종료", "Quit" } },
        { "title.lastsave", new[] { "마지막 저장: {0}", "Last save: {0}" } },
        { "confirm.newgame", new[] { "저장된 진행이 지워집니다.\n새로 시작할까요?", "Your saved progress will be erased.\nStart a new game?" } },
        { "confirm.quit", new[] { "게임을 종료할까요?", "Quit the game?" } },
        { "confirm.totitle", new[] { "시작 화면으로 돌아갈까요?\n(지금까지의 진행은 저장됩니다)", "Return to the main menu?\n(Your progress will be saved)" } },
        { "common.yes", new[] { "예", "Yes" } },
        { "common.no", new[] { "아니요", "No" } },
        { "common.on", new[] { "켜짐", "On" } },
        { "common.off", new[] { "꺼짐", "Off" } },
        { "pause.title", new[] { "일시 정지", "Paused" } },
        { "pause.resume", new[] { "계속하기", "Resume" } },
        { "pause.settings", new[] { "설정", "Settings" } },
        { "pause.totitle", new[] { "시작 화면으로", "Main Menu" } },
        { "pause.quit", new[] { "게임 종료", "Quit Game" } },
        { "settings.title", new[] { "설정", "Settings" } },
        { "settings.sound", new[] { "소리", "Sound" } },
        { "settings.display", new[] { "화면", "Display" } },
        { "settings.language", new[] { "언어", "Language" } },
        { "settings.master", new[] { "전체 음량", "Master Volume" } },
        { "settings.bgm", new[] { "배경음", "Music" } },
        { "settings.sfx", new[] { "효과음", "Sound Effects" } },
        { "settings.resolution", new[] { "해상도", "Resolution" } },
        { "settings.mode", new[] { "화면 모드", "Display Mode" } },
        { "settings.vsync", new[] { "수직 동기화", "V-Sync" } },
        { "settings.lang", new[] { "언어", "Language" } },
        { "settings.langnote", new[] { "게임 대사는 한국어로 나옵니다.", "In-game dialogue is in Korean only." } },
        { "settings.reset", new[] { "기본값", "Reset" } },
        { "settings.close", new[] { "닫기", "Close" } },
        { "mode.full", new[] { "전체 화면", "Fullscreen" } },
        { "mode.window", new[] { "창 모드", "Windowed" } },
        { "lang.ko", new[] { "한국어", "한국어" } },
        { "lang.en", new[] { "English", "English" } },
        { "hint.back", new[] { "Esc: 뒤로", "Esc: Back" } },
        // [추가] 치트키 메뉴
        { "settings.cheat", new[] { "치트키", "Cheats" } },
        { "cheat.title", new[] { "치트키 (시연, 테스트용)", "Cheats (Demo / Test)" } },
        { "cheat.subs", new[] { "이 방 서브 퍼즐 모두 완료", "Clear This Room's Sub Puzzles" } }, // [수정] 지금 방만
        { "cheat.roommain", new[] { "이 방 메인 퍼즐 완료", "Clear This Room's Main Puzzle" } }, // [수정] 소베크 전용 -> 지금 방
        { "cheat.next", new[] { "다음 스테이지로 이동", "Go to Next Stage" } },
        { "cheat.steles", new[] { "비석 모두 해석", "Decode All Steles" } },
        { "cheat.torch", new[] { "횃불 지급", "Give Torch" } },
        { "cheat.ranight", new[] { "라 방: 밤으로 바꾸기", "Ra: Switch to Night" } }, // [수정] F9/F10 두 개 -> 하나
        { "cheat.speed", new[] { "이동 속도 +5", "Move Speed +5" } },
        { "cheat.speedreset", new[] { "이동 속도 원래대로", "Reset Move Speed" } },
        { "cheat.cards", new[] { "수첩 카드 모두 수집", "Unlock All Notebook Cards" } },
        { "cheat.godcut", new[] { "신 공개 컷 보기 (지금 방)", "Show God Reveal (This Room)" } },
        { "cheat.gameclear", new[] { "게임 클리어 엔딩", "Game Clear Ending" } },
        { "cheat.gamefail", new[] { "클리어 실패 엔딩 (암무트)", "Game Over Ending (Ammit)" } },
        // [추가] 치트 창 묶음 제목
        { "cheat.group.room", new[] { "지금 방 퍼즐", "This Room" } },
        { "cheat.group.move", new[] { "이동", "Move" } },
        { "cheat.group.ending", new[] { "엔딩", "Endings" } },
        { "cheat.group.give", new[] { "지급, 해석", "Give / Decode" } },
        { "cheat.group.ra", new[] { "라의 방", "Ra's Room" } },
        { "cheat.group.puzzle", new[] { "지금 퍼즐 (단축키 F6)", "Current Puzzle (F6)" } }, // [추가]
        { "cheat.solvenow", new[] { "지금 퍼즐 바로 풀기", "Solve Current Puzzle" } }, // [추가]
        { "cheat.note", new[] { "방을 바꾸는 치트는 누르면 메뉴가 닫힙니다.", "Cheats that change the room close the menu." } },
    };

    public static string Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (Table.TryGetValue(key, out string[] v))
        {
            int i = (int)GameSettings.Language;
            return i < v.Length && !string.IsNullOrEmpty(v[i]) ? v[i] : v[0];
        }
        Debug.LogWarning($"[Loc] 번역 키 없음: {key}");
        return key;
    }

    public static string Format(string key, object arg) => string.Format(Get(key), arg);
}
