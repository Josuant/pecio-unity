// Pecio — menú «Pecio › Crear escena de prueba del maletín»: crea los assets que falten (datos, iconos, PanelSettings)
// y monta Scenes/Test_Inventory.unity con el maletín, el banco de pruebas y un EventSystem para teclado y mando.
using System;
using Pecio.Data.Unity;
using Pecio.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Pecio.Editor
{
    static class TestSceneBuilder
    {
        const string Root = "Assets/_Pecio/";
        const string ScenePath = Root + "Scenes/Test_Inventory.unity";

        [MenuItem("Pecio/Crear escena de prueba del maletín")]
        static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Primero la escena: NewScene descarga los objetos recién creados y dejaría vacías las referencias a los assets.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var data = Ensure<PecioJsonData>(Root + "Data/PecioJsonData.asset", d =>
            {
                d.items = Load<TextAsset>(Root + "Data/Json/items.json");
                d.recipes = Load<TextAsset>(Root + "Data/Json/recipes.json");
                d.market = Load<TextAsset>(Root + "Data/Json/market.json");
                d.loot = Load<TextAsset>(Root + "Data/Json/loot.json");
                d.texts = Load<TextAsset>(Root + "Data/Json/texts.json");
            });
            var icons = Ensure<ItemIconSet>(Root + "UI/Icons/ItemIconSet.asset", null);
            var panel = Ensure<PanelSettings>(Root + "UI/PanelSettings_Pecio.asset", p =>
            {
                p.themeStyleSheet = Load<ThemeStyleSheet>(Root + "UI/Uss/PecioTheme.tss");
                p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                p.referenceResolution = new Vector2Int(1920, 1080);
                p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                p.match = 0.5f;
            });

            var go = new GameObject("Maletín");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            doc.visualTreeAsset = Load<VisualTreeAsset>(Root + "UI/Uxml/UI_Case.uxml");
            Set(go.AddComponent<CaseView>(), "icons", icons);
            Set(go.AddComponent<CaseSandbox>(), "data", data);

            // Teclado y mando llegan a UI Toolkit como eventos de navegación a través del EventSystem.
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem") ?? typeof(StandaloneInputModule);
            es.AddComponent(module);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Pecio] Escena creada: {ScenePath}. Dale a Play.");
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Ensure<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("[Pecio] Falta " + path);
            return asset;
        }
    }
}
