using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace AutoTalkLoL
{
    internal sealed class Microphone : IDisposable
    {
        private const uint DefaultDevice = uint.MaxValue;
        private const int BufferCount = 8;
        private const int BufferBytes = VoiceGate.FrameSamples * sizeof(short);
        private const int DoneFlag = 1;

        private static readonly int HeaderSize = Marshal.SizeOf(typeof(WaveHeader));
        private static readonly int FlagsOffset = Marshal.OffsetOf(typeof(WaveHeader), "Flags").ToInt32();
        private static readonly int RecordedOffset = Marshal.OffsetOf(typeof(WaveHeader), "RecordedBytes").ToInt32();

        private readonly Buffer[] buffers = new Buffer[BufferCount];
        private readonly short[] samples = new short[VoiceGate.FrameSamples];
        private IntPtr handle;
        private int nextBuffer;

        public sealed class Device
        {
            public readonly uint Id;
            public readonly string Name;

            public Device(uint id, string name) { Id = id; Name = name; }
            public override string ToString() { return Name; }
        }

        public static List<Device> ListDevices()
        {
            List<Device> devices = new List<Device>();
            devices.Add(new Device(DefaultDevice, Program.Text("Windows default", "Padrão do Windows")));
            uint count = waveInGetNumDevs();
            uint size = (uint)Marshal.SizeOf(typeof(WaveInCaps));
            for (uint i = 0; i < count; i++)
            {
                WaveInCaps caps;
                if (waveInGetDevCapsW(new UIntPtr(i), out caps, size) == 0)
                    devices.Add(new Device(i, caps.Name));
            }
            return devices;
        }

        public Microphone(Device device)
        {
            WaveFormat format = new WaveFormat();
            format.Tag = 1;
            format.Channels = 1;
            format.SamplesPerSecond = VoiceGate.SampleRate;
            format.AverageBytesPerSecond = VoiceGate.SampleRate * sizeof(short);
            format.BlockAlign = sizeof(short);
            format.BitsPerSample = 16;
            try
            {
                IntPtr opened;
                Check(waveInOpen(out opened, device.Id, ref format, IntPtr.Zero, IntPtr.Zero, 0));
                handle = opened;
                for (int i = 0; i < buffers.Length; i++)
                {
                    Buffer buffer = new Buffer();
                    buffers[i] = buffer;
                    buffer.Data = Marshal.AllocHGlobal(BufferBytes);
                    buffer.Header = Marshal.AllocHGlobal(HeaderSize);
                    WaveHeader header = new WaveHeader();
                    header.Data = buffer.Data;
                    header.BufferLength = BufferBytes;
                    Marshal.StructureToPtr(header, buffer.Header, false);
                    Check(waveInPrepareHeader(handle, buffer.Header, HeaderSize));
                    buffer.Prepared = true;
                    Check(waveInAddBuffer(handle, buffer.Header, HeaderSize));
                }
                Check(waveInStart(handle));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int ReadFrames(Action<short[]> consume)
        {
            int frames = 0;
            for (int i = 0; i < buffers.Length; i++)
            {
                Buffer buffer = buffers[nextBuffer];
                if ((Marshal.ReadInt32(buffer.Header, FlagsOffset) & DoneFlag) == 0) break;
                if (Marshal.ReadInt32(buffer.Header, RecordedOffset) == BufferBytes)
                {
                    Marshal.Copy(buffer.Data, samples, 0, samples.Length);
                    consume(samples);
                    frames++;
                }
                Check(waveInAddBuffer(handle, buffer.Header, HeaderSize));
                nextBuffer = (nextBuffer + 1) % buffers.Length;
            }
            return frames;
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) waveInReset(handle);
            foreach (Buffer buffer in buffers)
            {
                if (buffer == null) continue;
                if (buffer.Prepared && waveInUnprepareHeader(handle, buffer.Header, HeaderSize) != 0)
                    continue; // O driver ainda possui esta memória.
                Marshal.FreeHGlobal(buffer.Header);
                Marshal.FreeHGlobal(buffer.Data);
            }
            if (handle != IntPtr.Zero) waveInClose(handle);
            handle = IntPtr.Zero;
            Array.Clear(buffers, 0, buffers.Length);
        }

        private static void Check(uint result)
        {
            if (result == 0) return;
            StringBuilder message = new StringBuilder(180);
            waveInGetErrorTextW(result, message, (uint)message.Capacity);
            string details = message.Length == 0 ? result.ToString() : message.ToString();
            throw new InvalidOperationException(Program.Text("Microphone error", "Falha no microfone") + " (" + details + ").");
        }

        private sealed class Buffer
        {
            public IntPtr Header;
            public IntPtr Data;
            public bool Prepared;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        private struct WaveFormat
        {
            public ushort Tag, Channels;
            public uint SamplesPerSecond, AverageBytesPerSecond;
            public ushort BlockAlign, BitsPerSample, ExtraSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHeader
        {
            public IntPtr Data;
            public uint BufferLength, RecordedBytes;
            public UIntPtr User;
            public uint Flags, Loops;
            public IntPtr Next;
            public UIntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WaveInCaps
        {
            public ushort Manufacturer, Product;
            public uint DriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public uint Formats;
            public ushort Channels, Reserved;
        }

        [DllImport("winmm.dll")] private static extern uint waveInGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint waveInGetDevCapsW(UIntPtr device, out WaveInCaps caps, uint size);
        [DllImport("winmm.dll")] private static extern uint waveInOpen(out IntPtr input, uint device, ref WaveFormat format, IntPtr callback, IntPtr context, uint flags);
        [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(IntPtr input, IntPtr header, int size);
        [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(IntPtr input, IntPtr header, int size);
        [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(IntPtr input, IntPtr header, int size);
        [DllImport("winmm.dll")] private static extern uint waveInStart(IntPtr input);
        [DllImport("winmm.dll")] private static extern uint waveInReset(IntPtr input);
        [DllImport("winmm.dll")] private static extern uint waveInClose(IntPtr input);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint waveInGetErrorTextW(uint error, StringBuilder text, uint size);
    }
}
