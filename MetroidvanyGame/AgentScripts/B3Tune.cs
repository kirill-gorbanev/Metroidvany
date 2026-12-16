using UnityEditor; using UnityEngine; using Fortress.Platformer;
public static class B3Tune
{
    public static string Rocks()
    {
        if (Application.isPlaying) return "в Play — не трогаю";
        var a = AssetDatabase.LoadAssetAtPath<PfTuning>("Assets/Resources/PfTuning.asset"); if (!a) return "нет PfTuning.asset";
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (var g in AssetDatabase.FindAssets("GrabRock_ t:Prefab", new[] { "Assets/Location/Mountain/Prefabs" })) list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)));
        a.grabRockPrefabs = list.ToArray(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
        return "префабов камня: " + list.Count + " | startSlopeLeft=" + a.startSlopeLeft + " startGap=" + a.startGap;
    }
    public static string Make()
    {
        if (Application.isPlaying) return "в Play — не создаю";
        const string p = "Assets/Resources/PfTuning.asset";
        var a = AssetDatabase.LoadAssetAtPath<PfTuning>(p);
        if (a) return "уже есть: startSlopeLeft=" + a.startSlopeLeft;
        a = ScriptableObject.CreateInstance<PfTuning>(); AssetDatabase.CreateAsset(a, p); AssetDatabase.SaveAssets();
        return "создан " + p + " startSlopeLeft=" + a.startSlopeLeft;
    }
}
