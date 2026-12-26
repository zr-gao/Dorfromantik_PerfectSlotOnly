# Dorfromantik_PerfectSlotOnly

A mod for game Dorfromantik https://store.steampowered.com/app/1455840/Dorfromantik/ that diables all tile slots that does not allow perfect placement of current tile. Toggle **CapsLock** state to turn the mod on/off.

While the mod is on, press **]** or **[** (or the forward or back mouse button) to raise or lower the minimum number of matching sides (1 to 6) a slot needs to stay available. The current minimum and the number of available slots are shown in the bottom left corner.

See Releases for download and installation instructions.

Written in C# and compiled using Visual Studio 2022. To build from the command line, run `dotnet build -c Release -p:GameDir="<game folder>"`; the game folder must contain BepInEx.
