using System;
using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// On-screen keyboard for typing a name or a lobby code with a controller. While it's open, the menu that opened
    /// it draws this instead of itself. A real keyboard also types into it.
    /// </summary>
    public static class PadKeyboard
    {
        static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL-", "ZXCVBNM._ " };

        static string title, text;
        static int max;
        static bool lower;
        static Action<string> onDone;

        public static bool IsOpen { get; private set; }

        public static void Open(string heading, string value, int maxLength, Action<string> done)
        {
            title = heading;
            text = value ?? "";
            max = maxLength;
            onDone = done;
            lower = false;
            IsOpen = true;
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            onDone?.Invoke(text);
            onDone = null;
        }

        static void Type(char c)
        {
            if (text.Length < max) text += c;
        }

        static void Delete()
        {
            if (text.Length > 0) text = text.Substring(0, text.Length - 1);
        }

        static void Paste()
        {
            string clip = (GUIUtility.systemCopyBuffer ?? "").Trim();
            text = clip.Length > max ? clip.Substring(0, max) : clip;
        }

        public static void Draw(float w, float h)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Backspace) Delete();
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape)
                {
                    e.Use();
                    Close();
                    return;
                }
                else if (e.character >= ' ') Type(e.character);
                e.Use();
            }

            const float key = 52f, gap = 6f;
            float pw = 10 * key + 9 * gap + 48f, ph = 370f;
            var r = new Rect((w - pw) / 2f, Mathf.Max(8f, (h - ph) * 0.6f), pw, ph);
            MenuStyles.Panel(r);
            PadMenu.Begin("keyboard", Close, "Q");
            GUI.Label(new Rect(r.x + 24, r.y + 14, pw - 48, 28), title, MenuStyles.PanelLabel);
            GUI.Label(new Rect(r.x + 24, r.y + 46, pw - 48, 34), text + "_", MenuStyles.Field);

            float y = r.y + 92;
            foreach (string row in Rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    char c = lower ? char.ToLowerInvariant(row[i]) : row[i];
                    PadMenu.Button(new Rect(r.x + 24 + i * (key + gap), y, key, 40), new GUIContent(c == ' ' ? "space" : c.ToString()),
                        c == ' ' ? Small : MenuStyles.Button, row[i].ToString(), () => Type(c));
                }
                y += 46;
            }
            float bw = (pw - 48f - 3 * gap) / 4f;
            Rect Slot(int i) => new Rect(r.x + 24 + i * (bw + gap), y + 4, bw, 40);
            PadMenu.Button(Slot(0), new GUIContent(lower ? "ABC" : "abc"), MenuStyles.Button, "case", () => lower = !lower);
            PadMenu.Button(Slot(1), new GUIContent("Paste"), MenuStyles.Button, "paste", Paste);
            PadMenu.Button(Slot(2), new GUIContent("Delete"), MenuStyles.Button, "delete", Delete);
            PadMenu.Button(Slot(3), new GUIContent("Done"), MenuStyles.Button, "done", Close);
            PadMenu.End();
        }

        static GUIStyle small;
        static GUIStyle Small => small ??= new GUIStyle(MenuStyles.Button) { fontSize = 12 };
    }
}
