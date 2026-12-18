#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.SceneManagement;

// ==================== СОЗДАНИЕ СЦЕНЫ ГЛАВНОГО МЕНЮ ====================
// Меню: Tools → Car Company → Create Main Menu Scene
public static class MainMenuSceneBuilder
{
    private const string UxmlPath = "Assets/UI/UXML/MainMenu2.uxml";
    private const string ScenePath = "Assets/Scenes/MainMenu2.unity";

    [MenuItem("Tools/Car Company/Create Main Menu Scene")]
    public static void Create()
    {
        if (AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath) == null)
        {
            Debug.LogError($"Не найден {UxmlPath}. Проверьте путь к разметке меню.");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Камера с фоном в тон меню — она ничего не рисует, но даёт цвет фона.
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.05f, 0.10f);

        // UIDocument с вашим меню + контроллер анимаций.
        var uiGo = new GameObject("MainMenuUI");
        var doc = uiGo.AddComponent<UIDocument>();
        doc.panelSettings = FindOrCreatePanelSettings();
        doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);

        var ctrl = uiGo.AddComponent<MainMenuController>();
        var so = new SerializedObject(ctrl); // поле приватное — заполняем через SerializedObject
        so.FindProperty("_menuAsset").objectReferenceValue = doc.visualTreeAsset;
        so.ApplyModifiedProperties();

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Debug.Log($"Сцена меню создана: {ScenePath}. " +
                  "Добавьте её в Build Settings первой: File → Build Profiles → Scene List.");
    }

    private static PanelSettings FindOrCreatePanelSettings()
    {
        var guids = AssetDatabase.FindAssets("t:PanelSettings");
        if (guids.Length > 0)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (existing != null)
            {
                Debug.Log($"PanelSettings найден и подключён: {path}");
                return existing;
            }
        }

        System.IO.Directory.CreateDirectory("Assets/Settings");
        var created = ScriptableObject.CreateInstance<PanelSettings>();
        AssetDatabase.CreateAsset(created, "Assets/Settings/PanelSettings_MainMenu.asset");
        Debug.Log("PanelSettings не найден — создан новый: Assets/Settings/PanelSettings_MainMenu.asset");
        return created;
    }
}
#endif
