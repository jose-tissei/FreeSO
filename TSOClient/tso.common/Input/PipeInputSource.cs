using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using Microsoft.Xna.Framework.Input;

namespace FSO.Common.Input
{
    /// <summary>
    /// Test input over the per-user named pipe "simitone-test" (the protocol simtool speaks). Only created when the
    /// game runs with -testhook; without it no pipe exists. Extra verbs (game control: list Sims, queue
    /// interactions...) are added by the host with <see cref="AddCommands"/> and run however the host chooses.
    /// </summary>
    public sealed class PipeInputSource : IInputSource
    {
        public const string PipeName = "simitone-test";

        public readonly TestInputState State;
        readonly List<(ISet<string> verbs, Func<string[], string> run)> extra = new List<(ISet<string>, Func<string[], string>)>();
        readonly List<Action> perFrame = new List<Action>();
        long activeUntilTicks;
        volatile bool focused;
        /// <summary>The physical mouse; replaced in tests.</summary>
        public Func<MouseState> RealMouse = Mouse.GetState;
        /// <summary>
        /// Whether the game window really is the one in front. The host should set this: MonoGame's own flag stays true
        /// for a window that opened behind the others.
        /// </summary>
        public Func<bool> HasFocus;
        Thread server;

        readonly string pipeName;

        public PipeInputSource(TestInputState state = null, string pipeName = PipeName)
        {
            State = state ?? new TestInputState();
            this.pipeName = pipeName;
        }

        /// <summary>
        /// Registers extra verbs. <paramref name="run"/> is called on the pipe thread; <paramref name="onFrame"/> once per
        /// frame on the game thread (where a host should execute anything that touches the game).
        /// </summary>
        public void AddCommands(ISet<string> verbs, Func<string[], string> run, Action onFrame = null)
        {
            lock (extra) extra.Add((verbs, run));
            if (onFrame != null) lock (perFrame) perFrame.Add(onFrame);
        }

        /// <summary>Starts the pipe server thread (once).</summary>
        public void Start()
        {
            if (server != null) return;
            server = new Thread(Serve) { IsBackground = true, Name = "PipeInputSource" };
            server.Start();
        }

        /// <summary>Handles one line: input verbs go to <see cref="State"/>, registered verbs to their handler.</summary>
        public string Handle(string line)
        {
            var p = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length > 0)
            {
                Func<string[], string> run = null;
                lock (extra) foreach (var e in extra) if (e.verbs.Contains(p[0])) { run = e.run; break; }
                if (run != null)
                {
                    State.Touch();
                    // game-control verbs need frames while the window is in the background, without taking the mouse
                    Interlocked.Exchange(ref activeUntilTicks, DateTime.UtcNow.AddSeconds(8).Ticks);
                    try { return run(p); } catch (Exception e) { return "err " + e.Message; }
                }
            }
            return State.Handle(line);
        }

        public void Poll()
        {
            Action[] actions;
            lock (perFrame) actions = perFrame.ToArray();
            foreach (var a in actions) a();
        }

        public MouseState GetMouse() => State.Mouse() ?? (focused ? RealMouse() : WithoutButtons(RealMouse()));
        public KeyboardState GetKeyboard() => State.Keyboard() ?? (focused ? Keyboard.GetState() : new KeyboardState());

        // MonoGame reports the buttons held anywhere on the desktop. A test game is kept "active" while the player works in
        // other windows, so while it does not have the focus their clicks must not reach it.
        static MouseState WithoutButtons(MouseState m) => new MouseState(m.X, m.Y, m.ScrollWheelValue, ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

        public bool IsActive(bool windowActive)
        {
            focused = HasFocus?.Invoke() ?? windowActive;
            return windowActive || State.Enabled || DateTime.UtcNow.Ticks < Interlocked.Read(ref activeUntilTicks);
        }

        void Serve()
        {
            while (true)
            {
                try
                {
                    // CurrentUserOnly: other users on the machine cannot connect
                    using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly))
                    {
                        pipe.WaitForConnection();
                        using (var r = new StreamReader(pipe))
                        using (var w = new StreamWriter(pipe) { AutoFlush = true })
                        {
                            string line;
                            while ((line = r.ReadLine()) != null) w.WriteLine(Handle(line));
                        }
                    }
                }
                // client went away mid-reply, or another game instance owns the pipe name: retry, never crash the game
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Thread.Sleep(200); }
            }
        }
    }
}
