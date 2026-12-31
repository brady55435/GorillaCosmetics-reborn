using System;
using System.Linq;
using GorillaCosmetics.Utils;
using UnityEngine;

namespace GorillaCosmetics.Data;

public class GorillaMaterial : IAsset
{
	private Material material;

	public string FileName { get; }

	public AssetBundle AssetBundle { get; }

	public CosmeticDescriptor Descriptor { get; }

	public GorillaMaterial(string path)
	{
		if (path != "Default")
		{
			try
			{
				FileName = path;
				(AssetBundle, PackageJSON) tuple = PackageUtils.AssetBundleAndJSONFromPackage(FileName);
				AssetBundle = tuple.Item1;
				PackageJSON item = tuple.Item2;
				GameObject gameObject = AssetBundle.LoadAsset<GameObject>("_Material")
					?? AssetBundle.LoadAllAssets<GameObject>().FirstOrDefault();
				Material rawMat = gameObject != null
					? gameObject.GetComponentInChildren<Renderer>(true)?.sharedMaterial
					: AssetBundle.LoadAllAssets<Material>().FirstOrDefault();
				material = UnityEngine.Object.Instantiate(rawMat);
				PackageUtils.UpgradeMaterialForURP(material);
				if (item != null)
				{
					Descriptor = PackageUtils.ConvertJsonToDescriptor(item);
				}
				else
				{
					Descriptor = new CosmeticDescriptor();
					var md = gameObject != null ? gameObject.GetComponent<MaterialDescriptor>() : null;
					Descriptor.Name = (md != null && !string.IsNullOrWhiteSpace(md.Name))
						? md.Name
						: System.IO.Path.GetFileNameWithoutExtension(FileName);
					Descriptor.AuthorName = md != null ? md.Author : "Unknown";
					Descriptor.Description = md != null ? md.Description : "";
					Descriptor.CustomColors = md != null && md.customColours;
				}
				AssetBundle.Unload(false);
				return;
			}
			catch (Exception message)
			{
				Debug.Log(message);
				throw new Exception("Loading material at " + path + " failed.");
			}
		}
		Descriptor = new CosmeticDescriptor();
		Descriptor.Name = "Default";
		Descriptor.CustomColors = true;
		material = Resources.Load<Material>("objects/treeroom/materials/lightfur");
	}

	public Material GetMaterial()
	{
		return UnityEngine.Object.Instantiate(material);
	}

	public GameObject GetPreviewOrb(Transform parent)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		Collider col = gameObject.GetComponent<Collider>();
		if (col != null)
		{
			UnityEngine.Object.Destroy(col);
		}
		gameObject.layer = 18;
		gameObject.transform.SetParent(parent);
		gameObject.transform.localPosition = Constants.PreviewOrbLocalPosition;
		gameObject.transform.rotation = Constants.PreviewOrbRotation;
		gameObject.transform.localScale = Constants.PreviewOrbLocalScale;
		gameObject.GetComponent<Renderer>().material = material;
		return gameObject;
	}
}
