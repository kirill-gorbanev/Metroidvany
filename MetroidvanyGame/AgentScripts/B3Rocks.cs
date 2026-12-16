using System.Linq; using System.Text; using UnityEngine;
public static class B3Rocks
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play"; var tr = Terrain.activeTerrain; var root = GameObject.Find("Гора: камни-зацепы").transform; var sb = new StringBuilder();
        sb.AppendLine("всего потомков " + root.GetComponentsInChildren<Transform>().Length + ", прямых " + root.childCount);
        foreach (Transform t in root.GetComponentsInChildren<Transform>().Where(x => x.name.Contains("дорожка")))
        {
            var r = t.GetComponentInChildren<Renderer>(); var c = t.GetComponentInChildren<Collider>(); float g = tr.SampleHeight(t.position) + tr.transform.position.y;
            sb.AppendLine(t.name + " поз " + t.position.ToString("F2") + " над землёй (центр) " + (t.position.y - g).ToString("F2") + " масштаб " + t.lossyScale.ToString("F2") + " границы " + (r ? r.bounds.size.ToString("F2") + " верх над землёй " + (r.bounds.max.y - g).ToString("F2") + " рендер вкл=" + r.enabled : "нет рендера") + " колл " + (c ? c.GetType().Name : "нет") + " акт=" + t.gameObject.activeInHierarchy);
        }
        return sb.ToString();
    }
}
