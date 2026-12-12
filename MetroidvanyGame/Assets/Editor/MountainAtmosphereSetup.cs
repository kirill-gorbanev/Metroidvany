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
        const string MatDir = "Assets/Location/Mountain/Materials";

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
            if (!go.GetComponent<MountainDevicePreset>()) go.AddComponent<MountainDevicePreset>();   // пресет «Слабое устройство» рядом со слоями
            if (!a.sun) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { a.sun = l; break; }
            a.cloudMap = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudMapPath);
            a.flakeMaterial = ParticleMat("Снежинка", 0.95f, new Vector2(0.5f, 1.4f));
            a.driftMaterial = ParticleMat("Позёмка", 0.8f, new Vector2(0.3f, 1.0f));
            EditorUtility.SetDirty(a);
            a.Apply();
            EditorSceneManager.MarkSceneDirty(go.scene);
            return $"[Atmo] {(created ? "создан" : "обновлён")} «{ObjName}»: солнце {(a.sun ? a.sun.name : "нет")}, облака {(a.cloudMap ? "есть" : "НЕТ")}, свет {a.lightSky}";
        }

        /// <summary>Материал частиц атмосферы (Fortress/SnowFlake) с мягкой точкой из встроенных ресурсов Unity.</summary>
        static Material ParticleMat(string name, float brightness, Vector2 nearFade)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Fortress/SnowFlake");
            if (!m) { m = new Material(sh) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetTexture("_MainTex", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            m.SetFloat("_Brightness", brightness);
            m.SetVector("_NearFade", new Vector4(nearFade.x, nearFade.y, 0f, 0f));
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
