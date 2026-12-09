if (UnityEditor.EditorApplication.isPlaying) return "playing — не трогаю";
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.isDirty) return "сцена не сохранена: " + s.path;
return Fortress.EditorTools.PlatformLabBuilder.Build();
