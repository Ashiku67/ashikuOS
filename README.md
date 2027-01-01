# ashikuOS

Free and open source. A macOS-style desktop for Windows 10 and 11: menu bar, Dock, Finder, Preview, Launchpad, Spotlight, Control Center, Mission Control, System Settings and widgets. One small program, nothing else to install.

**No account, no ads, no tracking. It collects no data about you and sends none anywhere.** [More on privacy](#privacy-and-safety)

<p align="center">
  <a href="https://github.com/Ashiku67/ashikuOS/releases/latest/download/ashikuOS-Setup.exe"><img src="docs/download.png" height="60" alt="Download ashikuOS for Windows"></a>
</p>
<p align="center">
  Free, for Windows 10 and 11. Open the file and press <b>Install</b>.<br>
  <a href="#install">Windows shows a warning?</a><br><br>
  <img src="https://img.shields.io/github/downloads/Ashiku67/ashikuOS/total?label=downloads&color=0A7AFF" alt="Number of downloads"> <img src="https://img.shields.io/github/v/release/Ashiku67/ashikuOS?label=version&color=34C759" alt="Latest version">
</p>

<p align="center"><img src="docs/demo.webp" width="100%" alt="ashikuOS in motion: the Dock in three parts, Spotlight, Finder with a PDF preview, Get Info and moving wallpapers"></p>

| Wallpapers, widgets | Preview, text settings |
| --- | --- |
| ![Settings](docs/settings.png) | ![Preview](docs/preview.png) |
| ![Widgets](docs/widgets.png) | ![Text](docs/text.png) |

![Get Info beside Finder](docs/get-info.png)

![Clear glass widgets on the Solar System wallpaper](docs/desktop-solar.png)

![Moving wallpapers](docs/wallpapers.jpg)

## What you get

- **Every app looks at home.** Red, yellow and green buttons on the left, by one rule for all apps: browsers, Adobe, Slack, dialogs, and older tools that draw their own window. It does not go by a list of names, so apps you install later follow it too.
- **A real Dock, in three parts.** The apps you keep, the apps that are open, and folders with the Trash. Pull an open app to the left and it stays. Drop an app or a folder on the Dock to keep it there, or lock the Dock so that nothing moves by accident. Magnification, running dots, hide by itself, on the left, bottom or right.
- **Finder instead of Explorer.** Icons, list and columns, Quick Look with the space bar, favourites from Quick access. Click a PDF, Word, text or picture file in columns and see it at the side. Sort by date and files stand under Today, Yesterday and so on. Paste a path to go straight to a folder.
- **Files the way your hands know them.** Select several with Ctrl, Shift or by drawing a rectangle, on the desktop and in Finder. Drag them into a folder, onto the Trash in the Dock, or to any place on the desktop, and they stay there. Delete moves them to the Trash, Ctrl+Z brings them back. It also undoes a copy, a move, a new name and a new folder. Right-click to compress files, open a ZIP, duplicate, or make a new text file.
- **Get Info.** Size, dates, picture dimensions, the app that opens it and a preview, in one small window. It works for files, folders, several things at once and whole disks.
- **Find anything fast.** Alt+Space opens Spotlight: apps, files, sums and web search.
- **All windows at a glance.** Mission Control, a Mac-style Alt+Tab, and a genie effect when you minimise.
- **A desktop that moves.** 15 animated wallpapers and 7 widgets.
- **Light by day, dark by night.** Set Appearance to Auto and choose the hours.
- **Text you can read.** Eight fonts, with size, thickness and spacing to your taste.
- **Notifications in one place.** A banner slides in with a short sound, a red bubble in the Dock shows how many are waiting, and the whole list is under the clock. Do Not Disturb is one click away, and you can switch off any app.
- **Two screens or more.** A menu bar on each one. Drag the screens into place, choose the main one, put the Dock on either, and give each its own wallpaper. It stays out of the way of a full-screen film, also while you work on the other screen.
- **Light on the computer.** Wallpapers stop moving when windows cover them or nobody is at the computer, and Light mode suits slower machines.
- **Stays up to date by itself**, if you want it to.
- **Easy to undo.** Your files and programs stay where they are. Quit, and the Windows taskbar, wallpaper and pointer are back.

## What it does not do

- It changes how Windows looks, not what Windows is. It does not run Mac apps, and games and programs work as before.
- The menus in the menu bar are the same for every app. They are not the app's own menus.
- Buttons and menus inside an app stay the way its maker drew them.
- Windows does not let it touch programs that run as administrator, so those keep their Windows title bar.
- The password box on the sign-in screen belongs to Windows and stays as it is.
- A click on a notification goes to the message or page it is about, if the app that sent it allows that. Otherwise it opens the app.
- Banners and their sound come from ashikuOS only while Do not disturb is on in Windows. Otherwise Windows shows its own, so that you never get two for one message. Bubbles and the list always work.
- With two screens at different scales (say 100% and 150%), the buttons may be off in size or place.

## Privacy and safety

- **Nothing about you is collected or sent.** No analytics, no crash reports, no account.
- **Updates are your choice.** ashikuOS asks once. If you say yes, it reads the public release page on GitHub once a day and downloads the new installer from there. As with any website, GitHub sees your internet address when that happens. A file that does not match the fingerprint GitHub gives for it is thrown away. If you say no, it never looks by itself.
- **Your settings stay with you**, in the `data` folder next to the program, together with your note, your picture and an error log. Delete the folder and they are gone.
- **Otherwise the internet is used only when you ask for it.** "Search the web" in Spotlight opens Google in your browser, and the links in About open their page.
- **What it looks at, and why.** It listens for Alt+Tab, Win+Tab and the Windows key to show its own switcher and Launchpad; other keys pass by and are never stored. It looks at the title row of windows to place the buttons, and takes a picture of a window or the screen for effects such as glass and genie. Those stay in memory and are never saved. For banners, bubbles and the list under the clock it reads the notifications Windows keeps on your computer, words included. It never saves or sends those words; it only notes which ones you have seen or cleared. Pictures in them are shown only if they are already on your computer. When you paste in Finder or open Go to Folder, it checks whether the text you copied is a path.
- **No administrator rights** to install or use. Two optional switches in System Settings > Lock Screen, "Clean page, like a Mac" and "Hide the Windows logo while starting", ask for them when you use them, because they count for everyone on the computer.
- **Check it yourself.** All the code is here, and you can build the program on your own computer with one command.

## Install

1. Download `ashikuOS-Setup.exe` from the [latest release](https://github.com/Ashiku67/ashikuOS/releases/latest).
2. Open it and press **Install**. No administrator rights are needed.

Prefer no installer? The zip on the same page holds the same program: unpack it and run `ashikuOS.exe`.

The program is not signed, so Windows may show "Windows protected your PC". Choose **More info > Run anyway**, or build it yourself as described below.

**Updates:** say yes when ashikuOS asks, or switch on "Update by itself" in System Settings > General. A new version is installed the next time ashikuOS opens, or at once with **Update Now**. Your settings stay. Versions up to 2.7 cannot do this yet: install the latest one by hand once.

To remove it, first switch off the options in System Settings > Lock Screen if you used them, so that Windows gets its own back. Then use Windows Settings > Apps, or run `Uninstall.exe` in `%LOCALAPPDATA%\Programs\ashikuOS`.

## Make it yours

- **Wallpapers that move:** Solar System, Circuit, Orbit, Code, Interface, Bezier, Silk, Hearts, Blossom, Together, Rain, Moon Cat, Ducks, Floating and Mist. They follow the mouse a little and stop while a window covers them.
- **Your picture:** your Windows profile picture shows in System Settings, or choose another one.
- **Text:** choose the font, size, thickness, letter edges, line spacing and kerning. Letter and word spacing work with ashikuOS, Inter, Poppins and Rubik.
- **Widgets:** clock (analog or digital), date, computer, calendar, note, photo and battery. Right-click a widget to change, move or remove it.
- **Startup and lock screen:** a dark startup screen with a soft tune, and an optional matching lock screen picture.
- **Open at login:** in System Settings > General. ashikuOS then starts through a task of your own in Windows Task Scheduler, because Windows opens the programs in its Startup list one after the other and can take minutes. Switching it off, or uninstalling, removes the task.
- **Ready behind the lock screen:** an option in System Settings > General. After Restart or Shut Down from the ashikuOS menu, Windows signs you in at the next start and locks at once, and ashikuOS opens meanwhile. Your password is still asked.
- **Light mode** for slower computers, in System Settings > General. It turns itself on with 2 processor cores or about 4 GB of memory.

## Use

- Quit: the logo in the top left > **Quit ashikuOS**. The Windows taskbar, wallpaper and pointer come back.
- Taskbar stuck hidden: run `Restore taskbar.bat`.
- Spotlight: Alt+Space. Launchpad: the Windows key or Ctrl+Alt+L (the Start menu is still there with Ctrl+Esc). Mission Control: Win+Tab. App switcher: Alt+Tab.
- Files, on the desktop and in Finder: Ctrl+A selects all, Delete moves to the Trash, Ctrl+Z undoes and Ctrl+Y does it again. Ctrl+D duplicates, Ctrl+I or Alt+Enter opens Get Info, and Shift+Delete deletes for good after asking. This covers what you did in ashikuOS since it was opened, not what was done in File Explorer.
- Dragging files moves them on the same disk and copies them to another disk. Hold Ctrl to copy, Shift to move. Desktop icons stand in a grid; right-click the desktop > **Clean Up** sorts them again.
- Finder: Space for Quick Look, F2 to rename, F5 to refresh, Ctrl+1/2/3 for icons, list and columns. Paste a copied path with Ctrl+V, or press Ctrl+L to type one. Ctrl+Shift+. shows hidden folders. Drag the edge of a column to make it wider; double-click it to fit the names. Folders pinned to Quick access appear under Favourites.
- The first start asks whether to keep **Refresh** in right-click menus. Change it later in System Settings > Desktop & Dock.
- Preview: arrow keys for the next picture, wheel to zoom, Ctrl+R to rotate the view. The file itself is not changed.
- Notifications: click the clock for the list. System Settings > Notifications has banners, sound, bubbles, hidden message text and a switch for each app.
- Displays: System Settings > Displays. Undo puts the screens back.
- Dock: drag to reorder, drag out to remove. Right-click an icon for options, including Change Icon. Right-click it also for **Keep Open Apps in Dock** and **Lock Dock**. Click a folder in the Dock for its newest files.
- Lightshot, when installed, gets its own icon in the menu bar.
- Real Mac icons: run `Export icons from my Mac.command` on your own Mac, then Desktop & Dock > Icons from your Mac > Import.

System Settings changes what it can itself and opens the matching Windows page for the rest.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This uses the C# compiler that is already part of Windows. `package.ps1` makes the installer and the zip in `dist`. `ashikuOS.exe --selftest <folder>` saves pictures of every screen.

## Good to know

- The Lake, Morning, Sunset, Dunes, Glow and Ribbon wallpapers are read from Windows 11 itself and are not part of this project. Without them, a painted wallpaper is used.
- Not made by or connected with Apple or Microsoft. The icons are original drawings or come from the apps on your computer.

## Support the dev

ashikuOS is free. If it made your day nicer, you can buy me a cup of coffee:

| <img src="src/pay/bkash.png" height="28" alt="bKash"> <img src="src/pay/nagad.png" height="28" alt="Nagad"> <img src="src/pay/upay.png" height="28" alt="Upay"> | <img src="src/pay/paypal.png" height="28" alt="PayPal"> |
| --- | --- |
| 01841410831 | paypal@ashikul.info |

## Licence

Code: [MIT](LICENSE). The interface fonts are made from Inter by `tools/make-fonts.py` and keep its licence, in `data/fonts`. Inter, Poppins and Rubik come along unchanged under the SIL Open Font License, each with its licence in its own folder there. The "Ai" logo belongs to Ashikul Islam and is not covered by the MIT licence. The bKash, Nagad, Upay and PayPal logos belong to their owners and are shown only to point to those services.

Made by [Ashikul Islam](https://ashikul.info/).
