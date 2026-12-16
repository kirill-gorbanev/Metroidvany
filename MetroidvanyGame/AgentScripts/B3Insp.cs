using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
public static class B3Insp
{
    public static string Run()
    {
        var sb = new StringBuilder("isPlaying=" + Application.isPlaying + "\n");
        var sills = GameObject.Find("Гора: пороги ленты");
        if (sills) foreach (Transform s in sills.transform) { var r = s.GetComponentInChildren<Renderer>(); sb.AppendLine("порог «" + s.name + "» поз " + s.position.ToString("F2") + " масштаб плиты " + r.transform.lossyScale.ToString("F3") + " границы " + r.bounds.size.ToString("F2") + " сетка " + r.GetComponent<MeshFilter>().sharedMesh.name + " размер сетки " + r.GetComponent<MeshFilter>().sharedMesh.bounds.size.ToString("F2")); }
        foreach (var b in Object.FindObjectsByType<PfBelt>(FindObjectsInactive.Include).OrderBy(x => x.name))
        { var rs = b.GetComponentsInChildren<Renderer>(true); var first = rs.FirstOrDefault(); sb.AppendLine(b.name + " поз " + b.transform.position.ToString("F2") + " длина " + b.Length.ToString("F2") + " звеньев " + rs.Length + " активных " + rs.Count(r => r.gameObject.activeInHierarchy) + (first ? " масштаб звена " + first.transform.lossyScale.ToString("F3") + " границы звена " + first.bounds.size.ToString("F2") : "")); }
        var shop = Object.FindAnyObjectByType<PfBodyShop>(); foreach (var r in shop.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("пол")).Take(2)) sb.AppendLine("плита пола: " + r.name + " сетка " + r.GetComponent<MeshFilter>().sharedMesh.name + " размер сетки " + r.GetComponent<MeshFilter>().sharedMesh.bounds.size.ToString("F2") + " центр сетки " + r.GetComponent<MeshFilter>().sharedMesh.bounds.center.ToString("F2") + " масштаб " + r.transform.lossyScale.ToString("F2"));
        return sb.ToString();
    }
}
