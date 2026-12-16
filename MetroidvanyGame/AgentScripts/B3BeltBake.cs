using System.Linq; using System.Globalization; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Fortress.Platformer;
// Запись ленты в сцену (вне Play): участки по точкам из Temp/b3belt.txt, дорожка камней выключается. Перед записью файл сцены копируется снаружи.
public static class B3BeltBake
{
    public static string Apply()
    {
        if (Application.isPlaying) return "в Play — сцену не пишу"; if (!System.IO.File.Exists("Temp/b3belt.txt")) return "нет Temp/b3belt.txt";
        var sc = EditorSceneManager.GetActiveScene(); if (sc.path != "Assets/Scenes/Mountain01.unity") return "открыта другая сцена: " + sc.path;
        foreach (var old in Object.FindObjectsByType<PfBelt>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
        var pts = System.IO.File.ReadAllLines("Temp/b3belt.txt").Where(l => l.Trim().Length > 0).Select(l => l.Split(' ')).Select(a => new Vector3(float.Parse(a[0], CultureInfo.InvariantCulture), float.Parse(a[1], CultureInfo.InvariantCulture), float.Parse(a[2], CultureInfo.InvariantCulture))).ToArray();
        if (pts.Length != 5) return "точек " + pts.Length + ", нужно 5";
        var tune = AssetDatabase.LoadAssetAtPath<PfTuning>("Assets/Resources/PfTuning.asset"); var shop = Object.FindAnyObjectByType<PfBodyShop>(); var tile = shop.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("пол"));
        float dw = Mathf.Min(tune.beltWidth, 1.0f); string[] names = { "Гора: лента 1 (в дверях)", "Гора: лента 2 (съезд)", "Гора: лента 3 (площадка)", "Гора: лента 4 (к камням)" }; float total = 0f;
        for (int i = 0; i < 4; i++) { var b = PfBelt.Create(pts[i], pts[i + 1], i < 2 ? dw : tune.beltWidth, tile, names[i], i == 0, i == 3); Undo.RegisterCreatedObjectUndo(b.gameObject, "belt"); total += b.Length; }
        int off = 0; foreach (Transform t in GameObject.Find("Гора: камни-зацепы").transform) if (t.name.Contains("дорожка от старта") && t.gameObject.activeSelf) { Undo.RecordObject(t.gameObject, "belt"); t.gameObject.SetActive(false); off++; }
        PfBelt.All.Clear(); EditorSceneManager.MarkSceneDirty(sc); bool saved = EditorSceneManager.SaveScene(sc);
        return "лента в сцене: 4 участка, " + total.ToString("F1") + " м; камней дорожки выключено " + off + "; сцена сохранена: " + saved;
    }
}
