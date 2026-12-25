#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using EnigmaSnake.Core;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>
    /// Automatic check inside the editor, started by EsBuild.Tour: takes a picture of every screen, plays all
    /// levels with their stored solutions through the real game screen, tries undo, death and hints, then
    /// closes the editor with 0 (all good) or 1.
    /// </summary>
    public sealed class Tour : MonoBehaviour
    {
        public const string Flag = "EnigmaSnake.Tour";
        private const string Folder = "Screenshots";
        private const float MaxSeconds = 1500;

        private readonly List<string> problems = new List<string>();
        private RenderTexture target;
        private float started;
        private bool done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.EraseBool(Flag);
            App.TestMode = true;
            var go = new GameObject("Tour");
            DontDestroyOnLoad(go);
            go.AddComponent<Tour>();
        }

        private void Awake()
        {
            started = Time.realtimeSinceStartup;
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            Directory.CreateDirectory(Folder);
        }

        private void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) problems.Add(type + ": " + text);
        }

        private IEnumerator Start()
        {
            while (App.I == null) yield return null;
            target = new RenderTexture(1080, 1920, 24);
            App.I.Camera.targetTexture = target;
            yield return Run();
            Finish();
        }

        private void Update()
        {
            if (!done && Time.realtimeSinceStartup - started > MaxSeconds)
            {
                problems.Add("Tour too slow: stopped");
                Finish();
            }
        }

        private void Finish()
        {
            if (done) return;
            done = true;
            Time.timeScale = 1;
            foreach (string m in Art.Missing) Debug.Log("[tour] placeholder used for: " + m);
            foreach (string p in problems) Debug.Log("[tour] PROBLEM " + p);
            Debug.Log("[tour] " + (problems.Count == 0 ? "OK" : "FAILED, problems: " + problems.Count));
            UnityEditor.EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        }

        private void Check(bool ok, string what) { if (!ok) problems.Add(what); }

        private IEnumerator Shot(string name)
        {
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            App.I.Camera.Render();
            var old = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        private IEnumerator CloseTips()
        {
            foreach (string tip in new[] { "move", "fruit", "undo", "spike", "crate", "sour", "brick", "gate", "orb" }) App.I.Progress.MarkTip(tip);
            while (App.I.DialogOpen) App.I.CloseDialog();
            yield return null;
        }

        private IEnumerator Send(Dir d)
        {
            App.I.Game.Press(d);
            yield return null;
            while (App.I.Game.Busy) yield return null;
        }

        private IEnumerator Run()
        {
            var app = App.I;
            var levels = app.Campaign.Levels;
            foreach (bool italian in new[] { false, true })
            {
                Loc.Italian = italian;
                string l = italian ? "it" : "en";
                Menus.Home();
                yield return Shot(l + "_home");
                Menus.Settings();
                yield return Shot(l + "_settings");
                app.CloseDialog();
                Menus.Worlds();
                yield return Shot(l + "_worlds");
                Menus.DailyScreen();
                yield return Shot(l + "_daily");
                app.Play(levels[0], 0, -1);
                yield return Shot(l + "_tip");
                app.CloseDialog();
            }
            yield return CloseTips();

            // Undo and hints, also from a position that cannot be solved any more.
            app.Play(levels[5], 5, -1);
            yield return CloseTips();
            var rng = new System.Random(3);
            for (int i = 0; i < 25 && !app.Game.Finished; i++) yield return Send((Dir)rng.Next(4));
            for (int i = 0; i < 40 && !app.Game.Finished; i++)
            {
                app.Progress.Hints = 5;
                app.Game.AskHint();
                yield return null;
                while (app.Game.Busy) yield return null;
                if (i == 1) yield return Shot("hint");
                for (int k = 0; k < 3 && !app.Game.Finished; k++)
                {
                    var h = HintFinder.Find(app.Game.Session.Level, app.Game.Session.Snapshot());
                    if (h == null || h.Undo > 0 || h.Path.Count == 0) break;
                    yield return Send(h.Path[0]);
                }
            }
            Check(app.Game.Finished, "Hints do not lead to the exit in level " + levels[5].Id);

            app.Progress.Pad = true;
            app.Play(levels[14], 14, -1);
            app.Game.Pause();
            yield return Shot("pause");
            app.CloseDialog();
            yield return Shot("arrows");
            app.Progress.Pad = false;
            app.Progress.ResetLevels();

            for (int i = 0; i < levels.Count; i++)
            {
                Check(app.Campaign.LevelOpen(app.Progress, i), "Level locked: " + levels[i].Id);
                app.Play(levels[i], i, -1);
                yield return CloseTips();
                bool picture = i % Campaign.LevelsPerWorld == 5 || i % Campaign.LevelsPerWorld == 11;
                int half = levels[i].Solution.Length / 2;
                Time.timeScale = 20;
                for (int m = 0; m < levels[i].Solution.Length; m++)
                {
                    if (picture && m == half)
                    {
                        Time.timeScale = 1;
                        yield return Shot("level_" + levels[i].Id);
                        Time.timeScale = 20;
                    }
                    yield return Send(Moves.FromChar(levels[i].Solution[m]));
                }
                for (int w = 0; w < 200 && app.Game.Busy; w++) yield return null;
                Time.timeScale = 1;
                Check(app.Game.Finished && app.Progress.Stars(levels[i].Id) == 3, "Not solved with 3 stars: " + levels[i].Id);
                if (i == 3) yield return Shot("won");
                if (i == 40) { Menus.Levels(3); yield return Shot("levels"); Menus.Worlds(); yield return Shot("worlds_half"); }
            }
            Menus.Ending();
            yield return Shot("ending");
        }
    }
}
#endif
