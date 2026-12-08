using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;

namespace FSO.Common.Input
{
    /// <summary>
    /// The synthetic input a test driver sets, and the text protocol that sets it (one command per line,
    /// reply "ok ..." or "err ..."). Thread-safe: the pipe thread writes, the game thread reads.
    /// Inactive until "enable"; switches itself off after <see cref="IdleSeconds"/> without commands,
    /// so a crashed driver cannot leave the game stuck with a held button.
    /// </summary>
    public class TestInputState
    {
        public const int IdleSeconds = 60;

        readonly object l = new object();
        readonly Func<DateTime> now;
        bool enabled;
        DateTime lastCmd = DateTime.MinValue;
        int mx, my, wheel;
        bool left, middle, right;
        readonly HashSet<Keys> keys = new HashSet<Keys>();

        public TestInputState(Func<DateTime> clock = null) { now = clock ?? (() => DateTime.UtcNow); }

        public bool Enabled
        {
            get
            {
                lock (l)
                {
                    if (enabled && (now() - lastCmd).TotalSeconds > IdleSeconds) Reset();
                    return enabled;
                }
            }
        }

        void Reset() { enabled = false; left = middle = right = false; keys.Clear(); wheel = 0; }

        /// <summary>Marks driver activity (any command, including game-control verbs handled elsewhere).</summary>
        public void Touch() { lock (l) lastCmd = now(); }

        /// <summary>The synthetic mouse, or null when not enabled.</summary>
        public MouseState? Mouse()
        {
            if (!Enabled) return null;
            lock (l)
                return new MouseState(mx, my, wheel, Btn(left), Btn(middle), Btn(right), ButtonState.Released, ButtonState.Released);
        }

        public KeyboardState? Keyboard()
        {
            if (!Enabled) return null;
            lock (l) return new KeyboardState(keys.ToArray());
        }

        static ButtonState Btn(bool b) => b ? ButtonState.Pressed : ButtonState.Released;

        /// <summary>Runs one input command. Unknown verbs return "err unknown command".</summary>
        public string Handle(string line)
        {
            var p = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) return "err empty command";
            try
            {
                lock (l)
                {
                    lastCmd = now();
                    switch (p[0])
                    {
                        case "ping": return "ok enabled=" + enabled;
                        case "enable": enabled = true; return "ok";
                        case "disable": Reset(); return "ok";
                        case "mouse": mx = Int(p, 1); my = Int(p, 2); return "ok";
                        case "down": SetBtn(Arg(p, 1), true); return "ok";
                        case "up": SetBtn(Arg(p, 1), false); return "ok";
                        case "wheel": wheel += Int(p, 1); return "ok";
                        case "keydown": keys.Add(ParseKey(Arg(p, 1))); return "ok";
                        case "keyup": keys.Remove(ParseKey(Arg(p, 1))); return "ok";
                        default: return "err unknown command";
                    }
                }
            }
            catch (FormatException e) { return "err " + e.Message; }
        }

        static string Arg(string[] p, int i) => i < p.Length ? p[i] : throw new FormatException("missing argument " + i + " for " + p[0]);
        static int Int(string[] p, int i) => int.TryParse(Arg(p, i), out var v) ? v : throw new FormatException("not a number: " + p[i]);

        void SetBtn(string b, bool v)
        {
            if (b == "l") left = v; else if (b == "r") right = v; else if (b == "m") middle = v;
            else throw new FormatException("button is l|r|m");
        }

        static Keys ParseKey(string n)
        {
            if (System.Enum.TryParse(n, true, out Keys k) && System.Enum.IsDefined(typeof(Keys), k)) return k;
            throw new FormatException("unknown key " + n);
        }
    }
}
