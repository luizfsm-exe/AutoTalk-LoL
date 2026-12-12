# AutoTalk LoL

[Leia em português](LEIA-ME.md)

Voice-activated push-to-talk for Windows. AutoTalk LoL listens for sound in the speech range and holds your configured key. Audio is processed on your PC without storing or uploading recordings.

## Official Windows download

**Gumroad is the only official source for the Windows ZIP containing `AutoTalkLoL.exe`.** [Download AutoTalk LoL on Gumroad](https://luizfsm.gumroad.com/l/jvcmye). Enter **$0** for a free download, or choose an amount if you want to support the project.

This GitHub repository hosts the source code. Executables offered by forks or other sites are third-party downloads, even if they use the AutoTalk LoL name.

## Setup

1. Extract the ZIP and open `AutoTalkLoL.exe`. Select your microphone.
2. Match the push-to-talk key in League of Legends. The default is `C`.
3. Click **Test microphone** and let the app calibrate briefly in silence. Speak and watch the key status. Lower the sensitivity if background sounds open the mic. Raise it if the app misses your voice.
4. Click **Enable in League**, minimize the window, and return to League. The app only sends the key while the League client or game window is in the foreground. Pause or exit from the system tray.

**Key release delay** is how long the app keeps the key held after speech stops. At 400 ms, pauses shorter than 0.4 seconds keep the mic open.

**Beta.** A player verified voice activation in champion select and in a match on one Windows PC. The mic opened when they spoke and closed when they stopped. For wider compatibility testing, Riot recommends the PBE. Where team voice is available, check that the voice indicator works with the physical key first. Then enable the app and check whether the same indicator reacts to speech. [Riot's Vanguard guidance](https://www.riotgames.com/en/DevRel/vanguard-faq).

## Streamer mute (1.1.0 or later)

Click **Choose a key** next to **Global mute shortcut**, then press a key such as **F8** or a shortcut such as **Ctrl+R**, **Alt+R**, or **Ctrl+Alt+R**. The key still goes to the focused app, so you can type normally. Pick a different main key from League push-to-talk. When editing the shortcut, Backspace clears it and Esc cancels the change.

Press your key to mute AutoTalk, even while the app is in the system tray. AutoTalk releases the League push-to-talk key if it is holding it. Your microphone stays available to OBS and other apps. Press the same key again to resume. You can also toggle mute in the app or its tray menu.

## Build from source

Run `./Compilar.ps1` from PowerShell in the extracted source directory. The script uses the Windows .NET Framework C# compiler and writes `AutoTalkLoL.exe` to the same directory.

## Contributing

Use **Issues** to report bugs or suggest improvements. For a bug report, include your AutoTalk LoL version, Windows version, steps to reproduce it, and whether it happened in the microphone test, champion select, or a match.

To submit a change, fork the repository, create a branch, and build locally with `./Compilar.ps1`. Open a pull request describing what changed and how you tested it.

## License

The source code is available under the [MIT License](LICENSE).
