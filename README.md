# Customize your Xbox Ally (even more)

First of all, I want to thank the makers of [G-Helper](https://github.com/seerge/g-helper) and [PawnIO](https://pawnio.eu/). Without their work, I couldn't have built this tool.

**Tune both fans and power limits on your ROG Xbox Ally.** Keep switching between Silent, Performance and Turbo in Command Center. Use the D-pad or touchscreen to adjust how each mode feels.

**[Download v1.0.0 for Windows 11 x64](https://github.com/Dangerismo/AllyStudio/releases/download/v1.0.0/AllyStudio-v1.0.0-win-x64.zip)** · [Setup & controls](Guide.md) · [Deutsch](Liesmich.md) · [☕ Support on Ko-fi](https://ko-fi.com/dangerismo)

## One curve for both fans

![Silent mode with both fan targets lowered by 700 RPM. The grey line shows the estimated Fan 1 preset.](docs/fans.png)

The presets approximate the original ASUS fan curves using readings from an Xbox Ally X20. I smoothed the readings and estimated the parts I couldn't measure, especially at higher temperatures. The grey line shows the starting curve for Fan 1. Green and blue show your targets.

Tap **Quieter** or **Cooler** to move both curves by 50 RPM, or adjust one temperature at a time. **ASUS fan ratio** keeps the estimated gap between the fans. Switch it off for matching targets. Link AC and battery, or save separate curves for each mode.

## Set a power budget

![Power limits for Silent mode with a 9 W sustained limit and separate 12 W and 16 W boosts.](docs/power.png)

Set sustained power and both boost limits independently of fan control. For one ceiling, set all three to the same value. The sidebar shows what AMD confirms.

*Both screenshots use example readings and settings.*

## Getting started

1. Extract the entire ZIP into a permanent writable folder. Open **AllyStudio.exe**.
2. Select an ASUS mode in Command Center. Enable fan or power control at the top of its editor. Each control asks you to review the risks once per Windows account.
3. Check both fan speeds and temperature at idle before gaming. **Minimize** keeps Studio running in the tray.

### Device support

**Made for Xbox Ally handhelds.** AllyStudio may also work on older ROG Ally handhelds. So far, I've only tested it on the Xbox Ally X20.

AllyStudio is unsigned. First setup asks before downloading G-Helper Experimental and installing PawnIO if required. Close other fan controllers first. [Setup, safety and removal](Guide.md) · [Third-party components](THIRD-PARTY.md)

[Report an issue](https://github.com/Dangerismo/AllyStudio/issues) · [GPLv3](LICENSE) · Independent community project

## Safety and liability

Low fan speeds or high power limits can cause overheating, hardware damage and data loss. Check both fans and temperatures at idle first. If a fan stops unexpectedly or temperatures rise rapidly, stop the workload, turn off both controls and reselect your ASUS mode.

Use AllyStudio at your own risk. To the extent permitted by law, the contributors provide no warranty and accept no liability for device damage, data loss or other losses. This does not exclude liability for intentional misconduct, gross negligence, personal injury, breach of essential contractual duties or any other liability that cannot be excluded by law.
