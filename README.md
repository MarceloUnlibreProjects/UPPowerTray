<div align="center">

<img src="docs/assets/Gamepad.png" alt="" width="64">

# UP PowerTray

**Switch Windows power plans with one click beside the clock.**

Windows 10 / 11 &nbsp; · &nbsp; v2.2.0 &nbsp; · &nbsp; C# / Windows Forms &nbsp; · &nbsp; 53.5 KiB

**English** &nbsp; | &nbsp; [Português](README.pt-BR.md)

[**Download for Windows ↓**](docs/downloads/UPPowerTray.exe?raw=true) &nbsp; · &nbsp; [Interactive guide](https://marcelounlibreprojects.github.io/UPPowerTray/?lang=en) &nbsp; · &nbsp; [Report an issue](https://github.com/MarceloUnlibreProjects/UPPowerTray/issues)

![Settings with three plans selected](docs/assets/settings-en.png)

</div>

In the screenshot, the green leaf marks the active plan. The purple gamepad previews the High performance plan being edited. Windows supplies the plan names.

## Getting started

1. **Download the app**<br>
   Save **UPPowerTray.exe** in a permanent folder and double-click it. The app runs on Windows 10 and 11 with .NET Framework 4.x. No installer or account is required.

2. **Choose your plans**<br>
   Check the plans you want in the cycle. Drag the six dots to reorder them, or press **Space** to select and **Alt + ↑ / ↓** to move a row. Select at least one plan.

3. **Make each icon distinct**<br>
   Select a plan name, then pick one of 12 symbols and 11 colors or use the multicolor button for a custom color. The purple outline marks the row you’re editing. The green **Active** label shows the current Windows plan.

4. **Save and switch**<br>
   Choose **Save**. Your power plan stays active until you click the tray icon. **Cancel**, **Esc** and **×** discard pending edits and leave the app running beside the clock.

## Tray controls

![Right-click menu](docs/assets/menu-en.png)

- **Single click**<br>
   Advance to the next checked plan. The last loops back to the first. If the current plan is outside the cycle, the first click selects the first checked plan. With one checked plan, clicking activates that plan.

- **Double-click**<br>
   Open settings without switching plans. To switch immediately on a single click, disable **Double-click to open this window**. Otherwise, the app waits for the Windows double-click interval.

- **Right-click**<br>
   Pick any installed plan, including unchecked ones. **Open window** shows settings. **Exit** closes the app and leaves the current plan active. Windows supplies the plan names, so their language may differ from the menu.

## Settings & troubleshooting

<details>
<summary><b>How do I change the language?</b></summary>

The app starts in English. Select **Português** or **English** in its window and save. Windows dialogs keep their system language.

</details>

<details>
<summary><b>Can it start silently?</b></summary>

Enable **Start with Windows** and save. This option is off by default. It registers the current executable with the **--tray** argument for your Windows account. Running the file manually brings the settings window back.

</details>

<details>
<summary><b>Where is the tray icon?</b></summary>

Open the **^** menu beside the clock and drag the icon onto the taskbar. On Windows 11, the app tries to show its own icon on first launch if there is no previous preference. Explorer versions and policies can affect this.

</details>

<details>
<summary><b>Why is a plan missing or blocked?</b></summary>

Check Power Options in Windows or run `powercfg /list`. Reopen settings after adding or renaming a plan. UP PowerTray only switches existing plans. It never creates or edits them. If Windows blocks a switch, check account permissions and power policies. External switches appear within five seconds.

</details>

<details>
<summary><b>What does it store?</b></summary>

Plan IDs, order, selection, icons, colors, language and double-click settings stay in `%LOCALAPPDATA%\UPPowerTray\config.xml`. Startup uses `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Windows 11 icon visibility uses the app’s entry under `HKCU\Control Panel\NotifyIconSettings`. The app works offline. The GitHub button opens your browser.

</details>

<details>
<summary><b>How do I update or move it?</b></summary>

Save your changes, then choose **Exit** in the tray menu before replacing the file. If you used Gaming Tray, exit it first. The new app reads its old configuration when no new file exists. Save once at the new location with your preferred startup option.

</details>

<details>
<summary><b>How do I uninstall it?</b></summary>

Turn off **Start with Windows**, save, choose **Exit** and delete the executable. To clear preferences, also remove the configuration file. If you upgraded from Gaming Tray, the previous copy may remain in `%LOCALAPPDATA%\GamingTray\config.xml`.

</details>

<details>
<summary><b>How can I verify the download?</b></summary>

In PowerShell, open the download folder and run `Get-FileHash .\UPPowerTray.exe -Algorithm SHA256`. Compare the result for version 2.2.0 with the value below.

```text
2315ECF69912C6490B8F02C4402BBD9D142FB917C75C91F9A2DAA18647428348
```

</details>

<details>
<summary><b>How do I build and test it?</b></summary>

From the source folder on 64-bit Windows with the .NET Framework compiler, exit the app and run `.\build.ps1` in PowerShell. This produces `UPPowerTray.exe`. Run `.\tests\Run.ps1 -Tray` to test settings and simulated clicks. Add `-TestVisibility` on Windows 11 to exercise the temporary test icon’s visibility setting.

</details>

## Credits

[Unlibre Projects](https://github.com/MarceloUnlibreProjects) · [@MarceloUnlibreProjects](https://github.com/MarceloUnlibreProjects)

![Credits window](docs/assets/credits-en.png)
