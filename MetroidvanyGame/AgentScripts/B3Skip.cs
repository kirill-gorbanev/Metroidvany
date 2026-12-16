using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using Fortress.Platformer;
// Только в Play: подаёт нажатия через InputSystem и читает, идёт ли показ. Сцену не трогает.
public static class B3Skip
{
    static string S() => "intro=" + PfOpening.Playing + " ready=" + PfOpening.Ready + " пауза=" + PfPause.Paused;
    public static string PauseOn() { if (!Application.isPlaying) return "не в Play"; typeof(PfPause).GetMethod("Pause", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Object.FindAnyObjectByType<PfPause>(), null); return S(); }
    public static string State() => Application.isPlaying ? S() : "не в Play";
    public static string Click() { if (!Application.isPlaying) return "не в Play"; InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left, true)); return "ЛКМ нажата | " + S(); }
    public static string ClickUp() { if (!Application.isPlaying) return "не в Play"; InputSystem.QueueStateEvent(Mouse.current, new MouseState()); return "ЛКМ отпущена | " + S(); }
    public static string Space() { if (!Application.isPlaying) return "не в Play"; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space)); return "пробел нажат | " + S(); }
    public static string Esc() { if (!Application.isPlaying) return "не в Play"; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Escape)); return "Esc нажат | " + S(); }
    public static string KeysUp() { if (!Application.isPlaying) return "не в Play"; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); return "клавиши отпущены | " + S(); }
}
