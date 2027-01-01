using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// "Möbius Gyroscope": three concentric rings on three perpendicular axes, one inside the
    /// next like a gyroscope's gimbals, with gravity from <see cref="GyroField"/>.
    /// - Both faces of every ring are walkways: the outside (the + face, gravity in toward the
    ///   core) and the inside (the - face, gravity outward). The rings are open to each other and
    ///   have glass lanes in the floor, so you see people walking at every angle, upside down
    ///   under your feet included.
    /// - Each face has two gates across it, half a lap apart, so its lap is two arcs. The gates
    ///   join all twelve arcs into one loop (<see cref="Circuit"/>): keep walking the same way and
    ///   every gate puts you on another ring and the other kind of face, until you're back where
    ///   you started. Walking the other way does the same loop backward.
    /// - Pivot pillars join the rings where they meet, as in a real gimbal, down to the glowing
    ///   rotor in the middle. Fall inward off an edge and you may land on a ring further in, or
    ///   on the solid glass ball round the rotor; fall outward and you may land on one further out,
    ///   or drift into space, which only kills you a long way out. You can orbit as long as you like.
    ///
    /// Uses the Skybridge station materials plus a colour per ring. Pure data, built by <see cref="PavilionBuilder"/>.
    /// </summary>
    public static class MobiusGyroscopeLayout
    {
        public const int RingCount = 3;             // 0 outer, 1 middle, 2 inner
        public static readonly float[] Radius = { 52f, 37f, 22f }; // middle of the floor's thickness
        public const float Thickness = 1f, HalfWidth = 7f;
        public const int Segments = 96;
        public const float GateHeight = 4.5f, GateThickness = 0.3f;
        /// <summary>The lanes of floor glass, across the band (either side of the middle).</summary>
        public const float GlassFrom = 3.4f, GlassTo = 5.6f;
        /// <summary>The solid ball in the middle. It has to stay solid: gravity would flip for anyone
        /// passing through the exact centre.</summary>
        public const float CoreRadius = 8f;
        /// <summary>Dying in space: far enough out to swing round the whole station, short of the stars.</summary>
        public const float VoidRadius = 200f;
        const float StarsFrom = 240f, StarsDepth = 90f;
        /// <summary>Every star stays in view from anywhere you can be.</summary>
        public const float ViewDistance = VoidRadius + StarsFrom + StarsDepth + 10f;
        public const string CoreName = "Rotor: Core Glass";

        // Every ring is laid out the same way: gates at these angles, and a pivot pillar a quarter
        // lap from the gates on each face that has a neighbour on that side.
        public const float InsideGateAngle = 0f, OutsideGateAngle = 90f;

        public static readonly Bounds VoidBounds = new Bounds(Vector3.zero, Vector3.one * (2f * VoidRadius + 10f));

        const int MatSteel = SkybridgeLayout.MatSteel, MatHazard = SkybridgeLayout.MatHazard, MatDark = SkybridgeLayout.MatDarkSteel,
            MatLight = SkybridgeLayout.MatLight;
        public const int MatGlass = SkybridgeLayout.MaterialCount, MatRingHull = MatGlass + 1, MatRingGlow = MatRingHull + RingCount,
            MaterialCount = MatRingGlow + RingCount;
        public static readonly Color[] RingColor = { new Color(1f, 0.55f, 0.15f), new Color(0.2f, 0.75f, 1f), new Color(0.85f, 0.35f, 1f) };

        /// <summary>One half lap: from this face's gate <see cref="Start"/> (0 or 1), the way of increasing
        /// angle, to its other gate.</summary>
        public struct Arc
        {
            public int Ring;
            public bool Outside;
            public int Start;
            public Arc(int ring, bool outside, int start) { Ring = ring; Outside = outside; Start = start; }
        }

        /// <summary>The whole loop. All six faces come up in the first six arcs, then each one's other half.</summary>
        public static readonly Arc[] Circuit =
        {
            new Arc(0, false, 0), new Arc(1, true, 0), new Arc(2, false, 0), new Arc(0, true, 0), new Arc(1, false, 0), new Arc(2, true, 0),
            new Arc(0, false, 1), new Arc(1, true, 1), new Arc(2, false, 1), new Arc(0, true, 1), new Arc(1, false, 1), new Arc(2, true, 1),
        };

        // Outer round Z, middle round X, inner round Y; Zero is each ring's angle 0. Neighbouring
        // rings meet at the inner one's angle 0 and the outer one's angle 90.
        public static Vector3 Axis(int ring) => ring == 0 ? Vector3.forward : ring == 1 ? Vector3.right : Vector3.up;
        static Vector3 Zero(int ring) => ring == 0 ? Vector3.right : ring == 1 ? Vector3.up : Vector3.forward;

        /// <summary>Straight out from a ring's axis at an angle (degrees).</summary>
        public static Vector3 Out(int ring, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return Zero(ring) * Mathf.Cos(a) + Vector3.Cross(Axis(ring), Zero(ring)) * Mathf.Sin(a);
        }

        /// <summary>Along a ring (increasing angle).</summary>
        public static Vector3 Along(int ring, float degrees) => Vector3.Cross(Axis(ring), Out(ring, degrees));

        public static float GateAngle(bool outside, int gate) => (outside ? OutsideGateAngle : InsideGateAngle) + 180f * gate;

        /// <summary>This map's gravity (the scene's <see cref="SpinGravity"/> gets a copy).</summary>
        public static GyroField Field()
        {
            var rings = new GyroField.Ring[RingCount];
            for (int i = 0; i < RingCount; i++) rings[i] = new GyroField.Ring { axis = Axis(i), radius = Radius[i] };
            return new GyroField { rings = rings, halfWidth = HalfWidth, voidRadius = VoidRadius };
        }

        public static PavilionLayout Generate()
        {
            var g = new Generator();
            g.Run();
            return g.Layout;
        }

        sealed class Generator
        {
            public readonly PavilionLayout Layout = new PavilionLayout();
            string frameName;
            Vector3 origin;
            Quaternion rot;

            Vector3 W(Vector3 local) => origin + rot * local;

            /// <summary>A frame standing on one face of a ring at an angle: local up away from the
            /// floor, forward along the ring (increasing angle), local x across the band.</summary>
            void Face(int ring, bool outside, float degrees)
            {
                Vector3 o = Out(ring, degrees);
                frameName = $"{(ring == 0 ? "Outer" : ring == 1 ? "Middle" : "Inner")} Ring {(outside ? "+" : "-")}";
                origin = o * (Radius[ring] + (outside ? 0.5f : -0.5f) * Thickness);
                rot = PavilionLayout.Basis(Along(ring, degrees), outside ? o : -o);
            }

            void B(string name, Vector3 c, Vector3 s, int mat, bool collide = true, Quaternion? worldRot = null, bool visible = true)
            {
                bool world = worldRot.HasValue;
                Layout.Boxes.Add(new PavilionBox
                {
                    Name = $"{frameName}: {name}", Center = world ? c : W(c), Size = s, Rotation = world ? worldRot.Value : rot,
                    Material = (PavilionMat)mat, Collide = collide, Visible = visible, BreakId = -1,
                });
            }

            public void Run()
            {
                for (int ring = 0; ring < RingCount; ring++)
                {
                    Floor(ring);
                    foreach (bool outside in new[] { true, false }) Walkway(ring, outside);
                }
                Gates();
                Pivots();
                Rotor();
                Stars();
            }

            /// <summary>True where the floor has to be solid: under a gate or a pivot pillar on either face
            /// (those all stand at multiples of 90 degrees).</summary>
            static bool Solid(int ring, float a)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(a * 4f, 0f)) / 4f;
                return off * Mathf.Deg2Rad * Radius[ring] < 1.5f;
            }

            /// <summary>The floor both faces share: hull with a lane of glass down each side.</summary>
            void Floor(int ring)
            {
                const float step = 360f / Segments, edge = HalfWidth + 0.2f;
                float chord = 2f * (Radius[ring] + Thickness * 0.5f) * Mathf.Tan(step * 0.5f * Mathf.Deg2Rad) + 0.02f;
                int hull = MatRingHull + ring;
                for (int k = 0; k < Segments; k++)
                {
                    Face(ring, true, k * step);
                    void Strip(string name, float x0, float x1, int mat) =>
                        B(name, new Vector3((x0 + x1) * 0.5f, -0.5f * Thickness, 0), new Vector3(x1 - x0, Thickness, chord), mat);
                    if (Solid(ring, k * step)) { Strip("Floor", -edge, edge, hull); continue; }
                    Strip("Floor", -GlassFrom, GlassFrom, hull);
                    Strip("Floor", GlassTo, edge, hull);
                    Strip("Floor", -edge, -GlassTo, hull);
                    Strip("Glass", GlassFrom, GlassTo, MatGlass);
                    Strip("Glass", -GlassTo, -GlassFrom, MatGlass);
                }
            }

            void Walkway(int ring, bool outside)
            {
                const float step = 360f / Segments;
                int glow = MatRingGlow + ring;
                float surface = Radius[ring] + (outside ? 0.5f : -0.5f) * Thickness;
                float chord = 2f * (surface + (outside ? 1f : 0f)) * Mathf.Tan(step * 0.5f * Mathf.Deg2Rad) + 0.02f;
                for (int k = 0; k < Segments; k++)
                {
                    Face(ring, outside, k * step);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        B("Rail", new Vector3(s * (HalfWidth - 0.1f), 0.95f, 0), new Vector3(0.12f, 0.1f, chord), MatSteel);
                        if (k % 2 == 0) B("Rail Post", new Vector3(s * (HalfWidth - 0.1f), 0.47f, 0), new Vector3(0.1f, 0.95f, 0.1f), MatSteel);
                        B("Edge Glow", new Vector3(s * (HalfWidth - 0.6f), 0.01f, 0), new Vector3(0.15f, 0.02f, chord), glow, collide: false);
                    }
                    if (k % 4 == 2) B("Seam", new Vector3(0, 0.01f, 0), new Vector3(2f * GlassFrom, 0.02f, 0.08f), glow, collide: false);
                    if (k % 12 == 6)
                        Layout.Lights.Add(new PavilionLight { Position = W(new Vector3(0, 5f, 0)), Range = 18f, Intensity = 1.8f, Color = Color.Lerp(RingColor[ring], Color.white, 0.6f) });
                }

                // + or - painted on the floor after each gate, for people coming either way, and
                // cover, spawns and crates in each half lap (angles from its first gate). The middle
                // of a half lap (90) is where a pivot pillar can stand.
                for (int half = 0; half < 2; half++)
                {
                    float a0 = GateAngle(outside, half);
                    foreach (float a in new[] { 18f, 162f }) Sign(ring, outside, a0 + a);
                    float side = half == 0 ? 1f : -1f;
                    Barrier(ring, outside, a0 + 30f, 1.2f * side);
                    Crate(ring, outside, a0 + 55f, -2.2f * side);
                    if (!HasPivot(ring, outside)) Barrier(ring, outside, a0 + 90f, 0f);
                    Conduit(ring, outside, a0 + 118f, 2f * side);
                    Barrier(ring, outside, a0 + 146f, -1.2f * side);

                    Face(ring, outside, a0 + 72f);
                    Layout.Spawns.Add(new PavilionMarker { Position = W(new Vector3(4.5f * side, 0.95f, 0)), Rotation = rot });
                    if (half == 0 && outside)
                    {
                        Face(ring, outside, a0 + 104f);
                        Layout.Props.Add(new PavilionMarker { Position = W(new Vector3(-2f, 0.5f, 0)), Rotation = rot });
                    }
                }
            }

            void Sign(int ring, bool outside, float a)
            {
                Face(ring, outside, a);
                B("Sign", new Vector3(0, 0.02f, 0), new Vector3(1.8f, 0.02f, 0.35f), MatRingGlow + ring, collide: false);
                if (outside) B("Sign", new Vector3(0, 0.025f, 0), new Vector3(0.35f, 0.02f, 1.8f), MatRingGlow + ring, collide: false);
            }

            void Barrier(int ring, bool outside, float a, float x)
            {
                Face(ring, outside, a);
                B("Barrier", new Vector3(x, 0.55f, 0), new Vector3(3f, 1.3f, 0.6f), MatDark);
                B("Barrier Stripe", new Vector3(x, 1.22f, 0), new Vector3(3f, 0.05f, 0.62f), MatHazard, collide: false);
            }

            void Crate(int ring, bool outside, float a, float x)
            {
                Face(ring, outside, a);
                B("Crate", new Vector3(x, 0.65f, 0), new Vector3(1.4f, 1.5f, 1.4f), MatSteel);
            }

            void Conduit(int ring, bool outside, float a, float x)
            {
                Face(ring, outside, a);
                B("Conduit", new Vector3(x, 1.7f, 0), new Vector3(1.2f, 3.6f, 1.2f), MatDark);
                B("Conduit Band", new Vector3(x, 2.4f, 0), new Vector3(1.3f, 0.15f, 1.3f), MatRingGlow + ring, collide: false);
            }

            // ---------------------------------------------------------------- the circuit

            /// <summary>Every gate is two portals back to back. Walking forward along an arc you meet
            /// the back of the gate at its end; it is linked to the front of the gate the next arc
            /// starts from, so you come out still walking forward. A gate's edge light and tint are
            /// the colour of the ring you'd come out on.</summary>
            void Gates()
            {
                int first = Layout.Portals.Count;
                int Index(int ring, bool outside, int gate, bool front) => first + ((ring * 2 + (outside ? 1 : 0)) * 2 + gate) * 2 + (front ? 0 : 1);
                var link = new int[RingCount * 8];
                var leadsTo = new int[RingCount * 8];
                for (int i = 0; i < Circuit.Length; i++)
                {
                    Arc arc = Circuit[i], next = Circuit[(i + 1) % Circuit.Length];
                    int exit = Index(arc.Ring, arc.Outside, 1 - arc.Start, false), entry = Index(next.Ring, next.Outside, next.Start, true);
                    link[exit - first] = entry; leadsTo[exit - first] = next.Ring;
                    link[entry - first] = exit; leadsTo[entry - first] = arc.Ring;
                }
                for (int ring = 0; ring < RingCount; ring++)
                    foreach (bool outside in new[] { false, true })
                        for (int gate = 0; gate < 2; gate++)
                        {
                            Face(ring, outside, GateAngle(outside, gate));
                            Gate(link, leadsTo, first);
                        }
            }

            void Gate(int[] link, int[] leadsTo, int first)
            {
                float w = 2f * (HalfWidth - 0.2f), h = GateHeight, t = GateThickness;
                B("Gate", new Vector3(0, h * 0.5f, 0), new Vector3(w, h, t), MatDark, visible: false);
                for (int s = -1; s <= 1; s += 2)
                    B("Gate Post", new Vector3(s * HalfWidth, (h + 0.4f) * 0.5f, 0), new Vector3(0.4f, h + 0.4f, 0.6f), MatDark);
                B("Gate Header", new Vector3(0, h + 0.2f, 0), new Vector3(2f * HalfWidth + 0.4f, 0.4f, 0.6f), MatDark);
                foreach (int f in new[] { 1, -1 })
                {
                    int i = Layout.Portals.Count - first, to = leadsTo[i];
                    B("Gate Light", new Vector3(0, h + 0.2f, f * 0.31f), new Vector3(w, 0.15f, 0.02f), MatRingGlow + to, collide: false);
                    for (int s = -1; s <= 1; s += 2)
                        B("Gate Jamb", new Vector3(s * HalfWidth, h * 0.5f, f * 0.31f), new Vector3(0.2f, h, 0.02f), MatRingGlow + to, collide: false);
                    Layout.Portals.Add(new PavilionPortal
                    {
                        Name = $"{frameName} Gate ({(f > 0 ? "front" : "back")})", Position = W(new Vector3(0, h * 0.5f, f * (t * 0.5f + 0.01f))),
                        Normal = rot * (f > 0 ? Vector3.forward : Vector3.back), Up = rot * Vector3.up,
                        Size = new Vector2(w, h), Doorway = true, Link = link[i], Color = RingColor[to],
                    });
                }
            }

            // ---------------------------------------------------------------- the gimbal's pivots and rotor

            static bool HasPivot(int ring, bool outside) => !outside || ring > 0;

            /// <summary>Eight-sided pillars joining each ring to the next one in where they meet, and
            /// the inner ring to the rotor.</summary>
            void Pivots()
            {
                for (int ring = 0; ring < RingCount; ring++)
                    foreach (float a in new[] { 90f, 270f })
                    {
                        Face(ring, false, a);
                        float r1 = Radius[ring] - Thickness * 0.5f + 0.2f;
                        float r0 = ring + 1 < RingCount ? Radius[ring + 1] + Thickness * 0.5f - 0.2f : 2f;
                        Vector3 o = Out(ring, a), across = Axis(ring), along = Along(ring, a);
                        frameName = "Pivot";
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 up = i == 0 ? across : (across + along).normalized;
                            var r = PavilionLayout.Basis(o, up);
                            B("Pillar", o * ((r0 + r1) * 0.5f), new Vector3(1.5f, 1.5f, r1 - r0), MatSteel, worldRot: r);
                            foreach (float at in new[] { r0 + 2.6f, r1 - 2.6f })
                                B("Pillar Band", o * at, new Vector3(1.6f, 1.6f, 0.2f), ring + 1 < RingCount && at < (r0 + r1) * 0.5f ? MatRingGlow + ring + 1 : MatRingGlow + ring,
                                    collide: false, worldRot: r);
                        }
                    }
            }

            /// <summary>The gyroscope's flywheel on the inner ring's axle, sealed in a solid glass ball
            /// with the wheel's rim standing out round it. The spokes and hub inside are scenery.</summary>
            void Rotor()
            {
                frameName = "Rotor";
                Vector3 axle = Out(2, 90f), u = Axis(2), v = Vector3.Cross(axle, u);
                const int Sides = 24;
                for (int i = 0; i < Sides; i++)
                {
                    float a = i * 2f * Mathf.PI / Sides;
                    Vector3 o = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    var r = PavilionLayout.Basis(Vector3.Cross(axle, o), o);
                    float chord = 2f * 9f * Mathf.Tan(Mathf.PI / Sides) + 0.02f;
                    B("Flywheel", o * 8.5f, new Vector3(1.6f, 1f, chord), MatDark, worldRot: r);
                    B("Flywheel Glow", o * 9.01f, new Vector3(0.4f, 0.02f, chord), MatLight, collide: false, worldRot: r);
                    if (i % 4 == 0) B("Flywheel Spoke", o * 4.5f, new Vector3(0.4f, 8f, 0.4f), MatSteel, collide: false, worldRot: r);
                }
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    B("Hub", Vector3.zero, new Vector3(2.6f, 2f, 2f), MatLight, collide: false,
                        worldRot: PavilionLayout.Basis(u * Mathf.Cos(a) + v * Mathf.Sin(a), v * Mathf.Cos(a) - u * Mathf.Sin(a)));
                }
                CoreBall();
                Layout.Lights.Add(new PavilionLight { Position = Vector3.zero, Range = 40f, Intensity = 2.5f, Color = new Color(0.85f, 0.95f, 1f) });
            }

            /// <summary>What you see of the ball. The scene builder gives it a sphere collider, which has no
            /// inside to get stuck in (a mesh collider is only a skin).</summary>
            void CoreBall()
            {
                const int Around = 48, Rows = 24;
                var ball = new PavilionSurface { Name = CoreName, Material = (PavilionMat)MatGlass, Collide = false };
                for (int r = 0; r <= Rows; r++)
                    for (int i = 0; i <= Around; i++)
                    {
                        float lat = Mathf.PI * r / Rows, lon = 2f * Mathf.PI * i / Around;
                        var n = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                        ball.Vertices.Add(n * CoreRadius);
                        ball.Normals.Add(n);
                        ball.UVs.Add(new Vector2(i / 4f, r / 4f));
                    }
                for (int r = 0; r < Rows; r++)
                    for (int i = 0; i < Around; i++)
                    {
                        int a = r * (Around + 1) + i, b = a + 1, c = a + Around + 1, d = c + 1;
                        if (r > 0) ball.Triangles.AddRange(new[] { a, b, c });         // (one point at each pole)
                        if (r < Rows - 1) ball.Triangles.AddRange(new[] { b, d, c });
                    }
                Layout.Surfaces.Add(ball);
            }

            void Stars()
            {
                frameName = "Space";
                var random = new System.Random(83);
                for (int made = 0; made < 300;)
                {
                    var d = new Vector3((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f);
                    float m = d.magnitude;
                    if (m < 0.2f || m > 1f) continue;
                    B("Star", d / m * (StarsFrom + (float)random.NextDouble() * StarsDepth), Vector3.one * (0.4f + (float)random.NextDouble()), MatLight,
                        collide: false, worldRot: Quaternion.identity);
                    made++;
                }
            }
        }
    }
}
