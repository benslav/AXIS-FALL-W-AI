using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Settings > Controls: every action with its two keys and two controller buttons. Pick a slot, then press what
    /// should go there. Changes are saved at once. <see cref="SettingsMenu"/> shows it and calls <see cref="Tick"/> from Update,
    /// because IMGUI's own events don't include Shift, Ctrl or the controller.
    /// </summary>
    public static class ControlsMenu
    {
        static readonly GameAction[] LeftColumn =
        {
            GameAction.Forward, GameAction.Back, GameAction.Left, GameAction.Right, GameAction.Jump, GameAction.Sprint,
            GameAction.Crouch, GameAction.Grapple, GameAction.Scores, GameAction.Respawn,
        };
        static readonly GameAction[] RightColumn =
        {
            GameAction.Fire, GameAction.Aim, GameAction.Reload, GameAction.Grenade, GameAction.Rifle, GameAction.Launcher,
            GameAction.Sniper, GameAction.NextWeapon, GameAction.PreviousWeapon, GameAction.ShowFps, GameAction.BackToStart,
        };
        static readonly string[] Headings = { "Key", "Key 2", "Controller", "Controller 2" };

        const string Hint = "Pick a slot, then press the key or button you want there.";

        enum Step { Idle, Waiting, Releasing }
        static Step step;
        static GameAction action;
        static int slot, startFrame;
        static string message, lastSlot;
        static bool confirmReset;
        static KeyCode[] bindable;

        /// <summary>Waiting for a key: nothing else should act on what's pressed.</summary>
        public static bool Capturing => step != Step.Idle;

        /// <summary>Back to how the screen opens; anything it was waiting for is dropped.</summary>
        public static void Restart()
        {
            step = Step.Idle;
            message = null;
            lastSlot = null;
            confirmReset = false;
        }

        // ------------------------------------------------------------------ listening for the new key

        static void Listen(GameAction a, int s)
        {
            action = a;
            slot = s;
            lastSlot = Id(a, s);
            step = Step.Waiting;
            startFrame = Time.frameCount;
            confirmReset = false;
            message = s < ControlBindings.KeySlots
                ? $"Press a key or mouse button for <b>{Name(a)}</b>.  Esc: cancel    Backspace: clear"
                : (GamepadInput.PadName == null ? "No controller found.  " : $"Press a controller button for <b>{Name(a)}</b>.  ")
                    + "Esc or Menu: cancel    Backspace: clear";
        }

        /// <summary>Once per frame while the screen is showing.</summary>
        public static void Tick()
        {
            if (step == Step.Releasing)
            {
                // Until the button is up, so a click that was just bound doesn't also press what's under it.
                for (int i = 0; i < 7; i++) if (Input.GetMouseButton(i)) return;
                step = Step.Idle;
                return;
            }
            if (step != Step.Waiting || Time.frameCount <= startFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.Pressed(PadButton.Menu)) Finish(null);
            else if (Input.GetKeyDown(KeyCode.Backspace))
            {
                Controls.Bindings.Clear(action, slot);
                Finish($"Cleared a slot of {Name(action)}.");
            }
            else if (slot < ControlBindings.KeySlots) ListenForKey();
            else ListenForButton();
        }

        static void ListenForKey()
        {
            KeyCode key = KeyCode.None;
            if (Controls.Wheel(ControlBindings.WheelUp)) key = ControlBindings.WheelUp;
            else if (Controls.Wheel(ControlBindings.WheelDown)) key = ControlBindings.WheelDown;
            else if (Input.anyKeyDown)
                foreach (var k in Bindable())
                    if (Input.GetKeyDown(k)) { key = k; break; }
            if (key == KeyCode.None) return;

            if (ControlBindings.IsWheel(key) && ControlBindings.IsHeld(action))
            {
                message = $"<b>{Name(action)}</b> has to be held down, which the wheel can't do. Press something else, or Esc to cancel.";
                return;
            }
            Report(ControlBindings.Label(key), Controls.Bindings.Assign(action, slot, key), false);
        }

        static void ListenForButton()
        {
            for (int i = 0; i < (int)PadButton.Count; i++)
            {
                var b = (PadButton)i;
                if (!ControlBindings.CanBind(b) || !GamepadInput.Pressed(b)) continue;
                Report(ControlBindings.Label(b), Controls.Bindings.Assign(action, slot, b), true);
                return;
            }
        }

        static void Report(string pressed, GameAction? from, bool pad)
        {
            string text = $"{Name(action)} is now <b>{pressed}</b>.";
            if (from != null)
                text += $"  {Name(from.Value)} had it before and is now <b>{Controls.Bindings.Prompt(from.Value, pad)}</b>.";
            Finish(text);
        }

        static void Finish(string text)
        {
            if (text != null) Controls.Save();
            message = text;
            step = Step.Releasing;
            GamepadInput.SwallowHeld(); // the press that was bound doesn't also move the highlight
        }

        static KeyCode[] Bindable()
        {
            if (bindable != null) return bindable;
            var list = new List<KeyCode>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                if (ControlBindings.CanBind(k) && !ControlBindings.IsWheel(k) && !list.Contains(k)) list.Add(k);
            return bindable = list.ToArray();
        }

        static void Reset()
        {
            if (!confirmReset)
            {
                confirmReset = true;
                message = "This puts every key and button back to the default. Press the button again to do it.";
                return;
            }
            confirmReset = false;
            Controls.Bindings.Reset();
            Controls.Save();
            message = "All controls are back to the defaults.";
        }

        // ------------------------------------------------------------------ drawing

        static GUIStyle slotStyle, headStyle, rowStyle, waitStyle;

        public static void Draw(float w, float h, Action onBack)
        {
            slotStyle ??= new GUIStyle(MenuStyles.Button)
                { fontSize = 13, fixedHeight = 0, clipping = TextClipping.Clip, padding = new RectOffset(2, 2, 2, 2) };
            headStyle ??= new GUIStyle(MenuStyles.Rich) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            rowStyle ??= new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            waitStyle ??= new GUIStyle(headStyle) { fontSize = 14 };

            const float rowH = 33f;
            float pw = Mathf.Min(w - 24f, 1140f), ph = 124f + RightColumn.Length * rowH + 74f;
            var r = new Rect((w - pw) / 2f, Mathf.Max(4f, Mathf.Min(h * 0.06f + 120f, h - ph - 32f)), pw, ph);
            MenuStyles.Panel(r);

            bool idle = !Capturing;
            PadMenu.Begin("controls", idle ? onBack : null, lastSlot ?? Id(GameAction.Jump, 0));
            GUI.Label(new Rect(r.x + 24, r.y + 12, 300, 32), "<size=22><b>Controls</b></size>", MenuStyles.Rich);
            GUI.Label(new Rect(r.x + 24, r.y + 46, pw - 48, 24), message ?? Hint, rowStyle);

            GUI.enabled = idle; // while listening, the mouse and controller only answer the question
            float colW = (pw - 48f - 36f) / 2f;
            Column(LeftColumn, r.x + 24f, r.y + 76f, colW, rowH);
            Column(RightColumn, r.x + 24f + colW + 36f, r.y + 76f, colW, rowH);

            float y = r.yMax - 52f;
            PadMenu.Button(new Rect(r.x + 24, y, 160, 40), new GUIContent("Back"), MenuStyles.Button, "back", onBack);
            PadMenu.Button(new Rect(r.x + 196, y, 220, 40), new GUIContent(confirmReset ? "Really reset?" : "Reset to defaults"),
                MenuStyles.Button, "reset", Reset);
            GUI.enabled = true;
            GUI.Label(new Rect(r.x + 436, y, pw - 460, 40),
                "<size=12><color=#9aa>Esc and the controller's Menu button always pause. Controller: sprint is a click on / off, " +
                "respawn is held.  * Test maps only.</color></size>", MenuStyles.Rich);
        }

        static void Column(GameAction[] actions, float x, float y, float width, float rowH)
        {
            const float labelW = 128f, gap = 4f;
            float slotW = (width - labelW) / ControlBindings.Slots;
            for (int s = 0; s < ControlBindings.Slots; s++)
                GUI.Label(new Rect(x + labelW + s * slotW, y, slotW, 20), $"<color=#7fe8ff>{Headings[s]}</color>", headStyle);
            y += 22f;
            foreach (var a in actions)
            {
                GUI.Label(new Rect(x, y, labelW, rowH), ControlBindings.Label(a), rowStyle);
                for (int s = 0; s < ControlBindings.Slots; s++)
                {
                    if (s >= ControlBindings.KeySlots && !ControlBindings.TakesPad(a))
                    {
                        GUI.Label(new Rect(x + labelW + s * slotW, y, slotW * 2f, rowH), "<color=#9aa>Left stick</color>", headStyle);
                        break;
                    }
                    var cell = new Rect(x + labelW + s * slotW + gap / 2f, y + 2f, slotW - gap, rowH - gap);
                    if (step == Step.Waiting && a == action && s == slot) { Waiting(cell); continue; }
                    string label = Controls.Bindings.Label(a, s);
                    GameAction rowAction = a;
                    int rowSlot = s;
                    PadMenu.Button(cell, new GUIContent(label.Length > 0 ? label : "<color=#678>-</color>"), slotStyle, Id(a, s),
                        () => Listen(rowAction, rowSlot));
                }
                y += rowH;
            }
        }

        static void Waiting(Rect cell)
        {
            bool was = GUI.enabled;
            GUI.enabled = true;
            GUI.color = new Color(1f, 0.8f, 0.25f, 0.55f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f));
            GUI.DrawTexture(cell, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(cell, "<b>Press...</b>", waitStyle);
            GUI.enabled = was;
        }

        static string Id(GameAction a, int s) => a + "/" + s;
        static string Name(GameAction a) => ControlBindings.Label(a).TrimEnd('*');
    }
}
