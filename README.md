# Sugar Shack

A cozy clicker/idle game about maple sugaring: tap trees, collect sap, boil it into syrup, sell jars, and grow from one bucket to a sugarhouse that runs while you're away.

Built in Unity for PC first, then mobile and console. This is the **playable prototype**: placeholder low-poly shapes seen from an isometric camera, rendered with an 8-bit pixel art look, but the full game loop works.

Design doc: [Maple syrup game design](https://claude.ai/artifact/2rqs4ugTayEgPz8NtNKPFc)

## Open and play

1. Clone this repo.
2. In Unity Hub, choose **Add > Add project from disk** and pick the cloned folder. Open it with **Unity 6.7** (the Hub may ask which version; pick 6.7).
3. The first open takes a few minutes while Unity imports packages. A setup script then creates `Assets/Scenes/Main.unity` and adds it to the build.
4. Press **Play**. The whole world is built in code, so any open scene works.

If Unity asks to enable the new Input System and restart, say **Yes**.

After the first open, commit the generated `.meta` files and `ProjectSettings/` folder so everyone shares the same asset IDs and settings.

### Screens

- **Woodlot:** tap maples and collect sap into the gathering tank.
- **Sugarhouse:** outside shows the steaming shack and tank; go inside to tend the fire and watch the sap boil. The boiling rig changes as you upgrade (kettle, flat pan, evaporator).
- **Farm stand:** sell jars to the customers who line up.

### Controls

| Action | Mouse / touch | Gamepad | Keyboard |
| --- | --- | --- | --- |
| Tap a tree / collect sap / stoke / sell | Click or tap it | Bumpers or d-pad to choose, A to use | A/D or arrows to choose, Space to use |
| Move between screens | Buttons at the top, or click a signpost | Triggers | Q / E |
| Go into / out of the sugarhouse | Click the sugarhouse or the door, or the top button | Select it and press A | Select it and press Space |
| Shop | Shop button | Y | Tab or B |
| Close menu | Click the button | B | Esc |

### Useful menu items

- **Sugar Shack > Erase Save Data** starts fresh.
- **Window > General > Test Runner > EditMode** runs the game-rule tests.

## How the code is laid out

```
Assets/SugarShack/
  Scripts/Core/        Pure C# game rules, no Unity dependency (state, simulation, shop, weather, balance numbers)
  Scripts/Runtime/     Unity side: GameManager, save system, input, world building, HUD
  Editor/              First-open setup and menu items
  Tests/EditMode/      Unit tests for the game rules
```

- **All tuning numbers** are in `Scripts/Core/GameBalance.cs`.
- **Game rules** are in `Scripts/Core/Simulation.cs` and `Upgrades.cs`. The same code runs the live game, offline progress, and the tests.
- **Input** goes through `GameInput.cs`, which reads mouse, touch, keyboard and gamepad through the Input System package (or the legacy Input Manager if that's what the project uses).
- **Saving** is JSON in `Application.persistentDataPath`, behind an `ISaveStorage` interface so console save APIs can be plugged in later. It autosaves every 30 seconds and when the app is paused or closed.

## The 8-bit look

The world camera draws into a small image about 256 pixels tall (`PixelRenderer.cs`). That image is scaled up with hard pixels and snapped to a 16-color palette with dithering (`Resources/Shaders/PixelPalette.shader`). All object colors come from that palette (`Palette` in `Art.cs`). The HUD stays sharp on top and uses the pixel font **Press Start 2P** by CodeMan38, licensed under the SIL Open Font License (`Resources/Fonts/PressStart2P-OFL.txt`).

To make it chunkier or finer, change `PixelRenderer.TargetHeight`.

## Before publishing (not in the prototype)

- Real 3D low-poly art, music and sound
- Console save storage and platform services
- Mobile and console builds, store pages
- Equipment tiers 4 and 5, specialty products, the off-season, tree growth
