// Pecio — menú «Pecio › Crear escena de dioramas»: monta Scenes/Test_Dioramas.unity (el mar, la ciudad en llamas y el desierto).
// Se puede repetir. «Capturar dioramas» juega sola una partida sin Play y guarda imágenes en Logs/Dioramas; también
// sirve sin abrir el editor: Unity -batchmode -projectPath … -executeMethod Pecio.Editor.DioramaSceneBuilder.CaptureBatch
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pecio.Camera;
using Pecio.Dioramas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Pecio.Editor
{
    static class DioramaSceneBuilder
    {
        const string Root = "Assets/_Pecio/", ScenePath = Root + "Scenes/Test_Dioramas.unity", MatDir = Root + "Art/Materials/";

        [MenuItem("Pecio/Crear escena de dioramas")]
        static void Menu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        static DioramaGame Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var solid = Mat("M_Diorama_Solido", "Pecio/Model", m => { m.SetFloat("_VertexColors", 1); m.SetFloat("_Clip", 0); });
            var table = Mat("M_Diorama_Mesa", "Pecio/Model", m => { m.SetColor("_BaseColor", Hex("#b9ab98")); m.SetFloat("_Clip", 0); });
            var water = Mat("M_Diorama_Agua", "Pecio/DioramaWater", m => m.SetFloat("_Side", 0));
            var side = Mat("M_Diorama_AguaCorte", "Pecio/DioramaWater", m => { m.SetFloat("_Side", 1); m.renderQueue = (int)RenderQueue.Transparent - 9; });
            var flame = Mat("M_Diorama_Llama", "Pecio/DioramaFlame", null);
            var under = Mat("M_Diorama_Subsuelo", "Pecio/DioramaUnder", null);
            var glass = Mat("M_Diorama_Cristal", "Pecio/DioramaGlass", null);

            // la misma luz de estudio que la escena de la barca (DiveSceneBuilder), con el cielo algo más oscuro para el fuego
            Lamp("Luz de estudio", new Color(1f, 0.93f, 0.82f), 1.25f, -new Vector3(-36, 60, -30), LightShadows.Soft);
            Lamp("Luz de contra", Hex("#ffe2bf"), 0.35f, new Vector3(-25, -35, -35), LightShadows.None);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.46f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.2f);
            StudioEnvBaker.Apply();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#b9ab98");
            cam.orthographic = true; cam.nearClipPlane = 1; cam.farClipPlane = 180;
            camGo.AddComponent<AudioListener>();
            var post = camGo.AddComponent<StudioPost>();
            post.band = 0.34f; post.maxBlur = 4; post.paint = 2; post.depthForWater = true;
            UrpSetup.EnsureStudioPost();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Mesa del estudio";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            floor.transform.position = new Vector3(0, 0.05f, 0); // por encima de y = 0, donde Pecio/Model empieza a teñir de agua
            floor.transform.localScale = new Vector3(400, 400, 1);
            floor.GetComponent<MeshRenderer>().sharedMaterial = table;

            var go = new GameObject("Dioramas");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(Root + "UI/PanelSettings_Pecio.asset");
            var hud = go.AddComponent<DioramaHud>();
            var game = go.AddComponent<DioramaGame>();
            var so = new SerializedObject(game);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("cam", cam); Set("hud", hud);
            Set("solid", solid); Set("water", water); Set("waterSide", side); Set("flame", flame); Set("glass", glass); Set("under", under);
            Set("walnut", Mat("M_Estudio_Nogal", null, null)); Set("brass", Mat("M_Estudio_Laton", null, null));
            Set("particle", Mat("M_Particulas", null, null));
            var models = Models("Trees").Concat(Models("Boat")).Concat(Models("Sites")).Concat(Models("Props"))
                .Concat(Models("Creatures").Where(m => m.name != "Kraken")).ToArray();
            var list = so.FindProperty("models");
            list.arraySize = models.Length;
            for (int i = 0; i < models.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Pecio] Escena creada: {ScenePath}. Dale a Play.");
            return game;
        }

        static void Lamp(string name, Color c, float intensity, Vector3 dir, LightShadows shadows)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Directional; l.color = c; l.intensity = intensity; l.shadows = shadows;
            l.transform.rotation = Quaternion.LookRotation(dir);
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Material Mat(string name, string shader, System.Action<Material> setup)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var sh = shader == null ? null : Shader.Find(shader);
                if (sh == null) throw new System.InvalidOperationException($"[Pecio] Falta {path}" + (shader == null ? " (crea antes la escena de inmersión)" : $" y no encuentro {shader}"));
                m = new Material(sh) { name = name };
                setup?.Invoke(m);
                AssetDatabase.CreateAsset(m, path);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            setup?.Invoke(m);
            return m;
        }

        static IEnumerable<GameObject> Models(string folder) =>
            AssetDatabase.FindAssets("t:Model", new[] { Root + "Art/Models/" + folder }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(m => m != null);

        // --------------------------------------------------------------------------------- capturas sin abrir el juego

        static void CaptureBatch()
        {
            try { Capture(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("Pecio/Capturar dioramas")]
        static void Capture()
        {
            var game = Build();
            Random.InitState(4);
            Directory.CreateDirectory("Logs/Dioramas");
            game.Begin();
            var cam = Object.FindFirstObjectByType<UnityEngine.Camera>();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            void Run(float s) { for (float t = 0; t < s; t += 1f / 30) game.Tick(1f / 30); }
            void Shot(string name)
            {
                cam.Render(); cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                File.WriteAllBytes($"Logs/Dioramas/{name}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            void Move(Pecio.Dioramas.Logic.Diorama b, double x, double z) { game.Table.Grab(b); game.Table.Drag(x, z); game.Table.Release(); }
            void Join(double x, double z) => Move(game.Sea, x, z);
            Run(9); Shot("1_separados");
            Join(-16, 0); Run(5); Shot("2_mar_y_ciudad");
            Move(game.Desert, 16, 0); Run(6); Shot("3_los_tres");
            Run(8); Join(-24, -2); Run(3); Shot("4_bebiendo");
            Run(25); Shot("5_oasis");
            Move(game.Desert, 25, 1); Run(2); Shot("6_desierto_aparte");
            game.Begin(); Run(5); Move(game.Sea, 0, 34); Join(0, 16); Run(4); Shot("7_por_el_fondo");
            Run(4); Move(game.Sea, 25, 27); Run(4); Move(game.Jungle, -16, 0); Run(12); Shot("8_la_selva_entra");
            Run(40); Move(game.Desert, 16, 0); Run(28); Shot("9_lianas_y_oasis");
            game.Begin(); Move(game.Jungle, 0, 16); Run(100); Shot("10_la_selva_arde");
            cam.targetTexture = null;
            RenderTexture.active = null;
            EditorSceneManager.OpenScene(ScenePath); // la partida de las capturas no se queda en la escena
        }
    }
}
