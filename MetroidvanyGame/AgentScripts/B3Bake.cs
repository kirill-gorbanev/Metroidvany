using System.Linq; using System.Text; using System.Globalization; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Fortress.Platformer; using Fortress.Hero.Arm2;
// Перенос в сцену того, что код ставит при запуске: старт робота, отметка «Старт», дорожка камней. Dump — в Play (чтение), Apply — вне Play (пишет сцену).
public static class B3Bake
{
    const string File = "Temp/b3bake.txt"; static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture); static string V(Vector3 v) => F(v.x) + " " + F(v.y) + " " + F(v.z);
    static Vector3 P(string[] a, int i) => new Vector3(float.Parse(a[i], CultureInfo.InvariantCulture), float.Parse(a[i + 1], CultureInfo.InvariantCulture), float.Parse(a[i + 2], CultureInfo.InvariantCulture));
    public static string Dump()
    {
        if (!Application.isPlaying) return "не в Play"; if (!PfOpening.Ready) return "начало ещё не отработало";
        var st = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include).First(c => c.title == "Старт"); var sb = new StringBuilder();
        sb.AppendLine("start " + V(st.spawn) + " " + F(st.yaw)); sb.AppendLine("flag " + V(st.transform.position));
        foreach (Transform t in GameObject.Find("Гора: камни-зацепы").transform) if (t.name.Contains("дорожка от старта")) sb.AppendLine("rock " + V(t.position) + " " + V(t.eulerAngles) + " " + F(t.localScale.x) + " " + t.name.Split(' ').Last());
        System.IO.File.WriteAllText(File, sb.ToString()); return sb.ToString();
    }
    public static string Apply()
    {
        if (Application.isPlaying) return "в Play — сцену не пишу"; if (!System.IO.File.Exists(File)) return "нет " + File;
        var sc = EditorSceneManager.GetActiveScene(); if (sc.path != "Assets/Scenes/Mountain01.unity") return "открыта другая сцена: " + sc.path;
        var root = GameObject.Find("Гора: камни-зацепы").transform; if (root.Cast<Transform>().Any(t => t.name.Contains("дорожка от старта"))) return "дорожка уже в сцене — повторно не пишу";
        var tune = AssetDatabase.LoadAssetAtPath<PfTuning>("Assets/Resources/PfTuning.asset"); var prefabs = tune.grabRockPrefabs; var tr = Terrain.activeTerrain; var sb = new StringBuilder("сцена была изменена до меня: " + sc.isDirty + "\n");
        var hero = GameObject.Find("HeroArm2").transform; var st = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include).First(c => c.title == "Старт"); int rocks = 0;
        foreach (var line in System.IO.File.ReadAllLines(File))
        {
            var a = line.Split(' '); if (a.Length < 4) continue;
            if (a[0] == "start")
            {
                Vector3 g = P(a, 1); float yaw = float.Parse(a[4], CultureInfo.InvariantCulture);
                float above = hero.position.y - (tr.SampleHeight(hero.position) + tr.transform.position.y);
                sb.AppendLine("робот: " + hero.position.ToString("F2") + " курс " + hero.eulerAngles.y.ToString("F0") + " → " + new Vector3(g.x, g.y + above, g.z).ToString("F2") + " курс " + yaw.ToString("F0"));
                Undo.RecordObject(hero, "bake start"); hero.SetPositionAndRotation(new Vector3(g.x, g.y + above, g.z), Quaternion.Euler(0f, yaw, 0f));
                Undo.RecordObject(st, "bake start"); st.spawn = g; st.yaw = yaw; EditorUtility.SetDirty(st);
            }
            else if (a[0] == "flag") { sb.AppendLine("флажок «Старт»: " + st.transform.position.ToString("F2") + " → " + P(a, 1).ToString("F2")); Undo.RecordObject(st.transform, "bake start"); st.transform.position = P(a, 1); }
            else if (a[0] == "rock")
            {
                int i = int.Parse(a[8]) - 1; var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Length], root);
                go.name = "камень-зацеп (дорожка от старта) " + (i + 1); go.transform.SetPositionAndRotation(P(a, 1), Quaternion.Euler(P(a, 4))); go.transform.localScale = Vector3.one * float.Parse(a[7], CultureInfo.InvariantCulture);
                Undo.RegisterCreatedObjectUndo(go, "bake start"); rocks++;
            }
        }
        EditorSceneManager.MarkSceneDirty(sc); bool saved = EditorSceneManager.SaveScene(sc);
        sb.AppendLine("камней в дорожке: " + rocks + "; сцена сохранена: " + saved); return sb.ToString();
    }
}
