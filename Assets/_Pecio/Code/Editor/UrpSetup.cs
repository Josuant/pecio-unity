// Pecio — menú «Pecio › Configurar URP»: crea (o reutiliza) el URP Asset y su Universal Renderer en Settings/URP
// y los asigna en Graphics y en todos los niveles de Quality. Se puede repetir sin duplicar nada.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Pecio.Camera;
using UnityEngine.Rendering.Universal;

namespace Pecio.Editor
{
    static class UrpSetup
    {
        const string Folder = "Assets/_Pecio/Settings/URP";
        const string RendererPath = Folder + "/Pecio_Renderer.asset";
        const string AssetPath = Folder + "/Pecio_URP.asset";
        const string StudioShaderPath = "Assets/_Pecio/Art/Shaders/PecioStudioPost.shader";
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
            EnsureStudioPost();

            Debug.Log("[Pecio] URP: " + Report());
        }

        /// <summary>
        /// Añade al Universal Renderer el pase del postproceso del estudio (fx.js: Post), con su sombreador, si aún no
        /// lo tiene. Solo actúa en cámaras con StudioPost.
        /// </summary>
        internal static void EnsureStudioPost()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null) return;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(StudioShaderPath);
            StudioPostFeature feature = null;
            foreach (var f in renderer.rendererFeatures) if (f is StudioPostFeature s) feature = s;
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<StudioPostFeature>();
                feature.name = "Postproceso del estudio";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
            }
            var so = new SerializedObject(feature);
            so.FindProperty("shader").objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();
            // el mapa de ids que guarda el renderer junto a la lista
            var rso = new SerializedObject(renderer);
            var list = rso.FindProperty("m_RendererFeatures");
            var map = rso.FindProperty("m_RendererFeatureMap");
            map.arraySize = list.arraySize;
            for (int i = 0; i < list.arraySize; i++)
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(list.GetArrayElementAtIndex(i).objectReferenceValue, out _, out long id))
                    map.GetArrayElementAtIndex(i).longValue = id;
            rso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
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
