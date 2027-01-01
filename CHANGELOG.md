# Changelog

## 3.3.0

1 January 2027

You can download maps for all zones from within MySEQ, and search for as many mobs as you like from one box. The map also draws faster.

### Before you upgrade

- MySEQ now runs as `client.exe`, not as a copy with a random name ending in `.bin`. If you allowed such a name in your firewall or antivirus, allow `client.exe` instead. The first start deletes the copies that older versions left in the folder.
- MySEQ no longer reads maps in the old `.map` format, only `.txt` maps. A zone that has only a `.map` file shows no map, so get a `.txt` map for it. If a zone has both, the `.txt` map is now used. Labels that you added to a `.map` file are not shown any more. MySEQ does not delete or change your `.map` files.
- `RGB.txt` was only used for `.map` files and is no longer included. You can delete it from the `cfg` folders.

### Alerts and filters

- The range circle alert now also sounds while MySEQ is minimized or spawns are turned off on the map.
- The range circle alert no longer repeats for a mob that stays in range when you are far above or below height 0.
- With the depth filter on, the range circle alert now uses the Z- setting for mobs below you, as the map does. Before, it used Z+ for them too.

### Mob searches

- One search box on the toolbar and a list of searches replace the six boxes and their Reset and L/F buttons. Type a name in the box and press Enter to add it to the list. There is no limit to how many you add.
- The list is in the new Mob Searches panel. It opens when you add a search, and you can show or hide it with the button next to the search box or in the View menu. Each search can be turned off, changed, moved or removed there, and shows how many mobs it finds.
- Mark and Hide replace L and F. Each search that marks mobs has its own ring color. If several searches find a mob, the last one in the list counts.
- A search can also look for a race, class, type or range of levels, for example clerics of level 50 to 55. In the toolbar box, `L:50` finds one level and `L:50-55` a range.
- Searches are saved, and stay the same in every zone.
- Hidden mobs can also be left out of the spawn list, with "Also hide in the spawn list". It is off at first. Alerts still work for hidden mobs.
- Searches now treat mobs that appear later like those that were already there, and always find pets, mercenaries, mounts and familiars.
- Searches and the View menu no longer undo each other. Mobs are shown on the map only if both allow it.

### Spawn list filters

- You can filter the spawn list by name too. Part of a name is enough.
- "Save as search" adds the filter to the mob searches, so those mobs stay marked on the map after you clear the filter or change zones.
- Moving the mouse over the spawn list no longer interrupts you while you type in the filters.

### Map

