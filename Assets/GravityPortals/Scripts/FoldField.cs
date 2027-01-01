using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Gravity for a deck bent back over itself (Skybridge): a half-cylinder joins the floor to the
    /// ceiling, and you can walk round its inside from one to the other. Positions are relative to a
    /// point on the bend's axis, which is world Z; the bend is the +X half. Pure maths, so the client,
    /// the server and the map checks all use exactly the same rule.
    ///
    /// The bend is a floor only to those whose gravity already pulls them into it:
    ///  - Close to its surface, down points straight into the curve when that is close to the gravity
    ///    you have (walking on from the floor or the ceiling, or round the curve), or when you land on it.
    ///  - To everyone else (it's above them, or their gravity points along it or out to space) it's a
    ///    roof or a wall, and their gravity doesn't change.
    ///  - Clear of the surface you keep the gravity you have. Off the bend altogether, gravity still
    ///    slanting from the curve settles on the nearest axis: the floor's or the ceiling's from its ends,
    ///    straight back into the bend (+X) from its middle half, so the bend stays the floor under you.
    /// </summary>
    [System.Serializable]
    public class FoldField
    {
        [Tooltip("Inside radius of the bend. 0 = no bend.")]
        public float radius;
        [Tooltip("Gravity turns smoothly with the curve within this height of it (more than a jump)...")]
        public float followHeight = 4f;
        [Tooltip("...while the curve's down is within this many degrees of yours.")]
        public float followAngle = 15f;
        [Tooltip("Your middle this close to the surface is landing on it...")]
        public float landHeight = 1.5f;
        [Tooltip("...which turns your gravity if the curve is no steeper than this to you (degrees).")]
        public float landAngle = 70f;

        public bool Active => radius > 0f;

        /// <summary>Gravity <paramref name="g"/> at <paramref name="p"/> (relative to the bend's axis).</summary>
        public Vector3 Resolve(Vector3 g, Vector3 p)
        {
            if (p.x <= 0f)
            {
                return RoomField.AxisAligned(g) ? g : RoomField.NearestAxis(g);
            }
            float r = new Vector2(p.x, p.y).magnitude, height = radius - r;
            if (height > followHeight || height < -1f) return g;
            Vector3 down = new Vector3(p.x / r, p.y / r, 0f);
            float angle = Vector3.Angle(g, down);
            return angle <= followAngle || (height <= landHeight && angle <= landAngle) ? down : g;
        }
    }
}
