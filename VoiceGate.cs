using System;

namespace AutoTalkLoL
{
    internal sealed class VoiceGate
    {
        public const int SampleRate = 16000;
        public const int FrameDurationMs = 10;
        public const int FrameSamples = SampleRate * FrameDurationMs / 1000;
        private const double QuietFloor = -80;
        private const double Silence = -90;

        private double previousSample;
        private double highPass;
        private double lowPass;
        private double noiseFloor;
        private int calibrationFrames;
        private int voicedFrames;
        private int quietFrames;

        public double Level { get; private set; }
        public double Threshold { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsMuted { get; private set; }
        public bool IsCalibrating { get { return calibrationFrames > 0; } }

        public VoiceGate() { Reset(true); }

        public void Reset(bool calibrate)
        {
            previousSample = highPass = lowPass = 0;
            noiseFloor = QuietFloor;
            Level = Threshold = Silence;
            calibrationFrames = calibrate ? 35 : 0;
            ClearActivity();
        }

        public void ClearActivity()
        {
            voicedFrames = quietFrames = 0;
            IsOpen = false;
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            ClearActivity();
        }

        public void Process(short[] samples, int sensitivity, int releaseMs)
        {
            double fullEnergy = 0;
            double speechBandEnergy = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double sample = samples[i] / 32768.0;
                // Aproximadamente 180 Hz a 3,4 kHz para reduzir graves e ruídos agudos.
                highPass = 0.934 * (highPass + sample - previousSample);
                previousSample = sample;
                lowPass += 0.737 * (highPass - lowPass);
                fullEnergy += sample * sample;
                speechBandEnergy += lowPass * lowPass;
            }

            Level = Math.Max(Silence, 10 * Math.Log10(speechBandEnergy / samples.Length + 1e-9));
            double minimumLevel = -30 - sensitivity * 0.40;
            double noiseMargin = 13 - sensitivity * 0.08;
            // Um ambiente muito ruidoso ainda pode ser ajustado manualmente.
            Threshold = Math.Max(minimumLevel, Math.Min(minimumLevel + 14, noiseFloor + noiseMargin));
            if (IsCalibrating)
            {
                calibrationFrames--;
                UpdateNoiseFloor(0.055);
                return;
            }
            if (IsMuted) return;

            bool aboveThreshold = Level >= Threshold - (IsOpen ? 4 : 0);
            bool inSpeechBand = speechBandEnergy >= fullEnergy * 0.16;
            if (aboveThreshold && inSpeechBand)
            {
                quietFrames = 0;
                if (voicedFrames < 2) voicedFrames++;
                if (voicedFrames == 2) IsOpen = true;
                return;
            }

            voicedFrames = 0;
            if (IsOpen)
            {
                if (++quietFrames * FrameDurationMs >= releaseMs) ClearActivity();
            }
            else
            {
                UpdateNoiseFloor(0.012);
            }
        }

        private void UpdateNoiseFloor(double risingRate)
        {
            double rate = Level < noiseFloor ? 0.09 : risingRate;
            noiseFloor = Math.Max(QuietFloor, noiseFloor + rate * (Level - noiseFloor));
        }
    }
}
