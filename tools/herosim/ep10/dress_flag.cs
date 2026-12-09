if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
foreach (var n in new[]{"Флаг не взят","Флаг был","Флаг горит"}) UnityEditor.AssetDatabase.DeleteAsset("Assets/Location/Mountain/Materials/"+n+".mat");
Fortress.EditorTools.MountainBuilder.DressFlagPrefab(); return "ok";
