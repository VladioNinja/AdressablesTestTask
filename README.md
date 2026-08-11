# Adressables Test Task

Unity test scene that demonstrates asynchronous Addressables loading for a single tappable target object.

## Overview

- The scene spawns one addressable cube prefab at startup.
- Each round loads a texture asynchronously through Addressables and applies it to the target.
- The HUD shows loading/ready/error states and the current score.
- A correct tap on the object increments the score and starts the next round.
- A missed tap keeps the current texture and flashes the object red.
- If a round texture fails to load, an addressable fallback texture is applied.

## Setup

- Open `Assets/Scenes/SampleScene.unity`.
- Addressables play mode is configured for local simulation through `BuildScriptPackedPlayMode`.
- The target prefab and fallback texture are loaded once during startup and released on teardown.
- Round textures are loaded per round and the previous texture handle is released after a replacement.

## Implementation Notes

- Runtime scripts are located in `Assets/AdressablesTestTask`.
- Namespace: `AdressablesTestTask`.
- Main scripts:
  - `AddressableRoundController` handles startup, input, scoring, round state, and cancellation.
  - `AddressableRoundAssetLoader` owns Addressables loading and release lifecycle.
  - `TargetObject` applies textures and shows the negative flash effect.
  - `GameHudView` updates status and score UI.

## Async Behavior

Texture loading uses `async`/`await` over Addressables operation tasks, so the main thread is not blocked. When a new round starts, the previous round cancellation token is cancelled and a round version check prevents an older completed load from overwriting the newer result.
