# Formicarium

A mobile formicarium (ant farm) simulator for iOS and Android, built with Unity 2D and C#.

## Status

First playable prototype. Open `Assets/_Project/Scenes/Main.unity` and press **Play**.
Everything (nest, ants, seeds, HUD) is created from code when the scene starts; there is no imported art.

- Unity Editor: **6.7 LTS (6000.7.0f1)**
- Based on the Unity 2D cross-platform template (URP 2D, Input System)
- Asset serialization: Force Text; Version Control: Visible Meta Files; default editor mode: 2D

## Requirements

- Unity Hub + Unity **6.7 LTS (6000.7.0f1)**
- Editor modules: **iOS Build Support** and **Android Build Support** (with OpenJDK and Android SDK & NDK Tools)
- Xcode (for iOS builds, macOS only)

## Getting started

1. Sign in to Unity Hub and activate a licence (Personal is fine).
2. In Unity Hub: **Add → Add project from disk**, choose this folder, open it with 6000.7.0f1.
   The first open rebuilds `Library/`, which can take a few minutes.
3. Open `Assets/_Project/Scenes/Main.unity`.
4. **File → Build Profiles**: switch the platform to iOS or Android.
5. Before the first store build, set the company name and bundle identifier in
   **Project Settings → Player** (they are still the template defaults).
6. Always commit `.meta` files together with their assets.

## How to play

A side view of an acrylic formicarium with a young *Messor structor* (harvester ant) colony:
30 chambers joined by tunnels, a foraging arena on top, the queen in the deepest chamber,
the brood in the nursery next to her and two seed stores near the top.

- **Watch**: foragers walk out to the arena, pick up seeds and carry them down to a seed store;
  nurses fetch seed meal and tend eggs, larvae and pupae; the queen lays eggs.
- **Follow an ant**: tap or click it. The camera follows it and a panel shows its role, what it is
  doing and its health. Tap empty space or **Stop following** to let go; **Whole nest** zooms out.
- **Look around**: drag to pan, scroll or pinch to zoom.
- **Care** (buttons at the bottom):
  - **Water** adds humidity. Ideal is 40–70 %; the nest dries out over time, and above 85 % mould sets in.
  - **Heat** warms the nest with the heat mat. Ideal is 24–30 °C; it cools back towards 21 °C room temperature.
  - **Add seeds** scatters seeds in the arena for the foragers. The colony eats from the seed stores.
  - **Speed** switches between 1x and 3x.
- The top panel shows workers, brood, humidity, temperature, food and the colony's mood.
  Good care makes the queen lay more and the brood grow into new workers; neglect (dry, cold,
  no seeds) slows the brood, then kills brood and workers. If the queen dies, start a new colony.

One in-game day is two minutes.

## Tests

Simulation logic is plain C# with no Unity references, covered by edit-mode tests:
**Window → General → Test Runner → EditMode → Run All**.

## Project structure

```
Assets/
  _Project/            # all game-specific content lives here
    Scripts/
      Simulation/      # Formicarium.Simulation: plain C#, no UnityEngine (nest, climate, ants, brood, colony)
      Game/            # Formicarium.Game: drawing, camera, input, HUD; wraps the simulation
    Tests/
      EditMode/        # NUnit edit-mode tests for the simulation
    Scenes/            # Main.unity: the game scene
    Settings/          # URP 2D pipeline, renderer, volume profile, input actions
    Prefabs/
    Sprites/
    Animations/
    Audio/
    Materials/
    ScriptableObjects/ # data assets: species, food, upgrades
    Resources/
  Plugins/             # third-party native plugins and SDKs
```

The `.gitkeep` files only keep empty folders in git; delete them once a folder has real content.

## Build targets

| Platform | Notes |
|----------|-------|
| iOS      | Unity generates an Xcode project; sign and archive it in Xcode. |
| Android  | Build an `.aab` for Google Play. Keystores stay out of the repository. |
