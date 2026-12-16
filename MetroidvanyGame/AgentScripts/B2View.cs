using UnityEditor;
using UnityEngine;

public static class B2View
{
    // вид редактора: точка, поворот (углы), размер
    public static string Look(float x, float y, float z, float pitch, float yaw, float size, bool ortho)
    {
        var sv = SceneView.lastActiveSceneView; if (sv == null) sv = EditorWindow.GetWindow<SceneView>();
        sv.orthographic = ortho; sv.LookAt(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0f), size, ortho, true); sv.Repaint();
        return "ok";
    }
}
