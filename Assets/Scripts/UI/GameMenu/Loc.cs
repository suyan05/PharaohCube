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
        { "cheat.subs", new[] { "모든 서브 퍼즐 완료", "Clear All Sub Puzzles" } },
        { "cheat.roommain", new[] { "이 방 메인 퍼즐 완료", "Clear This Room's Main Puzzle" } }, // [수정] 소베크 전용 -> 지금 방
        { "cheat.allmains", new[] { "모든 메인 퍼즐 완료 (엔딩)", "Clear All Main Puzzles (Ending)" } },
        { "cheat.next", new[] { "다음 스테이지로 이동", "Go to Next Stage" } },
        { "cheat.steles", new[] { "비석 모두 해석", "Decode All Steles" } },
        { "cheat.torch", new[] { "횃불 지급", "Give Torch" } },
        { "cheat.items", new[] { "아이템 전부 지급", "Give All Items" } },
        { "cheat.ranight", new[] { "라 방: 밤으로 전환 (F9)", "Ra: Switch to Night (F9)" } },
        { "cheat.raphase", new[] { "라 방: 지금 낮/밤 (F10)", "Ra: Show Day/Night (F10)" } },
        { "cheat.speed", new[] { "이동 속도 +5", "Move Speed +5" } },
        { "cheat.speedreset", new[] { "이동 속도 원래대로", "Reset Move Speed" } },
        { "cheat.cards", new[] { "수첩 카드 모두 수집", "Unlock All Notebook Cards" } },
        { "cheat.godcut", new[] { "신 공개 컷 보기 (지금 방)", "Show God Reveal (This Room)" } },
        { "cheat.gameclear", new[] { "게임 클리어 엔딩", "Game Clear Ending" } },
        { "cheat.gamefail", new[] { "클리어 실패 엔딩 (암무트)", "Game Over Ending (Ammit)" } },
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
