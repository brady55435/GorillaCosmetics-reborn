using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GorillaCosmetics.Utils;
using UnityEngine;

namespace GorillaCosmetics.Data;

public class GorillaCustomAsset : IAsset
{
	public enum AssetKind
	{
		Badge,
		Holdable,
		Shirt
	}

	public enum HandSide
	{
		None,
		Left,
		Right
	}

	private GameObject assetTemplate;

	public string FileName { get; }

	public AssetKind Kind { get; }

	public HandSide HoldableHand { get; }

	public CosmeticDescriptor Descriptor { get; }

	public GorillaCustomAsset(string path, AssetKind kind)
		: this(path, kind, HandSide.None)
	{
	}

	private GorillaCustomAsset(string path, AssetKind kind, HandSide handSide, GameObject sharedTemplate, CosmeticDescriptor sharedDescriptor)
	{
		FileName = path;
		Kind = kind;
		HoldableHand = handSide;
		assetTemplate = sharedTemplate;
		Descriptor = sharedDescriptor;
	}

	public GorillaCustomAsset(string path, AssetKind kind, HandSide handSide)
	{
		FileName = path;
		Kind = kind;
		HoldableHand = handSide;
		try
		{
			AssetBundle bundle = PackageUtils.LoadBundleSmart(path);
			if (bundle == null)
			{
				throw new Exception("AssetBundle was null");
			}
			assetTemplate = bundle.LoadAllAssets<GameObject>().FirstOrDefault();
			if (assetTemplate == null)
			{
				bundle.Unload(false);
				throw new Exception("No GameObject asset found inside bundle");
			}

			Descriptor = new CosmeticDescriptor();
			string resolvedName = null;
			string resolvedAuthor = "Unknown";
			string resolvedDesc = "";
			bool customColors = false;

			if (kind == AssetKind.Badge)
			{
				var bd = assetTemplate.GetComponent<BadgeDescriptor>();
				if (bd != null)
				{
					resolvedName = bd.Name;
					resolvedAuthor = bd.Author;
					resolvedDesc = bd.Description;
					customColors = bd.customColours;
				}
			}
			else if (kind == AssetKind.Holdable)
			{
				var hd = assetTemplate.GetComponent<HoldableDescriptor>();
				if (hd != null)
				{
					resolvedName = hd.Name;
					resolvedAuthor = hd.Author;
					resolvedDesc = hd.Description;
					customColors = hd.customColours;
				}
			}

			Descriptor.Name = !string.IsNullOrWhiteSpace(resolvedName)
				? resolvedName
				: Path.GetFileNameWithoutExtension(path);
			Descriptor.AuthorName = resolvedAuthor;
			Descriptor.Description = resolvedDesc;
			Descriptor.CustomColors = customColors;

			bundle.Unload(false);
		}
		catch (Exception ex)
		{
			Debug.LogError($"GorillaCosmetics: Loading {kind} at {path} failed: {ex}");
			throw new Exception($"Loading {kind} at {path} failed.");
		}
	}

	private static readonly string[] ShirtArmBoneNames =
	[
		"LeftUpper", "RightUpper", "LeftLower", "RightLower",
		"LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm",
		"LUpperArm", "RUpperArm", "LLowerArm", "RLowerArm",
		"LeftHand", "RightHand", "LHand", "RHand"
	];

	public static List<GorillaCustomAsset> LoadHoldablePair(string path)
	{
		GorillaCustomAsset left = new GorillaCustomAsset(path, AssetKind.Holdable, HandSide.Left);
		string baseName = left.Descriptor.Name;

		var leftDesc = new CosmeticDescriptor
		{
			Name = baseName + " (L)",
			AuthorName = left.Descriptor.AuthorName,
			Description = left.Descriptor.Description,
			CustomColors = left.Descriptor.CustomColors,
			DisablePublicLobbies = left.Descriptor.DisablePublicLobbies
		};
		var rightDesc = new CosmeticDescriptor
		{
			Name = baseName + " (R)",
			AuthorName = left.Descriptor.AuthorName,
			Description = left.Descriptor.Description,
			CustomColors = left.Descriptor.CustomColors,
			DisablePublicLobbies = left.Descriptor.DisablePublicLobbies
		};

		return new List<GorillaCustomAsset>
		{
			new GorillaCustomAsset(path, AssetKind.Holdable, HandSide.Left, left.assetTemplate, leftDesc),
			new GorillaCustomAsset(path, AssetKind.Holdable, HandSide.Right, left.assetTemplate, rightDesc)
		};
	}

	private static GameObject PrepareInstance(GameObject source)
	{
		if (source == null) return null;
		GameObject go = UnityEngine.Object.Instantiate(source);
		PackageUtils.UpgradeMaterialsForURP(go);
		foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
		{
			col.enabled = false;
		}
		go.SetActive(true);
		return go;
	}

	public GameObject GetAsset()
	{
		if (Kind == AssetKind.Holdable && assetTemplate != null)
		{
			return GetHoldablePart(HoldableHand == HandSide.Left);
		}
		return PrepareInstance(assetTemplate);
	}

	public GameObject GetHoldablePart(bool leftHand)
	{
		if (assetTemplate == null) return null;
		var hd = assetTemplate.GetComponent<HoldableDescriptor>();
		if (hd != null)
		{
			GameObject target = leftHand
				? (hd.leftHandObject ?? hd.rightHandObject ?? assetTemplate)
				: (hd.rightHandObject ?? hd.leftHandObject ?? assetTemplate);
			return PrepareInstance(target);
		}
		return PrepareInstance(assetTemplate);
	}

	public GameObject GetPreviewAsset()
	{
		GameObject go;
		if (Kind == AssetKind.Shirt && assetTemplate != null)
		{
			Transform bodyChild = assetTemplate.transform.Find("Body") ?? assetTemplate.transform.Find("BodyObject");
			if (bodyChild != null && (bodyChild.childCount > 0 || bodyChild.GetComponents<Component>().Length > 1))
			{
				go = PrepareInstance(bodyChild.gameObject);
			}
			else
			{
				go = PrepareInstance(assetTemplate);
				foreach (string bone in ShirtArmBoneNames)
				{
					Transform arm = go.transform.Find(bone);
					if (arm != null) UnityEngine.Object.DestroyImmediate(arm.gameObject);
				}
				foreach (string headName in new[] { "Head", "HeadObject" })
				{
					Transform head = go.transform.Find(headName);
					if (head != null) UnityEngine.Object.DestroyImmediate(head.gameObject);
				}
			}
		}
		else
		{
			go = GetAsset();
		}
		if (go == null) return null;
		foreach (Light l in go.GetComponentsInChildren<Light>(true)) UnityEngine.Object.Destroy(l);
		foreach (Camera c in go.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.Destroy(c);
		foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true)) UnityEngine.Object.Destroy(a);
		foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>(true)) UnityEngine.Object.Destroy(p);
		foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(col);
		return go;
	}
}
