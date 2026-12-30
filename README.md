# Gorilla Cosmetics

A PC cosmetic mod for Gorilla Tag that allows customizing the look of gorillas with materials and hats.

![An example of a custom gorilla](https://user-images.githubusercontent.com/34404266/108779287-7c9a8400-751b-11eb-8a9c-e279aaddf6dc.png)

## Installation

### Automatic installation
If you don't want to manually install, you can install this mod with the [Monke Mod Manager](https://github.com/DeadlyKitten/MonkeModManager/releases/latest)


## For Model Creators

If you'd like to create Materials or Hats, the unity project can be found here: https://github.com/legoandmars/GorillaCosmeticsUnityProject

More detailed information is found in the Unity Project's README.

## For Developers
This project is built with C# using .NET Standard.

Make sure to install the mod first so you have all of the required files. For references, create a Libs folder in the same folder as the project solution. Inside of this folder you'll need to copy:

```
0Harmony.dll
BepInEx.dll
BepInEx.Harmony.dll
Newtonsoft.Json
``` 
from `Gorilla Tag\BepInEx\core`,
```
Utilla.dll
``` 
from `Gorilla Tag\BepInEx\plugins\Utilla`, and
```
Assembly-CSharp.dll
PhotonRealtime.dll
PhotonUnityNetworking.dll
UnityEngine.dll
UnityEngine.AssetBundleModule.dll
UnityEngine.CoreModule.dll
UnityEngine.PhysicsModule.dll
``` 
from `Gorilla Tag\Gorilla Tag_Data\Managed`.


**AI was used as I didn't feel like recreating everything cause this is super old and everything needed to be ported**



## Disclaimers
This product is not affiliated with Gorilla Tag or Another Axiom LLC and is not endorsed or otherwise sponsored by Another Axiom LLC. Portions of the materials contained herein are property of Another Axiom LLC. ©2021 Another Axiom LLC.

