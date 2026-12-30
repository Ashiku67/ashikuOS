# ashikuOS

Free and open source. A macOS-style desktop for Windows 10 and 11: menu bar, Dock, Finder, Preview, Launchpad, Spotlight, Control Center, Mission Control, System Settings and widgets. One small program, nothing else to install.

![Desktop](docs/desktop.png)

| Wallpapers and settings | Pictures in Preview |
| --- | --- |
| ![Settings](docs/settings.png) | ![Preview](docs/preview.png) |

## Install

1. Download `ashikuOS-2.3.zip` from the [latest release](https://github.com/Ashiku67/ashikuOS/releases/latest).
2. Unpack it and double-click `Install.bat`.
3. ashikuOS starts, with a shortcut on the desktop and in the Start menu. No administrator rights are needed.

The program is not signed, so Windows may show "Windows protected your PC". Choose **More info > Run anyway**, or build it yourself as described below.

To remove it, run `Uninstall.bat` in `%LOCALAPPDATA%\Programs\ashikuOS`.

## Use

- Quit: the logo in the top left > **Quit ashikuOS**. The Windows taskbar, wallpaper and pointer come back.
- Taskbar stuck hidden: run `Restore taskbar.bat`.
- Spotlight: Alt+Space. Launchpad: Ctrl+Alt+L. Mission Control: Win+Tab. App switcher: Alt+Tab.
- Finder: Space for Quick Look, F2 to rename, F5 to refresh, Ctrl+1/2/3 for icons, list and columns. Folders pinned to Quick access appear under Favourites.
- The first start asks whether to keep **Refresh** in right-click menus. Change it later in System Settings > Desktop & Dock.
- Preview: arrow keys for the next picture, wheel to zoom, Ctrl+R to rotate the view. The file itself is not changed.
- Dock: drag to reorder, drag out to remove. Right-click an icon for options, including Change Icon.
- Lightshot, when installed, gets its own icon in the menu bar.
- Real Mac icons: run `Export icons from my Mac.command` on your own Mac, then Desktop & Dock > Icons from your Mac > Import.

System Settings changes what it can itself and opens the matching Windows page for the rest.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This uses the C# compiler that is already part of Windows. `package.ps1` makes the zip in `dist`. `ashikuOS.exe --selftest <folder>` saves pictures of every screen.

## Good to know

- Your settings stay on your computer, in the `data` folder. ashikuOS sends nothing anywhere.
- The Lake, Morning, Sunset, Dunes, Glow and Ribbon wallpapers are read from Windows 11 itself and are not part of this project. Without them, a painted wallpaper is used.
- Not made by or connected with Apple or Microsoft. The icons are original drawings or come from the apps on your computer.

## Support the dev

ashikuOS is free. If it made your day nicer, you can buy me a cup of coffee:

| <img src="src/pay/bkash.png" height="28" alt="bKash"> <img src="src/pay/nagad.png" height="28" alt="Nagad"> <img src="src/pay/upay.png" height="28" alt="Upay"> | <img src="src/pay/paypal.png" height="28" alt="PayPal"> |
| --- | --- |
| 01841410831 | paypal@ashikul.info |

## Licence

Code: [MIT](LICENSE). The interface fonts are made from Inter by `tools/make-fonts.py` and keep its licence, in `data/fonts`. The "Ai" logo belongs to Ashikul Islam and is not covered by the MIT licence. The bKash, Nagad, Upay and PayPal logos belong to their owners and are shown only to point to those services.

Made by [Ashikul Islam](https://ashikul.info/).
