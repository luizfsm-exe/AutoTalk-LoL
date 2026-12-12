using System;
using System.Windows.Forms;

namespace AutoTalkLoL
{
    internal sealed class MuteHotkey
    {
        private const Keys SupportedModifiers = Keys.Control | Keys.Alt | Keys.Shift;
        private readonly Func<Keys, bool> isDown;
        private bool wasDown;

        public Keys Shortcut { get; private set; }

        public MuteHotkey(Func<Keys, bool> isDown)
        {
            this.isDown = isDown;
        }

        public static bool IsSupported(Keys shortcut)
        {
            return (shortcut & ~(Keys.KeyCode | SupportedModifiers)) == Keys.None
                && PushToTalk.IsSupported(shortcut & Keys.KeyCode);
        }

        public void Set(Keys shortcut)
        {
            Shortcut = shortcut;
            wasDown = shortcut != Keys.None && isDown(shortcut & Keys.KeyCode);
        }

        public bool Poll()
        {
            if (Shortcut == Keys.None) return false;
            bool down = isDown(Shortcut & Keys.KeyCode);
            bool pressed = down && !wasDown;
            wasDown = down;
            if (!pressed || isDown(Keys.LWin) || isDown(Keys.RWin)) return false;

            Keys modifiers = Keys.None;
            if (isDown(Keys.ControlKey)) modifiers |= Keys.Control;
            if (isDown(Keys.Menu)) modifiers |= Keys.Alt;
            if (isDown(Keys.ShiftKey)) modifiers |= Keys.Shift;
            return modifiers == (Shortcut & SupportedModifiers);
        }
    }
}
