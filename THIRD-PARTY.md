# Components and integrity

The [AllyStudio license](LICENSE) covers the project code. Third-party products retain their own terms.

## Supplied by the user at first setup

**[G-Helper Experimental v0.291](https://github.com/seerge/g-helper-experimental-release/releases/tag/v0.291)** by seerge provides the ASUS fan and Ryzen SMU interfaces. AllyStudio uses components from the verified original executable. It does not launch a separate G-Helper control session. The release ZIP and this repository exclude the G-Helper binary.

The first setup asks for permission to retrieve [GHelper.zip](https://github.com/seerge/g-helper-experimental-release/releases/download/v0.291/GHelper.zip) directly from the author's release. Verify that the upstream terms are acceptable to you. You can decline and use the offline editor. The download checks SHA-256 on both the archive and the extracted program. If GitHub is unavailable, the original v0.291 download can be transferred from another computer.

For offline setup, extract the original GHelper.exe to **Motor\\GHelper.exe** beside the bundled Runtime folder before enabling either control. If a different version already exists there, move it out of that folder and use the pinned version. The setup and worker each check the executable again.

| File | Expected SHA-256 |
| --- | --- |
| GHelper.zip | `95ac62270c04ceb59f58ff2521c917f2946f881601e755fbc4ca8557c9778ef3` |
| Motor\\GHelper.exe | `a052dede96ae0e0ba4664b52f16200b33898b01f38e72f6df673215059401eb5` |

## Included in release assets

- **[PawnIO official setup 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0)** by namazso. The [author permits redistribution of the unmodified installer](https://github.com/a1ive/nwinfo/issues/86). We distribute that installer intact. SHA-256 `1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032`. When the driver is missing, setup requests consent before installing it. A system-wide driver can affect other software. Use the official installer for servicing or removal.
- **[Microsoft .NET Runtime and Windows Desktop Runtime 10.0.16, x64](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json)**. Both archives are checked against SHA-512 before extraction. Their license and notices ship in Motor\\Runtime\\LICENSE.txt and Motor\\Runtime\\ThirdPartyNotices.txt. These files are local to the app. No global installation of .NET 10 is required. The [Microsoft license terms](https://github.com/dotnet/runtime/blob/release/10.0/src/installer/pkg/LICENSE-MSFT.TXT) apply to the bundled Windows runtime. Review the included terms before using or redistributing it. They are also available from the safety notice in AllyStudio. The AllyStudio source code is licensed separately under GPLv3.

## Additional references

The ACPI status reader in this project references the [ASUS interface in G-Helper](https://github.com/seerge/g-helper) and [asus-wmi in Linux](https://github.com/torvalds/linux/blob/master/drivers/platform/x86/asus/asus-wmi.c). The AMD telemetry reader uses the installed AMD driver and the [AMD Display Library interface](https://github.com/GPUOpen-LibrariesAndSDKs/display-library). No AMD display driver or ASUS firmware is bundled.

Users can check the release archive with `Get-FileHash .\AllyStudio-v1.0.0-win-x64.zip -Algorithm SHA256` in PowerShell. Compare the output with the digest published on the GitHub release. The AllyStudio executables have no Authenticode signature.
