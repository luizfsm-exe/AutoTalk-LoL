using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AutoTalkLoL
{
    internal sealed class MainWindow : Form, IMessageFilter
    {
        private enum Mode { Paused, League, Test }
        private enum ShortcutInput { None, PushToTalk, Mute }

        private static readonly Color Background = Color.FromArgb(23, 27, 34);
        private static readonly Color PanelColor = Color.FromArgb(33, 40, 51);
        private static readonly Color Foreground = Color.FromArgb(235, 241, 249);
        private static readonly Color Secondary = Color.FromArgb(175, 191, 213);
        private static readonly Color Accent = Color.FromArgb(137, 227, 189);
        private static readonly Color Warning = Color.FromArgb(255, 191, 135);

        private readonly VoiceGate gate = new VoiceGate();
        private readonly PushToTalk keyboard = new PushToTalk();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer();
        private readonly ComboBox devices = new ComboBox();
        private readonly Button keyButton = new Button();
        private readonly Button muteShortcutButton = new Button();
        private readonly Button activateButton = new Button();
        private readonly Button testButton = new Button();
        private readonly Button muteButton = new Button();
        private readonly ToolStripMenuItem trayToggle = new ToolStripMenuItem();
        private readonly ToolStripMenuItem trayMute = new ToolStripMenuItem();
        private readonly Label status = new Label();
        private readonly Label sensitivityText = new Label();
        private readonly Label delayText = new Label();
        private readonly TrackBar sensitivity = new TrackBar();
        private readonly TrackBar delay = new TrackBar();
        private readonly AudioMeter meter = new AudioMeter();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly Icon applicationIcon;
        private readonly Icon trayIcon;
        private readonly MuteHotkey muteHotkey;
        private readonly string settingsPath = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), Program.AppName, "preferencias.txt");
        private readonly string previousSettingsPath = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "VozSemTecla", "preferencias.txt");

        private Keys key = Keys.C;
        private Keys muteShortcut = Keys.None;
        private Microphone microphone;
        private Mode mode;
        private long lastFrame;
        private IntPtr lastTarget;
        private ShortcutInput shortcutInput;
        private bool exiting;
        private bool updatingDevices;
        private bool testReceivedDown;
        private bool testReceivedUp;
        private string errorStatus;

        public MainWindow(bool loadPreferences = true)
        {
            Text = Program.AppName;
            using (Stream iconData = typeof(MainWindow).Assembly.GetManifestResourceStream("AutoTalkLoL.Icon"))
            {
                applicationIcon = new Icon(iconData);
            }
            Icon = applicationIcon;
            trayIcon = new Icon(applicationIcon, SystemInformation.SmallIconSize);
            BackColor = Background;
            ForeColor = Foreground;
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(548, 589);
            MinimumSize = new Size(510, 629);
            MaximizeBox = false;

            BuildInterface();
            if (loadPreferences) LoadSettings();
            else RefreshDevices("");
            BuildTray();
            if (loadPreferences)
            {
                muteHotkey = new MuteHotkey(MuteHotkeyPressed);
                muteHotkey.TrySet(muteShortcut);
                tray.Visible = true;
            }
            RefreshControls();

            timer.Interval = 15;
            timer.Tick += Tick;
            timer.Start();
            Application.AddMessageFilter(this);
        }

        private void BuildInterface()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(24, 20, 24, 16);
            layout.AutoScroll = true;
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            Label title = new Label();
            title.Text = Program.AppName;
            title.Font = new Font("Segoe UI Semibold", 23f);
            title.AutoSize = true;
            title.Margin = new Padding(0);
            layout.Controls.Add(title);
            layout.Controls.Add(LabelFor(T("Voice-activated push-to-talk for League of Legends", "Ativação por voz para o chat de equipe do LoL"), Secondary, 17));

            Label deviceLabel = LabelFor(T("Microphone", "Microfone"), Foreground, 3);
            layout.Controls.Add(deviceLabel);
            TableLayoutPanel inputRow = SplitRow();
            devices.DropDownStyle = ComboBoxStyle.DropDownList;
            devices.Dock = DockStyle.Fill;
            devices.Margin = new Padding(0, 0, 8, 3);
            devices.AccessibleName = deviceLabel.Text;
            devices.BackColor = PanelColor;
            devices.ForeColor = Foreground;
            devices.SelectedIndexChanged += delegate
            {
                if (updatingDevices) return;
                SaveSettings();
                if (mode != Mode.Paused) StartMode(mode);
            };
            inputRow.Controls.Add(devices, 0, 0);
            Button refresh = new Button();
            SetupButton(refresh, T("Refresh", "Atualizar"), false);
            refresh.Click += delegate
            {
                string currentDevice = DeviceName();
                Mode previous = mode;
                StopMode();
                bool found = RefreshDevices(currentDevice);
                if (found && previous != Mode.Paused) StartMode(previous);
                if (!found) errorStatus = T("The selected microphone was removed. Choose an input.", "O microfone selecionado foi removido. Selecione uma entrada.");
            };
            inputRow.Controls.Add(refresh, 1, 0);
            layout.Controls.Add(inputRow);

            layout.Controls.Add(LabelFor(T("Microphone level", "Nível do microfone"), Secondary, 2));
            meter.Margin = new Padding(0, 0, 0, 14);
            meter.Dock = DockStyle.Top;
            meter.Height = 12;
            meter.AccessibleName = T("Microphone level and activation threshold", "Nível do microfone e limiar de ativação");
            layout.Controls.Add(meter);

            TableLayoutPanel keyRow = SplitRow();
            Label keyLabel = LabelFor(T("League push-to-talk key", "Tecla de pressionar para falar no LoL"), Foreground, 0);
            keyLabel.Anchor = AnchorStyles.Left;
            keyRow.Controls.Add(keyLabel, 0, 0);
            SetupButton(keyButton, "", false);
            keyButton.Click += delegate
            {
                StopMode();
                shortcutInput = ShortcutInput.PushToTalk;
                keyButton.Text = T("Press a key…", "Pressione…");
                errorStatus = null;
                SetStatus(T("Press a key. Esc cancels.", "Pressione uma tecla. Esc cancela."), Accent);
            };
            keyRow.Controls.Add(keyButton, 1, 0);
            keyRow.Margin = new Padding(0, 0, 0, 12);
            layout.Controls.Add(keyRow);

            TableLayoutPanel muteRow = SplitRow();
            Label muteLabel = LabelFor(T("Global mute shortcut", "Atalho global para mutar"), Foreground, 0);
            muteLabel.Anchor = AnchorStyles.Left;
            muteRow.Controls.Add(muteLabel, 0, 0);
            SetupButton(muteShortcutButton, "", false);
            muteShortcutButton.AccessibleName = muteLabel.Text;
            muteShortcutButton.Click += delegate
            {
                if (muteHotkey == null) return;
                shortcutInput = ShortcutInput.Mute;
                muteShortcutButton.Text = T("Press a key…", "Pressione…");
                SetStatus(T("Press one key. Backspace clears it. Esc cancels.",
                    "Pressione uma tecla só. Backspace remove. Esc cancela."), Accent);
            };
            muteRow.Controls.Add(muteShortcutButton, 1, 0);
            muteRow.Margin = new Padding(0, 0, 0, 12);
            layout.Controls.Add(muteRow);

            SetupSlider(sensitivity, sensitivityText, T("Sensitivity", "Sensibilidade"), 0, 100, 5, 65);
            layout.Controls.Add(sensitivityText);
            layout.Controls.Add(sensitivity);
            SetupSlider(delay, delayText, T("Key release delay", "Tempo para soltar a tecla"), 150, 1000, 50, 400);
            layout.Controls.Add(delayText);
            layout.Controls.Add(delay);

            status.Dock = DockStyle.Top;
            status.Height = 43;
            status.Margin = new Padding(0, 4, 0, 10);
            status.Padding = new Padding(10, 0, 10, 0);
            status.BackColor = PanelColor;
            status.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(status);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.AutoSize = true;
            actions.WrapContents = false;
            actions.Margin = new Padding(0);
            SetupButton(activateButton, T("Enable in League", "Ativar no LoL"), true);
            activateButton.Click += delegate { ToggleLeague(); };
            actions.Controls.Add(activateButton);
            SetupButton(testButton, T("Test microphone", "Testar microfone"), false);
            testButton.Click += delegate
            {
                if (mode == Mode.Test) StopMode();
                else StartMode(Mode.Test);
            };
            actions.Controls.Add(testButton);
            SetupButton(muteButton, "", false);
            muteButton.Click += delegate { ToggleMute(); };
            actions.Controls.Add(muteButton);
            layout.Controls.Add(actions);
            Label trayHint = LabelFor(T("Minimize to keep the app in the system tray.", "Minimize para deixar o app na bandeja."), Secondary, 0);
            trayHint.Margin = new Padding(0, 10, 0, 0);
            layout.Controls.Add(trayHint);
        }

        private void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(T("Open settings", "Abrir configurações"), null, delegate { ShowWindow(); });
            menu.Items.Add(trayToggle);
            trayToggle.Click += delegate { ToggleLeague(); };
            menu.Items.Add(trayMute);
            trayMute.Click += delegate { ToggleMute(); };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("Exit", "Sair"), null, delegate { exiting = true; Close(); });
            tray.ContextMenuStrip = menu;
            tray.Icon = trayIcon;
            tray.Text = Program.AppName + " • " + T("Paused", "Pausado");
            tray.DoubleClick += delegate { ShowWindow(); };
        }

        private static TableLayoutPanel SplitRow()
        {
            TableLayoutPanel row = new TableLayoutPanel();
            row.AutoSize = true;
            row.Dock = DockStyle.Top;
            row.Margin = new Padding(0);
            row.ColumnCount = 2;
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return row;
        }

        private static Label LabelFor(string text, Color color, int bottom)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.ForeColor = color;
            label.Margin = new Padding(0, 0, 0, bottom);
            return label;
        }

        private static void SetupButton(Button button, string text, bool primary)
        {
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(primary ? 145 : 108, 34);
            button.Margin = new Padding(0, 0, 8, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(78, 94, 114);
            button.BackColor = primary ? Accent : PanelColor;
            button.ForeColor = primary ? Background : Foreground;
        }

        private void SetupSlider(TrackBar slider, Label label, string title, int min, int max, int step, int value)
        {
            slider.Minimum = min;
            slider.Maximum = max;
            slider.SmallChange = step;
            slider.LargeChange = step * 2;
            slider.Value = value;
            slider.Dock = DockStyle.Top;
            slider.Height = 30;
            slider.AutoSize = false;
            slider.TickStyle = TickStyle.None;
            slider.Margin = new Padding(0, 0, 0, 8);
            slider.AccessibleName = title;
            label.AutoSize = true;
            label.Margin = new Padding(0);
            slider.ValueChanged += delegate { RefreshSliderLabels(); };
            slider.Scroll += delegate { SaveSettings(); };
        }

        private void ToggleLeague()
        {
            if (mode == Mode.League) StopMode();
            else StartMode(Mode.League);
        }

        private void ToggleMute()
        {
            gate.SetMuted(!gate.IsMuted);
            if (gate.IsMuted) ReleaseKey();
            testReceivedDown = testReceivedUp = false;
            RefreshControls();
            RefreshStatus(lastTarget);
        }

        private void MuteHotkeyPressed()
        {
            if (shortcutInput == ShortcutInput.Mute) FinishShortcutSelection();
            else if (shortcutInput == ShortcutInput.PushToTalk)
                SetStatus(T("Choose a different key from the mute shortcut.", "Escolha uma tecla diferente do atalho de mute."), Warning);
            else if (shortcutInput == ShortcutInput.None) ToggleMute();
        }

        private void StartMode(Mode next)
        {
            StopMode();
            if (keyboard.IsHeld) return;
            errorStatus = null;
            Microphone.Device device = (Microphone.Device)devices.SelectedItem;
            try
            {
                microphone = new Microphone(device);
                gate.Reset(true);
                lastFrame = clock.ElapsedMilliseconds;
                mode = next;
                testReceivedDown = testReceivedUp = false;
                RefreshControls();
                RefreshStatus(IntPtr.Zero);
            }
            catch (InvalidOperationException error)
            {
                errorStatus = error.Message + T(" Check the input and Windows permissions.", " Verifique a entrada e a permissão do Windows.");
                RefreshStatus(IntPtr.Zero);
            }
        }

        private void StopMode()
        {
            mode = Mode.Paused;
            shortcutInput = ShortcutInput.None;
            lastTarget = IntPtr.Zero;
            errorStatus = null;
            ReleaseKey();
            if (microphone != null)
            {
                microphone.Dispose();
                microphone = null;
            }
            gate.Reset(false);
            meter.UpdateLevel(gate.Level, gate.Threshold, false, false);
            RefreshControls();
            RefreshStatus(IntPtr.Zero);
        }

        private void Tick(object sender, EventArgs args)
        {
            if (mode == Mode.Paused)
            {
                if (keyboard.IsHeld) ReleaseKey();
                RefreshStatus(IntPtr.Zero);
                return;
            }

            IntPtr target = keyboard.GetTarget(mode == Mode.Test ? Handle : IntPtr.Zero);
            if (target != lastTarget)
            {
                ReleaseKey();
                gate.ClearActivity();
                testReceivedDown = testReceivedUp = false;
                lastTarget = target;
            }

            long now = clock.ElapsedMilliseconds;
            int frames;
            try { frames = microphone.ReadFrames(ProcessAudio); }
            catch (InvalidOperationException error)
            {
                Fail(error.Message + T(" Check the microphone connection.", " Confira a conexão do microfone."));
                return;
            }
            if (frames > 0) lastFrame = now;
            if (now - lastFrame > 1300)
            {
                Fail(T("The microphone stopped sending audio. Check the connection and try again.", "O microfone parou de enviar áudio. Confira a conexão e tente novamente."));
                return;
            }

            if (!gate.IsOpen || target == IntPtr.Zero) ReleaseKey();
            else if (!keyboard.IsHeld)
            {
                try { keyboard.Press(key, target); }
                catch (Win32Exception)
                {
                    Fail(T("Windows rejected the keystroke. The app is paused.", "O Windows recusou a tecla. O aplicativo foi pausado."));
                    return;
                }
            }
            if (Visible) meter.UpdateLevel(gate.Level, gate.Threshold, gate.IsOpen, true);
            RefreshStatus(target);
        }

        private void ProcessAudio(short[] samples) { gate.Process(samples, sensitivity.Value, delay.Value); }

        private void Fail(string message)
        {
            StopMode();
            errorStatus = message;
            RefreshStatus(IntPtr.Zero);
            if (!Visible) tray.ShowBalloonTip(4000, Text, message, ToolTipIcon.Warning);
        }

        private void ReleaseKey()
        {
            try { keyboard.Release(); }
            catch (Win32Exception) { errorStatus = T("Windows has not allowed the key to be released yet.", "O Windows ainda não permitiu soltar a tecla."); }
        }

        private void RefreshControls()
        {
            if (shortcutInput != ShortcutInput.PushToTalk) keyButton.Text = new KeysConverter().ConvertToString(key);
            if (shortcutInput != ShortcutInput.Mute)
            {
                muteShortcutButton.Text = muteShortcut == Keys.None ? T("Choose a key", "Escolher tecla") : new KeysConverter().ConvertToString(muteShortcut);
                if (muteHotkey != null && muteHotkey.Shortcut != muteShortcut)
                    muteShortcutButton.Text += T(" (unavailable)", " (indisponível)");
            }
            activateButton.Text = mode == Mode.League ? T("Pause", "Pausar") : T("Enable in League", "Ativar no LoL");
            testButton.Text = mode == Mode.Test ? T("Stop test", "Encerrar teste") : T("Test microphone", "Testar microfone");
            muteButton.Text = gate.IsMuted ? T("Unmute LoL", "Desmutar LoL") : T("Mute LoL", "Mutar LoL");
            trayMute.Text = muteButton.Text;
            trayToggle.Text = activateButton.Text;
            RefreshSliderLabels();
        }

        private void RefreshSliderLabels()
        {
            sensitivityText.Text = sensitivity.AccessibleName + "  " + sensitivity.Value + "%";
            delayText.Text = delay.AccessibleName + "  " + delay.Value + " ms";
        }

        private void RefreshStatus(IntPtr target)
        {
            string activity = gate.IsMuted ? T("Muted", "Mutado") : mode == Mode.League ? T("Enabled in League", "Ativo no LoL") :
                mode == Mode.Test ? T("Test", "Teste") : T("Paused", "Pausado");
            string tip = Program.AppName + " • " + activity;
            if (tray.Text != tip) tray.Text = tip;

            if (shortcutInput != ShortcutInput.None) return;
            if (errorStatus != null) SetStatus(errorStatus, Warning);
            else if (gate.IsMuted) SetStatus(T("Muted • AutoTalk will not activate League voice.", "Mutado • O AutoTalk não abre o voice do LoL."), Warning);
            else if (mode == Mode.Paused) SetStatus(T("Paused", "Pausado"), Secondary);
            else if (gate.IsCalibrating) SetStatus(CalibrationMessage(), Secondary);
            else if (mode == Mode.Test)
            {
                if (target == IntPtr.Zero) SetStatus(T("Test paused. Return to this window.", "Teste pausado. Volte para esta janela."), Secondary);
                else if (testReceivedDown && !testReceivedUp) SetStatus(T("Test • Key held", "Teste • Tecla pressionada"), Accent);
                else if (testReceivedUp) SetStatus(T("Test • Key released. Speak again to repeat.", "Teste • Tecla solta. Fale de novo para repetir."), Accent);
                else SetStatus(T("Test • Speak and watch the key status.", "Teste • Fale e veja a tecla pressionar e soltar."), Secondary);
            }
            else if (target == IntPtr.Zero) SetStatus(T("Enabled • Waiting for the League window", "Ativo • Aguardando a janela do LoL"), Secondary);
            else if (keyboard.IsHeld) SetStatus(T("Enabled • Key held", "Ativo • Tecla pressionada"), Accent);
            else SetStatus(T("Enabled • Waiting for speech", "Ativo • Aguardando fala"), Accent);
        }

        private void SetStatus(string message, Color color)
        {
            if (status.Text != message) status.Text = message;
            if (status.ForeColor != color) status.ForeColor = color;
        }

        private static string T(string english, string portuguese) { return Program.Text(english, portuguese); }

        private static string CalibrationMessage()
        {
            return T("Calibrating. Stay quiet for a moment.", "Calibrando. Fique em silêncio por um instante.");
        }

        public bool PreFilterMessage(ref Message message)
        {
            bool down = message.Msg == 0x0100 || message.Msg == 0x0104;
            bool up = message.Msg == 0x0101 || message.Msg == 0x0105;
            if (!down && !up) return false;
            Keys input = (Keys)message.WParam.ToInt32();
            if (shortcutInput != ShortcutInput.None)
            {
                if (!down) return true;
                if (input == Keys.Escape) FinishShortcutSelection();
                else if (shortcutInput == ShortcutInput.Mute) PickMuteShortcut(input);
                else if (!PushToTalk.IsSupported(input) || ModifierKeys != Keys.None)
                {
                    SetStatus(T("Use a single keyboard key. Esc cancels.", "Use uma única tecla do teclado. Esc cancela."), Warning);
                }
                else if (input == muteShortcut)
                {
                    SetStatus(T("Choose a different key from the mute shortcut.", "Escolha uma tecla diferente do atalho de mute."), Warning);
                }
                else
                {
                    key = input;
                    SaveSettings();
                    FinishShortcutSelection();
                }
                return true;
            }
            if (mode != Mode.Test || input != key) return false;
            if (down && keyboard.IsHeld)
            {
                testReceivedDown = true;
                testReceivedUp = false;
            }
            if (up && testReceivedDown && !keyboard.IsHeld) testReceivedUp = true;
            return true;
        }

        private void PickMuteShortcut(Keys input)
        {
            if (ModifierKeys != Keys.None)
            {
                SetStatus(T("Use one key without Ctrl, Alt, or Shift.", "Use uma tecla só, sem Ctrl, Alt ou Shift."), Warning);
                return;
            }
            if (input == Keys.ControlKey || input == Keys.Menu || input == Keys.ShiftKey) return;
            Keys shortcut = input == Keys.Back ? Keys.None : input;
            if (shortcut != Keys.None && !MuteHotkey.IsSupported(shortcut))
            {
                SetStatus(T("That key is unavailable. Try a letter, a number, or F8.",
                    "Essa tecla está indisponível. Tente uma letra, um número ou F8."), Warning);
                return;
            }
            if (shortcut == key)
            {
                SetStatus(T("Choose a different key from League push-to-talk.", "Escolha uma tecla diferente da tecla de voz do LoL."), Warning);
                return;
            }
            if (!muteHotkey.TrySet(shortcut))
            {
                SetStatus(T("Shortcut unavailable. Try another or press Esc.", "Atalho indisponível. Tente outro ou pressione Esc."), Warning);
                return;
            }
            muteShortcut = shortcut;
            SaveSettings();
            FinishShortcutSelection();
        }

        private void FinishShortcutSelection()
        {
            shortcutInput = ShortcutInput.None;
            RefreshControls();
            RefreshStatus(lastTarget);
        }

        private string DeviceName()
        {
            Microphone.Device selected = devices.SelectedItem as Microphone.Device;
            return selected == null || devices.SelectedIndex == 0 ? "" : selected.Name;
        }

        private bool RefreshDevices(string preferred)
        {
            updatingDevices = true;
            devices.Items.Clear();
            int index = 0;
            foreach (Microphone.Device device in Microphone.ListDevices())
            {
                if (device.Name == preferred && index == 0) index = devices.Items.Count;
                devices.Items.Add(device);
            }
            devices.SelectedIndex = index;
            updatingDevices = false;
            return index != 0 || string.IsNullOrEmpty(preferred);
        }

        private void LoadSettings()
        {
            string device = "";
            try
            {
                string path = File.Exists(settingsPath) ? settingsPath : previousSettingsPath;
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path);
                    int value;
                    if (lines.Length > 0 && int.TryParse(lines[0], out value) && PushToTalk.IsSupported((Keys)value)) key = (Keys)value;
                    if (lines.Length > 1 && int.TryParse(lines[1], out value)) sensitivity.Value = Math.Max(sensitivity.Minimum, Math.Min(sensitivity.Maximum, value));
                    if (lines.Length > 2 && int.TryParse(lines[2], out value)) delay.Value = Math.Max(delay.Minimum, Math.Min(delay.Maximum, value));
                    if (lines.Length > 3) device = lines[3];
                    if (lines.Length > 4 && int.TryParse(lines[4], out value)
                        && MuteHotkey.IsSupported((Keys)value) && (Keys)value != key) muteShortcut = (Keys)value;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (!RefreshDevices(device))
                errorStatus = T("The saved microphone is unavailable. Check your input before enabling.", "O microfone salvo não está disponível. Confira a entrada antes de ativar.");
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                File.WriteAllLines(settingsPath, new string[] { ((int)key).ToString(), sensitivity.Value.ToString(), delay.Value.ToString(), DeviceName(), ((int)muteShortcut).ToString() });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void ShowWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void HideToTray()
        {
            if (mode == Mode.Test || shortcutInput == ShortcutInput.PushToTalk) StopMode();
            else if (shortcutInput == ShortcutInput.Mute) FinishShortcutSelection();
            Hide();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized) HideToTray();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
            }
            else
            {
                timer.Stop();
                StopMode();
                Application.RemoveMessageFilter(this);
                tray.Visible = false;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseKey();
                if (muteHotkey != null) muteHotkey.Dispose();
                if (microphone != null) microphone.Dispose();
                Application.RemoveMessageFilter(this);
                timer.Dispose();
                if (tray.ContextMenuStrip != null) tray.ContextMenuStrip.Dispose();
                tray.Dispose();
                trayIcon.Dispose();
            }
            base.Dispose(disposing);
            if (disposing) applicationIcon.Dispose();
        }

        private sealed class AudioMeter : Control
        {
            private double level, threshold;
            private bool open, listening;

            public AudioMeter() { DoubleBuffered = true; }

            public void UpdateLevel(double nextLevel, double nextThreshold, bool nextOpen, bool nextListening)
            {
                level = nextLevel;
                threshold = nextThreshold;
                open = nextOpen;
                listening = nextListening;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs args)
            {
                args.Graphics.Clear(PanelColor);
                if (!listening) return;
                int width = Position(level);
                using (SolidBrush fill = new SolidBrush(open ? Accent : Color.FromArgb(94, 147, 201)))
                    args.Graphics.FillRectangle(fill, 0, 0, width, Height);
                int mark = Position(threshold);
                using (Pen pen = new Pen(Foreground)) args.Graphics.DrawLine(pen, mark, 0, mark, Height);
            }

            private int Position(double db) { return (int)(Math.Max(0, Math.Min(1, (db + 72) / 72)) * Math.Max(0, Width - 1)); }
        }
    }
}
