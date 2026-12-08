// Pecio — al importar un modelo dentro de Art/Models (los de Meshy, en FBX), sus materiales pasan a Pecio/Model con la
// textura que traen, para que encajen solos en el estilo del mundo (luz por escalones, sombra azul, musgo, agua). Los
// valores dependen de la carpeta: la barca y el buzo no se recortan a la vitrina ni llevan musgo; los tesoros, las
// criaturas y los sitios sí se recortan, y lo que vive en el fondo admite musgo. Lo que tenía aspecto metálico recibe el
// brillo de borde limpio (en lo que marque su textura de metal, si la trae). Los que prepara MeshyInbox traen las
// texturas al lado con nombre fijo (<Nombre>_Color.png, <Nombre>_Metal.png). Se ejecuta después del de URP.
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Pecio.Editor.Importers
{
    sealed class PecioModelImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Pecio/Art/Models/";
        public const string ShaderName = "Pecio/Model";
        public const string ShaderPath = "Assets/_Pecio/Art/Shaders/PecioModel.shader";

        /// <summary>Lo que cada carpeta pide al material: recortar a la vitrina y cuánto musgo admite.</summary>
        public static (bool Clip, float Moss) Defaults(string path)
        {
            string rel = path.Substring(Root.Length);
            if (rel.StartsWith("Boat/") || rel.StartsWith("Diver/")) return (false, 0f);
            if (rel.StartsWith("Treasures/") || rel.StartsWith("Props/")) return (true, 0.4f);
            if (rel.StartsWith("Trees/")) return (true, 0f); // salen del mar: el musgo no les va
            if (rel.StartsWith("Sites/") || rel.StartsWith("Diorama/") || rel.StartsWith("Terrain/")) return (true, 1f);
            return (true, 0f); // Creatures y lo demás
        }

        static bool Ours(string path) => path.Replace('\\', '/').StartsWith(Root);

        public override int GetPostprocessOrder() => 100; // después del de URP, que crea el material Lit

        /// <summary>Subirla vuelve a importar todos los modelos (hace falta al cambiar lo que hace este importador).</summary>
        public override uint GetVersion() => 6;

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.materialSearch = ModelImporterMaterialSearch.Local;
            // el buzo trae esqueleto y animaciones (caminar, correr): «legacy», que DiverView mueve a mano al paso de la simulación
            if (assetPath.Replace('\\', '/').StartsWith(Root + "Diver/"))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
            }
        }

        /// <summary>
        /// Si el FBX trae las texturas dentro (Meshy lo exporta así), se sacan una vez a una carpeta al lado
        /// («Modelo.fbm», donde Unity las busca) y se vuelve a importar, para que el material las encuentre. No se puede hacer durante la
        /// importación: se deja para justo después.
        /// </summary>
        void OnPostprocessModel(GameObject root)
        {
            if (!Ours(assetPath) || root.GetComponentInChildren<Renderer>() == null) return; // solo animación: no hay texturas
            string path = assetPath, folder = System.IO.Path.ChangeExtension(path, null) + ".fbm";
            if (AssetDatabase.IsValidFolder(folder) || System.IO.File.Exists(Sibling(path, "_Color.png"))) return;
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.IsValidFolder(folder) || !(AssetImporter.GetAtPath(path) is ModelImporter mi)) return;
                string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
                if (mi.ExtractTextures(folder)) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                else AssetDatabase.DeleteAsset(folder); // no traía texturas dentro: estarán sueltas al lado
            };
        }

        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!Ours(assetPath)) return;
            // por ruta y como dependencia: si el sombreador es nuevo, Shader.Find aún no lo ve en la misma importación
            context.DependsOnSourceAsset(ShaderPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError($"[Pecio] No encuentro {ShaderName} para {assetPath}."); return; }

            // los que prepara MeshyInbox traen al lado <Nombre>_Color.png y <Nombre>_Metal.png
            Texture tex = Convention(Sibling(assetPath, "_Color.png"));
            Texture metalMap = Convention(Sibling(assetPath, "_Metal.png"));
            if (tex == null && material.HasProperty("_BaseMap")) tex = material.GetTexture("_BaseMap");
            if (tex == null && description.TryGetProperty("DiffuseColor", out TexturePropertyDescription d)) tex = d.texture;
            if (tex == null && description.TryGetProperty("base_color", out TexturePropertyDescription b)) tex = b.texture;
            Color tint = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            if (tex != null) tint = Color.white; // con textura, el color base de Meshy suele ser gris de relleno
            float metal = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f;

            material.shader = shader;
            material.SetTexture("_BaseMap", tex);
            material.SetColor("_BaseColor", tint);
            var (clip, moss) = Defaults(assetPath.Replace('\\', '/'));
            material.SetFloat("_Clip", clip ? 1 : 0);
            material.SetFloat("_Moss", moss);
            material.SetTexture("_MetalMap", metalMap);
            material.SetFloat("_Specular", metalMap != null || metal > 0.5f ? 0.6f : 0f);
        }

        static string Sibling(string modelPath, string suffix) =>
            System.IO.Path.ChangeExtension(modelPath, null).Replace("\\", "/") + suffix;

        /// <summary>Una textura por su ruta, como dependencia (si aparece o cambia, el modelo se vuelve a importar).</summary>
        Texture Convention(string path)
        {
            context.DependsOnSourceAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture>(path);
        }

        /// <summary>La del metal es un dato, no un color: sin sRGB.</summary>
        void OnPreprocessTexture()
        {
            if (!Ours(assetPath) || !assetPath.EndsWith("_Metal.png")) return;
            ((TextureImporter)assetImporter).sRGBTexture = false;
        }
    }
}
