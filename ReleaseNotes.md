## Customize your Xbox Ally (even more)

First of all, I want to thank the makers of [G-Helper](https://github.com/seerge/g-helper) and [PawnIO](https://pawnio.eu/). Without their work, I couldn't have built this tool.

Tune both fans with one curve and set sustained and boost limits for Silent, Performance, Turbo and Windows. Turn each control on once, then switch modes in Command Center as usual. In Manual mode, ASUS takes over until you switch back.

The presets approximate the original ASUS fan curves using readings from an Xbox Ally X20. Use a gamepad or touch in eight languages.

**Download AllyStudio-v1.0.0-win-x64.zip** under Assets and extract the entire folder. Start **AllyStudio.exe** normally. The two automatic GitHub source archives do not contain the runnable build.

**Made for Xbox Ally handhelds.** AllyStudio may also work on older ROG Ally handhelds. So far, I've only tested it on the Xbox Ally X20.

- The first setup asks before downloading the pinned experimental G-Helper release. It uses the official signed PawnIO installer if the driver is missing. Expect one UAC prompt for normal setup under your own administrator account. AllyStudio itself is unsigned.
- Start at idle with clear vents, check both RPM readings and verify AMD feedback before gaming. Close conflicting controllers. The X20 curves are estimates.
- If migrating from a private X20 Studio build, first disable its Windows startup option and exit from the tray. Keep a backup of your profile. AllyStudio uses its own tasks and installation directory.

![Performance mode with both fan curves lowered by 800 RPM](https://raw.githubusercontent.com/Dangerismo/AllyStudio/main/docs/fans.png)

![Turbo mode with 30 W sustained power and 40 W and 50 W boost limits](https://raw.githubusercontent.com/Dangerismo/AllyStudio/main/docs/power.png)

*Both screenshots use example readings and settings.*

[Setup and controls](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/Guide.md) · [Deutsch](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/Liesmich.md) · [Test scope](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/docs/Testing.md) · [Dependencies](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/THIRD-PARTY.md) · [☕ buy me a coffee](https://ko-fi.com/dangerismo)

## Safety and liability

Low fan speeds or high power limits can cause overheating, hardware damage and data loss. Check both fans and temperatures at idle first. If a fan stops unexpectedly or temperatures rise rapidly, stop the workload, turn off both controls and reselect your ASUS mode.

Use AllyStudio at your own risk. To the extent permitted by law, the contributors provide no warranty and accept no liability for device damage, data loss or other losses. This does not exclude liability for intentional misconduct, gross negligence, personal injury, breach of essential contractual duties or any other liability that cannot be excluded by law.
