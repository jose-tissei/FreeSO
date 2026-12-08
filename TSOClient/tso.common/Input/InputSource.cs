using Microsoft.Xna.Framework.Input;

namespace FSO.Common.Input
{
    /// <summary>
    /// Where the game reads mouse, keyboard and window focus from. The game loop (GameScreen, UILayer) asks
    /// <see cref="Current"/> instead of MonoGame directly, so a test driver can supply input without patching.
    /// Default is the real devices; Simitone installs <see cref="PipeInputSource"/> only with -testhook.
    /// </summary>
    public interface IInputSource
    {
        /// <summary>Called once per frame on the game thread, before input is read.</summary>
        void Poll();
        MouseState GetMouse();
        KeyboardState GetKeyboard();
        /// <summary>Whether the game should treat its window as focused; <paramref name="windowActive"/> is the real state.</summary>
        bool IsActive(bool windowActive);
    }

    public static class InputSource
    {
        public static IInputSource Current { get; set; } = RealInputSource.Instance;
    }

    public sealed class RealInputSource : IInputSource
    {
        public static readonly RealInputSource Instance = new RealInputSource();
        RealInputSource() { }
        public void Poll() { }
        public MouseState GetMouse() => Mouse.GetState();
        public KeyboardState GetKeyboard() => Keyboard.GetState();
        public bool IsActive(bool windowActive) => windowActive;
    }
}
