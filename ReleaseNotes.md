## Customize your Xbox Ally (even more)

First of all, I want to thank the makers of [G-Helper](https://github.com/seerge/g-helper) and [PawnIO](https://pawnio.eu/). Without their work, I couldn't have built the features I wanted.

Tune both fans with a single curve and set sustained and boost limits for each ASUS mode. The presets approximate the original curves using readings from an Xbox Ally X20. Use a gamepad or touch in eight languages.

**Download AllyStudio-v1.0.0-win-x64.zip** under Assets and extract the entire folder. Start **AllyStudio.exe** normally. The two automatic GitHub source archives do not contain the runnable build.

**Made for Xbox Ally handhelds.** So far, I've only tested AllyStudio on the Xbox Ally X20. Some features may also work on older ROG Ally handhelds, but I haven't tested those models. Version 1.0.0 [checks for an Xbox Ally](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/src/Ally.cs#L10-L20) before enabling fan or power control.

- The first setup asks before downloading the pinned experimental G-Helper release. It uses the official signed PawnIO installer if the driver is missing. Expect one UAC prompt for normal setup under your own administrator account. AllyStudio itself is unsigned.
- Start at idle with clear vents, check both RPM readings and verify AMD feedback before gaming. Close conflicting controllers. The X20 curves are estimates.
- If migrating from a private X20 Studio build, first disable its Windows startup option and exit from the tray. Keep a backup of your profile. AllyStudio uses its own tasks and installation directory.

![AllyStudio fan curve editor with sample readings](https://raw.githubusercontent.com/Dangerismo/AllyStudio/v1.0.0/docs/fans.png)

[Setup and controls](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/Guide.md) · [Deutsch](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/Liesmich.md) · [Test scope](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/docs/Testing.md) · [Dependencies](https://github.com/Dangerismo/AllyStudio/blob/v1.0.0/THIRD-PARTY.md) · [☕ Support on Ko-fi](https://ko-fi.com/dangerismo)
