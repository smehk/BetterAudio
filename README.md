<p align="center"><img src="docs/header-en.svg" width="960" alt="Better Audio · Volume mixer for Windows"></p>

<p align="center"><b>English</b> · <a href="README.fr.md" lang="fr">Français</a></p>

<p align="center"><strong>One Windows mixer for games, calls and music.</strong></p>

<p align="center"><a href="https://github.com/smehk/BetterAudio/releases/latest/download/BetterAudioDesktop-win-Setup.exe"><img src="docs/install-en.svg" width="300" alt="Install Better Audio for Windows"></a></p>

<table>
<tr>
<td width="33%" align="center" valign="top">
<img src="docs/route.svg" width="100%" alt="Switch outputs"><br>
<strong>Switch outputs</strong><br>
<sub>Drag an app from your headset to your speakers.</sub>
</td>
<td width="33%" align="center" valign="top">
<img src="docs/pin.svg" width="100%" alt="Keep favorites on top"><br>
<strong>Keep favorites on top</strong><br>
<sub>Pin your game and hide apps you rarely adjust.</sub>
</td>
<td width="33%" align="center" valign="top">
<img src="docs/level.svg" width="100%" alt="Dial in a level"><br>
<strong>Dial in a level</strong><br>
<sub>Click the handle and type an exact volume.</sub>
</td>
</tr>
</table>

## One mix, two looks

Headset on the left, speakers on the right. These illustrations show the same levels in two different styles.

<table>
<tr>
<td width="50%" align="center" valign="top">
<img src="docs/line-en.svg" width="100%" alt="Ligne · Glacier"><br>
<strong>Ligne · Glacier</strong><br>
<sub>A thin track with the volume on the handle.</sub>
</td>
<td width="50%" align="center" valign="top">
<img src="docs/studio-en.svg" width="100%" alt="Studio · Iris"><br>
<strong>Studio · Iris</strong><br>
<sub>A segmented track with fixed-width digits.</sub>
</td>
</tr>
</table>

<details>
<summary>Compare four slider handles</summary>

Open **Apparence → Curseur et pourcentage**. Preview four track styles, five palettes and different handles. Move the sample slider without changing your audio.

<p align="center"><img src="docs/settings-en.svg" width="820" alt="Circle, Line, Bar, Pill"></p>

</details>

## Set up two outputs

1. Install Better Audio and open **Paramètres → Périphériques** from its tray menu.
2. Pick two outputs, name them and choose their order. For example, put your headset on the left and speakers on the right.
3. Play audio in an app. Open the mixer and drag its name into the other column. Some apps need playback restarted before they switch outputs.

## Good to know

<p align="center">Windows 10 / 11 · French interface · .NET runtime included<br>
<a href="https://github.com/smehk/BetterAudio/releases">Release notes</a> · <a href="https://github.com/smehk/BetterAudio/issues">Report an issue</a></p>

<details>
<summary>Mouse and keyboard shortcuts</summary>

| To | Action |
| --- | --- |
| Open the mixer | Right-click the hidden icons arrow in the Windows taskbar when the shortcut is enabled |
| Mute one app | Click its icon |
| Fine-tune the volume | Hold Ctrl and scroll in one-point steps |
| Enter a level | Click the handle, type a value and press Enter |
| Set 100% | Double-click the slider |
| Organize the list | Drag to reorder, or right-click to pin or hide an app |

</details>

<details>
<summary>Automatic updates</summary>

The installed app checks stable GitHub Releases after startup and every six hours. It downloads updates in the background and installs them when you quit. Open **Général → Mises à jour** to check manually, restart when ready or disable automatic checks. Closing Settings leaves the tray app running.

</details>

<details><summary>Build and publish</summary>

Use Windows and the .NET 8 SDK. Run `dotnet build MixerCore.csproj -c Debug -p:Platform=x86` for development. The installer handles updates.

Maintainers can run **Actions → Windows release → Run workflow** on main with a new tag such as `v3.6.1`. The workflow packages the selected commit, creates a stable release and publishes the installer, full package and update feed. A new version tag also triggers it. Keep all three assets together.

</details>

Better Audio by [smehk](https://github.com/smehk) · [License and exclusions](LICENSE)

Based on [EarTrumpet](https://github.com/File-New-Project/EarTrumpet). See [third party notices](THIRD_PARTY_NOTICES.md).
