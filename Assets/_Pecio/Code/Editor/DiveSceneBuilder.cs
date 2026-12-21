// Pecio — menú «Pecio › Crear escena de inmersión»: monta Scenes/Test_Dive.unity con el fondo, el agua, la barca,
// el buzo con su manguera, los tesoros, las botellas a la deriva, las boyas, la cámara del diorama, la luz que
// cambia con la hora (y el farol de la barca), el HUD provisional, la carta náutica, la bitácora y el maletín (que en el puerto
// es la Lonja).
// Crea los materiales provisionales que falten en Art/Materials. Se puede repetir: rehace la escena y reutiliza
// los materiales.
using System.Linq;
using Pecio.Boat;
using Pecio.Camera;
using Pecio.Core;
using Pecio.Data.Unity;
using Pecio.Diver;
using Pecio.Treasure;
using Pecio.UI;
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

            // el agua de fx.js: el fondo con cáusticas y absorción, la superficie y los cortes de la vitrina
            var mSeabed = ShaderMat("M_Seabed_Agua", "Pecio/Ground");
            var mWater = ShaderMat("M_Water", "Pecio/Water");
            var mEarthWall = ShaderMat("M_Vitrina_Tierra", "Pecio/Ground", m => { m.SetFloat("_VertexColors", 1); m.SetFloat("_Cull", 0); m.SetFloat("_Underwater", 0); });
            var mWaterWall = ShaderMat("M_Vitrina_Agua", "Pecio/WaterWall");
            // el estudio (main.js: floorMat, plinth, trim)
            var mFloor = ShaderMat("M_Estudio_Mesa", "Pecio/StudioFloor", m => m.SetColor("_BaseColor", Hex("#d4cabb")));
            var mWalnut = ShaderMat("M_Estudio_Nogal", "Universal Render Pipeline/Complex Lit", m =>
            {
                m.SetColor("_BaseColor", Hex("#3b2415"));
                m.SetFloat("_Smoothness", 0.5f);
                m.SetFloat("_ClearCoat", 1);
                m.SetFloat("_ClearCoatMask", 0.8f);
                m.SetFloat("_ClearCoatSmoothness", 0.75f);
                m.EnableKeyword("_CLEARCOAT");
            });
            var mTrim = ShaderMat("M_Estudio_Laton", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", Hex("#c9a35a"));
                m.SetFloat("_Metallic", 0.9f);
                m.SetFloat("_Smoothness", 0.7f);
            });
            var mWood = Mat("M_Boat_Placeholder", Hex("#8a5a3a"), smoothness: 0.25f);
            var mCabin = Mat("M_BoatCabin_Placeholder", Hex("#efe6d6"), smoothness: 0.2f);
            var mSuit = Mat("M_DiverSuit_Placeholder", Hex("#3d5560"), smoothness: 0.3f);
            var mBrass = Mat("M_DiverBrass_Placeholder", Hex("#d0a047"), smoothness: 0.7f, metallic: 0.85f);
            var mHose = Mat("M_Hose_Placeholder", Hex("#d9a441"), smoothness: 0.3f);
            var mTreasure = Mat("M_Treasure_Placeholder", Color.white, smoothness: 0.55f, metallic: 0.2f);
            var mMound = Mat("M_Mound_Placeholder", Hex("#dccb9e"), smoothness: 0f);
            var mGlint = Mat("M_Glint_Placeholder", new Color(1f, 0.85f, 0.56f, 1f), smoothness: 0, unlitAdditive: true);
            var panel = Load<PanelSettings>(Root + "UI/PanelSettings_Pecio.asset");
            IconRenderer.Render(false); // los iconos del maletín que falten, de los modelos de los tesoros
            var data = Load<PecioJsonData>(Root + "Data/PecioJsonData.asset");
            if (data.placements == null || data.upgrades == null)
            {
                if (data.placements == null) data.placements = Load<TextAsset>(Root + "Data/Json/placements.json");
                if (data.upgrades == null) data.upgrades = Load<TextAsset>(Root + "Data/Json/upgrades.json");
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }

            // luz de estudio (main.js: KEYOFF = (−36, 64, 26) desde el centro hacia la lámpara; z invertida)
            var sun = new GameObject("Luz de estudio").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(-new Vector3(-36, 64, -26));
            // la luz de contra (main.js: rim, '#ffe2bf' 1,3, desde (+25, 30, −35) hacia (0, −5, 0)): alumbra las caras
            // de los cortes que no ve el sol; sin sombras. Va en proporción a la lámpara (1,3 frente a ~4,5 en three).
            var rim = new GameObject("Luz de contra").AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = Hex("#ffe2bf");
            rim.intensity = 0.4f;
            rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.LookRotation(new Vector3(-25, -35, -35));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.5f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.2f);
            StudioEnvBaker.Apply(); // los reflejos del latón y el barniz (fx.js: makeEnv)

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#d9d1c4"); // la mesa del estudio (index.html: fondo #d9d1c4)
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
            var sound = camGo.AddComponent<Pecio.Audio.AudioDirector>();
            // la canción de fondo (Audio/Music): si hay una carpeta con la canción separada en instrumentos, esas capas
            // (MusicMix decide cuánto suena cada una); si no, la primera canción suelta; sin nada, la del sintetizador
            var songs = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio/Music" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
            var layers = songs.GroupBy(System.IO.Path.GetDirectoryName).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).FirstOrDefault();
            foreach (var path in layers ?? Enumerable.Empty<string>())
            {
                // largas y a la vez: comprimidas en memoria y cargadas de antemano, para que arranquen juntas
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                var st = ai.defaultSampleSettings;
                if (st.loadType == AudioClipLoadType.CompressedInMemory && ai.loadInBackground == false) continue;
                st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f; st.preloadAudioData = true;
                ai.defaultSampleSettings = st; ai.loadInBackground = false;
                ai.SaveAndReimport();
            }
            SetArray(sound, "stems", (layers ?? Enumerable.Empty<string>()).Select(p => (Object)AssetDatabase.LoadAssetAtPath<AudioClip>(p)).ToArray());
            Set(sound, "music", layers != null ? null : songs.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault());
            // la música del combate con el kraken (Audio/Combat)
            var fight = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio/Combat" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).FirstOrDefault();
            if (fight != null)
            {
                var ai = (AudioImporter)AssetImporter.GetAtPath(fight);
                var st = ai.defaultSampleSettings;
                if (st.loadType != AudioClipLoadType.CompressedInMemory || ai.loadInBackground)
                {
                    st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f; st.preloadAudioData = true;
                    ai.defaultSampleSettings = st; ai.loadInBackground = false;
                    ai.SaveAndReimport();
                }
                Set(sound, "combatMusic", AssetDatabase.LoadAssetAtPath<AudioClip>(fight));
            }
            var dioramaCam = camGo.AddComponent<DioramaCamera>();
            camGo.AddComponent<StudioPost>().depthForWater = true; // tilt-shift, ACES, viñeta y grano (fx.js: Post); Pecio/Water lee la profundidad
            UrpSetup.EnsureStudioPost();

            var seabed = new GameObject("Fondo", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            seabed.GetComponent<MeshRenderer>().sharedMaterial = mSeabed;
            seabed.AddComponent<SeabedView>();

            var water = new GameObject("Agua", typeof(MeshFilter), typeof(MeshRenderer));
            var wr = water.GetComponent<MeshRenderer>();
            wr.sharedMaterial = mWater; wr.shadowCastingMode = ShadowCastingMode.Off;
            var waterView = water.AddComponent<WaterView>();

            var vitrina = new GameObject("Vitrina").AddComponent<VitrinaView>();
            Set(vitrina, "earthMaterial", mEarthWall);
            Set(vitrina, "waterMaterial", mWaterWall);

            var studio = new GameObject("Estudio").AddComponent<StudioView>();
            var plaque = studio.gameObject.AddComponent<PlaqueView>();
            Set(plaque, "basePanel", panel);
            Set(plaque, "material", ShaderMat("M_Estudio_Placa", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Metallic", 0.6f);
                m.SetFloat("_Smoothness", 0.65f);
            }));
            Set(studio, "floorMaterial", mFloor);
            Set(studio, "walnutMaterial", mWalnut);
            Set(studio, "trimMaterial", mTrim);

            var boat = new GameObject("Barca").AddComponent<BoatView>();
            Set(boat, "model", FirstModel("Boat")); // el de Meshy, si ya está en Art/Models/Boat
            Set(boat, "placeholderMaterial", mWood);
            Set(boat, "placeholderAccent", mCabin);
            // el farol de la barca (main.js: boat.light): se enciende de noche
            var lantern = new GameObject("Farol").AddComponent<Light>();
            lantern.type = LightType.Point;
            lantern.color = new Color(1f, 0.8f, 0.5f);
            lantern.range = 9;
            lantern.intensity = 0;
            lantern.shadows = LightShadows.None;
            lantern.transform.SetParent(boat.transform, false);
            lantern.transform.localPosition = new Vector3(0, 1.6f, 0);

            var hose = new GameObject("Manguera").AddComponent<LineRenderer>();
            hose.sharedMaterial = mHose;
            hose.widthMultiplier = 0.07f;
            hose.numCornerVertices = 2;
            hose.shadowCastingMode = ShadowCastingMode.On;
            var diver = new GameObject("Buzo").AddComponent<DiverView>();
            Set(diver, "suitMaterial", mSuit);
            Set(diver, "brassMaterial", mBrass);
            Set(diver, "hose", hose);
            // el de Meshy, si ya está en Art/Models/Diver: el personaje (el FBX que no es una animación) y su caminar
            var diverModels = Models("Diver");
            Set(diver, "buzoModel", diverModels.FirstOrDefault(m => !m.name.Contains("_")));
            var walkFbx = diverModels.FirstOrDefault(m => m.name.EndsWith("_Caminar"));
            Set(diver, "walkClip", walkFbx == null ? null : AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(walkFbx))
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview")));

            var treasures = new GameObject("Tesoros").AddComponent<TreasureView>();
            Set(treasures, "itemMaterial", mTreasure);
            SetArray(treasures, "models", Models("Treasures"));
            Set(treasures, "moundMaterial", mMound);
            Set(treasures, "glintMaterial", mGlint);

            var bottles = new GameObject("Botellas a la deriva").AddComponent<BottleView>();
            Set(bottles, "material", mTreasure);
            Set(bottles, "rippleMaterial", mGlint);

            var buoys = new GameObject("Boyas").AddComponent<BuoyView>();
            Set(buoys, "material", mTreasure);

            var creatures = new GameObject("Animales").AddComponent<CreaturesView>();
            Set(creatures, "material", mTreasure);
            SetArray(creatures, "koiModels", Models("Creatures").Where(m => m.name.StartsWith("Koi")).ToArray());

            var effects = new GameObject("Efectos").AddComponent<EffectsView>();
            Set(effects, "material", mGlint);

            // el decorado: el arrecife del fondo, Puerto Albor, las columnas, el Coloso y el pecio (world.js: buildScatter, buildDecor)
            var decor = new GameObject("Decorado").AddComponent<DecorView>();
            Set(decor, "material", ShaderMat("M_Decor", "Pecio/Decor", m => m.enableInstancing = true));

            // lo que viste el mundo para el ambiente de las referencias: árboles, islotes que flotan, ruinas, corales,
            // kelp y nadadores (modelos de Meshy), y las nubes por encima del diorama
            var dressing = new GameObject("Ambiente").AddComponent<DressingView>();
            var dressingModels = Models("Props").Concat(Models("Trees")).Concat(Models("Sites")).Concat(Models("Creatures")).ToArray();
            SetArray(dressing, "models", dressingModels);
            // con la mano gigante de Meshy, el Coloso de piezas sobra
            var decorSo = new SerializedObject(decor);
            decorSo.FindProperty("colossus").boolValue = !dressingModels.Any(m => m.name == "ManoColoso");
            decorSo.ApplyModifiedPropertiesWithoutUndo();
            // la Guarida del Kraken (otro diorama que se funde con la vitrina) y el combate
            var lairView = new GameObject("Guarida del Kraken").AddComponent<LairView>();
            Set(lairView, "earthMaterial", mEarthWall);
            Set(lairView, "waterMaterial", mWater);
            Set(lairView, "waterWallMaterial", mWaterWall);
            Set(lairView, "walnutMaterial", mWalnut);
            Set(lairView, "trimMaterial", mTrim);
            SetArray(lairView, "props", dressingModels);
            var krakenView = new GameObject("Kraken").AddComponent<KrakenView>();
            Set(krakenView, "krakenModel", dressingModels.FirstOrDefault(m => m.name == "Kraken"));
            Set(krakenView, "urchinModel", dressingModels.FirstOrDefault(m => m.name == "Erizo"));
            Set(krakenView, "cannonModel", dressingModels.FirstOrDefault(m => m.name == "Canon"));
            Set(krakenView, "fxMaterial", mGlint);
            Set(krakenView, "particleMaterial", ShaderMat("M_Particulas", "Universal Render Pipeline/Particles/Unlit"));
            var clouds = new GameObject("Nubes").AddComponent<CloudsView>();
            Set(clouds, "cloudMaterial", ShaderMat("M_Nube", "Pecio/Cloud"));

            // la luz del faro de Puerto Albor (world.js: linterna y haz; la torre va con el decorado)
            var lighthouse = new GameObject("Faro de Puerto Albor").AddComponent<LighthouseView>();
            Set(lighthouse, "lampMaterial", ShaderMat("M_Faro_Linterna", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", Hex("#fff2c4"));
                m.SetColor("_EmissionColor", Hex("#ffcf6b") * 1.5f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }));
            Set(lighthouse, "beamMaterial", ShaderMat("M_Faro_Haz", "Pecio/Beam", m => m.SetColor("_BaseColor", new Color(1, 0.89f, 0.63f, 0))));

            var dayLight = new GameObject("Luz del día").AddComponent<DayLightView>();
            Set(dayLight, "sun", sun);
            Set(dayLight, "lantern", lantern);
            Set(dayLight, "backgroundCamera", cam);

            // el maletín (y la Lonja) encima del HUD, en el mismo panel
            var caseGo = new GameObject("Maletín");
            var caseDoc = caseGo.AddComponent<UIDocument>();
            caseDoc.panelSettings = panel;
            caseDoc.visualTreeAsset = Load<VisualTreeAsset>(Root + "UI/Uxml/UI_Case.uxml");
            caseDoc.sortingOrder = 10;
            var caseView = caseGo.AddComponent<CaseView>();
            Set(caseView, "icons", Load<ItemIconSet>(Root + "UI/Icons/ItemIconSet.asset"));

            // la carta náutica: la pequeña abajo a la derecha y la grande con M, entre el HUD y el maletín
            var chartGo = new GameObject("Carta náutica");
            var chartDoc = chartGo.AddComponent<UIDocument>();
            chartDoc.panelSettings = panel;
            chartDoc.sortingOrder = 5;
            var chart = chartGo.AddComponent<ChartView>();

            // la bitácora (J o H), encima de la carta y debajo del maletín
            var logGo = new GameObject("Bitácora");
            var logDoc = logGo.AddComponent<UIDocument>();
            logDoc.panelSettings = panel;
            logDoc.sortingOrder = 8;
            var logbook = logGo.AddComponent<LogbookView>();
            Set(logbook, "icons", Load<ItemIconSet>(Root + "UI/Icons/ItemIconSet.asset"));

            // Sin EventSystem: UI Toolkit lee el teclado y el mando por su cuenta y se los da al elemento con el foco
            // (la cuadrícula del maletín). Con un EventSystem y la entrada clásica, el teclado no llega al panel.

            var game = new GameObject("Inmersión");
            var doc = game.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            var hud = game.AddComponent<DiveHud>();
            var dive = game.AddComponent<DiveGame>();
            Set(dive, "boatView", boat);
            Set(dive, "diverView", diver);
            Set(dive, "cameraView", dioramaCam);
            Set(dive, "waterView", waterView);
            Set(dive, "treasureView", treasures);
            Set(dive, "caseView", caseView);
            Set(dive, "bottleView", bottles);
            Set(dive, "buoyView", buoys);
            Set(dive, "creaturesView", creatures);
            Set(dive, "effectsView", effects);
            Set(dive, "sound", sound);
            Set(dive, "vitrina", vitrina);
            Set(dive, "studio", studio);
            Set(dive, "plaque", plaque);
            Set(dive, "lighthouse", lighthouse);
            Set(dive, "decor", decor);
            Set(dive, "dressing", dressing);
            Set(dive, "clouds", clouds);
            Set(dive, "lair", lairView);
            Set(dive, "krakenView", krakenView);
            Set(dive, "dayLight", dayLight);
            Set(dive, "chartView", chart);
            Set(dive, "logbookView", logbook);
            Set(dive, "data", data);
            Set(dive, "hud", hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Pecio] Escena creada: {ScenePath}. Dale a Play.");
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new System.InvalidOperationException("[Pecio] Falta " + path + " (crea antes la escena del maletín: Pecio › Crear escena de prueba del maletín)");
            return asset;
        }

        /// <summary>Un material de los sombreadores de Pecio (Art/Shaders), creado la primera vez.</summary>
        static Material ShaderMat(string name, string shader, System.Action<Material> setup = null)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) { setup?.Invoke(m); EditorUtility.SetDirty(m); return m; }
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError($"[Pecio] No encuentro el sombreador {shader}."); sh = Shader.Find("Universal Render Pipeline/Lit"); }
            m = new Material(sh) { name = name };
            setup?.Invoke(m);
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static Material Mat(string name, Color color, float smoothness, float metallic = 0, bool transparent = false, bool unlitAdditive = false)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find(unlitAdditive ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = name };
            if (unlitAdditive)
            {
                // transparente y aditivo: el destello suma luz y su alfa (por pieza) dice cuánto
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 2);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(m, path);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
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

        /// <summary>El primer modelo importado en Art/Models/«folder» (o nada, y se usa el provisional).</summary>
        static GameObject FirstModel(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Art/Models/" + folder }))
                return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            return null;
        }

        /// <summary>Todos los modelos importados en Art/Models/«folder».</summary>
        static GameObject[] Models(string folder) =>
            AssetDatabase.FindAssets("t:Model", new[] { Root + "Art/Models/" + folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null).ToArray();

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
