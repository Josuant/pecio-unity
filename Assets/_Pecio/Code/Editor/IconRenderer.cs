// Pecio — los iconos del maletín, fotografiados de los modelos de verdad (Art/Models/Treasures): un PNG por tesoro en
// UI/Icons, con el fondo transparente y la forma de sus casillas (1×2, 3×2…), y la lista ItemIconSet que usan el
// maletín, la Lonja y la bitácora. «Pecio › Iconos de los tesoros» los rehace todos; «Crear escena de inmersión» hace
// solo los que falten. El modelo se coloca solo: de las posturas posibles (de pie, tumbado, de lado) se queda con la
// que mejor llena sus casillas. Se fotografía dos veces, sobre negro y sobre blanco, y de la diferencia sale la
// transparencia (así no depende de cómo escriba el alfa el sombreador).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pecio.Data.Unity;
using Pecio.Treasure.Logic;
using Pecio.UI;
using UnityEditor;
using UnityEngine;

namespace Pecio.Editor
{
    static class IconRenderer
    {
        const string Dir = "Assets/_Pecio/UI/Icons/";
        const string ModelDir = "Assets/_Pecio/Art/Models/Treasures";
        const int CellPx = 192;
        /// <summary>La cámara mira desde delante, un poco de lado y desde arriba (el frente del modelo es −Z).</summary>
        static readonly Quaternion View = Quaternion.Euler(24, 28, 0);

        [MenuItem("Pecio/Iconos de los tesoros")]
        static void Menu() => Render(true);

