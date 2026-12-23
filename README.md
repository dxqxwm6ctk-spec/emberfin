# Emberfin

A landscape arcade game for Android and iOS. The sea went dark; you are a small fish that eats light. Eat what is smaller, avoid what is not, grow through five sizes and choose a new power at each one. 216 dives in eighteen seas: nine by day, nine after dark, plus an endless drift. Playable in English and Arabic.

![Emberfin running](Docs/first-look.png)

Code and folders keep the working title Lumivore; players only ever see Emberfin.

Unity 6000.5.0f1, URP. Art is generated in Blender from `Art/src`; everything else is C#.

## Run it

- Open the folder in Unity and play `Assets/Lumivore/Scenes/Main.unity`.
- Desktop controls: arrows/WASD or hold the mouse to swim, space or right click to dash, Esc to pause.
- Phone controls: drag anywhere on the left to swim, tap the right side to dash.

## How it is put together

| Folder | What it holds |
|---|---|
| `Scripts/Core` | Rules (pure, unit tested), save file, audio, haptics, ad interface |
| `Scripts/Data` | ScriptableObject types: species, heroes, biomes, levels, changes, missions |
| `Scripts/Gameplay` | One dive: player, fish brains, spawning, camera, sea, effects. Raises events, knows nothing about screens |
| `Scripts/UI` | Design tokens, widgets, screens, `App` (routing) and the playtest bot |
| `Editor/ProjectBuilder.cs` | Builds every asset from the tables inside it |
| `Shaders` | Water, fish (swim, jaw and puff on the GPU), props, rays, surface |

## Change or add content

Edit the tables in `Editor/ProjectBuilder.cs`, then run **Lumivore > Rebuild project content**. Hand edits to assets in `Data/` are overwritten by that command.

- New dive: edit a line in `Dives` (twelve per sea; the format is described above it). New biome: a row in `Biomes` plus its images in `Art/Env`.
- New fish: model it in `Art/src/species.py`, export, add a row in `Species`.
- New playable fish or change: a row in `Progression`.
- The leap out of the water: edit the keys in `Art/src/leap.blend`, then `blender -b Art/src/leap.blend -P Art/src/leap.py -- export`. `./play.sh out -mode leap -level 0` checks and photographs it.

## Test and balance

```
./unity.sh Setup            rebuild content
./cycle.sh setup            rebuild content and the Windows test player
./play.sh out -level 4 -seconds 40    the bot plays one dive and saves screenshots to Build/shots/out
FIRST=0 ./balance.sh 1      the bot plays the 108 day dives, headless, one result line each; FIRST=9 for the 108 night dives
```

Unit and content tests: Window > General > Test Runner > EditMode.
The bot only exists in development builds and uses its own save folder.

## Build

- Android test APK: **Lumivore > Build > Android APK**.
- Google Play bundle: **Android App Bundle**. Signing is read from `LUMIVORE_KEYSTORE`, `LUMIVORE_KEYSTORE_PASS`, `LUMIVORE_KEY_ALIAS`, `LUMIVORE_KEY_PASS`.
- iOS: **iOS Xcode project**, then archive on a Mac or in CI.

## Before release

- Check that the name "Emberfin" is free as a trademark and in both stores; the bundle id `com.alhasan.emberfin` cannot change after the first upload.
- Rewarded ads: implement `IRewardedAds` with your ad SDK and assign it to `Services.Ads`. Until then release builds hide every ad offer.
- Fonts are based on Inter (SIL Open Font License); keep the licence with the game.

## Devices

One build per store covers every screen shape from square to ultra-wide.

- App Store: iPhone, iPad, and Macs with Apple silicon through the iPad app
- Google Play: phones, tablets, foldables, Chromebooks, and Windows through Google Play Games

| | Swim | Dash | Menus |
|---|---|---|---|
| Touch | drag the left thumb | tap the right side | tap |
| Mouse | hold and point | right click, or double click on a Mac | click |
| Keyboard | arrows or WASD | Space | arrows, Enter, Escape |
| Gamepad | left stick or d-pad | bottom button | d-pad, bottom button, right button to go back |

`./play.sh OUT -mode hands -hands keys|pad|pointer` drives the real menus and a dive through each of these.
