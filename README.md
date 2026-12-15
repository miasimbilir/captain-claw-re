![Captain Claw RE](images/banner.png)

# Captain Claw RE

Captain Claw (1997) on today's PCs, built on the CrazyHook mod.

![Main menu](images/menu.png)

## What it adds

- **Classic or Enhanced.** Pick the 1997 look (4:3, sharp pixels) or widescreen with a smoothed picture. Change it any time.
- **One options screen** for display, sound, keys and language, with mouse, keyboard and controller, and a line that explains each setting.
- **24 achievements**, with their own page in the menu.
- **Smooth motion** on 120 Hz and faster screens.
- **Controllers** work out of the box, in the menus too.
- **Cutscene subtitles** in English and Turkish.
- **Turkish translation** of the menus, maps, loading screens and cutscenes.
- **Continue** takes you back to your last checkpoint.

| | |
| --- | --- |
| ![Achievements](images/achievements.png) | ![Options](images/options.png) |

![La Roca](images/level1.png)

## How to play

**There are no game files in this download.** You bring one file, whichever you have:

- **Your original Claw CD** as a disc image: `.iso`, `.mdf` or `.bin`. A `.7z` or `.zip` with the image in it works too.
- **`CLAW-1.4.5.4-Complete-Pack.zip`** from [captainclaw.net](https://captainclaw.net/en/downloads.html). Its
  cutscenes look better.

1. Download the latest `ClawRecomp-…-windows-x86.zip` from [Releases](https://github.com/miasimbilir/captain-claw-re/releases) and unpack it anywhere.
2. Open `ClawRecomp.exe` and drop your file on it.
3. Press **Set Up and Play**. Next time the same program starts the game straight away.

What your file doesn't have is downloaded from captainclaw.net during setup: the widescreen and quick save
plugins (7 MB), and CrazyHook (70 MB) when you use a CD.

You can also add this page's address to [RecompLauncher](https://recomplauncher.com) with **Add a Recomp**.

The translated screens and achievement icons are made from your copy during setup, so the game's pictures aren't in the
download.

Your files are only read, never changed. Everything the game writes goes in the `recompdata` folder next to
the program, so deleting the folder removes the game. Claw itself keeps a few sound and display options in
the Windows registry, as it did in 1997.

## Good to know

- Windows 10 or 11.
- Using a cheat stops achievements for that level.
- Some antivirus programs flag `ClawRecomp.exe` because it is new and unsigned. Its full source is in [src/installer](src/installer), and you can build it yourself.

## Thanks

- **CrazyHook** by Zax37, Cubuspl42 and TSxD. This release stands on their work.
- **Widescreen plugin** by TSxD and Emoon, **Quick Saves** by TSxD, **cnc-ddraw** by FunkyFr3sh.
- Everyone at **CaptainClaw.net**, who has kept this game alive for over twenty years.

Claw was made by Monolith Productions. This is a free fan project and isn't connected with or endorsed by
the game's owners.

The code written for this project (such as `src/installer`) is under the [MIT License](LICENSE). The license does not cover Captain Claw itself or anything taken from it, including its pictures, sounds, music, logo and the screenshots in `images/`, which belong to their owners. CrazyHook, the widescreen plugin, Quick Saves and cnc-ddraw keep their own authors' terms.

Made by MiAsimBilir.
