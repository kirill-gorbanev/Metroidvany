using System.Linq; using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
public static class B3Belt
{
    public static string Read()
    {
        if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; if (!h || !h.body) return "героя нет"; if (PfBelt.All.Count == 0) return "ленты нет";
        Vector3 p = h.body.Rb.position; var shop = Object.FindAnyObjectByType<PfBodyShop>(); Vector3 l = shop.transform.InverseTransformPoint(p); var c = PfClimber.Live;
        var on = PfBelt.All.OrderBy(b => (b.transform.position - p).sqrMagnitude).First();
        return "t=" + Time.time.ToString("F1") + " участков " + PfBelt.All.Count + ", ближайший «" + on.name + "» скорость " + on.Speed.ToString("F2") + " | тело " + p.ToString("F2") + " скорость " + h.body.Rb.linearVelocity.magnitude.ToString("F2") + " | в осях дома " + l.ToString("F2") + " | альпинист на спине=" + (c && c.Hooked) + " сидит=" + (c && c.Seated) + " сдано=" + PfBodyShop.Deliveries + " дверь открыта=" + PfOpening.DoorOpen;
    }
    public static string Hook() { if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; var c = PfClimber.Live; PfRobotBreak.Ignore(3f); h.PlaceAtStart(c.Center + new Vector3(0f, 0.4f, -0.9f), Quaternion.identity); Physics.SyncTransforms(); return "у альпиниста, Hook=" + c.Hook(); }
    // с альпинистом на спине — на верхний край ленты у камней (перенос вместе с грузом, как в отладке сборки)
    public static string ToBeltTop()
    {
        if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; var c = PfClimber.Live; var top = PfBelt.All.OrderByDescending(b => b.transform.position.y).Skip(1).FirstOrDefault(); if (!top) return "ленты нет";
        Vector3 p = top.transform.position + top.transform.up * 0.25f; PfRobotBreak.Ignore(3f);
        c.TeleportWith(() => h.PlaceAtStart(p, Quaternion.LookRotation(-new Vector3(top.Dir.x, 0, top.Dir.z)))); return "с грузом на ленте у камней " + p.ToString("F2") + " сидит=" + c.Seated;
    }
}
