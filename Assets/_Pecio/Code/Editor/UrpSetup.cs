// Pecio — menú «Pecio › Configurar URP»: crea (o reutiliza) el URP Asset y su Universal Renderer en Settings/URP
// y los asigna en Graphics y en todos los niveles de Quality. Se puede repetir sin duplicar nada.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pecio.Editor
{
    static class UrpSetup
    {
        const string Folder = "Assets/_Pecio/Settings/URP";
        const string RendererPath = Folder + "/Pecio_Renderer.asset";
        const string AssetPath = Folder + "/Pecio_URP.asset";
        const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        [MenuItem("Pecio/Configurar URP")]
        static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Pecio/Settings", "URP");

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            }
            // Creado por script no trae los shaders de post-procesado: sin esto el Bloom/Vignette de un Volume no hace nada.
            if (renderer.postProcessData == null)
            {
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                EditorUtility.SetDirty(renderer);
            }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, AssetPath);
                urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            }
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);

            // URP crea sus ajustes globales en la raíz de Assets; se mueven junto al resto (el GUID no cambia).
            foreach (var loose in new[] { "UniversalRenderPipelineGlobalSettings.asset", "DefaultVolumeProfile.asset" })
                if (AssetDatabase.LoadMainAssetAtPath("Assets/" + loose) != null)
                    AssetDatabase.MoveAsset("Assets/" + loose, Folder + "/" + loose);
            AssetDatabase.SaveAssets();

            Debug.Log("[Pecio] URP: " + Report());
        }

        /// <summary>Estado guardado: asset de Graphics, renderers y lo que usa cada nivel de Quality.</summary>
        static string Report()
        {
            var rows = new List<string>();
            var g = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            rows.Add("Graphics=" + (g != null ? g.name : "NULL"));
            if (g != null)
                foreach (var r in g.rendererDataList)
                    rows.Add("renderer=" + (r != null ? r.name : "NULL") +
                             " postProcess=" + (r is UniversalRendererData u && u.postProcessData != null));
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                var a = QualitySettings.GetRenderPipelineAssetAt(i);
                rows.Add(names[i] + "=" + (a != null ? a.name : "hereda"));
            }
            return string.Join(", ", rows);
        }
    }
}
