// Pecio — hornea el entorno de estudio (StudioEnv, fx.js: makeEnv) en un cubemap HDR para los reflejos del latón, el
// oro y el barniz. Escribe las seis caras en fila (+X −X +Y −Y +Z −Z) en un EXR y lo importa como cubemap con
// convolución especular: Unity hace los niveles borrosos para las superficies rugosas, como el PMREM de three.
using System.IO;
using Pecio.World.Logic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Editor
{
    static class StudioEnvBaker
    {
        public const string AssetPath = "Assets/_Pecio/Art/Textures/Env_Estudio.exr";
        const int Face = 128;

        [MenuItem("Pecio/Hornear entorno de reflejos")]
        static void Menu()
        {
            Bake();
            Apply();
            Debug.Log("[Pecio] Entorno de reflejos horneado en " + AssetPath);
        }

        /// <summary>El cubemap del entorno (lo hornea si aún no existe).</summary>
        internal static Cubemap Ensure()
        {
            if (!File.Exists(AssetPath)) Bake();
            return AssetDatabase.LoadAssetAtPath<Cubemap>(AssetPath);
        }

        /// <summary>Los reflejos de la escena abierta salen del entorno de estudio (la luz ambiente no cambia).</summary>
        internal static void Apply()
        {
            var cube = Ensure();
            if (cube == null) { Debug.LogError("[Pecio] No se pudo cargar " + AssetPath); return; }
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 1;
        }

        static void Bake()
        {
            var tex = new Texture2D(Face * 6, Face, TextureFormat.RGBAHalf, false, true);
            for (int f = 0; f < 6; f++)
                for (int y = 0; y < Face; y++)
                    for (int x = 0; x < Face; x++)
                    {
                        double sc = 2 * (x + 0.5) / Face - 1;
                        double tc = 2 * (Face - 1 - y + 0.5) / Face - 1; // la fila 0 de la textura es la de abajo
                        var d = FaceDir(f, sc, tc);
                        var c = StudioEnv.Radiance(d.x, d.y, -d.z); // z de Unity = −z del prototipo
                        tex.SetPixel(f * Face + x, y, new Color((float)c.R, (float)c.G, (float)c.B, 1));
                    }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            File.WriteAllBytes(AssetPath, tex.EncodeToEXR(Texture2D.EXRFlags.None));
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetPath);
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.textureShape = TextureImporterShape.TextureCube;
            s.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            s.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            s.mipmapEnabled = true;
            s.sRGBTexture = false;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }

        /// <summary>La dirección de un texel de cada cara del cubemap (convención de Unity / DirectX).</summary>
        static Vector3 FaceDir(int f, double sc, double tc)
        {
            float s = (float)sc, t = (float)tc;
            switch (f)
            {
                case 0: return new Vector3(1, -t, -s);
                case 1: return new Vector3(-1, -t, s);
                case 2: return new Vector3(s, 1, t);
                case 3: return new Vector3(s, -1, -t);
                case 4: return new Vector3(s, -t, 1);
                default: return new Vector3(-s, -t, -1);
            }
        }
    }
}
