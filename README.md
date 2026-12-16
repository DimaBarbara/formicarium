# Formicarium

A mobile formicarium (ant farm) simulator for iOS and Android, built with Unity 2D and C#.

## Status

Playable prototype styled after the approved mockups (Claude design canvas "Гра про мурах: макети екранів":
colony choice, formicarium, ant close-up, care). Open `Assets/_Project/Scenes/Main.unity` and press **Play**;
for the phone layout set the Game view to a portrait size such as 1080 × 2340 or 1170 × 2532.
All pictures are drawn in code when the game starts; the only imported assets are the two fonts.

- Unity Editor: **6.7 LTS (6000.7.0f1)**
- Based on the Unity 2D cross-platform template (URP 2D, Input System)
- **Gamma colour space** (so the IMGUI screens and sprites show the mockups' exact colours;
  in Linear space with URP, IMGUI colours come out washed out)
- Asset serialization: Force Text; Version Control: Visible Meta Files; default editor mode: 2D
- UI language: Ukrainian, like the mockups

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

A young *Messor structor* (harvester ant) colony in an acrylic formicarium, seen at an angle from above:
31 chambers joined by tunnels on a printed board (moss, lava or oak), a glass arena box on the back-right
corner, a water chamber at the front, the queen and nursery on the left, two seed stores.

1. **Colony choice** — pick the board finish (Мох / Лава / Дуб) and press **Заселити жнеців**.
   The queen starts with 12 workers; other species are marked "скоро".
2. **Colony** (tab **Колонія**) — the formicarium with labels, a spotlight on a busy ant, ring gauges for
   temperature, humidity, food (days of stored seed) and cleanliness, and a card with the most urgent
   problem and a one-tap fix. Drag to pan, scroll or pinch to zoom. The gear opens speed ×1/×3 and a new colony.
3. **Tap an ant** — a close-up under a magnifier: role (forager, nurse, miller, queen), age, size, what
   she is doing now with progress and a fact, and today's diary. **Стежити за нею** follows her on the
   formicarium; **Дати імʼя** names her.
4. **Care** (tab **Догляд**) — water the nest (norm 50–70 %, mould above 85 %), set the heat mat under
   the arena (Вимк / Слабо / Сильно; nights are cold, norm 21–26 °C), put food in the arena (seeds ×20,
   a cricket for protein, honey water for sugar) and clean up (leftovers and a full midden lower cleanliness).
5. **Journal** (tab **Журнал**) — the colony's events. **Shop** (tab **Магазин**) is a placeholder.

Good care makes the queen lay more and the brood grow into new workers (protein speeds up larvae, sugar
keeps workers fit); dry, cold, dirty or hungry nests slow the brood, then kill brood and workers. One
in-game day is two minutes. The winter countdown on the care screen is cosmetic for now.

## Tests

Simulation logic is plain C# with no Unity references, covered by edit-mode tests:
**Window → General → Test Runner → EditMode → Run All**.

## Project structure

```
Assets/
  _Project/            # all game-specific content lives here
    Scripts/
      Simulation/      # Formicarium.Simulation: plain C#, no UnityEngine (nest, climate, ants, brood, colony)
      Game/            # Formicarium.Game: board painting, sprites, camera, input, screens (IMGUI), Ukrainian texts
    Editor/            # editor helper: keeps an open editor in Gamma colour space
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
      Fonts/           # Unbounded Bold, Nunito Bold/ExtraBold (SIL Open Font License, OFL-*.txt)
  Plugins/             # third-party native plugins and SDKs
```

The `.gitkeep` files only keep empty folders in git; delete them once a folder has real content.

## Build targets

| Platform | Notes |
|----------|-------|
| iOS      | Unity generates an Xcode project; sign and archive it in Xcode. |
| Android  | Build an `.aab` for Google Play. Keystores stay out of the repository. |