- **Download Maps** in the File menu downloads [Good's Maps](https://github.com/RedGuides/goodurden-maps) for all zones. MySEQ offers this once at the start if you have no zone maps. Maps of your own are kept, and labels that you added are put into the new version of the map.
- If you downloaded the maps this way, MySEQ tells you in the menu when there are newer ones. You can turn this off in the options.
- The map draws faster when spawn names are on. With many spawns, a frame takes about half as long when zoomed in.
- The map draws mob trails much faster. This helps most after you have collected them for a while.
- The map no longer copies two frames to the screen each time it draws.

## 3.2.0

30 December 2026

You can filter the spawn list, see and remove your alert filters in a window, and get Discord alerts for more kinds of mobs.

### Before you upgrade

- You still need 64-bit Windows 10 or 11 and the **.NET 11 Desktop Runtime (x64)**. If version 3.0.0 or 3.1.0 works, you have it. Otherwise, [download it from Microsoft](https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe) and install it once.
- Close MySEQ, then extract the zip over your old folder. Your settings, filters, timers and own maps are kept.
- The Discord webhook address is now saved encrypted. Version 3.1.0 and older cannot read it, so if you go back to one of them, enter the address again in the options.
- If you have edited files in the `cfg` folder, copy them somewhere else before you extract the zip, because it replaces them this time too. Then put only the lines you changed in the new folder `%APPDATA%\MySEQ\cfg`. Later versions leave that folder alone. [The README lists the files](https://github.com/Bishop-Software/myseqclient#your-own-names-and-colors). Changes to `Races.txt` and `Classes.txt` go in `Races.ini` and `Classes.ini`, as `number=name`.
- If your version is older than 3.1.0, read the notes for the versions in between too.

### Alerts and filters

- Discord alerts can now also be sent for hunt, caution and danger mobs. Choose which on the Alerts tab of the options. Only rare mobs are on at first.
- Discord alerts no longer need a sound. If Discord alerts are on and the sound for rare mobs is None, you now get messages for them.
- Discord gets at most one message every 3 seconds. Mobs that appear in between are sent together.
- "View and Remove Alert Filters" in the Edit menu lists the filters for the zone and for all zones, and can remove them.
- Adding a filter from the map or a list keeps the rest of the filter file, such as comments, and no longer deletes old `.conf` files.
- Spoken alerts take turns when there are several at once.

### Map, lists and spawns

- You can filter the spawn list by race, class, level and type. The bar above the list shows when a filter is on and how many spawns it leaves. Filters are cleared when you zone or close MySEQ, and alerts still work for spawns they hide.
- Select "Also on the map" to hide the same spawns on the map. To hide the filters, turn off "Spawn List Filters" in the View menu.
- The map no longer gets slower the longer mob trails are collected. MySEQ keeps the latest 20,000 places, each of them once.

### Settings and windows

- When MySEQ starts, it looks for a new version on GitHub. If there is one, the menu bar shows it with a link. Nothing is downloaded, and you can turn this off on the General tab of the options.
- Only your Windows account on this computer can read the saved Discord webhook address. If you copy your settings to another computer, enter the address again there.
- The options hide the Discord webhook address until you choose to show it.
- Your own zone, race, class and item names, colors and con levels can now be in `%APPDATA%\MySEQ\cfg`, where a new version does not replace them.

## 3.1.0

27 December 2026

The program has a shorter name, checks that it matches the server, and knows many more races and items.

### Before you upgrade

- You still need 64-bit Windows 10 or 11 and the **.NET 11 Desktop Runtime (x64)**. If version 3.0.0 works, you have it. Otherwise, [download it from Microsoft](https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe) and install it once.
- Close MySEQ, then extract the zip over your old folder. If you have edited files in the `cfg` folder, copy them somewhere else first, because the zip replaces them. Your settings, filters, timers and own maps are kept.
- `MySEQ.exe` is now `client.exe`. Delete `MySEQ.exe` and change your shortcuts, because the old program would start the old version.
- You can delete `cfg/BodyTypes.txt`, and `cfg/ConLevels.Ini` if you never edited it. The download no longer contains them.
- If your version is older than 3.0.0, read the notes for 3.0.0 too.

### New

- MySEQ checks that the server uses the same data format when it connects. If not, it tells you whether to update the client or the server. Older servers still work.
- `Races.txt` now has the names of all races in the game. 282 are new and 21 are corrected.
- 17 more ground items and 6 more kinds of NPC, such as Task Merchant, have names.
- The About window and the log now call the program MySEQ Client.

### Fixed

- With a `ConLevels.Ini`, mobs no longer all turn blue at levels that the file does not list. Those levels get the built-in colors.
- Closing MySEQ while it is connected no longer writes errors to the log.
- The map's tab no longer has a × in the dark theme.
- The names of Neriak - Fourth Gate, Bixie Warfront and The Vortex are corrected.

## 3.0.0

26 December 2026

These are the changes since version 2.5.0.1.

### Before you upgrade

- You need 64-bit Windows 10 or 11 and the **.NET 11 Desktop Runtime (x64)**. Windows does not come with it, and MySEQ does not start without it. [Download it from Microsoft](https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe) and install it once.
- Close MySEQ, then extract the zip over your old folder. If you have edited files in the `cfg` folder, copy them somewhere else first, because the zip replaces them. Your filters, timers and own maps are kept.
- Your settings are copied to new files the first time you start this version. The old files are not changed, so you can go back to your older version.
- You can delete `MySEQ.exe.config` from the MySEQ folder. Only older versions use it.

### New

- Dark theme. Choose Light, Dark or Same as Windows under **View > Color Theme**. MySEQ offers to restart to change the colors. Light is still the default, and colors you have chosen are kept.
- Text, icons and spawns are sharp and the right size on high-resolution screens.
- New toolbar and menu icons.
- The options window is easier to use. All tabs are visible and the options are in clearer groups. Filters is now called Alerts, and SMTP is now called Email.
- The field of view in the range circle can be turned on and off in the options.
- The zone list has 152 more zones, up to the Favors of Fortune expansion.
- The window no longer freezes while MySEQ waits for a server. The status bar shows "Connecting...", and you can stop or choose another server meanwhile.

### Alerts and filters

- Discord alerts are now sent for mobs on the global rare list.
- The Discord webhook address, and whether Discord alerts are on, are now remembered.
- A failed Discord alert no longer closes MySEQ.
- Alerts no longer stay off after you refresh the spawn list.
- Filters and searches now match names with punctuation, such as ``Bo`bark``.
- A search or filter that is not a valid pattern no longer makes new spawns disappear. It is treated as plain text.
- Names you change in the Add Filter box are now used.
- Each mob search box now uses its own text.

### Map, lists and spawns

- Data that arrives in several pieces is no longer garbled.
- Older .map files with 2D or damaged lines now load.
- Changing a map layer keeps the zone name and spawn timers, and no longer repeats every alert.
- Saving a map label turns on the layer it is on.
- The Speed column is now updated, and hidden invisible men stay hidden.
- The spawn list keeps its column widths.
- Moving the mouse over a list no longer takes you out of the box you are typing in.

### Settings and windows

- Settings are saved when you use Save in the options or Save Prefs in the File menu, also when several copies of MySEQ close together.
- Cancel or Esc in the options window now drops all your changes.
- The main window stays maximized after a restart, and opens on a screen that is connected.
- Spawn timers are saved when MySEQ closes.
- The saved email password is now protected by your Windows account. If you move your settings to another computer or account, enter it again.
- Switching characters no longer stops working after choosing one of characters 3 to 12.

## 2.5.0.1

21 April 2022

No release notes were published for this version. This list comes from its code.

- Added Discord alerts for rare mobs. Enter a webhook address in the options, where you can also send a test message, and turn the alerts on or off with the button on the toolbar.
- MySEQ now starts a copy of itself with a random file name.
- The window title no longer starts with "MySEQ Open".

## 2.5.0

19 February 2021

This list comes from the changelog and commits of the RedGuides version.

- Added 5 more mob search boxes to the toolbar.
- Each search box can look up mobs (L) or filter them out (F). The boxes are used from left to right: look up all goblins in the first and filter scouts in the second, and only the goblins that are not scouts are marked.
- Added searching by level to the search boxes, with `L:` and the level.
- Added Lookup Text and Lookup Name/Number to the View menu. They choose whether mobs that are found show text on the map, and whether it is their name or the number of the search box.
- Added zone filters for the primary and offhand items of mobs. Mobs with a matching item are treated as hunt mobs.
- Added menu items to show or hide map layers 1, 2 and 3.
- Added Always On Top to the View menu.
- `a_tainted_egg` in the Vish encounter now acts like a normal mob, so it can be looked up and added to filters.
- Fixed mobs that were found by a search losing their mark when they respawned.

## 2.4.1

No release notes for the client are known. The server's notes for 2.4.1 are dated 8 February 2014.

## 2.3.0

11 February 2012

- The positions.xml, which stores the docking windows locations and positions, will now be stored in the application data folder.
- The prefs.xml and myseq.xml will also be stored in the application data folder now too.
- Timers will no longer be loaded or saved for certain zones like guild lobby, nexus, poknowledge.
- The character selection in the pull down menu should now show the correct character checked.
- Fixed a bug that would cause the character selection menu to not list all the characters available to select.
- Fixed a bug that would cause the data stream between the client/server to become corrupted when switching characters.
- Removed the refresh list from the character selection menu as it is updated when the menu is pulled down automatically.
- Added to the options menu the ability to show the current character name in the application title right after the map name.
- Changed the way the server/client interact when running multiple clients and switching between them. This requires using the new server version to work correct.
- The level override in the options is no longer limited to having a max value of 85.
- The zone name in the window title will now come from what is looked up in the zones.ini file, when the map is loaded.

## 2.2.13

24 January 2012

- Selecting a Ground Item on the item list will now draw a line to the location, even if it is depth filtered.
- Using the Mob Search box, will now mark mob respawns on the map too.
- The corpse alerts settings will now work with the Mob Search Text box. If you do not want corpses to trigger alerts, then the Mob Search window will behave the same way.
- Made a few changes to how the mob name history is saved for spawn timers. This preserves the lists better.
- Added some code to help prevent the data stream from becoming corrupted. It has to do with processing incomplete packets of data. Let me know if server/clients lose sync more. I increased the size of the incomplete buffer. And at the end of processing a set of packets, I make sure the incompletebuffer is empty.
- Depth Filtering will be saved on a per zone basis. The client will remember the last setting for the depth filter being enabled or not for each zone. These settings are saved in the Application Data folder.
- Made some improvements on how the client updates while zoning. This makes the zoning a bit smoother.

## 2.2.12

14 December 2012

- Ground Items list background color now updates with list background color changes.
- The target window will now adjust size better so the in game date/time are not cut off.
- The target window will adjust height better when selecting spawn timers.
- Timers, Spawns, Players, Ground items, should no longer appear on tooltips while hovering on the map if they are depth filtered.
- Abbreviated the month in the target window so the minimum width is smaller.
- Added a new columns to the spawn timer list which will display a countdown of remaining time in seconds until respawn and the zone shortname.
- Selecting a mob on the map, with the left mouse button while pressing the control key, will now work correctly.
- Selecting a spawn timer on the map will now update show the selected item on the Spawn Timer List.
- Using the Control-Mouse Left button over a mob on the map, will now select the corresponding timer on the Spawn Timer List.
- The spawn timer list will change color as the countdown timer gets closer to zero.
- Added the ability to Sticky timers. Right clicking a timer on the Spawn Timer List, will have a check box to Sticky the timer. A stickied timer will continue to show even after you zone. No, it won't show the respawn. I am not a miracle worker. But you can see it count down from outside the zone. This is not persistent upon restart. I might add saving these later. But for now, they have to be stickied each time you use them like this.
- Changed the timers so that the Last Spawn Name, is now just Spawn Name. It will try to keep the name of possible named mobs listed here. It prefers mobs that start with a capital letter or a #.
- Made adjustments in client so that upon startup, it will not clear the target, if there was one already.

## 2.2.11

22 November 2012

- Updated Races.txt.
- Changed zoning some in the client to help work better with timers and appearance of spawns when zoning.
- Added a cfg/Zones.ini file with the short name and long name of zones. This text is what will now show in the map pane tab when the zone is found.
- Significant optimizations were made to the depth filtering code. CPU savings up to 40% are seen in some cases.
- Added a + symbol on the map for labels indicating the position where map text location indicates. This is similar to how the in game maps look. That way it is a bit easier to see the location the label specifies.
- If multiple map labels are at the same coordinates, subsequent labels will be shifted up when drawn on the map.

## 2.2.10

16 November 2012

- Closed the corner missing dot on map drawn player corpses.
- Players drawn on map will now have sharper edges.
- Purple border around players indicating they are invis will have better edges.
- The Character Selection list will now be dynamically updated when the File menu is opened.
- Updated GroundItems.ini. Added a lot of ornamentations and house items. There are still plenty missing, but I filled in quite a few holes.
- Fixed serveral exceptions triggered by files not existing, by checking if they exist first. Rather than rely on a try::catch
- Fixed out of range exception associated with the con colors array.

## 2.2.9

14 November 2012

- Map will readjust better when changing window size or state.
- Saved Settings will be better preserved when updating to a newer version.

## 2.2.7

26 October 2012

- Readded double buffering of the lists. This should make that annoying flickering go away again.
- The Mob Search text box now shows a descriptive faded text. More typical behavior of search boxes as we expect in windows applications.
- Mob corpses will now look more symmetric.

## 2.2.6

27 September 2012

- Improved handling of manually entering values for zoom and Z depth filtering in tool strip. Moving the mouse off the text box, will no longer steal focus. So it will work like we have traditionally come to expect entering values into text boxes in windows applications.
- Improved handling of Lookup text box in tool bar. Deleting the text, will work in place of hitting the reset button.
- Reverted pets/familiars con color changes, except on map. On map, they show the con color as gray. Elsewhere, they reflect the real con color. I am not sure which way I like this. Any input is desired on this change.
- LDON Objects will now show as con color gray on the map and lists.
- Additional CPU optimizations (minor)

## 2.2.5

21 September 2012

- Further reductions in the flicker of the spawn lists. The flicker should be mostly gone now.
- Added some optimizations for updating spawns that saves some CPU cycles.
- Fixed bugs associated with the Server Address list in options. Only the first two slots were working correctly. Putting server addresses in the additional slots would not function as predicted.
- There is now an option in the client to automatically connect to the server upon starting. The default for this is on. You can turn it off by unselecting the "Connect on Startup" in the File menu.
- Changed way pets are identified. The owner's spawn id is now sent over from the server. This will require both the server and client to be running at least version 2.2.5.
- Player pets, familiars, mounts, will now all show in the spawn list as grey, and on the map as grey. No more running in fear from a player's pet unnecessarily.

## 2.2.4

30 August 2012

- Added new email alerts. Email alerts are only for a zone and not global. Enable the email alerts by pressing the envelope icon on the toolbar. When MySEQ is started, it will always turn off the email alerts. Email alerts will require matching the full text name of the mob, including a # prefix if they have one.
- The settings for the SMTP server are in the options dialog on the SMTP tab.
- The email uses .net mail. The secure authentication only uses TLS as that is what's in .Net 2.0. This should work for emails like gmail and hotmail.
- Password storage and the connections are very basic. There is no certificate verification with the smtp server.
- The use network credentials option, will use the credentials used to log on to your computer (or your network) for the smtp login.
- If you want to receive the email alert as a text message, there are sms gateways for most wireless networks. A list of some of them are found here: http://en.wikipedia.org/wiki/List_of_SMS_gateways
- Updated Races.txt and Classes.txt.
- Fixed a bug with matching full text for alerts. It just flat out was not working. It should work now. To match a mob name beginning with #, matching full text, will require having the # in the filters too.
- Dynamic Alpha filtering of map lines will is now tied to the Depth Filter. If not enabled, a filtered map line will be completed blank. Enabled a faded line will be drawn.
- On the Options->Map tab, there is an option to set the alpha transparency setting of the faded map lines. A setting of 0 is completely transparent, with 100 being the non-transparent setting.

## 2.2.2

12 July 2012

- Fixed typo in one of the Item Alerts.

## 2.2.1

13 March 2012

- Selected targets will stay visible better in the Spawn List window. Moving cursor to the map window will no longer automatically lose focus of a previously focused list, i.e. Spawn List. With auto selection of targets, it will also change the focus to the spawn list when selecting a mob.
- The Spawn List, Spawn Timer List and Ground Item List are now double buffered. There should be no more flashing or blinking of the items in the lists.
- Because of the way Spawn List grid lines get distorted sometimes scrolling, the new default setting for list grid lines is now off. This is just a more visual tweak, that you only would notice scrolling the lists manually sometimes.
- Selecting a value for the map zoom from the pull down menu, will now change the map zoom.
- Uninstalling the client will no longer delete the maps folder if other files are present, such as player installed maps.

## 2.2.0

05 March 2012

- The target window will be smaller and more compact by default. If you want the larger detailed version, click the small target window option off under the map pulldown menu settings.
- Flashing skittles will have a more constant flash rate with changes in the update delay settings in the options.

## 2.1.1

05 January 2012

- Changed appearance for mobs identified using the lookup option in the toolbar. The is the start of some fancier skittles options. More to come.
- Performed some optimizations to reduce CPU utilization by the client.
- Client window position will be saved better when closing client.

## 2.1.0

30 December 2011

- Updated Docking Library to DockPanel Suite.
- Added option to hide search box in the list panels. This will now be hidden by default.
- Combined the toolbars. They are no longer moveable, since this caused issues with the docking panels.

## 2.0.3

30 November 2011

- Updated grounditems.ini from ACTORDEF data from 13th floor.
- Updated races.txt from dbstr_us.txt

## 2.0.2

25 November 2011

- Changed SOE map loading to do all the .txt maps, the same way the client does. It loads the .txt, _1.txt, _2.txt and _3.txt. This makes using the client default map folder work better.
- Alert rings are wider now, so they are more visible on the map. They are hard to miss now, and very distinct.
- Re-Added the Lookup text box for the map. It is on it's own toolbar now and called "Find Mob" now. Changed the color to blue for the looked up mobs, so it does not match any of the alert filters. For those that do not know what this is, it is like a temporary highlight, mark mobs, option for the map. Try it out. Type the mob name, press enter, tada. It is a wildcard based match, so pretend there is a * at the beginning and end of the mob name you type.
- Typing in mob names in the Find Mob box, will now match using spaces. You no longer have to type the underscore in place of spaces.
- The map now supports the 3 sizes of map labels setting for SOE maps. For SEQ maps, the size 2, is the default size. The small size 1 is 90% of the normal size. The large size is 110% normal size.
- Added option to add map text label's to the map.
  - Right clicking a mob, will bring up an option to add text where they mob was located when clicked. Adding text to the SOE map, saves the additional text to the _2.txt file (SOE maps) or .map file (SEQ maps).
  - Right clicking a spawn timer, will allow adding text at that spawn location. For locations where multiple mobs have spawned, it will search through the list looking for names that start with # or upper case letters.
  - Right clicking a mob name in the Spawn List, will work the same as adding map labels by clicking on mobs.
  - The spawn timer list can also be used to add map labels.
  - Right clicking a region with no mobs, will have the map label added at the current location of the player.

## 2.0.1

16 November 2011

- Mobs and Ground items can now be added directly to zone alert fiters by right clicking them from the map window. This brings up a context menu, that is different from the normal one in the map window.
- Updated the menus, including re-arranging where some items are located.
- There is now an option to hide the main menu, depth filtering toolbar, and status bar. Hiding the main menu will also show on the map context menu when it is hidden. It can be made visible again using the context menu of the map window with the menu bar hidden.
- Holding the control key down, while right clicking a mob on the map, will show that mob's spawn timer information (if it exists) instead of the mob information.
- The options menu will now remember it's previous location, when it is opened again. If the client is closed maximized, it is now possible to restore it to the normal windowed mode.

## 2.0.0

15 October 2011

- Added Ground Items List. Ground Items can now be depth filtered.
- Ground Items will also be able to match alerts. The cfg\GroundItems.ini is where it ties the description to the ActorDef. The alerts match the description text string.
- Alert/Filters colors are now clearer on the map. Hunt=Green, Caution=Yellow, Danger=Red, Rare=White.

## 1.28.1

12 October 2011

- Distinct and faded colors for Drawing pens will now be precalculated when map loads. This saves CPU cycles
- All map text distinct colors will also be precalculated.
- Added a Distinct Text option for map text under Depth Filter options. This allows more visible text like distinct lines.
- Cleaned up some of the depth filtering code to not recalculate pens hardly ever.
- Updated races.txt and bodytypes.txt from showeq.

## 1.28.0

02 October 2011

- Updated to compile with VS2010. Updated installer to Wix 3.0.
- Fixed some issues with built in con colors for Titanium/SoDalaya client.
- There is now a check box in options for alerts, to prevent corpses from triggering alert filters
- Alerts on maps will now be depth filtered with the NPCs to which they apply
- If an alert type matches a mob, no more alerts will match it. Only one match, then it will stop checking that mob against other alerts.
- If Auto Expand is off, the amount of zoom on a map with respect to actual map range will attempted to be maintained when changing zones.
- The range circle can now be reduced to a size of 0 to allow getting rid of it altogether on the map.
- Map text can now be depth filtered. SEQ format .map files, only have x,y for text so this requires using SOE style maps with x,y,z coordinates for text.

## 1.27.2

6 November 2009

- Fixed bug with spawn timers not saving with SOE or MapFiend maps.

## 1.27.1

25 October 2009

- Fixed bugs with listview sorts on SpawnID and SpawnTime.
- Split Corpse Filtering to NPC, PC, and My Corpses. These are on the View menu.
- Added option to display a countdown of timers on the Map->Show menu. When this is enabled, timers will show remaining seconds on the map when less than 2 minutes remain.
- Moved some of the identification code for pets, familiars, Mercs and Mounts to a location that is called less often in an effort to reduce CPU usage.

## 1.27.0

18 October 2009

- Fixed minor bugs with voice alerts.
- Fixed bug with alert prefix and suffix being added to Search.
- Hovering mouse on map will now preferentially identify actual NPCs and PCs over pets, mounts and familiars.
- Added Primary and Offhand item listing for spawns. The client now requires server 1.27 or higher to work due to change in data stream to support this. The items used for the text translation are from the GroundItems.ini. This is where to add additional items. The GroundItems.ini was created from the weapons header files in SEQ.
- Changed drawing order on map, so spawn timers will be drawn on top of corpses.
- Moved GroundItems.ini to be loaded into hash table for ground items and primary/offhand lookups. Updated GroundItems.ini file.
- Added logging option for spawns under the SpawnList menu. There can be a slight overlap of spawns while zoning due to NPC info for new zone being sent earlier than the zone name in the location in memory where the MySEQ server reads the zone.
- This version of client requires 1.27.0 or higher server version. This client is not compatible with older server versions.
- Fixed bug with pet regex matches for EQEmu servers."

## 1.26.2

07 September 2009

- Added lookup table for Sin and Cos function calls. This resulted in 20-30% reduction in CPU usage in some cases.
- Fixed so that on EMU servers for mobs having default directions, the lines will no longer show. Only real direction lines appear now.
- Fixed minor bug with mobs staying on alert after proximity alerts turned off.

## 1.26.1

16 August 2009

- Linked Go-Stop button to auto updated when client disconnects from server.
- Added Map option to show NPC level only above the skittles.
- Added Map option to turn on/off the Auto Expand of Maps when an NPC or PC is outside max map extents.

## 1.26

01 August 2009

- Removed voice selection options due to erroring out with some voices (bugfix).
- Added Filter options for depth filtering, so you can select what is filtered
- Added PVP display option for players on maps similar to SEQ.
- Added PVP level range in options to change settings for range of levels for PVP
- Added ability to display player and npc names on maps.
- Added built in selectable con colors for EQEmu Server client support.

## 1.25.2

7 May 2009

- Fixed bug with MapFiend Maps not loading correctly.

## 1.25.1

24 April 2009

- Minor editorial changes and bug fixes.

## 1.25

19 April 2009

- More tweaks to improve Spawn Timer accuracy and performance.
- Selecting a Spawn Timer will now identify the mob that last spawned on the map (if it is still alive). Even if mob is a roamer, it can be identified by selecting the Spawn Timer on list or map.
- Consolidated view options to a single list.
- Added several optimizations to reduce cpu usage (improvement is very noticable).
- Enhanced Depth Filtering (without dynamic alpha) to better view maps. Map lines filtered above will be faded and dashed. Lines filtered below will be faded only. Mobs below will be small dots while mobs above will be hollow circles of normal spawn size. Spawn points above will be normal size but faded. Spawn points below will be small size.

## 1.24.3

11 April 2009

- Changed index for cleared target.

## 1.24.2

11 April 2009

- Fixed Spawn Timers - Again

## 1.24.1

10 April 2009

- Fixed bug with Spawn Information Window not going away when set not to show in options.
- Fixed a bug with Map Resizing when no maps loaded.
- More little tweaks to timers.

## 1.24

9 April 2009

- Made minor changes to improve spawn sizing.
- Maps will now automatically resize on loading ensuring all map text is visible.
- Added support for displaying EQ game date and time. This requires server 1.24 or higher.
- Spawn Information Window will now clear, when you clear your target in game. This requires server 1.24 or higher.
- Made several fixes to timers. After establishing timers for respawns, the timers should be maintained even after zoning.

## 1.23.2

28 February 2009

- Fixed various bugs with menus not updating settings and check marks.
- Add yellow con range setting to ConLevels.ini. This will be a single setting for level 0. If the yellow range covers three, then the line will read 0=3. If set up for an EQEmu server, where it uses two levels for yellow, it would be 0=2.
- Collect Spawn Trails will now always be off on client startup and zoning.

## 1.23.1

20 February 2009

- Fixed some bugs in menus not updating all the time. Added items to menus in more convenient locations. Moved around menus to be more structure oriented.
- Playing a wav file for an alerts is now truely asynchronous. No more delays waiting for the sound to finish.
- Made improvements to the speech alerts. They now sound more like actual speech (what a concept). They are also asynchronous, in the sense that the map doesn't stop updating when there is speech alerts.
- Added back in the cfg/Conlevels.ini. It will use it if the file exists, otherwise the built in cons are used.
- Added dialog with filter/alert additions. This allows you to edit any text as it gets added.
- Changed Spawn Point colors slightly when counting down to spawn. At 120 Seconds Spawn Point turns yellow. At 90 Seconds Spawn Point turns orange. At 60 Seconds Spawn Point turns Red. At 30 Seconds, Spawn Point starts flashing red.
- Support for Shards of Dalaya: Included a SoDConLevels.ini and SoDmyseqserver.ini files, for working with Shards of Dalaya. These do not work with EQLive. Rename to ConLevels.ini, and put in the cfg folder to have proper SoD con colors. Rename the other to myseqserver.ini, and use with the server when connecting to SoD to have the proper offsets.

## 1.23

31 January 2009

- Cleaned up Map grid lines.
- Added ability to change color for map grid labels.
- Added more Map Optimizations.
- Improved Pet Identification.
- Changed Spawn Sizing to have less interpolation, making sharper skittles.
- Moved Folder Browser to .Net Framework.
- Fixed bugs with some alert settings being swapped.
- Moved FPS indicator to status bar.
- Fixed bug assocated with filters not always clearing before reloading.
- Updated Con Colors through level 50.
- Fixed a bug when adding Filters/Alerts, if the name contained an apostrophe, it would not match.

## 1.19.8

04 January 2009

- Performed Optimizations to lines on map loads to speed up map rendering. Minor bug fixes in Depth Filtering.
- Moved line filtering for Depth Filters based off variable settings.
- Minor tweaks to dynamic alpha line filtering. Fixed inverted z-axis on one of the map line points for SOE maps. It was weird, the point at one end of the line had the z-axis inverted, and the other did not. I found it when I was doing optimizations to connect the dots in map lines.
- Moved mapping to use scale and translate transforms. After the transforms and optimizations, map rendering is on the order of 6 times faster. The maps optimized and converted to SEQ .map format using the mapconvert.vbs (included) will provide the best performance. With new optimizations, the converted maps render up to 3 times faster. On my cheap old test computer (2.6 Ghz P4 laptop) the mapfiend Katta Castrum map would render in about 250 milliseconds. This is one of the biggest maps. With converting to SEQ .map format with mapconvert vbs, this map would render in 100 milliseconds (prior to transforms and optimization changes). With the new optimizations the mapfiend map in the native SOE format renders in 40 milliseconds. The optimized SEQ .map rendered in 32 milliseconds. The optimizations take a significant hit when depth filtering is turned on, but performance is still improved. There will be a few second delay before the Katta Castrum mapfiend map displays due to the optimizations. Only for the biggest maps is there any noticeable difference in the map loading times.
- Updated all con levels through level 44.
- Added Internet Search Option that is clickable from the Spawn List. The default option is to search Allakhazam’s for the mob name. There is a setting for this in the options, and it will use a formatted string. The default is set to "http://everquest.allakhazam.com/search.html?q={0}". The mob name will be entered where the "{0}" is located in the format string. If you change it to search differently, then don’t forget to put in the {0}.

## 1.19.7

25 December 2008

- Cleaned up history of spawn names. Now it will only keep the actual name, and not the extra 01, 02, 03, extra information. Only the base name will be used. Minor cleanup for timers storing spawn information.
- Updated all con levels through level 32.
- Proximity Alerts!!!!! The range circle around the player now functions as a proximity alert for mobs. If they come in the circle, with the alerts turned on it will play a system sound. The range circle size can be changed by dragging the outer circle. The proximity alert can be turned on and off by double clicking inside the range circle. If the hatch inside the circle is visible, then the alerts are turned on. If the hatch is not visible, then alerts are turned off. If a mob goes inside the alert circle it will have a flashing circle around it, unless the mob is targeted. Targeted mobs moving inside the circle, will not set off the alert, as it assumes you are already aware that the mob exist.
- Minor cleanup on some colors, where better choices could be made.

## 1.19.6

21 December 2008

- Compiled Docking.bmp as embedded resource, so no longer needs copied to the client folder.
- Removed the Vistypes.txt, SpawnTypes.txt and Conlevels.ini, and built them into the client. Used the pattern of the code from ShowEQ for the Conlevels so it can be updated easily if cons change. Updated all Con's through level 28.
- Invisible mobs will now show with a purple border. Invisible men types will be a purple skittle, the same as ShowEQ. Mobs or PCs that are invis type 2 (stealth) will have a flashing purple border.
- Spawn points will now appear on zoning, for zones where the timers have gone through a few spawn cycles of mobs to identify spawn locations.
- Added ability to clear the timers/spawns for a zone from the menu.
- Updated Spawn Timers Window to be selectable.
- Updated Spawn Information Window to display selected Spawn Points/Timers.

## 1.19.5

06 December 2008

- Removed Background drawing options. Windows generally reduces CPU usage of the client enough, that this is no longer needed. Fixed a bug with using map options that was introduced in 1.19.4.
- Optimized some checks in drawing alerts to speed up code. Performed some basic code optimizations for speed, reducing Math function calls, etc.
- Fixed a bug on first time start up, if you change the address of the ServerIP address used, it will now connect on pressing "Go". Before, you had to restart, or select the server you wanted from the menu again.
- Fixed a bug where the spawn timer list window was not clearing all the time. There were more issues, when there was not a map loaded, or if the desired map was not found.
- Added selection menu in Options, for selecting different hatch brush styles for the circle pattern around the player.
- Added Ability to Change Fonts for Map Text Labels

## 1.19.4

05 December 2008

- Moved mapping to .NET 2.0 managed double buffering. Turned on Anti-Aliasing. Moved spawn sizes to floats, so offsets won't be rounded. This helps clean up skittles on map some more.
- Fixed Spawn Timers to save and read properly.
- Updated filters to ShowEQ 5.xx compatibility. Added popup to Spawn Lists so you can add/edit/save/reload alerts. If you have old alerts, they will automatically be converted to 5.xx format and then deleted.
- Cleaned Up Menus some more.
- Some minor updates for voice alerts. There is now an option to select other voices when available.
- Fixed crash on startup that was caused by mouse movement trying to look up mobs, before loading has finished. Usually would happened if you connected to server, immediately after startup.
- Updated the Color Range Circle around the player to be more consistent with ShowEQ. Updated the con colors through level 10. More have changed at the lower levels probably.
- Fixed minor bug when on first time starting up, if you changed folders, the positions.xml and pref.xml would save elsewhere.
- Added ability to identify Mercenaries. They will now appear with a border the same color as players, except still being a round NPC spawn style skittle. Enhanced ability to identify player corpses a little better. It should work for all cases now. Added a small ring around selected mobs, the same way normal ShowEQ does.
- Added from 1.22, so if you exit while minimized or with the window off screen, the windows will be visible when you restart.
- Changed map loading to try and load SEQ .map format files first. If these are optimized, with the "mapconvert.vbs" script included, there is a significant increase in performance due to less lines needed drawn. Just copy this into the folder container your .txt SOE/Mapfiend maps, and run it. It doesn’t do any fancy iteration to make sure it gets rid of extra lines, but will do it sequentially in the file. Then it basically connects the dots, so sequential lines are drawn as longer lines connecting. Added minor changes to map drawing to try and reduce the number of pens destroyed and recreated during map draws.

## 1.19.3

8 November 2008

- Removed MQConsole and Radar.
- Updated Con Colors to use the 1.22.x style ConLevels.ini .
- Fixed Follow Player and Follow Target map options.
- Cleaned Up Menus.
- Changed the Force Black Lines options for maps to Force Distinct Lines. It will now always make lines distinct from background.

## 1.19.2

27 January 2007

- Added ground items back into client. Requires 1.19.2 server or greater.
- Added FPS indicator.
- Fixed bug with zoom/pan not readjusting screen using keyboard or map controls.

## 1.19.0

1 January 2006

- Fixed bug with saving preferences in wrong folder, making it appear that they were not saved.
- Fixed bug with Depth Filter not working when viewing SEQ maps (.map extension). Z-axis values were inverted.
- Added 'Force Black Lines' feature under the Map Settings. Enabling this will render all lines in black, ignoring color information in the map file. Greatly speeds up performance.
- Added 'Dynamic Alpha' feature under Map Settings. This is a special mode of Depth Filter where map lines are drawn with a varying transparency depending how far either endpoint is from the player (in 3D space). Lines with the closest endpoint <= 75 are drawn fully. Lines with the closest endpoint = 300 are drawn at about 1/8 transparency (ghosted). All other lines are drawn with varying transparency, with the closer lines being more full, and the farther ones being more transparent.
- Changed normal Depth Filter mode so that map lines that were previously not drawn, are now drawn, but with 1/8 transparency (ghosted). Map lines are ghosted if both endpoints differ from the player's Z-axis value by more than 75. This is a fixed value. The ZNeg and ZPos fields are only used to filter spawns, not map lines.
- Changed map loading order. We will now attempt to load maps like this:
  - zonename_1.txt (Sony format, actual game map)
  - zonename.txt (Sony format, mapfiend.net map)
  - zonename.map (SEQ format, mapfiend.net map)
  I did this because some of the mapfiend.net maps had incorrect values throughout them, messing up depth filtering. If you want more control over what gets loaded, just remove files from your client/maps folder that are being autoloaded. For example, if you do not want _1.txt maps being loaded, just remove them from client/maps.
- Changed filtering algorithm. The filters have never been shipped officially with version 1.X of MySEQ. Starting with this release, we ship the 6/2005 version 4 list of filters (special thanks to BlueAdept). There are two types of filter files now. The 'base' ones are named 'filters_zonename.conf' and are shipped with MySEQ. The 'custom' ones are named 'custom_zonename.conf'. If you have existing filter files, you will need to rename them (to the 'custom' format) for this new version to read them. The global file is now called 'custom_global.conf'. Do not make changes to the base filters, because they may change with new releases. Keep all your changes in the custom filter files.
- There are some new preferences saved, so this will automatically trigger a reset of your preferences file. Sorry.. that's they way it was designed. You will need to re-enter your preferences.
- Cleaned up the About box. We now have working hyperlinks to the forums.
- Changed some stuff with manual opening of a map file. It would not open the proper Alert files. Now it is a lot smarter.
- Improved drawing performance. After adding in the first attempt at the Dynamic Alpha feature, I noticed that the client was using 99% CPU resources to draw a map. The old client used about 55% (on my 2.2GHz test machine). In order to normalize things, I reduced the sampling rate from 250msec to 500msec in the client, and obtained the following CPU utilization information:
- Old Client

| Depth Filter | CPU Utilization |
| --- | --- |
| Off | 27% |
| On | 10%-27% |

  New Client

| Depth Filter | Dynamic Alpha | Force Black Lines | CPU Utilization |
| --- | --- | --- | --- |
| Off | Off | Off | 29% |
| Off | Off | On | 19% |
| Off | On | Off | 29% |
| Off | On | On | 20% |
| On | Off | Off | 39% |
| On | Off | On | 20% |
| On | On | Off | 43% |
| On | On | On | 18% |

  Because the old client filtered lines by not drawing them, the CPU usage actually dropped as more of the map was filtered out. The problem was that in most zones, this left too much of the map unrendered, and the depth filter was pretty useless. In the new client, all lines are drawn, but the ones that were previously filtered are ghosted in (drawn at 1/8 transparency). This is why you see the CPU utilization jump from 29% to 39% with Dynamic Alpha off. Also notice that by using the 'Force Black Lines' feature, you can cut the CPU utilization nearly in half. This is a nice option if you are using a slower system that runs the client.
- Added 6/2005 4.xx filters to zip release. Thanks BlueAdept!
- Added missing file, Docking.bmp, to zip release. This caused unhandled exception popup messages on some users' systems.
- Fixed a few typos I came across.

## 1.18.0

10 December 2005

- It's been awhile since the last update. Minimal changes to the client.
- Reversed priority of loading LoY maps over SEQ maps because the SEQ maps have problems and they also have inverted values, which affects the depth filter.
- Added new Microsoft Visual Express (2005) C# sln/project files to the source tree. Also fixed a bug with a missing file.
- Updated the cfg/Races.txt file from the latest Everquest dbstr_us.txt file.
- Updated the server (separate download) to work with the 12/7/05 patch. Added four debug modes to the server to allow for easier offset hunting.
- Changed MyShowEQ in About box to MySEQ Open.
- Added simple Makefile to generate binary releases.
- The new client was built with Microsoft NET v2.0, so you may need to update to NET v2.0 to use it. Previous releases used NET v1.0 and NET v1.1. NET v2.0 can be downloaded free here. The server does not use NET, only the client.

## 1.17.0

19 October 2004

- Changed the way the client requests packets from the server - you will need version 1.17.0+ of the server. (This will enable us to configure separate update frequencies for each packet type)
- Fixed synchronisation of the map context menu.
- Made the border colour of Player Characters configurable.
- Added 42's Radar changes.
- Added 42's "Powesaving mode" - and can now configure options for foreground and background working.

## 1.16.3

30 September 2004

- Fixed up spawnInfo so that X contains the X co-ordinate for Player + Spawn packets. (They are still reversed in the packet stream - I will probably release a new server to correct this soon)
- Changed the way "Center on Player" works to restore the original behavior but add in the ability to keep the player or target centered "Follow None" = Do not scroll the map "Follow Player" = move map to keep player in view "Follow target" = move map to keep target in viewtered on screen Keep Centered" = The follow target (either player or target) will remain in the same position on the screen, even if this causes most of the map to be off the screen.
- Integrated 42!'s latest changes for doing a quick lookup for spawns by name.

## 1.16.2

28 September 2004

- Added all missing Con Level Information - please post feedback if any of the con level data is incorrect.
- Fixed the MobInfo panel background color. (Thanks CybMax for spotting it).
- Added the ability to select which character to monitor when multiboxing. Note: The list does not refresh automatically - you must click on the refresh menu item. (this is an attempt to keep the overhead of this feature to a minimum). Also Note that a new server version is required for this to work...
- Added 42!'s ability to select a point on the map for navigation purposes. Shift Left-click on the map to toggle the selected point. (I changed 42's code a little to preserve the default behavior for selecting spawns, also made the line dashed so that it is easy to distinguish from the selected spawn)

## 1.16.1

18 September 2004

- Updated program to read con level data from an ini file.
- Updated Con Level Information to include level 66-70 (using extrapolated data)
- Added new race names for OOW
