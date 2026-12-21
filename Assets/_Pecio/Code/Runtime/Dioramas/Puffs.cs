// Pecio — las partículas de los dioramas, emitidas a mano: humo, vapor, polvo, pavesas y salpicaduras.
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Dioramas
{
    public sealed class Puffs : MonoBehaviour
    {
        ParticleSystem soft, drops;

        public void Build(Material particle)
        {
            var mat = new Material(particle) { name = "Partículas de los dioramas" };
            var dot = SoftDot();
            mat.SetTexture("_BaseMap", dot);
            // transparente, sin escribir profundidad, mezcla normal: el color y el alfa vienen de cada partícula
            mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", Color.white);
            mat.renderQueue = (int)RenderQueue.Transparent + 8;
            soft = Make("Humo y vapor", mat, 0, 0.5f, 2.4f);
            drops = Make("Gotas y pavesas", mat, 1, 0, 0.5f);
        }

        ParticleSystem Make(string name, Material mat, float gravity, float drag, float endSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 1500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, endSize));
            if (drag > 0) { var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = drag; lim.dampen = 0; lim.limit = 1000; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 at, Vector3 vel, float size, Color c, float life) =>
            ps.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startColor = c, startLifetime = life }, 1);

        static Vector3 Jitter(float r) => Random.insideUnitSphere * r;

        public void Smoke(Vector3 at, float size)
        {
            float g = Random.Range(0.1f, 0.24f);
            Emit(soft, at, new Vector3(0.45f, 1.5f, 0.15f) + Jitter(0.3f), size * Random.Range(0.8f, 1.3f), new Color(g, g * 0.95f, g * 0.95f, 0.5f), Random.Range(1.8f, 3.2f));
        }

        public void Steam(Vector3 at, float size) =>
            Emit(soft, at, new Vector3(0.2f, 1.7f, 0.1f) + Jitter(0.6f), size * Random.Range(0.6f, 1.2f), new Color(0.95f, 0.98f, 1, 0.6f), Random.Range(0.9f, 1.8f));

        public void Dust(Vector3 at) =>
            Emit(soft, at, Vector3.up * 0.5f + Jitter(1.6f), Random.Range(0.6f, 1.2f), new Color(0.62f, 0.54f, 0.45f, 0.7f), Random.Range(0.9f, 1.8f));

        public void SandWisp(Vector3 at) =>
            Emit(soft, at, new Vector3(1.3f, 0.25f, 0.2f) + Jitter(0.25f), Random.Range(0.35f, 0.7f), new Color(0.93f, 0.78f, 0.53f, 0.35f), Random.Range(1f, 1.9f));

        public void Ember(Vector3 at) =>
            Emit(drops, at, new Vector3(0.4f, 4.6f, 0.1f) + Jitter(1.4f), Random.Range(0.06f, 0.13f), new Color(1, 0.62f, 0.2f, 1), Random.Range(0.7f, 1.2f));

        public void Drop(Vector3 at, Vector3 vel) =>
            Emit(drops, at, vel + Jitter(0.8f), Random.Range(0.1f, 0.24f), new Color(0.88f, 0.98f, 1, 0.95f), Random.Range(0.4f, 0.8f));

        /// <summary>Fuera de Play (las capturas del editor) las partículas no avanzan solas.</summary>
        public void StepByHand(float dt) { soft.Simulate(dt, false, false); drops.Simulate(dt, false, false); }

        static Texture2D SoftDot()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Punto blando", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float a = Mathf.Clamp01((1 - Mathf.Sqrt(dx * dx + dy * dy)) * 2.2f); // casi un disco: humo de dibujo
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * (3 - 2 * a) * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return tex;
        }
    }
}
