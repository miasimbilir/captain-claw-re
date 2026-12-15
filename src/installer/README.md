# ClawRecomp.exe source

This is the full source of `ClawRecomp.exe`, the setup and launcher in the release zip. Run `build.cmd` to build it; it only needs the C# compiler that comes with Windows (.NET Framework 4.x).

What it does:

- Finds the player's own copy of Captain Claw (CrazyHook 1.4.5.4 zip, or the original CD) and checks it.
- If needed, downloads CrazyHook and the widescreen plugin from captainclaw.net and checks each file against a fixed SHA-256 hash before using it.
- Unpacks archives with Windows' own `tar.exe`, applies the files in `patch\`, and makes the remade pictures from the player's copy (`Resimler.cs`).
- Starts `CLAW.exe`.

It does not change system settings, does not need administrator rights, and sends nothing anywhere. The only network requests are the downloads from captainclaw.net above.

Comments in the code are in Turkish. Version 0.1.4 is the first release built with file version information (Surum.cs); earlier releases were built from the same code without it.
