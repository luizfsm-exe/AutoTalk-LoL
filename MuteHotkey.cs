using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoTalkLoL
{
    internal sealed class MuteHotkey : NativeWindow, IDisposable
    {
        private const int HotkeyMessage = 0x0312;
        private const uint NoRepeat = 0x4000;

        private readonly Action onPressed;
        private int registration;

        public Keys Shortcut { get; private set; }

        public MuteHotkey(Action onPressed)
        {
            this.onPressed = onPressed;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE
        }

        public static bool IsSupported(Keys shortcut)
        {
            return shortcut != Keys.F12 && PushToTalk.IsSupported(shortcut);
        }

        public bool TrySet(Keys shortcut)
        {
            if (shortcut == Shortcut) return true;
            if (shortcut == Keys.None)
            {
                Unregister();
                return true;
            }
            if (!IsSupported(shortcut)) return false;

            // Keep the old shortcut registered if Windows rejects the replacement.
            int next = registration == 1 ? 2 : 1;
            if (!RegisterHotKey(Handle, next, NoRepeat, (uint)shortcut)) return false;
            Unregister();
            registration = next;
            Shortcut = shortcut;
            return true;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == HotkeyMessage && registration != 0 && message.WParam.ToInt32() == registration)
                onPressed();
            else base.WndProc(ref message);
        }

        private void Unregister()
        {
            if (registration != 0) UnregisterHotKey(Handle, registration);
            registration = 0;
            Shortcut = Keys.None;
        }

        public void Dispose()
        {
            Unregister();
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
