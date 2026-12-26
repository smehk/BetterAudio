<p align="center"><img src="docs/header-en.svg" width="960" alt="Better Audio · Volume mixer for Windows"></p>

<p align="center"><b>English</b> · <a href="README.fr.md" lang="fr">Français</a></p>

<p align="center"><strong>Keep the game in your headset. Send music to your speakers.</strong><br>
Drag an app from one output to another without opening Windows Settings.</p>

<p align="center"><a href="https://github.com/smehk/BetterAudio/releases/latest/download/BetterAudioDesktop-win-Setup.exe"><img src="docs/install-en.svg" width="300" alt="Install Better Audio for Windows"></a></p>

<p align="center">Windows 10 / 11 · French interface · .NET runtime included<br>
<a href="https://github.com/smehk/BetterAudio/releases">Release notes</a> · <a href="https://github.com/smehk/BetterAudio/issues">Report an issue</a></p>

## Set up two outputs

1. Install Better Audio and open **Paramètres → Périphériques** from its tray menu.
2. Pick two outputs, name them and choose their order. VoiceMeeter users can put **Input** next to **AUX Input**.
3. Play audio in an app. Open the mixer and drag its name into the other column. Some apps need playback restarted before they switch outputs.

| To | Action |
| --- | --- |
| Open the mixer | Right-click the hidden icons arrow in the Windows taskbar when the shortcut is enabled |
| Mute one app | Click its icon |
| Fine-tune the volume | Hold Ctrl and scroll in one-point steps |
| Enter a level | Click the handle, type a value and press Enter |
| Set 100% | Double-click the slider |
| Organize the list | Drag to reorder, or right-click to pin or hide an app |

## Try a different slider

Open **Apparence → Curseur et pourcentage**. Preview four track styles, five palettes and different handles. Move the sample slider without changing your audio.

<p align="center"><img src="docs/settings.png" width="820" alt="Live preview with a circular handle, centered percentages and the Sage palette"></p>

## Updates

The installed app checks stable GitHub Releases after startup and every six hours. It downloads updates in the background and installs them when you quit. Open **Général → Mises à jour** to check manually, restart when ready or disable automatic checks. Closing Settings leaves the tray app running.

<details><summary>Build and publish</summary>

Use Windows and the .NET 8 SDK. Run `dotnet build MixerCore.csproj -c Debug -p:Platform=x86` for development. The installer handles updates.

Maintainers can run **Actions → Windows release → Run workflow** on main with a new tag such as `v3.6.1`. The workflow packages the selected commit, creates a stable release and publishes the installer, full package and update feed. A new version tag also triggers it. Keep all three assets together.

</details>

Better Audio by [smehk](https://github.com/smehk) · [License and exclusions](LICENSE)
