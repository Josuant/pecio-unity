// Pecio — menú «Pecio › Crear escena de inmersión»: monta Scenes/Test_Dive.unity con el fondo, el agua, la barca,
// el buzo con su manguera, la cámara del diorama, la luz y el HUD provisional. Crea los materiales provisionales que
// falten en Art/Materials. Se puede repetir: rehace la escena y reutiliza los materiales.
using Pecio.Boat;
using Pecio.Camera;
using Pecio.Core;
using Pecio.Diver;
using Pecio.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Pecio.Editor
{
    static class DiveSceneBuilder
    {
        const string Root = "Assets/_Pecio/";
        const string ScenePath = Root + "Scenes/Test_Dive.unity";
        const string MatDir = Root + "Art/Materials/";

        [MenuItem("Pecio/Crear escena de inmersión")]
        static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Primero la escena: NewScene descarga lo que no esté guardado y dejaría vacías las referencias.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mSeabed = Mat("M_Seabed", Color.white, smoothness: 0.05f);
            var mWater = Mat("M_Water_Placeholder", new Color(0.16f, 0.55f, 0.62f, 0.45f), smoothness: 0.85f, transparent: true);
            var mWood = Mat("M_Boat_Placeholder", Hex("#8a5a3a"), smoothness: 0.25f);
            var mCabin = Mat("M_BoatCabin_Placeholder", Hex("#efe6d6"), smoothness: 0.2f);
            var mSuit = Mat("M_DiverSuit_Placeholder", Hex("#3d5560"), smoothness: 0.3f);
            var mBrass = Mat("M_DiverBrass_Placeholder", Hex("#d0a047"), smoothness: 0.7f, metallic: 0.85f);
            var mHose = Mat("M_Hose_Placeholder", Hex("#d9a441"), smoothness: 0.3f);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Root + "UI/PanelSettings_Pecio.asset");

            // luz de estudio (main.js: KEYOFF = (−36, 64, 26) desde el centro hacia la lámpara; z invertida)
            var sun = new GameObject("Luz de estudio").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(-new Vector3(-36, 64, -26));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.5f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.2f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.17f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
            var dioramaCam = camGo.AddComponent<DioramaCamera>();

            var seabed = new GameObject("Fondo", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            seabed.GetComponent<MeshRenderer>().sharedMaterial = mSeabed;
            seabed.AddComponent<SeabedView>();

            var water = new GameObject("Agua", typeof(MeshFilter), typeof(MeshRenderer));
            var wr = water.GetComponent<MeshRenderer>();
            wr.sharedMaterial = mWater; wr.shadowCastingMode = ShadowCastingMode.Off;
            var waterView = water.AddComponent<WaterView>();

            var boat = new GameObject("Barca").AddComponent<BoatView>();
            Set(boat, "placeholderMaterial", mWood);
            Set(boat, "placeholderAccent", mCabin);

            var hose = new GameObject("Manguera").AddComponent<LineRenderer>();
            hose.sharedMaterial = mHose;
            hose.widthMultiplier = 0.07f;
            hose.numCornerVertices = 2;
            hose.shadowCastingMode = ShadowCastingMode.On;
            var diver = new GameObject("Buzo").AddComponent<DiverView>();
            Set(diver, "suitMaterial", mSuit);
            Set(diver, "brassMaterial", mBrass);
            Set(diver, "hose", hose);

            var game = new GameObject("Inmersión");
            var doc = game.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            var hud = game.AddComponent<DiveHud>();
            var dive = game.AddComponent<DiveGame>();
            Set(dive, "boatView", boat);
            Set(dive, "diverView", diver);
            Set(dive, "cameraView", dioramaCam);
            Set(dive, "waterView", waterView);
            Set(dive, "hud", hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Pecio] Escena creada: {ScenePath}. Dale a Play.");
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Material Mat(string name, Color color, float smoothness, float metallic = 0, bool transparent = false)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (transparent)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
