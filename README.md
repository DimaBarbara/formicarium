# Formicarium

A mobile formicarium (ant farm) simulator for iOS and Android, built with Unity 2D and C#.

## Status

Empty project skeleton. Only the folder structure, `.gitignore` and this README are committed so far.
`ProjectSettings/` and `Packages/` have not been generated yet: they are created by the Unity Editor
the first time the project is opened (see Getting started).

## Requirements

- Unity Hub + a Unity LTS Editor version
- Editor modules: **iOS Build Support** and **Android Build Support** (with OpenJDK and Android SDK & NDK Tools)
- Xcode (for iOS builds, macOS only)

## Getting started

1. In Unity Hub, create a new project with the **2D (URP)** or **2D** template, then move the generated
   `ProjectSettings/` and `Packages/` folders into this repository (or open this folder directly with
   **Add → Add project from disk** and let Unity generate them).
2. In **Edit → Project Settings → Editor**, keep *Version Control* set to **Visible Meta Files** and
   *Asset Serialization* set to **Force Text**.
3. **File → Build Settings**: switch the platform to iOS or Android.
4. Commit `ProjectSettings/`, `Packages/` and all `.meta` files.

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
    Scenes/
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
