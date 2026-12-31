using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// The gravity of a gyroscope station: concentric rings, each round its own axis through the
    /// centre (positions relative to that centre). Pure maths, so the server, the client and the
    /// map checks all use exactly the same rule.
    ///
    /// Gravity always points either out from the centre or in toward it, keeping the sign it has
    /// (only a portal flips it), so both faces of every ring can be walked: outward gravity holds you
    /// to a ring's inside, inward gravity to its outside. Close to a ring's band "down" is exactly
    /// square to its axis, so the curved floor feels level; away from every ring it points straight
    /// out from (or in to) the centre, and it blends between the two, so it never jumps.
    /// </summary>
    [System.Serializable]
    public class GyroField
    {
        [System.Serializable]
        public struct Ring
        {
            public Vector3 axis;
            public float radius;    // middle of the ring's thickness
        }

        public Ring[] rings = new Ring[0];
        [Tooltip("Half the width of every ring's band.")]
        public float halfWidth = 7f;
        [Tooltip("Down is exactly square to a ring's axis this far above either face...")]
        public float nearHeight = 5.5f;
        [Tooltip("...and points straight from the centre from here on.")]
        public float farHeight = 7.4f;
        [Tooltip("How far past a ring's edge the same blend takes.")]
        public float edgeBlend = 4f;
        [Tooltip("Falling this close to the centre is falling into the core.")]
        public float coreRadius = 7f;
        [Tooltip("Falling this far out is falling into space.")]
        public float voidRadius = 80f;

        public bool Active => rings != null && rings.Length > 0;

        /// <summary>1 up to <paramref name="from"/>, easing to 0 at <paramref name="to"/>.</summary>
        static float Fade(float x, float from, float to)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>"Outward" at <paramref name="p"/>: the way outward gravity points there.</summary>
        public Vector3 Outward(Vector3 p)
        {
            float distance = p.magnitude;
            if (distance < 1e-3f) return Vector3.zero;
            Vector3 centre = p / distance, sum = centre;
            foreach (var ring in rings)
            {
                float along = Vector3.Dot(p, ring.axis);
                Vector3 flat = p - ring.axis * along;
                float r = flat.magnitude;
                if (r < 1e-3f) continue;
                float weight = Fade(Mathf.Abs(along), halfWidth + 0.5f, halfWidth + 0.5f + edgeBlend)
                    * Fade(Mathf.Abs(r - ring.radius), nearHeight, farHeight);
                if (weight > 0f) sum += (flat / r - centre) * weight;
            }
            return sum.normalized;
        }

        /// <summary>Gravity <paramref name="g"/> at <paramref name="p"/> (relative to the centre).</summary>
        public Vector3 Resolve(Vector3 g, Vector3 p)
        {
            Vector3 outward = Outward(p);
            if (outward == Vector3.zero) return g;
            // The sign against the centre direction, which every ring's outward agrees with.
            return Vector3.Dot(g, p) >= 0f ? outward : -outward;
        }

        /// <summary>Clear of every ring's walkways. Nothing slows you in the air, so a fast jump off an
        /// edge can circle the core without ever landing; the server ends that (see PlayerCombat).</summary>
        public bool Adrift(Vector3 p)
        {
            foreach (var ring in rings)
            {
                float along = Vector3.Dot(p, ring.axis);
                if (Mathf.Abs(along) < halfWidth + 1f && Mathf.Abs((p - ring.axis * along).magnitude - ring.radius) < farHeight) return false;
            }
            return true;
        }

        public bool OutOfBounds(Vector3 p)
        {
            float d = p.sqrMagnitude;
            return d < coreRadius * coreRadius || d > voidRadius * voidRadius;
        }
    }
}
