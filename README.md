# Gorilla Cosmetics Reborn (v3.1.0)

A Unity 6 / URP port of **GorillaCosmetics** for Gorilla Tag that lets you equip custom hats, materials, badges, dual-hand holdables, and shirts directly from the Stump Wardrobe.

## Features
- **Unity 6 & URP Ready:** Automatically upgrades legacy Built-in materials while preserving custom URP-compatible shaders (such as `Matrix`, `TV Static`, `Rainbow`, `OutlinedFur`, and `Gold`).
- **No Utilla Required:** Works standalone with BepInEx 5.
- **Built-in Stump Mirror:** Spawns a VR-friendly Stump Mirror automatically (and auto-detects standalone `StumpMirror` so there is never a duplicate).
- **Full Custom Cosmetic Support:**
  - **Hats** (`.hat`, `.ghat`)
  - **Materials** (`.gmat`, `.material`, `.cmat`) with colorable & animated support
  - **Badges** (`.badge`)
  - **Dual-Hand Holdables** (`.holdable`) — equip separate left `(L)` and right `(R)` hand items at the same time
  - **Shirts** (`.gshirt`, `.shirt`)
- **Clean Wardrobe UI:** Only shows category buttons for cosmetic types you actually have installed, with lit/unlit `<` and `>` page arrows.
- **Embedded Photon Networking:** Syncs all 6 cosmetic slots with other mod users via direct `PhotonNetwork.RaiseEvent` packets without adding any custom player properties.
- **Stock Cosmetics + Holdable Included:** Comes pre-packaged with the classic stock `.hat` / `.gmat` pack plus `Galxay Knife.holdable`.

## Installation

### Manual Installation
1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) into your `Gorilla Tag` folder if you haven't already.
2. Download the latest `GorillaCosmetics-Reborn-v3.1.0.zip` from [Releases](https://github.com/brady55435/GorillaCosmetics-reborn/releases/latest) and extract it directly into your `Gorilla Tag` root folder (so `BepInEx/plugins/GorillaCosmetics/GorillaCosmetics.dll` and `CustomCosmetics.dll` land inside `BepInEx/plugins/GorillaCosmetics/`).
3. Drop any extra cosmetics into the folders inside `Gorilla Tag/BepInEx/plugins/GorillaCosmetics/`:
   - `Hats/` (`.hat`, `.ghat`)
   - `Materials/` (`.gmat`, `.material`, `.cmat`)
   - `Badges/` (`.badge`)
   - `Holdables/` (`.holdable`)
   - `Shirts/` (`.gshirt`, `.shirt`)

## Configuration
After launching the game once, a config file is generated at:
`Gorilla Tag/BepInEx/config/org.legoandmars.gorillatag.gorillacosmetics.cfg`

You can press **Hide Debug GUI** in-game to hide the on-screen debug buttons (and set `ShowDebugGui = true` in the config file or delete the config to bring them back).

---

**AI was used as I didn't feel like recreating everything cause this is super old and everything needed to be ported**

## Disclaimers
This product is not affiliated with Gorilla Tag or Another Axiom LLC and is not endorsed or otherwise sponsored by Another Axiom LLC. Portions of the materials contained herein are property of Another Axiom LLC. ©2021 Another Axiom LLC.
