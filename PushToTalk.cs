using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoTalkLoL
{
    internal sealed class PushToTalk
    {
        private const uint KeyboardInput = 1;
        private const uint ExtendedKey = 0x0001;
        private const uint KeyUp = 0x0002;
        private const uint ScanCode = 0x0008;
        private static readonly int InputSize = Marshal.SizeOf(typeof(Input));
        private IntPtr lastWindow;
        private uint lastProcess;
        private bool lastWindowWasLeague;
        private KeyboardEvent held;

        public bool IsHeld { get; private set; }

        public static bool IsSupported(Keys key)
        {
            return (key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9)
                || (key >= Keys.NumPad0 && key <= Keys.NumPad9) || (key >= Keys.F1 && key <= Keys.F24)
                || (key >= Keys.Multiply && key <= Keys.Divide) || (key >= Keys.Prior && key <= Keys.Down)
                || (key >= Keys.OemSemicolon && key <= Keys.Oemtilde)
                || (key >= Keys.OemOpenBrackets && key <= Keys.OemBackslash)
                || key == Keys.Space || key == Keys.Tab || key == Keys.Enter || key == Keys.Back
                || key == Keys.Insert || key == Keys.Delete;
        }

        public IntPtr GetTarget(IntPtr testWindow)
        {
            IntPtr window = GetForegroundWindow();
            if (testWindow != IntPtr.Zero) return window == testWindow ? window : IntPtr.Zero;
            if (window == IntPtr.Zero) return IntPtr.Zero;

            uint processId;
            GetWindowThreadProcessId(window, out processId);
            if (window != lastWindow || processId != lastProcess)
            {
                lastWindow = window;
                lastProcess = processId;
                lastWindowWasLeague = IsLeague(processId);
            }
            return lastWindowWasLeague ? window : IntPtr.Zero;
        }

        public bool Press(Keys key, IntPtr target)
        {
            if (IsHeld || target == IntPtr.Zero || IsDown(key)
                || IsDown(Keys.ShiftKey) || IsDown(Keys.ControlKey) || IsDown(Keys.Menu)
                || IsDown(Keys.LWin) || IsDown(Keys.RWin)) return false;

            uint processId;
            uint thread = GetWindowThreadProcessId(target, out processId);
            uint scanCode = MapVirtualKeyEx((uint)key, 4, GetKeyboardLayout(thread));
            KeyboardEvent entry = new KeyboardEvent();
            if (scanCode == 0)
            {
                entry.VirtualKey = (ushort)key;
            }
            else
            {
                entry.ScanCode = (ushort)(scanCode & 0xff);
                entry.Flags = ScanCode;
                if ((scanCode & 0xff00) == 0xe000) entry.Flags |= ExtendedKey;
            }
            if (GetForegroundWindow() != target) return false;
            Send(entry);
            held = entry;
            IsHeld = true;
            return true;
        }

        public void Release()
        {
            if (!IsHeld) return;
            KeyboardEvent entry = held;
            entry.Flags |= KeyUp;
            Send(entry);
            IsHeld = false;
        }

        private static bool IsLeague(uint processId)
        {
            if (processId == 0) return false;
            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    string name = process.ProcessName;
                    return string.Equals(name, "League of Legends", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(name, "LeagueClientUx", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (Win32Exception) { return false; }
        }

        private static bool IsDown(Keys key) { return (GetAsyncKeyState((int)key) & 0x8000) != 0; }

        private static void Send(KeyboardEvent entry)
        {
            Input input = new Input();
            input.Type = KeyboardInput;
            input.Data.Keyboard = entry;
            if (SendInput(1, ref input, InputSize) != 1)
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Input { public uint Type; public InputData Data; }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputData
        {
            [FieldOffset(0)] public KeyboardEvent Keyboard;
            [FieldOffset(0)] public MouseEvent Mouse;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardEvent
        {
            public ushort VirtualKey, ScanCode;
            public uint Flags, Time;
            public UIntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseEvent
        {
            public int X, Y;
            public uint MouseData, Flags, Time;
            public UIntPtr ExtraInfo;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] private static extern uint MapVirtualKeyEx(uint value, uint mapType, IntPtr layout);
        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, ref Input input, int size);

    }
}
