using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GorillaCosmetics.Data;
using UnityEngine;

namespace GorillaCosmetics;

public class AssetLoader : IAssetLoader
{
	private const string MaterialsLocation = "Materials";
	private const string HatsLocation = "Hats";
	private const string BadgesLocation = "Badges";
	private const string HoldablesLocation = "Holdables";
	private const string ShirtsLocation = "Shirts";
	private const string CustomCosmeticsLocation = "CustomCosmetics";

	private Dictionary<Type, List<IAsset>> assets;

	public AssetLoader()
	{
		assets = GetAllAssets();
	}

	public T GetAsset<T>(string name) where T : IAsset
	{
		if (name == null)
		{
			return default(T);
		}
		string text = name.Trim().ToLower();
		if (assets.TryGetValue(typeof(T), out var value))
		{
			foreach (IAsset item in value)
			{
				if (item.Descriptor.Name.Trim().ToLower() == text)
				{
					return (T)item;
				}
			}
		}
		return default(T);
	}

	public List<T> GetAssets<T>() where T : IAsset
	{
		if (assets.TryGetValue(typeof(T), out var value))
		{
			List<T> list = new List<T>();
			foreach (IAsset item in value)
			{
				list.Add((T)item);
			}
			return list;
		}
		return null;
	}

	public List<GorillaCustomAsset> GetCustomAssets(GorillaCustomAsset.AssetKind kind)
	{
		var all = GetAssets<GorillaCustomAsset>();
		return all != null ? all.Where(a => a.Kind == kind).ToList() : new List<GorillaCustomAsset>();
	}

	private static Dictionary<Type, List<IAsset>> GetAllAssets()
	{
		Dictionary<Type, List<IAsset>> dictionary = new Dictionary<Type, List<IAsset>>();
		string root = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
		string materialsDir = Path.Combine(root, MaterialsLocation);
		string hatsDir = Path.Combine(root, HatsLocation);
		string badgesDir = Path.Combine(root, BadgesLocation);
		string holdablesDir = Path.Combine(root, HoldablesLocation);
		string shirtsDir = Path.Combine(root, ShirtsLocation);
		string customDir = Path.Combine(root, CustomCosmeticsLocation);

		Directory.CreateDirectory(materialsDir);
		Directory.CreateDirectory(hatsDir);
		Directory.CreateDirectory(badgesDir);
		Directory.CreateDirectory(holdablesDir);
		Directory.CreateDirectory(shirtsDir);
		Directory.CreateDirectory(customDir);

		string[] searchRoots = [materialsDir, hatsDir, badgesDir, holdablesDir, shirtsDir, customDir];

		IEnumerable<string> materialFiles = GetFileNamesAcross(searchRoots, ["*.material", "*.gmat", "*.cmat"]);
		dictionary.Add(typeof(GorillaMaterial), LoadMaterials(materialFiles).Cast<IAsset>().ToList());

		IEnumerable<string> hatFiles = GetFileNamesAcross(searchRoots, ["*.hat", "*.ghat"]);
		dictionary.Add(typeof(GorillaHat), LoadHats(hatFiles).Cast<IAsset>().ToList());

		List<IAsset> customAssets = new List<IAsset>();
		customAssets.AddRange(LoadCustomAssets(GetFileNamesAcross(searchRoots, ["*.badge"]), GorillaCustomAsset.AssetKind.Badge));
		customAssets.AddRange(LoadCustomAssets(GetFileNamesAcross(searchRoots, ["*.holdable"]), GorillaCustomAsset.AssetKind.Holdable));
		customAssets.AddRange(LoadCustomAssets(GetFileNamesAcross(searchRoots, ["*.gshirt", "*.shirt"]), GorillaCustomAsset.AssetKind.Shirt));
		dictionary.Add(typeof(GorillaCustomAsset), customAssets);

		return dictionary;
	}

	private static IEnumerable<string> GetFileNamesAcross(string[] roots, string[] filters)
	{
		HashSet<string> results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string dir in roots)
		{
			if (!Directory.Exists(dir)) continue;
			foreach (string filter in filters)
			{
				foreach (string file in Directory.GetFiles(dir, filter, SearchOption.AllDirectories))
				{
					results.Add(file);
				}
			}
		}
		return results.OrderBy(Path.GetFileName);
	}

	private static IEnumerable<GorillaMaterial> LoadMaterials(IEnumerable<string> materialFiles)
	{
		List<GorillaMaterial> list = new List<GorillaMaterial>();
		foreach (string materialFile in materialFiles)
		{
			try
			{
				list.Add(new GorillaMaterial(materialFile));
			}
			catch (Exception ex)
			{
				Debug.LogError("Failed to load material cosmetic " + materialFile + ": " + ex);
			}
		}
		return list;
	}

	private static IEnumerable<GorillaHat> LoadHats(IEnumerable<string> hatFiles)
	{
		List<GorillaHat> list = new List<GorillaHat>();
		foreach (string hatFile in hatFiles)
		{
			try
			{
				list.Add(new GorillaHat(hatFile));
			}
			catch (Exception ex)
			{
				Debug.LogError("Failed to load hat cosmetic " + hatFile + ": " + ex);
			}
		}
		return list;
	}

	private static IEnumerable<GorillaCustomAsset> LoadCustomAssets(IEnumerable<string> files, GorillaCustomAsset.AssetKind kind)
	{
		List<GorillaCustomAsset> list = new List<GorillaCustomAsset>();
		foreach (string file in files)
		{
			try
			{
				if (kind == GorillaCustomAsset.AssetKind.Holdable)
				{
					list.AddRange(GorillaCustomAsset.LoadHoldablePair(file));
				}
				else
				{
					list.Add(new GorillaCustomAsset(file, kind));
				}
			}
			catch (Exception ex)
			{
				Debug.LogError($"Failed to load {kind} cosmetic {file}: {ex}");
			}
		}
		return list;
	}

	public static IEnumerable<string> GetFileNames(string path, IEnumerable<string> filters, SearchOption searchOption, bool returnShortPath = false)
	{
		IList<string> list = new List<string>();
		foreach (string filter in filters)
		{
			IEnumerable<string> files = Directory.GetFiles(path, filter, searchOption);
			if (returnShortPath)
			{
				foreach (string item in files)
				{
					string text = item.Replace(path, "");
					if (text.Length > 0 && text.StartsWith("\\"))
					{
						text = text.Substring(1, text.Length - 1);
					}
					if (!string.IsNullOrWhiteSpace(text) && !list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
			else
			{
				list = list.Union(files).ToList();
			}
		}
		return list.Distinct();
	}
}
