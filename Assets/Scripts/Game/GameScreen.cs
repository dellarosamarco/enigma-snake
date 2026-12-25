using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using EnigmaSnake.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EnigmaSnake
{
    /// <summary>The level being played: input, animation, buttons at the top and bottom, result.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        private const int HintSteps = 3;

        public GameSession Session { get; private set; }
        /// <summary>True while an animation or the search for a hint is running.</summary>
        public bool Busy { get; private set; }
        public bool Finished { get; private set; }

        private App app;
        private RectTransform root;
        private RectTransform boardArea;
        private Level level;
        private int index;
        private int day;
        private Theme theme;
        private BoardView board;
        private Text moves;
        private Text hints;
        private Text toast;
        private GameObject toastBox;
        private float toastLeft;
        private Transform gravityIcon;
        private readonly Queue<Dir> queue = new Queue<Dir>();
        private readonly Queue<Dir> hintPath = new Queue<Dir>();
        private Vector2 fingerFrom;
        private bool dragging;
        private Vector2 lastArea;

        public void Open(RectTransform screen, Level lvl, int levelIndex, int dayNumber, Theme t)
        {
            app = App.I;
            root = screen;
            level = lvl;
            index = levelIndex;
            day = dayNumber;
            theme = t;
            Session = new GameSession(level);
            if (app.Progress.ResumeId == SaveId) Session.Replay(app.Progress.ResumeMoves);
            if (Session.Current.Won) Session.Restart();

            BuildHud();
            board = BoardView.Create(level, theme);
            board.Show(Session.Current);
            Refresh();
            ShowTips();
        }

        private string SaveId { get { return day >= 0 ? "day:" + day : level.Id; } }

        /// <summary>Stores the unfinished attempt, so that it goes on after the app was closed.</summary>
        public void Remember()
        {
            bool keep = !Finished && Session.MoveCount > 0;
            app.Progress.ResumeId = keep ? SaveId : "";
            app.Progress.ResumeMoves = keep ? Session.PlayedText : "";
        }

        public void Close()
        {
            Remember();
            app.Save();
            if (board != null) Destroy(board.gameObject);
        }

        // ---------------------------------------------------------------- interface

        private void BuildHud()
        {
            Color plate = new Color(0.12f, 0.09f, 0.17f, 0.72f);
            Ui.At((RectTransform)Ui.IconButton(root, "icon_pause", plate, Color.white, Pause).transform, 0, 1, 32, -28, 136, 136);
            var title = Ui.Picture(root, "button", plate);
            Ui.At(title.rectTransform, 0.5f, 1, 0, -28, 560, 136);
            string name = day >= 0 ? Loc.T("daily") : Loc.F("level", level.Id);
            Ui.At(Ui.Label(title.transform, name, 48, Color.white).rectTransform, 0.5f, 1, 0, -10, 500, 62);
            moves = Ui.Label(title.transform, "", 40, Theme.Gold);
            Ui.At(moves.rectTransform, 0.5f, 0, 0, 14, 500, 52);

            if (level.Has(Tile.Orb))
            {
                var g = Ui.Picture(root, "button", plate);
                Ui.At(g.rectTransform, 1, 1, -32, -28, 136, 136);
                var arrow = Ui.Picture(g.transform, "arrow", Theme.Rgb(0xF08BC8));
                Ui.At(arrow.rectTransform, 0.5f, 0.5f, 0, 0, 84, 84);
                gravityIcon = arrow.transform;
            }

            bool pad = app.Progress.Pad;
            float padHeight = pad ? 400 : 0;
            boardArea = Ui.Fill(Ui.Rect(root, "BoardArea"), 24, 220 + padHeight, 24, 190);

            string[] icons = { "icon_restart", "icon_undo", "icon_hint" };
            System.Action[] actions = { Restart, Undo, AskHint };
            for (int i = 0; i < 3; i++)
            {
                Color c = i == 1 ? theme.Accent : plate;
                var b = Ui.IconButton(root, icons[i], c, Color.white, actions[i]);
                Ui.At((RectTransform)b.transform, 0.5f, 0, (i - 1) * 290, 40 + padHeight, 250, 150);
                if (i != 2) continue;
                var badge = Ui.Picture(b.transform, "circle", Theme.Gold);
                Ui.At(badge.rectTransform, 1, 1, 12, 14, 72, 72);
                hints = Ui.Label(badge.transform, "", 38, Theme.Ink);
                Ui.Fill(hints.rectTransform, 6, 4, 6, 4);
            }
            if (pad) BuildPad(plate);

            var box = Ui.Picture(root, "button", new Color(0.1f, 0.07f, 0.15f, 0.9f));
            Ui.At(box.rectTransform, 0.5f, 0, 0, 215 + padHeight, 960, 120);
            toast = Ui.Label(box.transform, "", 38, Color.white);
            Ui.Fill(toast.rectTransform, 40, 12, 40, 12);
            toastBox = box.gameObject;
            toastBox.SetActive(false);
        }

        private void BuildPad(Color color)
        {
            float[,] at = { { 0, 205 }, { 250, 110 }, { 0, 15 }, { -250, 110 } }; // U R D L
            for (int i = 0; i < 4; i++)
            {
                var d = (Dir)i;
                var b = Ui.Button(root, color, () => Press(d));
                b.onClick.RemoveAllListeners(); // no click sound: the snake makes its own
                b.onClick.AddListener(() => Press(d));
                Ui.At((RectTransform)b.transform, 0.5f, 0, at[i, 0], at[i, 1], 230, 175);
                var icon = Ui.Picture(b.transform, "arrow", Color.white);
                Ui.At(icon.rectTransform, 0.5f, 0.5f, 0, 4, 96, 96);
                icon.transform.localRotation = Quaternion.Euler(0, 0, 90 - 90 * i);
            }
        }

        private void Refresh()
        {
            moves.text = Loc.F("moves", Session.MoveCount) + "   " + Loc.F("goal", level.Par);
            hints.text = app.Progress.Hints.ToString();
            if (gravityIcon != null) gravityIcon.localRotation = Quaternion.Euler(0, 0, Session.Current.GravityUp ? 90 : -90);
            board.ShowHint(hintPath.Count > 0 ? hintPath.Peek() : (Dir?)null);
        }

        private void Toast(string text, float seconds)
        {
            toast.text = text;
            toastBox.SetActive(true);
            toastLeft = seconds;
        }

        private void ShowTips()
        {
            var tips = new List<string>();
            if (index == 0) tips.Add("move");
            if (level.Fruits.Length > 0) tips.Add("fruit");
            if (index == 2) tips.Add("undo");
            if (level.Has(Tile.Spike)) tips.Add("spike");
            if (level.Crates.Length > 0) tips.Add("crate");
            if (level.Sours.Length > 0) tips.Add("sour");
            if (level.Fragiles.Length > 0) tips.Add("brick");
            if (level.Has(Tile.Gate)) tips.Add("gate");
            if (level.Has(Tile.Orb)) tips.Add("orb");
            tips.RemoveAll(app.Progress.TipSeen);
            ShowTip(tips, 0);
        }

        private void ShowTip(List<string> tips, int i)
        {
            if (i >= tips.Count) return;
            string tip = tips[i];
            System.Action done = () =>
            {
                app.CloseDialog();
                app.Progress.MarkTip(tip);
                app.Save();
                ShowTip(tips, i + 1);
            };
            var p = app.Dialog(900, 820, done);
            string icon = tip == "move" ? "head" : tip == "undo" ? "icon_hint" : tip;
            var pic = Ui.Picture(p, icon, tip == "undo" ? Theme.Gold : Color.white);
            Ui.At(pic.rectTransform, 0.5f, 1, 0, -50, 200, 200);
            var text = Ui.Label(p, Loc.T("tip_" + tip), 46, Theme.Ink);
            Ui.Fill(text.rectTransform, 60, 220, 60, 270);
            Ui.At((RectTransform)Ui.TextButton(p, Loc.T("ok"), theme.Accent, done).transform, 0.5f, 0, 0, 50, 520, 140);
        }

        public void Pause()
        {
            if (Finished) return;
            queue.Clear();
            Menus.Pause(this);
        }

        // ---------------------------------------------------------------- commands

        public void Press(Dir d)
        {
            if (Finished || app.DialogOpen) return;
            if (queue.Count < 3) queue.Enqueue(d);
        }

        public void Undo()
        {
            if (Busy || Finished) return;
            queue.Clear();
            if (!Session.Undo()) return;
            hintPath.Clear();
            app.Sound.Play("undo", 0.6f);
            board.Show(Session.Current);
            Refresh();
        }

        public void Restart()
        {
            if (Busy || Finished) return;
            queue.Clear();
            hintPath.Clear();
            Session.Restart();
            board.Show(Session.Current);
            Refresh();
        }

        public void AskHint()
        {
            if (Busy || Finished || hintPath.Count > 0) return;
            queue.Clear();
            StartCoroutine(FindHint());
        }

        private IEnumerator FindHint()
        {
            Busy = true;
            var positions = Session.Snapshot();
            var search = Task.Run(() => HintFinder.Find(level, positions));
            while (!search.IsCompleted) yield return null;
            Busy = false;
            if (search.IsFaulted || search.Result == null)
            {
                if (search.Exception != null) Debug.LogException(search.Exception);
                yield break;
            }
            var hint = search.Result;
            if (hint.Undo > 0)
            {
                // Telling that a position is lost is free; the way out costs a hint.
                for (int i = 0; i < hint.Undo; i++) Session.Undo();
                board.Show(Session.Current);
                Toast(Loc.F("dead_end", hint.Undo), 4);
                app.Sound.Play("undo");
                Refresh();
                yield break;
            }
            if (!app.Progress.UseHint())
            {
                Toast(Loc.T("no_hints"), 4);
                yield break;
            }
            app.Save();
            Session.MarkHintUsed();
            for (int i = 0; i < hint.Path.Count && i < HintSteps; i++) hintPath.Enqueue(hint.Path[i]);
            Toast(Loc.F("hint_follow", hintPath.Count), 2.5f);
            app.Sound.Play("hint");
            Refresh();
        }

        // ---------------------------------------------------------------- frame by frame

        private void LateUpdate()
        {
            // Waits until the interface has its size, and follows changes (folding phones, split screen).
            var size = new Vector2(boardArea.rect.width, boardArea.rect.height) * boardArea.lossyScale.x;
            if (size == lastArea || size.x <= 0) return;
            lastArea = size;
            var c = new Vector3[4];
            boardArea.GetWorldCorners(c);
            board.Fit(new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y));
        }

        private void Update()
        {
            if (toastLeft > 0 && (toastLeft -= Time.deltaTime) <= 0) toastBox.SetActive(false);
            if (Finished) return;
            if (app.DialogOpen) { dragging = false; return; }
            ReadInput();
            if (!Busy && queue.Count > 0) StartCoroutine(PlayMove(queue.Dequeue()));
        }

        private void ReadInput()
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Press(Dir.Up);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Press(Dir.Right);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Press(Dir.Down);
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Press(Dir.Left);
            if (Input.GetKeyDown(KeyCode.Z)) Undo();
            if (Input.GetKeyDown(KeyCode.R)) Restart();

            // Unity reports the first finger as a mouse too, so this covers touch and mouse.
            if (Input.GetMouseButtonDown(0))
            {
                var es = EventSystem.current;
                bool overButton = es != null && (Input.touchCount > 0 ? es.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : es.IsPointerOverGameObject());
                dragging = !overButton;
                fingerFrom = Input.mousePosition;
            }
            if (!Input.GetMouseButton(0)) dragging = false;
            if (!dragging) return;
            float step = Screen.dpi > 50 ? Screen.dpi * 0.2f : Screen.width * 0.07f;
            step = Mathf.Min(step, Screen.width * 0.1f);
            Vector2 d = (Vector2)Input.mousePosition - fingerFrom;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < step) return;
            fingerFrom = Input.mousePosition;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) Press(d.x > 0 ? Dir.Right : Dir.Left);
            else Press(d.y > 0 ? Dir.Up : Dir.Down);
        }

        private IEnumerator PlayMove(Dir dir)
        {
            var before = Session.Current;
            var frames = new List<State>();
            var ev = Session.Move(dir, frames);
            if (ev == StepEvents.None)
            {
                app.Sound.Play("blocked", 0.4f);
                yield break;
            }
            Busy = true;
            if (hintPath.Count > 0)
            {
                if (hintPath.Peek() == dir) hintPath.Dequeue();
                else hintPath.Clear();
            }
            board.ShowHint(null);
            bool died = (ev & StepEvents.Died) != 0;
            if (!died) Refresh();
            board.ShowHint(null);

            int head = frames[0].Head;
            app.Sound.Play((ev & StepEvents.Pushed) != 0 ? "push" : "move", 0.5f, Random.Range(0.95f, 1.05f));
            if ((ev & StepEvents.Ate) != 0) { app.Sound.Play("eat"); board.Burst(head, Theme.Rgb(0xE8435A), 10); }
            if ((ev & StepEvents.AteSour) != 0) { app.Sound.Play("sour"); board.Burst(head, Theme.Rgb(0x8BC34A), 10); }
            if ((ev & StepEvents.Flipped) != 0) { app.Sound.Play("flip"); board.Burst(head, Theme.Rgb(0xE05BC0), 12); }
            if ((ev & StepEvents.GateChanged) != 0) app.Sound.Play("gate", 0.7f);

            var a = before;
            float fall = 0.085f;
            for (int i = 0; i < frames.Count; i++)
            {
                var b = frames[i];
                bool broke = a.Fragiles != b.Fragiles;
                float time = i == 0 ? (queue.Count > 0 ? 0.07f : 0.11f) : broke ? 0.04f : fall;
                if (i > 0 && !broke) fall = Mathf.Max(0.035f, fall * 0.82f);
                if (broke)
                {
                    app.Sound.Play("break");
                    for (int f = 0; f < level.Fragiles.Length; f++)
                        if (((a.Fragiles & ~b.Fragiles) >> f & 1) != 0) board.Burst(level.Fragiles[f], Theme.Rgb(0xC9B79C), 12);
                }
                for (float t = 0; t < time; t += Time.deltaTime)
                {
                    board.Show(a, b, t / time);
                    yield return null;
                }
                board.Show(a, b, 1);
                a = b;
            }

            if (died)
            {
                queue.Clear();
                app.Sound.Play("die");
                board.Shake();
                Toast(Loc.T("died"), 2);
                yield return new WaitForSeconds(0.45f);
                board.Show(Session.Current);
            }
            else if ((ev & StepEvents.Won) != 0)
            {
                Finished = true;
                queue.Clear();
                app.Sound.Play("win");
                board.Burst(level.Exit, Theme.Gold, 24);
                yield return board.EnterExit(Session.Current);
                Busy = false;
                Win();
                yield break;
            }
            else if ((ev & StepEvents.Fell) != 0) app.Sound.Play("land", 0.6f);
            Refresh();
            Busy = false;
        }

        private void Win()
        {
            var p = app.Progress;
            int n = Session.MoveCount;
            int stars = Progress.StarsFor(n, level.Par, Session.HintUsed);
            bool hint, opened = false;
            int nextWorld = index / Campaign.LevelsPerWorld + 1;
            if (day >= 0) hint = p.RecordDaily(day);
            else
            {
                bool more = nextWorld < app.Campaign.WorldCount;
                bool wasOpen = more && app.Campaign.WorldOpen(p, nextWorld);
                hint = p.RecordLevel(level.Id, n, level.Par, Session.HintUsed);
                opened = more && !wasOpen && app.Campaign.WorldOpen(p, nextWorld);
            }
            Remember();
            app.Save();
            string extra = opened ? Loc.F("world_open", Loc.T("world" + (nextWorld + 1))) : "";
            if (hint) extra += (extra.Length > 0 ? "\n" : "") + Loc.T("hint_won");
            Menus.Won(level, index, day, n, stars, extra, theme);
        }
    }
}
