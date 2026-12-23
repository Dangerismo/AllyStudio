# AllyStudio user guide

[Overview](README.md) · [Deutsch](Liesmich.md) · [Components and downloads](THIRD-PARTY.md)

## Compatibility

| Handheld | Silent / Performance / Turbo | Test status |
| --- | --- | --- |
| ROG Xbox Ally X20 · RC74XA, BIOS 303 | 13 / 17 / 35 W | Reference device for fan and power testing |
| ROG Xbox Ally X · RC73XA | 13 / 17 / 35 W | Experimental, no hardware test yet |
| ROG Xbox Ally · RC73YA | 6 / 15 / 20 W | Experimental, no hardware test yet |
| ROG Ally (2023) · RC71L and Ally X (2024) · RC72LA | 10 / 15 / 30 W | Untested. Availability depends on sensors and firmware. |

The table shows [nominal plugged-in profiles](https://www.tomshardware.com/video-games/handheld-gaming/asus-rog-xbox-ally-ryzen-z2-a-review). Turbo on battery is 25 W on the X models. The [Z2 A](https://www.amd.com/en/products/processors/handhelds/ryzen-z-series/z2-series/z2-a.html) uses a sustained range of 6–20 W. Some firmware and AMD interfaces may reject control. On [earlier Ally handhelds](https://rog.asus.com/us/gaming-handhelds/rog-ally/rog-ally-x-2024/), Turbo uses 25 W on battery. AllyStudio checks the ASUS Ally family and hardware interfaces. It has no list of permitted model numbers or BIOS versions. The fan presets come from one X20 and may be unsuitable for other devices. On older models, the power controller limits boosts to the values read from the active profile.

> **Before you start** — Presets are estimates from one X20, including extrapolated hot points. Start at idle with clear vents. Check both fan readings, then check power limits separately before gaming. Stop the workload if readings disappear, a fan stops unexpectedly or temperatures climb unusually fast. Turn off both controls and reselect the ASUS mode. Recovery depends on responsive firmware, Windows and drivers.

## First launch

1. Download **AllyStudio-v1.0.0-win-x64.zip** under release assets. Extract the entire ZIP into a permanent writable folder on a local disk. The GitHub source archives are for developers.
2. Keep Armoury Crate SE, ASUS System Control Interface and AMD drivers installed. Exit other third-party fan and power controllers. Select Silent, Performance, Turbo or Windows in Command Center.
3. Launch **AllyStudio.exe** normally from a Windows 11 administrator account. For another language, select **Languages** at the bottom left. The editor supports English, German, French, Spanish, Italian, Brazilian Portuguese, Japanese and Simplified Chinese.
4. Turn on the desired control. Fan control and power control each show a safety notice on first use. Your Windows account remembers each confirmation across restarts, profiles and BIOS updates. **Cancel** leaves that control off. The **Microsoft .NET** button opens the terms for the bundled runtime. First setup asks before downloading the pinned experimental G-Helper release from its author. If missing, the signed PawnIO driver is installed using its official installer. Confirm **AllyStudio.Setup.exe** at the Windows UAC prompt with the same account. See [offline setup and integrity checks](THIRD-PARTY.md).
5. Verify the switch turns green. **Minimize** keeps the controller running in the notification area. **×** exits and requests ASUS control. Startup restores only controls you have confirmed, using saved settings when the active ASUS profile and sensors are ready.

The editor runs with ordinary permissions. A protected worker runs on demand through Task Scheduler. **Start with Windows** adds a second, account-specific task for the tray app. Normal starts of the installed build require no additional UAC confirmation. The AllyStudio executables are unsigned. Windows may show a separate download warning. Updates, repairs and removal may require administrator confirmation again.

### Xbox mode

Add **AllyStudio.exe** to [My apps in the Xbox library](https://news.xbox.com/en-us/2026/04/30/april-xbox-update-2026/). Leave launch arguments empty. Launching the editor again brings the existing window out of the tray. Use **Minimize** after making changes.

## Switching modes

The fan and power switches work independently across all four modes. Turn each one on once. The editor follows the mode and power source selected in Command Center. You can also edit another profile in Studio while you play. **Open active profile** takes you back to the current one without saving your other edits. The sidebar shows what the device has confirmed.

Windows has its own settings and starts with the Performance fan curve as a reference. In Manual mode, ASUS controls both fans and power. Studio waits for a stable supported profile and valid sensor readings before resuming the controls that were running.

## Fan curves

The two switches above the graph link operating modes and power sources independently. **ASUS fan ratio** uses the estimated difference between the two fans at each original point. Turn it off to give both fans the same target.

Each tap changes one point or the whole curve by 50 RPM. The controller interpolates every whole degree and rounds targets to 10 RPM. Lowering a curve preserves its shape at the 2,000 RPM floor. RPM feedback can differ from target due to discrete fan settings. ASUS-only readings can have a resolution of 100 RPM.

With fan control enabled, edits take effect live. Save to keep them across launches. A green save button means the displayed settings are saved. A grey button remains usable. To discard a trial curve, exit without saving and reopen. Reset loads the estimated preset.

## Power limits

Use **SPL** for sustained power, **SPPT** for [up to two minutes and **FPPT** for up to ten seconds](https://rog.asus.com/uk/articles/how-to-boost-gaming-performance-on-the-rog-ally/). Power changes in steps of 1 W. SPL ≤ SPPT ≤ FPPT. Choose the same value for all three to cap boosts too. Actual consumption varies with the workload.

When power control is on, a profile without custom limits uses the values reported by the device. The switch stays on even when every profile uses ASUS defaults. You only need to save the settings you change. **Reset** followed by **Save & apply** restores the original values for that profile and any linked power source. Other modes keep their settings.

On the X20, Studio can request up to 35 W of sustained power on battery. Once the device reports its original limits, the editor shows the maximum for each setting. A higher limit can increase heat and drain the battery faster. The AMD readback confirms the configured limits. Actual power draw depends on the workload and firmware.

| Input | Action |
| --- | --- |
| D-pad · A | Move and select. Hold a plus or minus control for 0.5 seconds to repeat. |
| LB · RB | Switch editors |
| X | Save the current editor |
| B | Back |

## Diagnostics and removal

In PowerShell from the extracted folder, run `.\AllyStudio.exe --pruefen | Out-String` for model, BIOS and sensor readings. Run `.\AllyStudio.exe --anmeldung-pruefen | Out-String` for task and setup status. Neither command changes the hardware. When reporting issues, include model, BIOS, mode, AC or battery, and the behavior you observed. Omit serial numbers, account IDs and personal paths.

To uninstall, exit via the tray, then run `.\AllyStudio.exe --entfernen | Out-String`. This removes the worker and both scheduled tasks. Profiles stay in the extracted folder. PawnIO is shared with other tools and remains installed. Remove it separately only if you no longer need it.

## Build from source

On Windows x64 use PowerShell 7.4 or newer, the .NET 8 x64 runtime for compilation references, and the Windows .NET Framework 4.8 compiler. Run in the repository root.

```powershell
.\Build.ps1 -Render
.\tests\Regeltest.ps1
.\Package.ps1 -Build 'out\<folder printed by Build.ps1>'
```

The build verifies pinned dependencies, embeds a SHA-256 manifest and runs hardware-free editor and input tests. The package script extracts and checks the resulting ZIP. No administrator access is required to build. See [the test scope for v1.0.0](docs/Testing.md).

## License

Copyright © 2026 AllyStudio contributors. AllyStudio is released under [GPL-3.0-only](LICENSE), without warranty. [Third-party components](THIRD-PARTY.md) retain their own licenses. This is an independent community project.
