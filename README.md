# Chud Menu

A wrist menu for Gorilla Tag. Needs [BepInEx 5](https://github.com/BepInEx/BepInEx).

Modding can get your account banned.

## Install

**[Download the DLL](https://github.com/Plmokni00/Chud-menu/releases/download/v1.0.0/Chud.Menu.dll)** and put it in `Gorilla Tag/BepInEx/plugins`. Delete any older Chud Menu DLL from that folder.

GitHub also builds every push: open a run under **Actions** to get that build.

## Build it yourself

```
dotnet build Chud-Menu.csproj -c Release
```

With the game in Steam's default folder this builds against your copy of it and puts the DLL in `BepInEx/plugins`. For another folder, add `-p:GameDir="D:\Games\Gorilla Tag"`.

Without the game it builds against `.github/stubs`, which declares only the parts of the game the menu calls. If a new mod uses something else from the game, declare it there too or the GitHub build fails.

## Use

- **VR:** hold Y to open the menu and press with your other hand. Guns: grip aims, trigger fires.
- **PC:** press Q to open the window on your screen, with or without a headset. Click with the mouse, scroll for more, right click a setting to go back one, and drag the top bar to move it. When it is closed, right mouse is grip, left mouse is trigger, G is A, F is B and T is X.
- **Search:** on PC, click the box at the top of the window and type. In VR, press Search on the first page: a keyboard comes up in front of you with the menu above it, and both follow you. Press the keys with either hand. Close ends the search. If you hold Y to open the menu, hold it while you press Close to get the menu back on your hand, or it closes too. Your menu button also ends the search, and with Toggle Menu on it closes the menu. On PC, Enter keeps the results and Esc clears them.
- **Room Mods > Players** lists everyone in the room. Pick someone to teleport to them, mute them, copy their ID, or see their platform, FPS and rare cosmetics.
- **Macros:** turn on **Macro Recorder** and hold left trigger to record what you do (G on PC), up to 5 minutes. Let go, open the menu, and save it with a name. Each saved macro is its own button: turn it on and a ghost with its name waits at the start. Stand on the ghost and hold right trigger to play it (G on PC), and let go to stop. **Macro Gun** records someone else: grip aims, and hold trigger while they move. With **Settings > Loop Macros** on it repeats while you hold. They are files in `Gorilla Tag/Chud Menu/Macros`, so you can share them: drop one in and open the Macros category again. If you use Right Hand, the triggers swap.
- **Settings > Menu Layout** switches between Tiles, Slim, Classic and Frame.
- Put mp3, wav or ogg files in `Gorilla Tag/Chud Menu/Sounds` for the soundboard.

## Code

| File | What is in it |
|---|---|
| `Plugin.cs` | Where the menu starts |
| `Catalog.cs` | The tabs and what is in them |
| `Movement.cs`, `Macros.cs`, `Visuals.cs`, `Fun.cs`, `BodyMods.cs`, `TagMods.cs`, `MasterMods.cs`, `RoomMods.cs`, `Safety.cs`, `Soundboard.cs`, `Options.cs` | The mods, one file per tab |
| `Theme.cs`, `Layout.cs` | Colors and how the menu looks |
| `KeyLayout.cs`, `Keypad.cs`, `Follow.cs` | The VR keyboard, and how it follows you |
| `Players.cs` | The list of players |
| `Route.cs` | One recorded macro and its file |
| `ToastCard.cs`, `Toasts.cs` | How notifications look, and how they move |
| `Mic.cs` | Puts sounds and effects into your voice |
| `Hooks.cs` | Changes to the game itself |

`dotnet run --project .github/tests` checks the layout. Add a file name to draw the panel in every theme: `dotnet run --project .github/tests preview.html`.

Made by Jolyne/Sayori.
