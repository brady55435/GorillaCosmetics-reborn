<img width="1919" height="1079" alt="Screenshot 2026-12-31 135154" src="https://github.com/user-attachments/assets/9d9a8c3c-4da5-4792-8750-844561a892c3" />
<img width="1919" height="1079" alt="Screenshot 2026-12-31 141214" src="https://github.com/user-attachments/assets/5113ab5a-ea09-4a9c-8667-bd4e0f4b6e77" />

# Gorilla Cosmetics Reborn (v3.1.0)

A Unity 6 port of **GorillaCosmetics** for Gorilla Tag that lets you equip custom hats, materials, badges, holdables, and shirts directly from the Stump Wardrobe.

**If you'd like to create Materials or Hats,the unity project can be found here but I haven't tested it yet so idk if it works but I will fix it soon if it doesn't work**
[Project](https://github.com/brady55435/GorillaCosmeticsRebornUnityProject)

### Supported Cosmetic File Types
| Category | Extensions | Folder |
| --- | --- | --- |
| **Hats** | `.hat`, `.ghat` | `Hats/` |
| **Materials** | `.gmat`, `.material`, `.cmat` | `Materials/` |
| **Badges** | `.badge` | `Badges/` |
| **Holdables** | `.holdable` *(auto-creates Left `(L)` & Right `(R)`)* | `Holdables/` |
| **Shirts** | `.gshirt`, `.shirt` | `Shirts/` |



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
