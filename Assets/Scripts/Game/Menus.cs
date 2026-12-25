using System;
using EnigmaSnake.Core;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Every screen and panel outside the board.</summary>
    public static class Menus
    {
        private static App A { get { return App.I; } }
        private static readonly Color Glass = new Color(0.12f, 0.09f, 0.17f, 0.72f);

        private static RectTransform R(Component c) { return (RectTransform)c.transform; }

        public static void Home()
        {
            var p = A.Progress;
            var s = A.NewScreen(0, "music_menu", Application.Quit);
            var logo = Ui.Picture(s, "logo", Color.white);
            Ui.At(logo.rectTransform, 0.5f, 1, 0, -90, 860, 640);
            if (Art.Missing.Contains("logo")) Ui.Fill(Ui.Label(logo.transform, "Enigma Snake", 90, Theme.Ink).rectTransform);

            int next = A.Campaign.NextToPlay(p);
            bool started = p.ResumeId.Length > 0 || A.Campaign.TotalSolved(p) > 0;
            var play = Ui.TextButton(s, Loc.T(started ? "continue" : "play"), Theme.Good, () =>
            {
                if (A.TryResume()) return;
                if (next >= 0) A.Play(A.Campaign.Levels[next], next, -1);
                else Worlds();
            }, "icon_play", 72);
            Ui.At(R(play), 0.5f, 0.5f, 0, -60, 720, 190);
            Ui.At(R(Ui.TextButton(s, Loc.T("levels"), Theme.Paper, Worlds, "icon_levels")), 0.5f, 0.5f, 0, -260, 720, 150);
            int today = Daily.DayNumber(DateTime.Now);
            var daily = Ui.TextButton(s, Loc.T("daily"), Theme.Gold, DailyScreen, p.DailyDone(today) ? "icon_check" : "icon_calendar");
            Ui.At(R(daily), 0.5f, 0.5f, 0, -430, 720, 150);
            Ui.At(R(Ui.TextButton(s, Loc.T("settings"), Theme.Paper, Settings, "icon_settings")), 0.5f, 0.5f, 0, -600, 720, 150);
            StarCount(s, 0.5f, 0, 0, 60);
        }

        private static void StarCount(Transform s, float ax, float ay, float x, float y)
        {
            var box = Ui.Picture(s, "button", Glass);
            Ui.At(box.rectTransform, ax, ay, x, y, 330, 100);
            Ui.At(Ui.Picture(box.transform, "star", Color.white).rectTransform, 0, 0.5f, 28, 2, 64, 64);
            var t = Ui.Label(box.transform, A.Campaign.TotalStars(A.Progress) + " / " + A.Campaign.Levels.Count * 3, 42, Color.white);
            Ui.Fill(t.rectTransform, 100, 8, 24, 8);
        }

        private static void Header(Transform s, string title, Action back)
        {
            Ui.At(R(Ui.IconButton(s, "icon_back", Glass, Color.white, back)), 0, 1, 32, -28, 136, 136);
            var box = Ui.Picture(s, "button", Glass);
            Ui.At(box.rectTransform, 0.5f, 1, 0, -28, 660, 136);
            Ui.Fill(Ui.Label(box.transform, title, 58, Color.white).rectTransform, 30, 10, 30, 10);
        }

        public static void Worlds()
        {
            var s = A.NewScreen(0, "music_menu", Home);
            Header(s, Loc.T("levels"), Home);
            var content = Ui.Scroll(Ui.Fill(Ui.Rect(s, "List"), 40, 30, 40, 200));
            const float step = 218;
            int count = A.Campaign.WorldCount;
            for (int w = 0; w < count; w++)
            {
                int world = w;
                var t = Theme.Of(w);
                bool open = A.Campaign.WorldOpen(A.Progress, w);
                var b = Ui.Button(content, open ? t.Accent : Theme.Rgb(0x6D6680), () => Levels(world));
                b.interactable = open;
                var colors = b.colors;
                colors.disabledColor = Color.white;
                b.colors = colors;
                var rt = R(b);
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1);
                rt.sizeDelta = new Vector2(0, step - 24);
                rt.anchoredPosition = new Vector2(0, -w * step);
                Ui.At(Ui.Picture(b.transform, open ? WorldIcon(w) : "icon_lock", Color.white).rectTransform, 0, 0.5f, 44, 4, 116, 116);
                var name = Ui.Label(b.transform, (w + 1) + ". " + Loc.T("world" + (w + 1)), 56, Color.white, TextAnchor.MiddleLeft);
                Ui.Fill(name.rectTransform, 200, 92, 40, 20);
                string info = open
                    ? Loc.F("solved_count", A.Campaign.SolvedInWorld(A.Progress, w), Campaign.LevelsPerWorld, A.Campaign.StarsInWorld(A.Progress, w), Campaign.LevelsPerWorld * 3)
                    : Loc.F("world_locked", Campaign.SolvedToAdvance);
                Ui.Fill(Ui.Label(b.transform, info, 36, Color.white, TextAnchor.MiddleLeft).rectTransform, 200, 28, 40, 100);
            }
            content.sizeDelta = new Vector2(0, count * step);
        }

        private static string WorldIcon(int w)
        {
            return new[] { "fruit", "spike", "crate", "sour", "brick", "gate", "orb", "exit" }[Mathf.Clamp(w, 0, 7)];
        }

        public static void Levels(int world)
        {
            var s = A.NewScreen(world, "music_menu", Worlds);
            Header(s, Loc.T("world" + (world + 1)), Worlds);
            var t = Theme.Of(world);
            for (int i = 0; i < Campaign.LevelsPerWorld; i++)
            {
                int index = world * Campaign.LevelsPerWorld + i;
                var level = A.Campaign.Levels[index];
                bool open = A.Campaign.LevelOpen(A.Progress, index);
                int stars = A.Progress.Stars(level.Id);
                Color c = !open ? new Color(0.3f, 0.27f, 0.35f, 0.75f) : stars > 0 ? t.Accent : Theme.Paper;
                var b = Ui.Button(s, c, () => A.Play(level, index, -1));
                b.interactable = open;
                var colors = b.colors;
                colors.disabledColor = Color.white;
                b.colors = colors;
                Ui.At(R(b), 0.5f, 0.5f, (i % 3 - 1) * 316, 480 - i / 3 * 316, 290, 290);
                if (!open)
                {
                    Ui.At(Ui.Picture(b.transform, "icon_lock", new Color(1, 1, 1, 0.6f)).rectTransform, 0.5f, 0.5f, 0, 6, 110, 110);
                    continue;
                }
                var n = Ui.Label(b.transform, (i + 1).ToString(), 100, stars > 0 ? Color.white : Theme.Ink);
                Ui.At(n.rectTransform, 0.5f, 0.5f, 0, 40, 220, 130);
                Ui.Stars(b.transform, stars, 70, -72);
            }
        }

        public static void DailyScreen()
        {
            var p = A.Progress;
            int today = Daily.DayNumber(DateTime.Now);
            var s = A.NewScreen(7, "music_menu", Home);
            Header(s, Loc.T("daily"), Home);
            var intro = Ui.Label(s, Loc.T("daily_text"), 44, Color.white);
            Ui.At(intro.rectTransform, 0.5f, 1, 0, -200, 900, 170);
            var streak = Ui.Label(s, Loc.F("streak", p.Streak(today)), 60, Theme.Gold);
            Ui.At(streak.rectTransform, 0.5f, 1, 0, -380, 900, 90);
            for (int i = 0; i < 7; i++)
            {
                int day = today - i;
                bool done = p.DailyDone(day);
                var date = Daily.DateOf(day);
                string label = i == 0 ? Loc.T("today") : date.Day + "/" + date.Month;
                if (!Loc.Italian && i > 0) label = date.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture);
                Color c = done ? Theme.Good : i == 0 ? Theme.Gold : Theme.Paper;
                var b = Ui.TextButton(s, label, c, () => A.Play(Daily.Pick(A.DailyPool, day), -1, day), done ? "icon_check" : "icon_play", i == 0 ? 72 : 48);
                if (i == 0) Ui.At(R(b), 0.5f, 0.5f, 0, 260, 760, 200);
                else Ui.At(R(b), 0.5f, 0.5f, i % 2 == 1 ? -200 : 200, 60 - (i - 1) / 2 * 176, 376, 152);
            }
        }

        public static void Settings()
        {
            var p = A.Progress;
            var d = A.Dialog(940, 1130, A.CloseDialog);
            Ui.At(Ui.Label(d, Loc.T("settings"), 68, Theme.Ink).rectTransform, 0.5f, 1, 0, -44, 800, 100);
            Toggle(d, 0, "icon_music", "music", () => p.Music, v => { p.Music = v; A.Sound.MusicOn = v; });
            Toggle(d, 1, "icon_sound", "sounds", () => p.Sounds, v => { p.Sounds = v; A.Sound.EffectsOn = v; });
            Toggle(d, 2, "icon_pad", "pad", () => p.Pad, v => p.Pad = v);
            Ui.At(R(Ui.TextButton(d, Loc.T("reset"), Theme.Bad, AskReset, null, 44)), 0.5f, 1, 0, -640, 780, 130);
            Ui.At(Ui.Label(d, Loc.T("about") + "\n" + Application.version, 34, Theme.Quiet).rectTransform, 0.5f, 0, 0, 220, 820, 110);
            Ui.At(R(Ui.TextButton(d, "Privacy", Theme.Quiet, () => Application.OpenURL("https://github.com/dellarosamarco/policies/blob/main/enigma-snake-privacy-policy.md"), null, 44)), 0.5f, 0, -205, 50, 370, 140);
            Ui.At(R(Ui.TextButton(d, Loc.T("close"), Theme.Good, A.CloseDialog)), 0.5f, 0, 205, 50, 370, 140);
        }

        private static void Toggle(Transform d, int row, string icon, string key, Func<bool> get, Action<bool> set)
        {
            float y = -190 - row * 145;
            Ui.At(Ui.Picture(d, icon, Theme.Ink).rectTransform, 0, 1, 70, y - 22, 80, 80);
            Ui.At(Ui.Label(d, Loc.T(key), 46, Theme.Ink, TextAnchor.MiddleLeft).rectTransform, 0, 1, 180, y, 440, 124);
            UnityEngine.UI.Button b = null;
            UnityEngine.UI.Text t = null;
            Action paint = () =>
            {
                b.targetGraphic.color = get() ? Theme.Good : Theme.Quiet;
                t.text = Loc.T(get() ? "on" : "off");
            };
            b = Ui.Button(d, Color.white, () => { set(!get()); A.Save(); paint(); });
            t = Ui.Label(b.transform, "", 46, Color.white);
            Ui.Fill(t.rectTransform, 20, 12, 20, 12);
            Ui.At(R(b), 1, 1, -60, y, 220, 124);
            paint();
        }

        private static void AskReset()
        {
            var d = A.Dialog(880, 620, A.CloseDialog);
            Ui.Fill(Ui.Label(d, Loc.T("reset_ask"), 48, Theme.Ink).rectTransform, 60, 240, 60, 60);
            Ui.At(R(Ui.TextButton(d, Loc.T("no"), Theme.Good, A.CloseDialog)), 0, 0, 50, 60, 375, 140);
            Ui.At(R(Ui.TextButton(d, Loc.T("yes"), Theme.Bad, () =>
            {
                A.Progress.ResetLevels();
                A.Save();
                Home();
            })), 1, 0, -50, 60, 375, 140);
        }

        public static void Pause(GameScreen game)
        {
            var p = A.Progress;
            var d = A.Dialog(940, 1290, A.CloseDialog);
            Ui.At(Ui.Label(d, Loc.T("pause"), 68, Theme.Ink).rectTransform, 0.5f, 1, 0, -44, 800, 100);
            Toggle(d, 0, "icon_music", "music", () => p.Music, v => { p.Music = v; A.Sound.MusicOn = v; });
            Toggle(d, 1, "icon_sound", "sounds", () => p.Sounds, v => { p.Sounds = v; A.Sound.EffectsOn = v; });
            Ui.At(R(Ui.TextButton(d, Loc.T("resume"), Theme.Good, A.CloseDialog, "icon_play")), 0.5f, 1, 0, -520, 780, 150);
            Ui.At(R(Ui.TextButton(d, Loc.T("restart"), Theme.Gold, () => { A.CloseDialog(); game.Restart(); }, "icon_restart")), 0.5f, 1, 0, -700, 780, 150);
            Ui.At(R(Ui.TextButton(d, Loc.T("levels"), Theme.Rgb(0xE6DCC8), Worlds, "icon_levels")), 0.5f, 1, 0, -880, 780, 150);
            Ui.At(R(Ui.TextButton(d, Loc.T("exit_level"), Theme.Rgb(0xE6DCC8), Home, "icon_home")), 0.5f, 1, 0, -1060, 780, 150);
        }

        public static void Won(Level level, int index, int day, int moves, int stars, string extra, Theme theme)
        {
            Action leave = () => { if (day >= 0) DailyScreen(); else Levels(index / Campaign.LevelsPerWorld); };
            var d = A.Dialog(920, 1080, leave);
            Ui.At(Ui.Label(d, Loc.T(stars == 3 ? "perfect" : "solved"), 84, Theme.Ink).rectTransform, 0.5f, 1, 0, -50, 800, 120);
            Ui.Stars(d, stars, 200, 230);
            Ui.At(Ui.Label(d, Loc.F("result", moves, level.Par), 44, Theme.Ink).rectTransform, 0.5f, 0.5f, 0, 50, 820, 120);
            Ui.At(Ui.Label(d, extra, 46, theme.Accent).rectTransform, 0.5f, 0.5f, 0, -80, 820, 130);
            for (int i = 0; i < stars; i++) A.Sound.Play("star", 0.5f, 0.9f + i * 0.15f);

            bool all = day < 0 && !A.Progress.EndingSeen && A.Campaign.NextToPlay(A.Progress) < 0;
            Action next = () =>
            {
                if (all) { Ending(); return; }
                if (day >= 0) { DailyScreen(); return; }
                // The level after this one, or the first one still to solve.
                int n = index + 1;
                if (n >= A.Campaign.Levels.Count || !A.Campaign.LevelOpen(A.Progress, n)) n = A.Campaign.NextToPlay(A.Progress);
                if (n >= 0) A.Play(A.Campaign.Levels[n], n, -1);
                else Worlds();
            };
            Ui.At(R(Ui.TextButton(d, Loc.T("next"), Theme.Good, next, "icon_play", 60)), 0.5f, 0, 0, 220, 780, 160);
            Ui.At(R(Ui.TextButton(d, Loc.T("again"), Theme.Gold, () => A.Play(level, index, day), "icon_restart", 44)), 0.5f, 0, -200, 50, 380, 140);
            Ui.At(R(Ui.TextButton(d, Loc.T(day >= 0 ? "close" : "levels"), Theme.Rgb(0xE6DCC8), leave, "icon_levels", 44)), 0.5f, 0, 200, 50, 380, 140);
        }

        public static void Ending()
        {
            A.Progress.EndingSeen = true;
            A.Save();
            var s = A.NewScreen(7, "music_menu", Home);
            Ui.At(Ui.Picture(s, "logo", Color.white).rectTransform, 0.5f, 1, 0, -80, 760, 560);
            Ui.At(Ui.Label(s, Loc.T("ending_title"), 76, Theme.Gold).rectTransform, 0.5f, 0.5f, 0, 230, 980, 120);
            var text = Loc.F("ending", A.Campaign.TotalStars(A.Progress), A.Campaign.Levels.Count * 3);
            Ui.At(Ui.Label(s, text, 50, Color.white).rectTransform, 0.5f, 0.5f, 0, -120, 920, 560);
            Ui.At(R(Ui.TextButton(s, Loc.T("daily"), Theme.Gold, DailyScreen, "icon_calendar")), 0.5f, 0, 0, 260, 760, 160);
            Ui.At(R(Ui.TextButton(s, Loc.T("close"), Theme.Paper, Home, "icon_home")), 0.5f, 0, 0, 70, 760, 150);
            A.Sound.Play("win");
        }
    }
}
