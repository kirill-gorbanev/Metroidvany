using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fortress.Rendering;

namespace Fortress.EditorTools
{
    /// <summary>«Атмосфера (слои)» в «Горе 01»: объект с <see cref="MountainAtmosphere"/> и его ссылками (солнце, готовые
    /// текстуры HDRP). Уровни слоёв, уже выставленные в сцене, не трогает — только досоздаёт и чинит ссылки.</summary>
    public static class MountainAtmosphereSetup
    {
        public const string ObjName = "Атмосфера (слои)";
        const string CloudMapPath = "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/Texture/DefaultCloudMap.png";

        [MenuItem("Fortress/Mountain/Atmosphere (слои: свет, туман, пост, снег, ветер)")]
        public static void Menu() { Debug.Log(Place()); }

        public static string Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Atmo] выйди из Play";
            var go = GameObject.Find(ObjName);
            bool created = !go;
            if (created) go = new GameObject(ObjName);
            var a = go.GetComponent<MountainAtmosphere>();
            if (!a) { a = go.AddComponent<MountainAtmosphere>(); a.lightSky = MountainAtmosphere.Level.High; }
            if (!a.sun) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { a.sun = l; break; }
            a.cloudMap = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudMapPath);
            EditorUtility.SetDirty(a);
            a.Apply();
            EditorSceneManager.MarkSceneDirty(go.scene);
            return $"[Atmo] {(created ? "создан" : "обновлён")} «{ObjName}»: солнце {(a.sun ? a.sun.name : "нет")}, облака {(a.cloudMap ? "есть" : "НЕТ")}, свет {a.lightSky}";
        }
    }
}
