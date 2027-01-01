using HarmonyLib;

namespace GorillaCosmetics.HarmonyPatches.Patches;

[HarmonyPatch(typeof(VRRig))]
[HarmonyPatch("ChangeMaterialLocal", MethodType.Normal)]
internal class ChangeMaterialPatch
{
	internal static void Prefix(VRRig __instance, out bool __state, ref int materialIndex)
	{
		bool flag = false;
		if (materialIndex == 0 &&
		    __instance.GetComponent<CustomCosmeticsController>() is CustomCosmeticsController ccc &&
		    ccc.CurrentMaterial != null &&
		    ccc.MatIndex > 0 &&
		    __instance.materialsToChangeTo != null &&
		    ccc.MatIndex < __instance.materialsToChangeTo.Length)
		{
			flag = true;
			materialIndex = ccc.MatIndex;
		}
		__state = flag;
	}

	internal static void Postfix(VRRig __instance, in bool __state)
	{
		if (__state)
		{
			__instance.setMatIndex = 0;
			if (__instance.GetComponent<CustomCosmeticsController>() is CustomCosmeticsController ccc && ccc.CurrentMaterial != null)
			{
				ccc.ApplyCurrentMaterial();
			}
		}
		else if (__instance.GetComponent<CustomCosmeticsController>() is CustomCosmeticsController ccc)
		{
			ccc.ClearCustomOverrideIfActive();
		}
	}
}
