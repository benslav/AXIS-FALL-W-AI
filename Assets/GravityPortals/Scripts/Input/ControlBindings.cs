using System;
using System.Text;
using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Which keys and buttons do what: four slots per action, two for keyboard and mouse and two for the controller.
    /// Pure data (nothing here reads input or settings), so it can be checked outside Unity. A key or button never
    /// does two things: giving it to an action takes it from the one that had it.
    /// </summary>
    public class ControlBindings
    {
        public const int KeySlots = 2, Slots = 4; // slots 0-1 are keys, 2-3 controller buttons

        // One notch of the wheel. Read from its axis (Controls.Wheel), not as a key.
        public const KeyCode WheelUp = KeyCode.WheelUp, WheelDown = KeyCode.WheelDown;
        public const PadButton NoButton = PadButton.Count;

        const int Actions = (int)GameAction.Count;
        readonly KeyCode[,] keys = new KeyCode[Actions, KeySlots];
        readonly PadButton[,] pads = new PadButton[Actions, Slots - KeySlots];

        public ControlBindings() => Reset();

        public KeyCode Key(GameAction a, int slot) => keys[(int)a, slot];
        public PadButton Pad(GameAction a, int slot) => pads[(int)a, slot - KeySlots];

        // ------------------------------------------------------------------ rules

        /// <summary>Moving with the controller is always the left stick.</summary>
        public static bool TakesPad(GameAction a) => a > GameAction.Right;

        /// <summary>Works by holding it down, which a notch of the wheel can't do.</summary>
        public static bool IsHeld(GameAction a) =>
            a <= GameAction.Right || a == GameAction.Sprint || a == GameAction.Crouch || a == GameAction.Grapple
            || a == GameAction.Aim || a == GameAction.Scores;

        public static bool IsWheel(KeyCode k) => k == WheelUp || k == WheelDown;
        public static bool IsMouse(KeyCode k) => (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) || IsWheel(k);

        /// <summary>Escape always pauses and cancels, Backspace clears a slot, and joystick buttons go in the
        /// controller slots.</summary>
        public static bool CanBind(KeyCode k)
        {
            if (IsWheel(k)) return true;
            if (k == KeyCode.None || k == KeyCode.Escape || k == KeyCode.Backspace) return false;
            return Enum.IsDefined(typeof(KeyCode), k) && !k.ToString().StartsWith("Joystick", StringComparison.Ordinal);
        }

        /// <summary>Menu always pauses.</summary>
        public static bool CanBind(PadButton b) => b >= 0 && b < PadButton.Count && b != PadButton.Menu;

        // ------------------------------------------------------------------ changing

        public void Reset()
        {
            for (int a = 0; a < Actions; a++) ResetAction((GameAction)a);
        }

        void ResetAction(GameAction a)
        {
            switch (a)
            {
                case GameAction.Forward: Set(a, KeyCode.W, KeyCode.UpArrow); break;
                case GameAction.Back: Set(a, KeyCode.S, KeyCode.DownArrow); break;
                case GameAction.Left: Set(a, KeyCode.A, KeyCode.LeftArrow); break;
                case GameAction.Right: Set(a, KeyCode.D, KeyCode.RightArrow); break;
                case GameAction.Jump: Set(a, KeyCode.Space, KeyCode.None, PadButton.A); break;
                case GameAction.Sprint: Set(a, KeyCode.LeftShift, KeyCode.None, PadButton.LeftStick); break;
                case GameAction.Crouch: Set(a, KeyCode.LeftControl, KeyCode.C, PadButton.B); break;
                case GameAction.Grapple: Set(a, KeyCode.F, KeyCode.None, PadButton.LB); break;
                case GameAction.Fire: Set(a, KeyCode.Mouse0, KeyCode.None, PadButton.RT); break;
                case GameAction.Aim: Set(a, KeyCode.Mouse1, KeyCode.None, PadButton.LT); break;
                case GameAction.Reload: Set(a, KeyCode.R, KeyCode.None, PadButton.X); break;
                case GameAction.Grenade: Set(a, KeyCode.G, KeyCode.None, PadButton.RB); break;
                case GameAction.Rifle: Set(a, KeyCode.Alpha1); break;
                case GameAction.Launcher: Set(a, KeyCode.Alpha2); break;
                case GameAction.Sniper: Set(a, KeyCode.Alpha3); break;
                case GameAction.NextWeapon: Set(a, WheelUp, KeyCode.None, PadButton.Y, PadButton.Right); break;
                case GameAction.PreviousWeapon: Set(a, WheelDown, KeyCode.None, PadButton.Left); break;
                case GameAction.Scores: Set(a, KeyCode.Tab, KeyCode.None, PadButton.View); break;
                case GameAction.Respawn: Set(a, KeyCode.K, KeyCode.None, PadButton.Down); break;
                case GameAction.ShowFps: Set(a, KeyCode.F3); break;
                case GameAction.BackToStart: Set(a, KeyCode.H, KeyCode.None, PadButton.Up); break;
            }
        }

        void Set(GameAction a, KeyCode k0, KeyCode k1 = KeyCode.None, PadButton p0 = NoButton, PadButton p1 = NoButton)
        {
            keys[(int)a, 0] = k0;
            keys[(int)a, 1] = k1;
            pads[(int)a, 0] = p0;
            pads[(int)a, 1] = p1;
        }

        public void Clear(GameAction a, int slot)
        {
            if (slot < KeySlots) keys[(int)a, slot] = KeyCode.None;
            else pads[(int)a, slot - KeySlots] = NoButton;
        }

        /// <summary>Puts a key in a slot. If another action had it, that one gets the key this slot had before.
        /// Returns that action, or null. Does nothing if the key isn't allowed there.</summary>
        public GameAction? Assign(GameAction a, int slot, KeyCode k)
        {
            if (!CanBind(k) || (IsWheel(k) && IsHeld(a))) return null;
            KeyCode old = keys[(int)a, slot];
            GameAction? from = null;
            for (int o = 0; o < Actions; o++)
                for (int s = 0; s < KeySlots; s++)
                {
                    if (keys[o, s] != k || (o == (int)a && s == slot)) continue;
                    keys[o, s] = IsWheel(old) && IsHeld((GameAction)o) ? KeyCode.None : old;
                    if (o != (int)a) from = (GameAction)o;
                }
            keys[(int)a, slot] = k;
            return from;
        }

        /// <summary>The same for a controller button.</summary>
        public GameAction? Assign(GameAction a, int slot, PadButton b)
        {
            if (!CanBind(b) || !TakesPad(a)) return null;
            int mine = slot - KeySlots;
            PadButton old = pads[(int)a, mine];
            GameAction? from = null;
            for (int o = 0; o < Actions; o++)
                for (int s = 0; s < Slots - KeySlots; s++)
                {
                    if (pads[o, s] != b || (o == (int)a && s == mine)) continue;
                    pads[o, s] = old;
                    if (o != (int)a) from = (GameAction)o;
                }
            pads[(int)a, mine] = b;
            return from;
        }

        // ------------------------------------------------------------------ saving

        /// <summary>Only the actions that differ from the defaults, as "Jump=Space,None,A,None;...".</summary>
        public string Save()
        {
            var defaults = new ControlBindings();
            var s = new StringBuilder();
            for (int i = 0; i < Actions; i++)
            {
                var a = (GameAction)i;
                string mine = Line(a);
                if (mine == defaults.Line(a)) continue;
                if (s.Length > 0) s.Append(';');
                s.Append(a).Append('=').Append(mine);
            }
            return s.ToString();
        }

        string Line(GameAction a)
        {
            int i = (int)a;
            return $"{keys[i, 0]},{keys[i, 1]},{Name(pads[i, 0])},{Name(pads[i, 1])}";
        }

        static string Name(PadButton b) => b == NoButton ? "None" : b.ToString();

        /// <summary>The defaults with saved changes on top. Anything unreadable or not allowed is left unbound, and a
        /// key a player chose wins over a default that uses the same one (defaults can change between versions).</summary>
        public void Load(string saved)
        {
            Reset();
            if (string.IsNullOrEmpty(saved)) return;
            var chosen = new bool[Actions];
            foreach (string entry in saved.Split(';'))
            {
                int eq = entry.IndexOf('=');
                if (eq < 0 || !Enum.TryParse(entry.Substring(0, eq), out GameAction a) || a < 0 || a >= GameAction.Count) continue;
                string[] v = entry.Substring(eq + 1).Split(',');
                if (v.Length != Slots) continue;
                chosen[(int)a] = true;
                Set(a, ReadKey(a, v[0]), ReadKey(a, v[1]), ReadPad(a, v[2]), ReadPad(a, v[3]));
            }
            // Chosen ones first, then the defaults: whoever comes second loses a key that's taken.
            var usedKeys = new System.Collections.Generic.HashSet<KeyCode>();
            var usedPads = new System.Collections.Generic.HashSet<PadButton>();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Actions; i++)
                {
                    if (chosen[i] != (pass == 0)) continue;
                    for (int s = 0; s < KeySlots; s++)
                        if (keys[i, s] != KeyCode.None && !usedKeys.Add(keys[i, s])) keys[i, s] = KeyCode.None;
                    for (int s = 0; s < Slots - KeySlots; s++)
                        if (pads[i, s] != NoButton && !usedPads.Add(pads[i, s])) pads[i, s] = NoButton;
                }
        }

        static KeyCode ReadKey(GameAction a, string text) =>
            Enum.TryParse(text, out KeyCode k) && CanBind(k) && !(IsWheel(k) && IsHeld(a)) ? k : KeyCode.None;

        static PadButton ReadPad(GameAction a, string text) =>
            Enum.TryParse(text, out PadButton b) && CanBind(b) && TakesPad(a) ? b : NoButton;

        // ------------------------------------------------------------------ names

        public string Label(GameAction a, int slot) =>
            slot < KeySlots ? Label(Key(a, slot)) : Label(Pad(a, slot));

        /// <summary>The first bound key (or controller button) of an action, for prompts; "unbound" if there's none.</summary>
        public string Prompt(GameAction a, bool pad)
        {
            for (int s = pad ? KeySlots : 0; s < (pad ? Slots : KeySlots); s++)
            {
                string l = Label(a, s);
                if (l.Length > 0) return l;
            }
            return "unbound";
        }

        public static string Label(PadButton b)
        {
            switch (b)
            {
                case NoButton: return "";
                case PadButton.LeftStick: return "L stick click";
                case PadButton.RightStick: return "R stick click";
                case PadButton.Up: return "D-pad up";
                case PadButton.Down: return "D-pad down";
                case PadButton.Left: return "D-pad left";
                case PadButton.Right: return "D-pad right";
                default: return b.ToString();
            }
        }

        public static string Label(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.None: return "";
                case WheelUp: return "Wheel up";
                case WheelDown: return "Wheel down";
                case KeyCode.Mouse0: return "Left mouse";
                case KeyCode.Mouse1: return "Right mouse";
                case KeyCode.Mouse2: return "Middle mouse";
                case KeyCode.LeftControl: return "Left Ctrl";
                case KeyCode.RightControl: return "Right Ctrl";
                case KeyCode.Return: return "Enter";
                case KeyCode.UpArrow: return "Up";
                case KeyCode.DownArrow: return "Down";
                case KeyCode.LeftArrow: return "Left";
                case KeyCode.RightArrow: return "Right";
                case KeyCode.BackQuote: return "`";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
            }
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((char)('0' + (k - KeyCode.Alpha0))).ToString();
            if (k >= KeyCode.Mouse3 && k <= KeyCode.Mouse6) return "Mouse " + (k - KeyCode.Mouse0 + 1);
            // "KeypadPlus" -> "Num Plus", "PageDown" -> "Page Down"
            string n = k.ToString().Replace("Keypad", "Num");
            var s = new StringBuilder();
            for (int i = 0; i < n.Length; i++)
            {
                if (i > 0 && char.IsLower(n[i - 1]) && !char.IsLower(n[i])) s.Append(' ');
                s.Append(n[i]);
            }
            return s.ToString();
        }

        public static string Label(GameAction a)
        {
            switch (a)
            {
                case GameAction.Forward: return "Move forward";
                case GameAction.Back: return "Move back";
                case GameAction.Left: return "Move left";
                case GameAction.Right: return "Move right";
                case GameAction.Crouch: return "Crouch / slide";
                case GameAction.Grapple: return "Grapple (hold)";
                case GameAction.Aim: return "Aim";
                case GameAction.Grenade: return "Grenade (hold)";
                case GameAction.Rifle: return "Pulse Rifle";
                case GameAction.Launcher: return "Rocket Launcher";
                case GameAction.Sniper: return "Rail Sniper";
                case GameAction.NextWeapon: return "Next weapon";
                case GameAction.PreviousWeapon: return "Previous weapon";
                case GameAction.Scores: return "Scores (hold)";
                case GameAction.Respawn: return "Respawn";
                case GameAction.ShowFps: return "Show FPS";
                case GameAction.BackToStart: return "Back to start*";
                default: return a.ToString();
            }
        }
    }
}
