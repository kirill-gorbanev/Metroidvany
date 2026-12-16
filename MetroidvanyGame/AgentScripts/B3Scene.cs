using System.Linq; using UnityEngine; using UnityEditor.SceneManagement; using Fortress.Platformer;
public static class B3Scene
{
    public static string Run()
    {
        var sc = EditorSceneManager.GetActiveScene(); var hero = GameObject.Find("HeroArm2"); var rocks = GameObject.Find("Гора: камни-зацепы"); var shop = Object.FindAnyObjectByType<PfBodyShop>();
        return "isPlaying=" + Application.isPlaying + " сцена " + sc.path + " изменена и не сохранена=" + sc.isDirty + " корней " + sc.rootCount + " | робот " + (hero ? hero.transform.position.ToString("F2") : "НЕТ") + " | камней " + (rocks ? rocks.transform.childCount.ToString() : "НЕТ") + " | приёмная " + (shop ? shop.transform.position.ToString("F1") + " детей " + shop.transform.childCount : "НЕТ") + " | лишние объекты: " + string.Join(", ", sc.GetRootGameObjects().Where(g => g.name.StartsWith("B3") || g.name.Contains("(Clone)")).Select(g => g.name));
    }
}
