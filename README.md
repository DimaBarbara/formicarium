# Formicarium

A mobile formicarium (ant farm) simulator for iOS and Android, built with Unity 2D and C#.

## Status

Empty Unity 2D project (URP 2D renderer), ready for development. It has one starter scene,
`Assets/_Project/Scenes/Main.unity`, which is also the only scene in Build Settings.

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

## Project structure

```
Assets/
  _Project/            # all game-specific content lives here
    Scripts/
      Core/            # bootstrap, game loop, save/load, services
      Colony/          # colony state: queen, brood, population, resources
      Ants/            # ant agents: castes, needs, behaviour, pathfinding
      Habitat/         # formicarium: chambers, tunnels, substrate, climate
      UI/              # HUD, menus, screens
      Platform/        # iOS/Android specifics: input, notifications, IAP
    Scenes/            # Main.unity: starter scene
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
