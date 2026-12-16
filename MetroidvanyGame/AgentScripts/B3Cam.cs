using System.Collections.Generic; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.InputSystem; using Fortress.Hero.Arm2; using UnityEngine.InputSystem.LowLevel;
// Только чтение, только в Play: покадровая запись камеры героя и тела на несколько секунд. Ничего не меняет, объект-самописец скрыт и не сохраняется.
public class B3CamRec : MonoBehaviour
{
    public struct S { public float t, dt, bodyYaw, camYaw, pitch, dist, raiseT, mouse; public Vector3 body, cam, focus; public Quaternion rot; }
    public static List<S> log = new List<S>(); public static float until;
    static FieldInfo fRaiseT = typeof(Arm2Camera).GetField("raiseTarget", BindingFlags.NonPublic | BindingFlags.Instance);
    public static bool inject, rmb; Vector2 last; bool have;
    void Update()
    {
        if (!inject || Mouse.current == null) return;
        float a = Time.unscaledTime * 6.283f * 0.8f; Vector2 p = new Vector2(Screen.width * 0.5f + Mathf.Cos(a) * 220f, Screen.height * 0.5f + Mathf.Sin(a) * 160f);
        InputSystem.QueueStateEvent(Mouse.current, (rmb ? new MouseState { position = p, delta = have ? p - last : Vector2.zero }.WithButton(MouseButton.Right, true) : new MouseState { position = p, delta = have ? p - last : Vector2.zero })); last = p; have = true;
    }
    void LateUpdate()
    {
        if (Time.unscaledTime > until) { System.IO.File.WriteAllText("Temp/b3cam.txt", B3Cam.Read()); Destroy(gameObject); return; }
        var h = Arm2Hero.Live; if (!h || !h.body || !h.cam) return; var c = h.cam;
        log.Add(new S { t = Time.time, dt = Time.deltaTime, body = h.body.transform.position, bodyYaw = h.body.Yaw(0f), camYaw = c.yaw, pitch = c.PitchNow, dist = c.DistanceNow, raiseT = (float)fRaiseT.GetValue(c), cam = c.transform.position, rot = c.transform.rotation, focus = c.Focus, mouse = Mouse.current != null ? Mouse.current.delta.ReadValue().magnitude : 0f });
    }
}
public static class B3Cam
{
    public static string StartMouse() { B3CamRec.inject = true; B3CamRec.rmb = false; return Start(); }
    public static string StartRmb() { B3CamRec.inject = true; B3CamRec.rmb = true; return Start(); }
    public static string Start()
    {
        if (!Application.isPlaying) return "не в Play"; if (!Arm2Hero.Live || !Arm2Hero.Live.body) return "героя ещё нет";
        B3CamRec.log.Clear(); B3CamRec.until = Time.unscaledTime + 8f; System.IO.File.Delete("Temp/b3cam.txt");
        var go = new GameObject("B3CamRec") { hideFlags = HideFlags.HideAndDontSave }; go.AddComponent<B3CamRec>();
        return "запись 8 с";
    }
    public static string Read()
    {
        var L = B3CamRec.log; if (L.Count < 3) return "кадров " + L.Count;
        var sb = new StringBuilder(); float bodyMove = 0, maxBodyV = 0, maxRot = 0, maxCamV = 0, mouse = 0, pMin = 999, pMax = -999, dMin = 999, dMax = -999, yMin = 999, yMax = -999; int spikes = 0, raiseChanges = 0;
        var steps = new List<float>();
        for (int i = 1; i < L.Count; i++)
        {
            var a = L[i - 1]; var b = L[i]; float dt = Mathf.Max(b.dt, 1e-4f);
            float bv = (b.body - a.body).magnitude / dt, rot = Quaternion.Angle(a.rot, b.rot) / dt, cv = (b.cam - a.cam).magnitude / dt;
            bodyMove += (b.body - a.body).magnitude; maxBodyV = Mathf.Max(maxBodyV, bv); maxRot = Mathf.Max(maxRot, rot); maxCamV = Mathf.Max(maxCamV, cv); mouse += b.mouse; steps.Add(rot);
            pMin = Mathf.Min(pMin, b.pitch); pMax = Mathf.Max(pMax, b.pitch); dMin = Mathf.Min(dMin, b.dist); dMax = Mathf.Max(dMax, b.dist); yMin = Mathf.Min(yMin, b.camYaw); yMax = Mathf.Max(yMax, b.camYaw);
            if (Mathf.Abs(b.raiseT - a.raiseT) > 0.01f) raiseChanges++;
        }
        // рывок: смена угловой скорости камеры между соседними кадрами
        float maxJerk = 0; for (int i = 1; i < steps.Count; i++) { float j = Mathf.Abs(steps[i] - steps[i - 1]); maxJerk = Mathf.Max(maxJerk, j); if (j > 15f) spikes++; }
        sb.AppendLine($"кадров {L.Count} за {L[L.Count - 1].t - L[0].t:F1} с; мышь, сумма сдвигов {mouse:F0} px; тело: путь {bodyMove:F3} м, наиб. скорость {maxBodyV:F2} м/с, курс {L[0].bodyYaw:F1}→{L[L.Count - 1].bodyYaw:F1}°");
        sb.AppendLine($"камера: наиб. угловая скорость {maxRot:F1} °/с, наиб. скорость {maxCamV:F2} м/с, наиб. скачок угловой скорости между кадрами {maxJerk:F1} °/с, скачков больше 15 °/с: {spikes}");
        sb.AppendLine($"курс камеры {yMin:F1}…{yMax:F1}°, наклон {pMin:F1}…{pMax:F1}°, дальность {dMin:F2}…{dMax:F2} м, смен цели подъёма {raiseChanges}");
        int n = 0; for (int i = 1; i < L.Count && n < 14; i++) { float r = Quaternion.Angle(L[i - 1].rot, L[i].rot) / Mathf.Max(L[i].dt, 1e-4f); float rp = Quaternion.Angle(L[Mathf.Max(0, i - 2)].rot, L[i - 1].rot) / Mathf.Max(L[i - 1].dt, 1e-4f); if (Mathf.Abs(r - rp) > maxJerk * 0.5f && maxJerk > 5f) { var b = L[i]; var a = L[i - 1]; sb.AppendLine($"  t={b.t:F2} dt={b.dt * 1000:F0}мс поворот {r:F0}°/с: курс тела {a.bodyYaw:F2}→{b.bodyYaw:F2}, наклон {a.pitch:F2}→{b.pitch:F2}, цель подъёма {a.raiseT:F0}→{b.raiseT:F0}, дальность {a.dist:F2}→{b.dist:F2}, тело сдвиг {(b.body - a.body).magnitude * 1000:F1} мм"); n++; } }
        return sb.ToString();
    }
}
