# MySEQ client

MySEQ client is a Windows map viewer for EverQuest. It draws the map of your current zone and shows spawns, ground items and spawn timers on it. It can also alert you by sound, speech, email or Discord when a spawn you are looking for appears.

The client does not read the game itself. It gets its data over the network from a separate **MySEQ server**, which is not in this repository. You need a running server before the client can show anything.

## Install and start

You need 64-bit Windows 10 or 11 with the **.NET 11 Desktop Runtime (x64)**. Windows does not come with it: [download it from Microsoft](https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe) and install it once.

1. Download `myseq.client.<version>.zip` from [Releases](https://github.com/Bishop-Software/myseqclient/releases). If there is no release yet, [build the client](#build) instead.
2. Extract it to a folder you can write to, such as `C:\MySEQ`. Do not use `Program Files`: the client writes to its own folder.
3. Start your MySEQ server.
4. Run `client.exe`.
5. Choose **File > Options** and enter the server's address and port. The defaults are `127.0.0.1` and `5555`.
6. Choose **File > Connect**.

The download has only a default map. **File > Download Maps** gets [Good's Maps](https://github.com/RedGuides/goodurden-maps) for all zones, and later updates them without changing maps of your own or maps that you added labels to. You can also put your own zone maps in the `maps` folder, named `<zone>.txt`, with optional layers `<zone>_1.txt`, `<zone>_2.txt` and `<zone>_3.txt`.

When it starts, the client asks GitHub whether there is a newer version. If there is, the main menu shows its version, with a link to the download page. The client does not download or install it, and sends nothing about you or your settings. To turn this off, clear **Look for a new version when MySEQ starts** under **File > Options**.

## Where files are kept

Settings are in `%APPDATA%\MySEQ`.

When you upgrade from an older version, the client copies your settings from `prefs.xml`, `myseq.xml` and `discord.xml` to new `.json` files. It leaves the old files alone, so you can go back to the older version. Changes you make after upgrading are not in the old files. Once you no longer need the older version, you can delete them. `myseq.xml` may contain your email password, which older versions encrypted only weakly.

These folders are next to `client.exe` by default. You can change them under **File > Options**, on the **Folders** tab.

| Folder | Contents |
| --- | --- |
| `maps` | Zone maps |
| `filters` | Alert lists, for all zones and for each zone |
| `timers` | Saved spawn timers |
| `cfg` | Zone, race, class and item names. A new version replaces these files |
| `logs` | One log file per day |

### Your own names and colors

Do not edit the files in the `cfg` folder next to `client.exe`, because a new version replaces them. Create the folder `%APPDATA%\MySEQ\cfg` and put files with only your changes there. MySEQ uses them first, and takes everything else from its own files. Restart MySEQ after a change.

| File | Example |
| --- | --- |
| `Zones.ini` | `[Zones]` on the first line, then `qeynos=South Qeynos` |
| `GroundItems.ini` | `IT1_ACTORDEF=My sword` |
| `Races.ini` | `12=Gnome`, with the number of the race |
| `Classes.ini` | `2=Cleric`, with the number of the class |
| `ConLevels.ini` | See below |

An unknown race is shown with its number, for example "1008: Unknown".

To use your own con colors, create `ConLevels.ini`. Levels that are not listed get the built-in colors. A `ConLevels.ini` in the `cfg` folder next to `client.exe` still works too.

```ini
[Con Levels]
; Your level = highest gray / highest green / highest light blue
80=59/64/75
; Levels above you that are yellow
0=3
```

## Mob searches

Type part of a name in the Mob Search box on the toolbar and press Enter. The search is added to the Mob Searches panel, and the mobs it finds get a ring on the map. `L:50` finds a level and `L:50-55` a range of levels.

In the panel:

- Click Add or Edit, or double-click a search, to also choose a race, class, type and ring color.
- Click Mark or Hide to switch between them. Hide removes the mobs from the map, and with "Also hide in the spawn list" from the list too. Alerts still work for them.
- Untick a search to turn it off, and press Delete to remove it.
- Drag a search, or press Alt+Up or Alt+Down, to move it. If several find the same mob, the last one counts.

"Save as search" in the filters above the spawn list adds the current filter as a search.

Searches are saved and are the same in every zone. The button next to the search box and View > Mob Searches show or hide the panel.

## Build

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Run this from the repository root in PowerShell:

```powershell
dotnet build MySEQ.client.sln -c Debug -p:Platform=x64
```

The program is then in `bin\Debug`. Only x64 is supported. To make the single `client.exe` that releases contain:

```powershell
dotnet publish MySEQ.client.csproj -c Release -p:Platform=x64 -o bin/Publish
```

## Test

Build first, then run:

```powershell
dotnet test tests/bin/Debug/MySEQ.Tests.dll
```

## Protocol

The server's repository [describes what the client and the server send each other](https://github.com/Bishop-Software/myseqserver/blob/develop/docs/protocol.md).

## License

GPL version 3 or later. See [LICENSE](LICENSE) and [NOTICE.txt](NOTICE.txt). Licenses of third-party components are in [licenses](licenses).