        /// <summary>Hace los iconos (todos, o solo los que falten) y rellena ItemIconSet.</summary>
        public static void Render(bool force)
        {
            var data = AssetDatabase.LoadAssetAtPath<PecioJsonData>("Assets/_Pecio/Data/PecioJsonData.asset");
            var set = AssetDatabase.LoadAssetAtPath<ItemIconSet>(Dir + "ItemIconSet.asset");
            if (data == null || set == null) { Debug.LogWarning("[Pecio] Iconos: faltan PecioJsonData o ItemIconSet."); return; }
            var models = AssetDatabase.FindAssets("t:Model", new[] { ModelDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(m => m != null).ToList();
            var catalog = data.LoadCatalog();
            var made = new List<string>();
            PreviewRenderUtility pru = null;
            try
            {
                foreach (var def in catalog.All)
                {
                    var model = models.FirstOrDefault(m => TreasureModels.Matches(def.Id, m.name));
                    string path = Dir + def.Id + ".png";
                    if (model == null || (!force && File.Exists(path))) continue;
                    pru ??= NewStage();
                    var tex = Shoot(pru, model, def.GridW, def.GridH, Poses.TryGetValue(def.Id, out var fixedPose) ? fixedPose : (Quaternion?)null);
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    made.Add(path);
                }
            }
            finally { pru?.Cleanup(); }

            if (made.Count > 0) AssetDatabase.Refresh();
            foreach (var path in made)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }

            var entries = new List<ItemIconSet.Entry>();
            foreach (var def in catalog.All)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + def.Id + ".png");
                if (sprite != null) entries.Add(new ItemIconSet.Entry { id = def.Id, sprite = sprite });
            }
            bool same = entries.Count == set.icons.Count && entries.Zip(set.icons, (a, b) => a.id == b.id && a.sprite == b.sprite).All(x => x);
            if (!same) { set.icons = entries; EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); }
            if (made.Count > 0) Debug.Log($"[Pecio] Iconos de los tesoros: {made.Count} hechos, {entries.Count} en ItemIconSet.");
        }

        static PreviewRenderUtility NewStage()
        {
            var pru = new PreviewRenderUtility();
            var cam = pru.camera;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
            pru.lights[0].intensity = 1.5f;
            pru.lights[0].color = new Color(1f, 0.96f, 0.88f);
            pru.lights[0].transform.rotation = Quaternion.Euler(42, -20, 0);
            pru.lights[1].intensity = 0.7f;
            pru.lights[1].color = new Color(0.7f, 0.85f, 1f);
            pru.lights[1].transform.rotation = Quaternion.Euler(-10, 150, 0);
            pru.ambientColor = new Color(0.5f, 0.5f, 0.52f);
            return pru;
        }

        /// <summary>Los que no se dejan colocar solos: la máscara viene tumbada boca arriba y se pone de pie, de frente.</summary>
        static readonly Dictionary<string, Quaternion> Poses = new Dictionary<string, Quaternion>
        {
            ["mascara"] = Quaternion.Euler(88, 0, 0) * Quaternion.Euler(0, 180, 0) * Quaternion.Euler(90, 0, 0),
        };

        static Texture2D Shoot(PreviewRenderUtility pru, GameObject model, int gridW, int gridH, Quaternion? fixedPose)
        {
            int w = gridW * CellPx, h = gridH * CellPx;
            var go = Object.Instantiate(model);
            go.hideFlags = HideFlags.HideAndDontSave;
            var temps = new List<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => { var l = Lit(m); temps.Add(l); return l; }).ToArray();
            pru.AddSingleGO(go);

            // la postura que mejor llena las casillas: de pie tal cual, o volcado, y girado un cuarto
            float want = Mathf.Log((float)w / h), best = float.MaxValue;
            Quaternion pose = Quaternion.identity; Vector2 half = Vector2.one; Vector3 center = Vector3.zero;
            var tilts = new[] { Quaternion.identity, Quaternion.Euler(0, 0, 90), Quaternion.Euler(90, 0, 0) };
            if (fixedPose.HasValue)
            {
                pose = fixedPose.Value * model.transform.localRotation;
                go.transform.SetPositionAndRotation(Vector3.zero, pose);
                Frame(go, out center, out half);
                tilts = new Quaternion[0];
            }
            for (int t = 0; t < tilts.Length; t++)
                for (int y = 0; y < 2; y++)
                {
                    var q = Quaternion.Euler(0, y * 90, 0) * tilts[t] * model.transform.localRotation;
                    go.transform.SetPositionAndRotation(Vector3.zero, q);
                    Frame(go, out var c, out var hf);
                    float score = Mathf.Abs(Mathf.Log(hf.x / hf.y) - want) + (t > 0 ? 0.45f : 0) + y * 0.02f;
                    if (score < best) { best = score; pose = q; half = hf; center = c; }
                }
            go.transform.SetPositionAndRotation(Vector3.zero, pose);

            var cam = pru.camera;
            cam.transform.rotation = View;
            cam.transform.position = center - View * Vector3.forward * 50;
            cam.orthographicSize = Mathf.Max(half.y, half.x * h / w) * 1.1f;

            var black = Pass(pru, w, h, Color.black);
            var white = Pass(pru, w, h, Color.white);
            var a = black.GetPixels(); var b = white.GetPixels();
            for (int i = 0; i < a.Length; i++)
            {
                a[i] = Deepen(a[i]); b[i] = Deepen(b[i]); // la foto llega aclarada: se le devuelve cuerpo
                float alpha = Mathf.Clamp01(1 - Mathf.Max(b[i].r - a[i].r, b[i].g - a[i].g, b[i].b - a[i].b));
                a[i] = alpha < 0.004f ? new Color(0, 0, 0, 0) : new Color(a[i].r / alpha, a[i].g / alpha, a[i].b / alpha, alpha);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(a); tex.Apply();
            Object.DestroyImmediate(black); Object.DestroyImmediate(white);
            Object.DestroyImmediate(go);
            foreach (var m in temps) Object.DestroyImmediate(m);
            return tex;
        }

        static Color Deepen(Color c) => new Color(Mathf.Pow(c.r, 1.2f), Mathf.Pow(c.g, 1.2f), Mathf.Pow(c.b, 1.2f), 1);

        /// <summary>El centro del modelo y lo que ocupa (medio ancho y medio alto) visto desde la cámara.</summary>
        static void Frame(GameObject go, out Vector3 center, out Vector2 half)
        {
            var inv = Quaternion.Inverse(View);
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var vs = mf.sharedMesh.vertices;
                int step = Mathf.Max(1, vs.Length / 4000);
                for (int i = 0; i < vs.Length; i += step)
                {
                    var p = inv * mf.transform.TransformPoint(vs[i]);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                for (int k = 0; k < 8; k++)
                {
                    var b = sk.bounds;
                    var p = inv * (b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)));
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            center = View * ((lo + hi) / 2);
            half = new Vector2(Mathf.Max(1e-3f, (hi.x - lo.x) / 2), Mathf.Max(1e-3f, (hi.y - lo.y) / 2));
        }

        static Texture2D Pass(PreviewRenderUtility pru, int w, int h, Color background)
        {
            pru.camera.backgroundColor = background;
            pru.BeginStaticPreview(new Rect(0, 0, w, h));
            pru.Render(true, false);
            return pru.EndStaticPreview();
        }

        /// <summary>Un material corriente con la textura y el color del modelo: el de Pecio depende del agua y de la vitrina.</summary>
        static Material Lit(Material src)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
            if (src == null) return m;
            if (src.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
            if (src.HasProperty("_BaseColor")) m.SetColor("_BaseColor", src.GetColor("_BaseColor"));
            m.SetFloat("_Smoothness", 0.4f);
            m.SetFloat("_Metallic", 0.1f);
            if (src.HasProperty("_EmissionColor"))
            {
                var e = src.GetColor("_EmissionColor");
                if (e.maxColorComponent > 0.01f) { m.SetColor("_EmissionColor", e * 0.5f); m.EnableKeyword("_EMISSION"); }
            }
            return m;
        }
    }
}
