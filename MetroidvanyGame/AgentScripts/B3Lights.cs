using System.Linq; using System.Text; using UnityEngine;
public static class B3Lights
{
    public static string Run()
    {
        var sb = new StringBuilder("isPlaying=" + Application.isPlaying + "\n");
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            string path = l.name; for (var t = l.transform.parent; t; t = t.parent) path = t.name + "/" + path;
            sb.AppendLine(path + " | " + l.type + " вкл=" + (l.enabled && l.gameObject.activeInHierarchy) + " поз " + l.transform.position.ToString("F1") + " дальность " + l.range.ToString("F1") + " сила " + l.intensity.ToString("F0") + " цвет " + ColorUtility.ToHtmlStringRGB(l.color) + " hideFlags=" + l.gameObject.hideFlags + " комп: " + string.Join(",", l.GetComponents<Component>().Select(c => c.GetType().Name)));
        }
        return sb.ToString();
    }
}
