# Coastal Survival

A single-player 3D survival prototype made with Unity. Explore an island, gather
resources, manage survival needs, craft supplies and place structures.

## Getting started

1. Install Unity Hub and Unity 6000.7.1f1 with the Windows build module if you
   want to build for Windows.
2. Clone this repository and add its folder in Unity Hub.
3. Open the project and allow Unity to import the assets and restore packages.
4. Open `Assets/Scenes/IslandSurvival.unity` and press Play.

## Controls

- WASD to move, mouse to look
- Shift to sprint, Space to jump
- E to interact or gather
- Tab for inventory, C for crafting, B for building
- R to rotate a placement, left click to place, right click to cancel
- H to eat, F5 to save, F9 to load, Escape to pause

## Project layout

- `Assets/Assets/Scripts` contains gameplay, inventory and interface code.
- `Assets/Assets/Models/Resource` contains resource models and textures.
- `Assets/Assets/Environment` contains island environment assets.
- `Assets/Assets/Editor` contains scene setup tools.
- `Assets/Scenes/IslandSurvival.unity` is the playable scene.

The public scene includes an original procedural survivor. The editor menu
Tools > Open Source > Install Original Survivor can recreate it.

## License

Original project code and assets are MIT licensed. See [LICENSE](LICENSE) and
[third-party notices](THIRD_PARTY_NOTICES.md) for exceptions and dependencies.
