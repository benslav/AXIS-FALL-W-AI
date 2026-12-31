using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// The controller, read once per frame before everything else. Works with anything that shows up as an Xbox
    /// pad: that includes a Steam Controller when the game is started through Steam (Steam Input). Keyboard and
    /// mouse are read separately and always work too, so a trackpad or gyro set to act as a mouse just adds to
    /// the stick.
    ///
    /// Uses the old Input Manager's per-joystick axes "Pad{n} Axis{m}" (added by the ControllerAxes editor script).
    /// Axis and button numbers differ between Windows and Linux; see <see cref="ReadPad"/>.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GamepadInput : MonoBehaviour
    {
        public const int MaxPads = 8, AxisCount = 10;
        public static string AxisName(int pad, int axis) => $"Pad{pad} Axis{axis}"; // both from 1

        // ------------------------------------------------------------------ settings

        const string EnabledKey = "Pad.Enabled", LookKey = "Pad.LookSpeed", DeadzoneKey = "Pad.Deadzone", InvertKey = "Pad.InvertY";
        static bool padEnabled = true, invertY;
        static float lookSpeed = 1f, deadzone = 0.15f;

        public static bool Enabled { get => padEnabled; set { padEnabled = value; PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); } }
        public static bool InvertY { get => invertY; set { invertY = value; PlayerPrefs.SetInt(InvertKey, value ? 1 : 0); } }
        /// <summary>Stick look speed, 1 = normal.</summary>
        public static float LookSpeed { get => lookSpeed; set { lookSpeed = value; PlayerPrefs.SetFloat(LookKey, value); } }
        public static float Deadzone { get => deadzone; set { deadzone = value; PlayerPrefs.SetFloat(DeadzoneKey, value); } }

        // ------------------------------------------------------------------ state

        /// <summary>The controller was used more recently than the keyboard: show its button names and the menu
        /// highlight. Mouse movement and clicks don't count, because Steam can send those from a trackpad,
        /// gyro or trigger.</summary>
        public static bool UsingPad { get; private set; }
        /// <summary>The connected pad's name, or null.</summary>
        public static string PadName { get; private set; }
        /// <summary>Left stick, deadzone applied (length 0-1).</summary>
        public static Vector2 Move { get; private set; }
        /// <summary>How fast the right stick turns the view: degrees per second, x right, y up.</summary>
        public static Vector2 LookRate { get; private set; }

        static readonly bool[] held = new bool[(int)PadButton.Count], before = new bool[(int)PadButton.Count];
        static readonly bool[] swallowed = new bool[(int)PadButton.Count]; // ignored until let go

        public static bool Held(PadButton b) => held[(int)b] && !swallowed[(int)b];
        public static bool Down(PadButton b) => Held(b) && !before[(int)b];
        /// <summary>Pressed this frame even if that press is otherwise ignored (for choosing a binding).</summary>
        public static bool Pressed(PadButton b) => held[(int)b] && !before[(int)b];

        /// <summary>Buttons held right now do nothing until let go. Call when a press changes what the buttons
        /// mean (closing a menu), so the press that chose Resume doesn't also jump.</summary>
        public static void SwallowHeld()
        {
            for (int i = 0; i < held.Length; i++) swallowed[i] |= held[i];
        }

        // ------------------------------------------------------------------ polling

        /// <summary>One joystick as read this frame.</summary>
        struct Reading
        {
            public Vector2 left, right;
            public uint buttons;
            public bool Has(PadButton b) => (buttons & (1u << (int)b)) != 0;
            public void Set(PadButton b, bool on) { if (on) buttons |= 1u << (int)b; }
        }

        static string[,] axisNames;
        readonly string[] names = new string[MaxPads];
        readonly bool[] awake = new bool[MaxPads];
        readonly bool[] fullRange = new bool[MaxPads * 2]; // this trigger rests at -1, not 0 (Linux)
        readonly bool[] triggerHeld = new bool[MaxPads * 2];
        int active = -1;
        float nextNameCheck;
        bool axesMissing, linux;
        Vector2 smoothLook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (Application.isBatchMode) return;
            padEnabled = PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            invertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            lookSpeed = PlayerPrefs.GetFloat(LookKey, 1f);
            deadzone = PlayerPrefs.GetFloat(DeadzoneKey, 0.15f);
            var go = new GameObject("Gamepad Input");
            DontDestroyOnLoad(go);
            go.AddComponent<GamepadInput>();
        }

        void Awake()
        {
            linux = Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.LinuxEditor;
            axisNames = new string[MaxPads, AxisCount];
            for (int p = 0; p < MaxPads; p++)
                for (int a = 0; a < AxisCount; a++) axisNames[p, a] = AxisName(p + 1, a + 1);
            Clear();
        }

        void OnApplicationFocus(bool focus) => SwallowHeld();

        void Clear()
        {
            for (int i = 0; i < held.Length; i++) held[i] = before[i] = swallowed[i] = false;
            Move = LookRate = smoothLook = Vector2.zero;
            UsingPad = false;
            PadName = null;
            active = -1;
        }

        void Update()
        {
            if (!padEnabled || axesMissing)
            {
                if (UsingPad || PadName != null) Clear();
                return;
            }
            if (Time.unscaledTime >= nextNameCheck) { nextNameCheck = Time.unscaledTime + 1f; CheckNames(); }

            Reading now = default;
            try
            {
                // Follow whichever pad was used last; the others are only watched for a press.
                if (active >= 0) now = ReadPad(active);
                for (int p = 0; p < MaxPads; p++)
                {
                    if (p == active || string.IsNullOrEmpty(names[p])) continue;
                    var r = ReadPad(p);
                    if (!awake[p] || (r.buttons == 0 && r.left.magnitude < 0.5f && r.right.magnitude < 0.5f)) continue;
                    bool idle = active < 0 || (now.buttons == 0 && now.left.magnitude < 0.5f && now.right.magnitude < 0.5f);
                    if (idle) { active = p; now = r; }
                }
            }
            catch (System.ArgumentException e)
            {
                axesMissing = true;
                Debug.LogWarning($"[Gamepad] Controller axes are missing from the Input Manager; run Tools > Gravity Portals > Add Controller Axes. {e.Message}");
                return;
            }

            bool pressed = false;
            for (int i = 0; i < held.Length; i++)
            {
                before[i] = held[i];
                held[i] = now.Has((PadButton)i);
                if (!held[i]) swallowed[i] = false;
                if (held[i] && !before[i]) pressed = true;
            }

            Move = Shape(now.left, 1f);
            // A gentle curve (fine aim near the centre) and a short ease (~40 ms), both independent of frame
            // rate: LookRate is a speed, and the player multiplies it by the frame time.
            Vector2 stick = Shape(now.right, 1.7f);
            Vector2 target = new Vector2(stick.x * MaxYaw, stick.y * MaxPitch * (invertY ? -1f : 1f)) * lookSpeed;
            smoothLook = Vector2.Lerp(smoothLook, target, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            if (target == Vector2.zero && smoothLook.sqrMagnitude < 0.25f) smoothLook = Vector2.zero;
            LookRate = smoothLook;

            bool wasPad = UsingPad;
            if (pressed || Move.magnitude > 0.3f || stick.magnitude > 0.3f) UsingPad = true;
            else if (Input.anyKeyDown && now.buttons == 0 && !MouseButtonDown()) UsingPad = false; // a keyboard key

            // The first press after using the keyboard only brings up the menu highlight.
            if (UsingPad && !wasPad && PadMenu.Live) SwallowHeld();
            PadMenu.Tick();
        }

        /// <summary>For the settings screen: the pad found and what it's reading right now.</summary>
        public static string Describe()
        {
            if (!padEnabled) return "Controller off";
            if (PadName == null) return "No controller found. A Steam Controller needs the game started from Steam.";
            var s = new System.Text.StringBuilder(PadName);
            for (int i = 0; i < held.Length; i++) if (held[i]) s.Append("  ").Append((PadButton)i);
            if (Move != Vector2.zero) s.Append($"  move {Move.x:0.0} {Move.y:0.0}");
            if (LookRate != Vector2.zero) s.Append($"  look {LookRate.x:0} {LookRate.y:0}");
            return s.ToString();
        }

        const float MaxYaw = 230f, MaxPitch = 140f; // degrees per second at full stick, look speed 1

        static bool MouseButtonDown()
        {
            for (int i = 0; i < 7; i++) if (Input.GetMouseButtonDown(i)) return true;
            return false;
        }

        /// <summary>Round deadzone (no snapping to the axes), full speed just before the rim, then the curve.</summary>
        static Vector2 Shape(Vector2 stick, float power)
        {
            float m = stick.magnitude;
            if (m <= deadzone) return Vector2.zero;
            float k = Mathf.Clamp01((m - deadzone) / (0.97f - deadzone));
            return stick / m * Mathf.Pow(k, power);
        }

        void CheckNames()
        {
            var list = Input.GetJoystickNames();
            for (int p = 0; p < MaxPads; p++)
            {
                string n = p < list.Length ? list[p] : "";
                if (n == names[p]) continue;
                names[p] = n;
                fullRange[p * 2] = fullRange[p * 2 + 1] = triggerHeld[p * 2] = triggerHeld[p * 2 + 1] = false;
                awake[p] = LooksLikeXbox(n);
                if (p == active) active = -1;
            }
            PadName = active >= 0 ? names[active] : null;
            for (int p = 0; p < MaxPads && PadName == null; p++)
                if (!string.IsNullOrEmpty(names[p])) PadName = names[p];
        }

        static bool LooksLikeXbox(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("xbox") || n.Contains("x-box") || n.Contains("xinput") || n.Contains("steam virtual");
        }

        /// <summary>
        /// Windows (XInput): right stick = axes 4/5, d-pad = 6/7 (up is +), triggers = 9/10, stick clicks = buttons 8/9.
        /// Linux (evdev order): left trigger = 3, right stick = 4/5, right trigger = 6, d-pad = 7/8 (up is -),
        /// 8 = the guide button, stick clicks = 9/10; triggers rest at -1.
        /// </summary>
        Reading ReadPad(int p)
        {
            var r = new Reading
            {
                left = new Vector2(Axis(p, 1), -Axis(p, 2)),
                right = new Vector2(Axis(p, 4), -Axis(p, 5)),
            };
            for (int b = 0; b < 8; b++) r.Set(PadButton.A + b, Button(p, b)); // A B X Y LB RB View Menu
            r.Set(PadButton.LeftStick, Button(p, linux ? 9 : 8));
            r.Set(PadButton.RightStick, Button(p, linux ? 10 : 9));
            r.Set(PadButton.LT, Trigger(p, 0, Axis(p, linux ? 3 : 9)));
            r.Set(PadButton.RT, Trigger(p, 1, Axis(p, linux ? 6 : 10)));
            float dx = Axis(p, linux ? 7 : 6), dy = linux ? -Axis(p, 8) : Axis(p, 7);
            r.Set(PadButton.Left, dx < -0.5f);
            r.Set(PadButton.Right, dx > 0.5f);
            r.Set(PadButton.Up, dy > 0.5f);
            r.Set(PadButton.Down, dy < -0.5f);

            // Something that isn't clearly an Xbox-style pad (a flight stick, a pad with another layout whose
            // resting trigger sits where our right stick is) does nothing until one of its buttons is pressed
            // while both sticks rest, so it can never spin the view of someone playing with a mouse.
            if (!awake[p])
            {
                if ((r.buttons & 0xFFu) != 0 && r.left.magnitude < 0.4f && r.right.magnitude < 0.4f) awake[p] = true;
                else return default;
            }
            return r;
        }

        static float Axis(int pad, int axis) => Input.GetAxisRaw(axisNames[pad, axis - 1]);

        static bool Button(int pad, int button) =>
            Input.GetKey(KeyCode.Joystick1Button0 + pad * (KeyCode.Joystick2Button0 - KeyCode.Joystick1Button0) + button);

        /// <summary>A trigger as a button, with some slack so it can't flutter at the threshold.</summary>
        bool Trigger(int pad, int side, float v)
        {
            int i = pad * 2 + side;
            if (v < -0.5f) fullRange[i] = true;
            if (fullRange[i]) v = (v + 1f) * 0.5f;
            return triggerHeld[i] = v > (triggerHeld[i] ? 0.2f : 0.35f);
        }
    }
}
