using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using HighStrung.Core;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>
    /// The whole game: hang a puzzle in the room, let the player listen and cut, light the room when every lamp is in its ring.
    /// The first puzzle is also the title screen, so the first thing a player does is the thing the game is about.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        const float Distance = 1.95f, HoldToCut = 0.55f, Grace = 0.12f, NightDark = 0.93f, LoftDark = 0.84f, WokenDark = 0.16f;
        const int Tonight = -1;
        const string Title = "<size=150%>HIGH STRUNG</size>";

        Camera eye;
        Transform space;
        Pointer pointer;
        Scissors scissors;
        RoomScan room;
        LevelBook book;
        Transform stage;
        RigView rig;
        Plate sign, count, first, second, third;
        Loft loft;
        readonly List<Plate> oldPlates = new List<Plate>();
        Task<Report> report;
        int level, link = -1, pressed = -1, tries;
        float aside, fresh, hold, place, pressedPlace, woken, openFor, nextLook;
        bool started, announced, hinted;
        LineRenderer beam;
        string message = "";

        public RigView Rig => rig;
        public Camera Eye => eye;
        public Pointer Pointer => pointer;
        public bool Started => started;
        public RoomScan Room => room;
        public Loft Loft => loft;
        public int Level => level;

        /// <summary>The cords to cut, once the checker has tried everything.</summary>
        public IReadOnlyList<int> Answer => report != null && report.IsCompleted ? report.Result.Order : new List<int>();

        /// <summary>Hangs a level straight away, by number from 0.</summary>
        public void Open(int which) => Hang(which);

        void Awake()
        {
            eye = Rigging.Build(transform, out space);
            gameObject.AddComponent<Sound>();
            pointer = gameObject.AddComponent<Pointer>();
            pointer.Eye = eye;
            pointer.Space = space;
            scissors = new GameObject("Scissors").AddComponent<Scissors>();
            room = new GameObject("Room").AddComponent<RoomScan>();
            room.Surface = Look.RoomSurface;
            stage = new GameObject("Stage").transform;
            if (Journal.Asked("fresh")) LevelBook.Forget();
            if (Journal.Asked("journal")) gameObject.AddComponent<Journal>();
            book = new LevelBook();
            level = book.FirstOpen;
            Look.Dark = 0;
            Look.Awake = 0;
            beam = MakeBeam();
        }

        IEnumerator Start()
        {
            Rigging.ShowRoom();
            float waited = 0;
            // The headset needs a moment to find the head and the room.
            while (waited < 9 && (waited < 0.8f || room.Meshes == 0))
            {
                waited += Time.deltaTime;
                yield return null;
            }
            room.UseOwnRoomIfNeeded(eye.transform.position);
            SetStage();
            loft = Loft.Hang(stage, room, book.Levels.Count);
            for (int i = 0; i < book.Levels.Count; i++) loft.Mark(i, book.IsSolved(i), book.IsClean(i));
            Hang(level);
            started = true;
            Debug.Log($"[HighStrung] ready after {waited:0.0} s: {room.Meshes} meshes, {room.Planes} planes, ceiling {room.CeilingAbove(stage.position):0.00} m, ground {room.GroundUnder(stage.position):0.00} m, stage at {stage.position:0.00}");
        }

        /// <summary>Picks the clearest spot in front of the player and faces it to them.</summary>
        void SetStage()
        {
            var from = eye.transform.position;
            var ahead = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up);
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            float best = float.MaxValue;
            foreach (float angle in new[] { 0f, 12, -12, 24, -24, 36, -36 })
                foreach (float far in new[] { Distance, 1.5f, 2.05f })
                {
                    var way = Quaternion.Euler(0, angle, 0) * ahead;
                    var spot = new Vector3(from.x, room.Floor, from.z) + way * far;
                    float cost = room.Crowding(spot, 0.55f, RoomScan.LowFurniture + 0.02f, 2.1f) + Mathf.Abs(angle) * 0.02f + Mathf.Abs(far - Distance);
                    if (cost >= best) continue;
                    best = cost;
                    aside = angle;
                    stage.SetPositionAndRotation(spot, Quaternion.LookRotation(way));
                }
        }

        void Hang(int which)
        {
            level = which;
            var puzzle = which == Tonight ? book.Tonight(DateTime.Now) : book.Levels[which];
            loft.Open = false;
            if (rig != null) StartCoroutine(TakeDown(rig));
            // The rig hangs above whatever is under its lamps, a bed as well as the floor. Under a low ceiling it is a little smaller,
            // so that a lamp still touches down where the checker says.
            Vector3 On(V3 p) => stage.TransformPoint(new Vector3((float)p.X, 0, (float)p.Z));
            float ground = room.Floor, hooks = RigView.HookHeight;
            foreach (var r in puzzle.Rings) ground = Mathf.Max(ground, room.GroundUnder(On(r)));
            foreach (int lamp in puzzle.Rig.Lamps) ground = Mathf.Max(ground, room.GroundUnder(On(puzzle.Rig.Nodes[lamp].Place)));
            foreach (var n in puzzle.Rig.Nodes)
                if (n.Kind == NodeKind.Hook) hooks = Mathf.Min(hooks, room.CeilingAbove(On(n.Place)) - ground - 0.03f);
            rig = new GameObject($"Rig {puzzle.Name}").AddComponent<RigView>();
            rig.transform.SetPositionAndRotation(new Vector3(stage.position.x, ground + hooks, stage.position.z), stage.rotation);
            rig.transform.localScale = Vector3.one * (hooks / RigView.HookHeight);
            rig.Build(puzzle, room);
            if (started) rig.WaitForRoom();
            report = Task.Run(() => Checker.Check(puzzle));
            announced = hinted = false;
            tries = 0;
            openFor = 0;
            pressed = link = -1;
            HangPlates();
        }

        IEnumerator TakeDown(RigView old)
        {
            old.Leave();
            if (old.Hidden)
            {
                Destroy(old.gameObject);
                yield break;
            }
            while (!old.Gone)
            {
                old.Tick(Time.deltaTime, eye.transform);
                yield return null;
            }
            Destroy(old.gameObject);
        }

        /// <summary>A place on the stage as the player sees it: right, up from the floor, and a little nearer.</summary>
        Vector3 Spot(float right, float up, float near = 0) => stage.position + stage.right * right + Vector3.up * up - stage.forward * near;

        Quaternion Facing(float right) => stage.rotation * Quaternion.Euler(0, right * 26, 0);

        void HangPlates()
        {
            foreach (var p in new[] { sign, count, first, second, third })
                if (p != null) Retire(p);
            float wide = 0;
            foreach (var n in rig.Puzzle.Rig.Nodes) wide = Mathf.Max(wide, Mathf.Abs((float)n.Place.X));
            // Beside the rig, but never so far out that a player has to turn to read.
            var away = stage.position - eye.transform.position;
            float reach = 0.78f * new Vector2(away.x, away.z).magnitude - 0.30f;
            float x = Mathf.Min(Mathf.Clamp(wide + 0.42f, 0.92f, 1.10f), Mathf.Max(reach, wide + 0.34f));
            // Straight ahead, the words hang on the left and what can be pressed on the right. When the clear spot was to one side,
            // everything hangs on the side the player is already looking at.
            bool ahead = Mathf.Abs(aside) < 8;
            float words = ahead || aside > 0 ? -x : x, press = ahead ? x : words, top = ahead ? 1.76f : 1.20f, lift = ahead ? 0 : 0.10f;
            sign = NewPlate("Sign", 0.66f, 0.33f, words, 1.66f + lift, 0.046f);
            count = NewPlate("Cuts", 0.36f, 0.125f, words, 1.38f + lift, 0.055f);
            first = NewPlate("First", 0.46f, 0.14f, press, top, 0.056f);
            second = NewPlate("Second", 0.46f, 0.14f, press, top - 0.185f, 0.056f);
            third = NewPlate("Third", 0.46f, 0.14f, press, top - 0.37f, 0.056f);
            first.Hide();
            Opening();
            second.Words = "Levels";
            second.Pressed = OpenLoft;
            third.Words = level == Tonight ? "Back to the levels" : "Tonight's lamp";
            third.Pressed = () => Hang(level == Tonight ? book.FirstOpen : Tonight);
            if (level != 0 || book.IsSolved(0)) return;
            // Nothing to choose from until the first lamp has gone up.
            second.Hide();
            third.Hide();
        }

        Plate NewPlate(string label, float w, float h, float x, float y, float letters) =>
            Plate.Hang(stage, label, new Vector2(w, h), Spot(x, y, 0.08f), Facing(x), room, letters);

        void Retire(Plate p)
        {
            p.Hide();
            p.Pressed = null;
            oldPlates.Add(p);
        }

        void Opening()
        {
            if (level == Tonight) message = $"Tonight's lamp\n{DateTime.Now:d MMMM}\n{Task1()}";
            else if (level == 0) message = $"{Title}\nRaise the lamp into the ring.\nYou can only cut.";
            else message = $"{level + 1}. {rig.Puzzle.Name}\n{Lesson()}";
        }

        static string Number(int n) => n == 1 ? "One" : n == 2 ? "Two" : n == 3 ? "Three" : $"{n}";

        static string Left(int n) => n == 1 ? "One cut left." : $"{Number(n)} cuts left.";

        /// <summary>The first levels each say one thing worth knowing.</summary>
        string Lesson() => level switch
        {
            1 => "Listen first.\nTight rings, loose knocks.",
            2 => "Straight means tight.\nA slack cord carries nothing.",
            3 => "Not every cord here does something.",
            _ => rig.Puzzle.Cuts > 1 && level > 0 && book.Levels[level - 1].Cuts == 1 ? "This one takes two cuts." : Task1(),
        };

        string Task1() => rig.Puzzle.Rig.Lamps.Count == 1 ? "Raise the lamp into the ring." : $"Raise {(rig.Puzzle.Rig.Lamps.Count == 2 ? "both lamps" : "all three lamps")}\ninto their rings.";

        /// <summary>Calls the lamps down from under the ceiling, to choose one.</summary>
        void OpenLoft()
        {
            loft.Open = true;
            rig.Away = true;
            second.Words = "Close";
            second.Pressed = CloseLoft;
        }

        void CloseLoft()
        {
            loft.Open = false;
            rig.gameObject.SetActive(true);
            rig.Away = false;
            Opening();
            second.Words = "Levels";
            second.Pressed = OpenLoft;
        }

        string Tally()
        {
            int solved = book.Solved, clean = book.Clean, all = book.Levels.Count;
            if (solved == 0) return $"{all} lamps to raise.\nChoose one.";
            string first = clean == 0 ? "" : clean == solved ? "\nAll at the first try." : $"\n{clean} at the first try.";
            return solved == all ? $"Every lamp is up.{first}" : $"{solved} of {all} lamps {(solved == 1 ? "is" : "are")} up.{first}";
        }

        void Update()
        {
            for (int i = oldPlates.Count - 1; i >= 0; i--)
            {
                if (!oldPlates[i].Gone) continue;
                Destroy(oldPlates[i].gameObject);
                oldPlates.RemoveAt(i);
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Light(dt);
            if (!started) return;
            Point(dt);
            if (rig.gameObject.activeSelf) rig.Tick(dt, eye.transform);
            if (rig.Hidden) rig.gameObject.SetActive(false);
            loft.Tick(dt, eye.transform);
            Follow(dt);
        }

        void Light(float dt)
        {
            bool solved = rig != null && rig.Solved && !rig.Away;
            woken = Mathf.MoveTowards(woken, solved ? 1 : 0, dt * (solved ? 0.55f : 1.2f));
            float night = !started ? 0 : loft.Open ? LoftDark : NightDark;
            Look.Dark = Mathf.MoveTowards(Look.Dark, Mathf.Lerp(night, WokenDark, Mathf.SmoothStep(0, 1, woken)), dt * 0.7f);
            Look.Awake = Mathf.SmoothStep(0, 1, woken);
            var blue = Look.Night * Look.Dark;
            var clear = new Color(blue.x, blue.y, blue.z).gamma;
            eye.backgroundColor = new Color(clear.r, clear.g, clear.b, Look.Dark);
        }

        /// <summary>The signs that can be pressed.</summary>
        public IEnumerable<Plate> Plates
        {
            get
            {
                yield return first;
                yield return second;
                yield return third;
            }
        }

        void Point(float dt)
        {
            Plate over = null;
            float near = float.PositiveInfinity;
            if (pointer.Valid && pressed < 0)
                foreach (var p in Plates)
                {
                    float d = p.CanPress ? p.Hit(pointer.Ray) : float.PositiveInfinity;
                    if (d >= near) continue;
                    near = d;
                    over = p;
                }
            foreach (var p in Plates)
            {
                if (p == over && !p.Pointed && Sound.Instance != null) Sound.Instance.Tick(p.transform.position);
                p.Pointed = p == over;
            }
            int lamp = over == null && pointer.Valid ? loft.Hit(pointer.Ray) : -1;
            if (lamp >= 0 && lamp != loft.Pointed && Sound.Instance != null) Sound.Instance.Tick(loft.Place(lamp));
            loft.Pointed = lamp;
            if (lamp >= 0) near = Vector3.Distance(pointer.Ray.origin, loft.Place(lamp));
            bool open = rig.Ready && !rig.Solved && !rig.Broken && !loft.Open;
            int was = link;
            if (pressed < 0)
            {
                link = -1;
                if (open && over == null && pointer.Valid && rig.Point(pointer.Ray, was, out int found, out float at))
                {
                    link = found;
                    place = at;
                }
            }

            // Closing the fingers moves the ray, and an emulator may press before it points, so a press still counts a moment later.
            fresh = pointer.Down ? Grace : fresh - dt;
            if (fresh > 0 && (over != null || lamp >= 0 || link >= 0) && pressed < 0)
            {
                fresh = 0;
                if (over != null)
                {
                    if (Sound.Instance != null) Sound.Instance.Snip(over.transform.position);
                    pointer.Buzz(0.4f, 0.03f);
                    over.Pressed();
                    return;
                }
                if (lamp >= 0)
                {
                    if (Sound.Instance != null) Sound.Instance.Snip(loft.Place(lamp));
                    pointer.Buzz(0.4f, 0.03f);
                    Hang(lamp);
                    return;
                }
                if (link >= 0)
                {
                    pressed = link;
                    pressedPlace = place;
                    hold = 0;
                    rig.Pluck(link, place);
                    // The hand feels what the ear hears: the tighter the cord, the stronger and longer the buzz.
                    float tight = Mathf.Clamp01((float)rig.Pull(link) / 15);
                    pointer.Buzz(0.15f + 0.85f * tight, 0.03f + 0.12f * tight);
                }
            }
            if (pressed >= 0)
            {
                if (!pointer.Held || !open) Release();
                else if (rig.CutsLeft > 0)
                {
                    hold += dt / HoldToCut;
                    if (hold >= 1)
                    {
                        rig.Cut(pressed, pressedPlace);
                        pointer.Buzz(1, 0.06f);
                        Release();
                        link = -1;
                    }
                }
            }
            for (int k = 0; k < rig.Links.Count; k++) rig.Links[k].Highlight = k == link ? 1 : 0;
            bool show = open && link >= 0;
            scissors.Closing = Mathf.Clamp01(hold);
            float where = pressed >= 0 ? pressedPlace : place;
            scissors.Hold(show ? rig.Links[link].At(where) : scissors.transform.position, show ? rig.Links[link].Along(where) : Vector3.up, eye.transform, dt, show);
            ShowBeam(over != null || lamp >= 0 ? pointer.Ray.GetPoint(near) : show ? rig.Links[link].At(where) : pointer.Ray.GetPoint(1.6f), over != null || lamp >= 0 || show);
        }

        void Release()
        {
            pressed = -1;
            hold = 0;
        }

        void Follow(float dt)
        {
            if (loft.Open)
            {
                int at = loft.Pointed;
                sign.Words = at < 0 ? Tally() : $"{at + 1}. {book.Levels[at].Name}\n{(book.IsClean(at) ? "Up at the first try." : book.IsSolved(at) ? "Up." : at == 0 ? "" : book.Levels[at].Cuts == 1 ? "One cut." : $"{Number(book.Levels[at].Cuts)} cuts.")}";
                count.Hide();
                first.Hide();
                return;
            }
            count.Show();
            int left = rig.CutsLeft;
            count.Words = rig.Solved ? "Solved" : left == 0 ? "No cuts left" : left == 1 ? "1 cut" : $"{left} cuts";
            openFor += dt;

            if (rig.Solved)
            {
                if (!announced) Announce();
            }
            else if (rig.Broken)
            {
                message = "The lamp hit the floor.\nTie it back, and listen.";
                Offer("Tie it back", TieBack);
            }
            else if (rig.CutsMade > 0 && rig.Settled)
            {
                if (left == 0)
                    message = !rig.Moved ? "Nothing moved.\nThat one was loose." : rig.Rise > 0 ? "Up, but not in the ring.\nTie it back and try another." : "Down.\nTie it back and try another.";
                else message = $"{Left(left)}\nAny order will do.";
                if (left > 0 && rig.Puzzle.Rig.Lamps.Count == 1) message = !rig.Moved ? "Nothing moved.\nThat one was loose." : rig.Rise > 0 ? $"Up.\n{Left(left)}" : $"Down, and that may be right.\n{Left(left)}";
                Offer("Tie it back", TieBack);
            }
            else if (rig.CutsMade == 0)
            {
                if (level == 0 && openFor > 6 && openFor < 60) message = $"{Title}\nPress a cord to hear it.\nKeep pressing to cut it.";
                if (openFor > 30 || tries > 0) Offer(hinted ? "Show me" : "Hint", Hint);
                else first.Hide();
            }
            sign.Words = message;
        }

        void Offer(string words, Action action)
        {
            first.Words = words;
            first.Pressed = action;
            first.Show();
        }

        void TieBack()
        {
            if (!rig.Undo()) return;
            tries++;
            foreach (var l in rig.Links) l.Mark = Color.black;
            Opening();
            first.Hide();
        }

        void Hint()
        {
            if (!hinted)
            {
                hinted = true;
                message = "A loose cord knocks. A tight one rings.\nLook for the cord that makes two springs pull in a row.";
                return;
            }
            if (!report.IsCompleted) return;
            foreach (int k in report.Result.Order)
            {
                if (rig.Links[k].IsCut) continue;
                rig.Links[k].Mark = new Color(0.55f, 0.30f, 0.08f);
                rig.Pluck(k, 0.5f);
                message = "This one.";
                break;
            }
        }

        void Announce()
        {
            announced = true;
            bool wasUp = level >= 0 && book.IsSolved(level);
            foreach (var l in rig.Links) l.Mark = Color.black;
            if (level >= 0)
            {
                book.Solve(level, tries == 0);
                loft.Mark(level, true, book.IsClean(level));
            }
            rig.Ring();
            if (Sound.Instance != null) Sound.Instance.Swell(rig.Lamps[0].Globe);
            string up = $"{Mathf.RoundToInt(rig.Rise * 100)} cm";
            string cuts = rig.CutsMade == 1 ? "one cut" : $"{Number(rig.CutsMade).ToLower()} cuts";
            if (level == 0) message = $"It went up {up}.\nBoth springs held the whole lamp, one after the other.\nNow they share it.";
            else message = $"{rig.Puzzle.Name}\nUp {up} with {cuts}{(tries == 0 && level != Tonight ? ",\nat the first try" : "")}.";
            if (book.Solved == book.Levels.Count && level >= 0 && !wasUp) message = $"Every lamp is up.\nA new one hangs here every night.";
            if (level == Tonight) message = $"Tonight's lamp is lit.\nUp {up} with {cuts}. Another one tomorrow.";
            // After the last level and after tonight's lamp, the sign for the levels is already there.
            if (level >= 0 && level < book.Levels.Count - 1) Offer("Next", () => Hang(level + 1));
            else first.Hide();
            second.Show();
            third.Show();
        }

        LineRenderer MakeBeam()
        {
            var l = new GameObject("Beam").AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.positionCount = 2;
            l.widthCurve = AnimationCurve.Linear(0, 0.0016f, 1, 0.0032f);
            l.material = Look.Glow(new Color(0.5f, 0.6f, 0.8f), 0.5f);
            l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
            return l;
        }

        void ShowBeam(Vector3 end, bool on)
        {
            beam.enabled = pointer.Valid && pointer.Source != "mouse" && !pointer.FromEye;
            if (!beam.enabled) return;
            var start = pointer.Ray.origin + pointer.Ray.direction * 0.06f;
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            var c = on ? new Color(1f, 0.8f, 0.5f) : new Color(0.45f, 0.52f, 0.7f);
            beam.startColor = new Color(c.r, c.g, c.b, 0);
            beam.endColor = new Color(c.r, c.g, c.b, 0.9f);
        }
    }
}
