using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Controller navigation for the IMGUI menus. A menu calls <see cref="Begin"/> and then draws its controls
    /// through this class instead of GUI/GUILayout. With the mouse they behave exactly like the originals; they're
    /// also remembered with their place on screen, so the d-pad or left stick can move a highlight between them.
    /// A press runs the control's action from <see cref="Tick"/> (in Update), outside OnGUI, so it can switch
    /// screens freely without upsetting IMGUI's layout.
    /// </summary>
    public static class PadMenu
    {
        struct Item
        {
            public string key;
            public Rect rect;       // in screen (GUI) coordinates
            public Action press;
            public Action<int> adjust; // sliders: left/right
        }

        static readonly List<Item> building = new List<Item>(), items = new List<Item>();
        static string buildingScreen, currentScreen, buildingDefault, focus;
        static Action buildingBack, back;
        static int lastFrame = -10;
        static float screenSince;
        static bool collecting;

        // Held direction
        static Vector2Int heldDir;
        static float nextRepeat;

        /// <summary>A menu that takes the controller is on screen.</summary>
        public static bool Live => Time.frameCount - lastFrame <= 2;

        // ------------------------------------------------------------------ drawing

        /// <summary>Start of a menu's OnGUI. <paramref name="screen"/> names it (a new name puts the highlight back on
        /// the default control). <paramref name="active"/> false: draw as normal, controller ignored.</summary>
        public static void Begin(string screen, Action onBack = null, string defaultKey = null, bool active = true)
        {
            collecting = active && Event.current.type == EventType.Repaint;
            if (!collecting) return;
            building.Clear();
            buildingScreen = screen;
            buildingBack = onBack;
            buildingDefault = defaultKey;
        }

        /// <summary>End of a menu's OnGUI.</summary>
        public static void End()
        {
            if (!collecting) return;
            collecting = false;
            items.Clear();
            items.AddRange(building);
            back = buildingBack;
            if (buildingScreen != currentScreen || !Live)
            {
                currentScreen = buildingScreen;
                focus = null;
                screenSince = Time.unscaledTime;
            }
            lastFrame = Time.frameCount;
            if (IndexOf(focus) < 0) focus = IndexOf(buildingDefault) >= 0 ? buildingDefault : items.Count > 0 ? items[0].key : null;
        }

        static int IndexOf(string key)
        {
            if (key == null) return -1;
            for (int i = 0; i < items.Count; i++) if (items[i].key == key) return i;
            return -1;
        }

        static void Add(string key, Rect local, Action press, Action<int> adjust = null)
        {
            if (!collecting || !GUI.enabled) return;
            building.Add(new Item { key = key, rect = GUIUtility.GUIToScreenRect(local), press = press, adjust = adjust });
            if (GamepadInput.UsingPad && key == focus && buildingScreen == currentScreen) Highlight(local);
        }

        /// <summary>The control just laid out (only known while repainting, the only time it's needed).</summary>
        static Rect LastRect() => collecting ? GUILayoutUtility.GetLastRect() : default;

        static void Highlight(Rect r)
        {
            var was = GUI.color;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            GUI.color = new Color(1f, 0.8f, 0.25f, 0.14f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.8f, 0.25f, pulse);
            const float t = 3f; // inside the edge, so the layout area can't clip it
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.color = was;
        }

        /// <summary>GUILayout.Button. <paramref name="key"/> tells apart buttons with the same or a changing label.</summary>
        public static void Button(string label, GUIStyle style, Action press, string key = null, params GUILayoutOption[] options)
        {
            bool clicked = GUILayout.Button(label, style, options);
            Add(key ?? label, LastRect(), press);
            if (clicked) press();
        }

        /// <summary>GUI.Button.</summary>
        public static void Button(Rect rect, GUIContent content, GUIStyle style, string key, Action press)
        {
            bool clicked = GUI.Button(rect, content, style);
            Add(key, rect, press);
            if (clicked) press();
        }

        /// <summary>GUILayout.TextField; a press opens the on-screen keyboard.</summary>
        public static string TextField(string value, int maxLength, GUIStyle style, string key, string title,
            Action<string> onTyped, params GUILayoutOption[] options)
        {
            string edited = GUILayout.TextField(value, maxLength, style, options);
            Add(key, LastRect(), () => PadKeyboard.Open(title, value, maxLength, onTyped));
            return edited;
        }

        /// <summary>GUILayout.HorizontalSlider; left/right changes it by <paramref name="step"/>.</summary>
        public static void Slider(float value, float min, float max, float step, string key, Action<float> set)
        {
            float edited = GUILayout.HorizontalSlider(value, min, max);
            Add(key, LastRect(), null,
                dir => set(Mathf.Clamp(Mathf.Round((value + dir * step) / step) * step, min, max)));
            if (!Mathf.Approximately(edited, value)) set(edited);
        }

        /// <summary>GUILayout.Toggle.</summary>
        public static void Toggle(bool value, string label, GUIStyle style, Action<bool> set)
        {
            bool edited = GUILayout.Toggle(value, label, style);
            Add(label, LastRect(), () => set(!value));
            if (edited != value) set(edited);
        }

        // ------------------------------------------------------------------ input

        /// <summary>Once per frame, right after the controller is read.</summary>
        public static void Tick()
        {
            if (!Live) { heldDir = Vector2Int.zero; return; }

            Vector2Int dir = Direction();
            bool step = false;
            if (dir != heldDir) { heldDir = dir; step = dir != Vector2Int.zero; nextRepeat = Time.unscaledTime + 0.4f; }
            else if (dir != Vector2Int.zero && Time.unscaledTime >= nextRepeat) { step = true; nextRepeat = Time.unscaledTime + 0.12f; }

            int i = IndexOf(focus);
            if (step && i >= 0)
            {
                if (dir.x != 0 && items[i].adjust != null) { items[i].adjust(dir.x); return; }
                int next = Next(i, dir);
                if (next >= 0) { focus = items[next].key; i = next; }
            }

            // A vote can start by itself: don't let a press meant for the last screen land on this one.
            if (Time.unscaledTime - screenSince < 0.2f) return;
            if (i >= 0 && items[i].press != null && GamepadInput.Down(PadButton.A)) Run(items[i].press);
            else if (back != null && GamepadInput.Down(PadButton.B)) Run(back);
        }

        static void Run(Action action)
        {
            GamepadInput.SwallowHeld(); // this press is used up
            action();
        }

        static Vector2Int Direction()
        {
            if (GamepadInput.Held(PadButton.Up)) return new Vector2Int(0, -1);
            if (GamepadInput.Held(PadButton.Down)) return new Vector2Int(0, 1);
            if (GamepadInput.Held(PadButton.Left)) return new Vector2Int(-1, 0);
            if (GamepadInput.Held(PadButton.Right)) return new Vector2Int(1, 0);
            Vector2 m = GamepadInput.Move;
            if (m.magnitude < 0.5f) return Vector2Int.zero;
            return Mathf.Abs(m.x) > Mathf.Abs(m.y)
                ? new Vector2Int(m.x > 0f ? 1 : -1, 0)
                : new Vector2Int(0, m.y > 0f ? -1 : 1); // screen y points down
        }

        /// <summary>The nearest control that way: closest along the direction, strongly preferring ones in line.</summary>
        static int Next(int from, Vector2Int dir)
        {
            Rect a = items[from].rect;
            int best = -1;
            float bestCost = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == from) continue;
                Rect b = items[i].rect;
                Vector2 d = b.center - a.center;
                float along, side, gap;
                if (dir.x != 0)
                {
                    along = dir.x > 0 ? b.xMin - a.xMax : a.xMin - b.xMax;
                    gap = Mathf.Max(0f, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax));
                    side = Mathf.Abs(d.y);
                }
                else
                {
                    along = dir.y > 0 ? b.yMin - a.yMax : a.yMin - b.yMax;
                    gap = Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax));
                    side = Mathf.Abs(d.x);
                }
                if (along < -2f) continue; // not that way
                float cost = Mathf.Max(0f, along) + gap * 3f + side * 0.1f;
                if (cost < bestCost) { bestCost = cost; best = i; }
            }
            return best;
        }
    }
}
