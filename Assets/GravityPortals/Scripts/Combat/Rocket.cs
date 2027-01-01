using UnityEngine;
using UnityEngine.Rendering;

namespace GravityPortals
{
    /// <summary>
    /// What a rocket looks like: body, nose, fins, exhaust and a trail of smoke. Looks only, built at runtime over
    /// whatever flies (the server's <see cref="Projectile"/>, or the shooter's own <see cref="PreviewBolt"/>). It
    /// points the way it's really moving, so it turns with the portals it goes through.
    /// </summary>
    public class Rocket : MonoBehaviour
    {
        const float PuffEvery = 0.9f; // metres
        static Material hull;

        Transform model;
        Vector3 last;
        float sincePuff;
        bool hidden;

        public static Rocket Attach(GameObject flying, Color accent)
        {
            // The plain ball it replaces stays as the collider.
            foreach (var r in flying.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var rocket = flying.AddComponent<Rocket>();
            rocket.Build(accent);
            return rocket;
        }

        void Build(Color accent)
        {
            if (hull == null)
            {
                hull = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = "Rocket (runtime)" };
                hull.SetColor("_BaseColor", new Color(0.32f, 0.34f, 0.38f));
                hull.SetFloat("_Smoothness", 0.5f);
            }
            model = new GameObject("Rocket").transform;
            model.SetParent(transform, false);
            model.localScale = Vector3.one / transform.lossyScale.x; // in metres, whatever the ball's size
            model.rotation = transform.rotation;
            last = transform.position;

            var along = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cylinder, new Vector3(0, 0, 0), new Vector3(0.13f, 0.24f, 0.13f), along, null);
            Part(PrimitiveType.Sphere, new Vector3(0, 0, 0.24f), new Vector3(0.13f, 0.13f, 0.26f), Quaternion.identity, accent * 1.6f);
            for (int i = 0; i < 2; i++)
                Part(PrimitiveType.Cube, new Vector3(0, 0, -0.19f), new Vector3(0.34f, 0.015f, 0.12f), Quaternion.Euler(0, 0, 45f + 90f * i), null);
            Part(PrimitiveType.Sphere, new Vector3(0, 0, -0.32f), new Vector3(0.12f, 0.12f, 0.3f), Quaternion.identity, accent * 4f);
        }

        /// <summary>One piece; with a glow colour it's lit from within, otherwise it's hull metal.</summary>
        void Part(PrimitiveType type, Vector3 at, Vector3 size, Quaternion turn, Color? glow)
        {
            var go = GameObject.CreatePrimitive(type);
            var c = go.GetComponent<Collider>();
            c.enabled = false; // Destroy is deferred
            Destroy(c);
            go.transform.SetParent(model, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.sharedMaterial = glow.HasValue ? CombatFx.Unlit : hull;
            if (glow.HasValue) CombatFx.SetColor(r, glow.Value);
        }

        /// <summary>Gone from view (it exploded, or it's the shooter's own and they see their preview).</summary>
        public void Hide()
        {
            hidden = true;
            model.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            Vector3 step = transform.position - last;
            last = transform.position;
            float moved = step.magnitude;
            if (hidden || moved < 1e-3f || moved > 4f) return; // still, or it jumped through a portal
            model.rotation = Quaternion.LookRotation(step);
            sincePuff += moved;
            if (sincePuff < PuffEvery) return;
            sincePuff = 0f;
            CombatFx.Smoke(transform.position - step.normalized * 0.4f);
        }
    }
}
