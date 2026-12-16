using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
// Только в Play: пробные шары (временные, уничтожаются) катятся в фасад снаружи. Прошёл шар сквозь стену или нет.
public static class B3Push
{
    static readonly float[] Xs = { -2.4f, -0.8f, 0.8f, 2.4f };
    public static string Side() { return Launch(true); }
    public static string Go() { return Launch(false); }
    static string Launch(bool side)
    {
        if (!Application.isPlaying) return "не в Play"; var s = Object.FindAnyObjectByType<PfBodyShop>().transform;
        foreach (var old in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include).Where(r => r.name.StartsWith("B3Ball"))) Object.Destroy(old.gameObject);
        foreach (float x in Xs)
        {
            var go = new GameObject("B3Ball " + x); go.transform.position = s.TransformPoint(side ? new Vector3(x < 0 ? -4.2f : 4.2f, 0.45f, x * 0.4f) : new Vector3(x, 0.45f, 2.6f));
            var c = go.AddComponent<SphereCollider>(); c.radius = 0.15f; var rb = go.AddComponent<Rigidbody>(); rb.mass = 20f; rb.useGravity = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = s.TransformDirection(side ? (x < 0 ? Vector3.right : Vector3.left) : Vector3.back) * 1.2f; rb.linearDamping = 0f;
        }
        return "шары пущены";
    }
    public static string Read()
    {
        if (!Application.isPlaying) return "не в Play"; var s = Object.FindAnyObjectByType<PfBodyShop>().transform; var sb = new StringBuilder();
        foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include).Where(r => r.name.StartsWith("B3Ball")).OrderBy(r => r.name))
        { Vector3 l = s.InverseTransformPoint(rb.position); sb.AppendLine(rb.name + ": в осях дома x=" + l.x.ToString("F2") + " z=" + l.z.ToString("F2") + " " + (Mathf.Abs(l.x) < 2.9f && Mathf.Abs(l.z) < 1.3f ? "ВНУТРИ ДОМА (прошёл сквозь)" : "снаружи (остановлен)")); Object.Destroy(rb.gameObject); }
        return sb.ToString();
    }
}
