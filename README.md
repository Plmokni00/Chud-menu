# Chud Menu

A wrist menu for Gorilla Tag. Needs [BepInEx 5](https://github.com/BepInEx/BepInEx).

Modding can get your account banned.

## Install

**[Download the DLL](https://github.com/Plmokni00/Chud-menu/releases/download/v1.0.0/Chud.Menu.dll)** and put it in `Gorilla Tag/BepInEx/plugins`. Delete any older Chud Menu DLL from that folder.

GitHub also builds every push: open a run under **Actions** to get that build.

## Try it in VR without the game

**[plmokni00.github.io/Chud-menu](https://plmokni00.github.io/Chud-menu/)** in your headset's browser. It is a copy of the menu in a small map with fake players, so it shows how things look and feel, not whether they work in the real game.

## Build it yourself

```
dotnet build Chud-Menu.csproj -c Release
```

With the game in Steam's default folder this builds against your copy of it and puts the DLL in `BepInEx/plugins`. For another folder, add `-p:GameDir="D:\Games\Gorilla Tag"`.

Without the game it builds against `.github/stubs`, which declares only the parts of the game the menu calls. If a new mod uses something else from the game, declare it there too or the GitHub build fails.

## Use

- **VR:** hold Y to open the menu and press with your other hand. Guns: grip aims, trigger fires.
- **Flat screen:** Q opens it and the mouse clicks. Right mouse aims, left mouse fires, F is B and G is A.
- **Settings > Menu layout** switches between New, Modern and Normal.
- The dot left of a mod pins it to the Pinned tab.
- Put mp3, wav or ogg files in `Gorilla Tag/Chud Menu/Sounds` for the soundboard.

## Code

| File | What is in it |
|---|---|
| `Plugin.cs` | Where the menu starts |
| `Catalog.cs` | The tabs and what is in them |
| `Movement.cs`, `Visuals.cs`, `Fun.cs`, `BodyMods.cs`, `TagMods.cs`, `MasterMods.cs`, `RoomMods.cs`, `Safety.cs`, `Soundboard.cs`, `Options.cs` | The mods, one file per tab |
| `Theme.cs`, `Layout.cs` | Colors and how the menu looks |
| `ToastCard.cs`, `Toasts.cs` | How notifications look, and how they move |
| `Mic.cs` | Puts sounds and effects into your voice |
| `Hooks.cs` | Changes to the game itself |
| `index.html` | The VR demo. Needs the same change when you change the layout, the colors, or a mod's name or tip |

`dotnet run --project .github/tests` checks the layout. Add a file name to draw the panel in every theme: `dotnet run --project .github/tests preview.html`.

Made by Jolyne/Sayori.
