using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Shooter-only stand-in for a rocket, so a client sees their shot leave the
    /// barrel instantly instead of one round trip later. It flies with the same physics
    /// (portals included) and vanishes on impact; the server's real rocket, hidden from the
    /// shooter, does the damage and the explosion. The push it gives the shooter happens here,
    /// so a rocket jump doesn't wait for the round trip (the server leaves that part out).
    /// </summary>
    public class PreviewBolt : MonoBehaviour
    {
        float dieAt;
        PlayerCombat shooter;
        int weapon;

        public static void Launch(PlayerCombat shooter, int weapon, Vector3 position, Vector3 velocity, Vector3 gravity, Collider[] ignore)
        {
            var def = WeaponDefs.Get(weapon);
            Color color = def.Accent;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PreviewBolt";
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            go.transform.localScale = Vector3.one * 0.28f;
            Rocket.Attach(go, color);

            var col = go.GetComponent<Collider>();
            foreach (var c in ignore) if (c != null) Physics.IgnoreCollision(col, c);

            var body = go.AddComponent<GravityBody>(); // adds the Rigidbody
            body.GravityDirection = gravity;
            body.gravityStrength = def.ProjectileGravity;
            body.Body.mass = 1f;
            body.Body.interpolation = RigidbodyInterpolation.Interpolate;
            body.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.Body.linearVelocity = velocity;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 5f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;

            var bolt = go.AddComponent<PreviewBolt>();
            bolt.dieAt = Time.time + 6f;
            bolt.shooter = shooter;
            bolt.weapon = weapon;
        }

        void Update()
        {
            if (Time.time > dieAt) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (shooter == null) return; // already gone off
            var contact = collision.GetContact(0);
            shooter.PredictSelfBlast(contact.point, contact.normal, weapon);
            shooter = null;
            Destroy(gameObject);
        }
    }
}
