using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using GorillaCosmetics.Data;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace GorillaCosmetics.Utils;

public static class PackageUtils
{
	public static AssetBundle LoadBundleSmart(string path)
	{
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return null;
		}
		byte[] header = new byte[4];
		using (FileStream fs = File.OpenRead(path))
		{
			fs.Read(header, 0, 4);
		}
		bool isZip = header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04;
		if (!isZip)
		{
			return AssetBundle.LoadFromFile(path);
		}
		using ZipArchive zip = ZipFile.OpenRead(path);
		ZipArchiveEntry bundleEntry = zip.Entries
			.Where(e => e.Length > 0 &&
				!e.FullName.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase) &&
				!e.FullName.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) &&
				!e.FullName.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) &&
				!e.FullName.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(e => e.Length)
			.FirstOrDefault();
		if (bundleEntry == null)
		{
			return null;
		}
		using MemoryStream ms = new MemoryStream();
		using Stream s = bundleEntry.Open();
		s.CopyTo(ms);
		return AssetBundle.LoadFromMemory(ms.ToArray());
	}

	public static (AssetBundle bundle, PackageJSON json) AssetBundleAndJSONFromPackage(string path)
	{
		AssetBundle item = null;
		PackageJSON packageJSON = null;
		byte[] header = new byte[4];
		using (FileStream fs = File.OpenRead(path))
		{
			fs.Read(header, 0, 4);
		}
		bool isZip = header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04;
		if (!isZip)
		{
			return (bundle: AssetBundle.LoadFromFile(path), json: null);
		}
		using (ZipArchive zipArchive = ZipFile.OpenRead(path))
		{
			ZipArchiveEntry zipArchiveEntry = zipArchive.Entries.FirstOrDefault((ZipArchiveEntry i) => i.Name == "package.json");
			if (zipArchiveEntry != null)
			{
				StreamReader streamReader = new StreamReader(zipArchiveEntry.Open(), Encoding.Default);
				string value = streamReader.ReadToEnd();
				packageJSON = JsonConvert.DeserializeObject<PackageJSON>(value);
			}
			foreach (ZipArchiveEntry entry in zipArchive.Entries)
			{
				if (packageJSON != null && entry.Name == packageJSON.pcFileName)
				{
					using MemoryStream memoryStream = new MemoryStream();
					using Stream entryStream = entry.Open();
					entryStream.CopyTo(memoryStream);
					item = AssetBundle.LoadFromMemory(memoryStream.ToArray());
				}
			}
			if (item == null)
			{
				ZipArchiveEntry fallbackEntry = zipArchive.Entries
					.Where(e => e.Length > 0 &&
						!e.FullName.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase) &&
						!e.FullName.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) &&
						!e.FullName.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) &&
						!e.FullName.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
					.OrderByDescending(e => e.Length)
					.FirstOrDefault();
				if (fallbackEntry != null)
				{
					using MemoryStream ms = new MemoryStream();
					using Stream es = fallbackEntry.Open();
					es.CopyTo(ms);
					item = AssetBundle.LoadFromMemory(ms.ToArray());
				}
			}
		}
		return (bundle: item, json: packageJSON);
	}

	public static AssetBundle AssetBundleFromPackage(string path)
	{
		return AssetBundleAndJSONFromPackage(path).bundle;
	}

	public static CosmeticDescriptor ConvertJsonToDescriptor(PackageJSON json)
	{
		CosmeticDescriptor cosmeticDescriptor = new CosmeticDescriptor();
		cosmeticDescriptor.Name = json.descriptor.objectName;
		cosmeticDescriptor.AuthorName = json.descriptor.author;
		cosmeticDescriptor.Description = json.descriptor.description;
		cosmeticDescriptor.CustomColors = json.config.customColors;
		cosmeticDescriptor.DisablePublicLobbies = json.config.disableInPublicLobbies;
		return cosmeticDescriptor;
	}

	public static void UpgradeMaterialsForURP(GameObject root)
	{
		if (root == null)
		{
			return;
		}
		foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
		{
			if (renderer == null)
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int i = 0; i < sharedMaterials.Length; i++)
			{
				UpgradeMaterialForURP(sharedMaterials[i]);
			}
		}
	}

	private static bool HasUrpRenderablePass(Shader shader)
	{
		if (shader == null || !shader.isSupported || shader.passCount <= 0)
		{
			return false;
		}
		ShaderTagId lightModeTag = new ShaderTagId("LightMode");
		for (int p = 0; p < shader.passCount; p++)
		{
			ShaderTagId lightMode = shader.FindPassTagValue(p, lightModeTag);
			if (lightMode == ShaderTagId.none)
			{
				return true;
			}
			string modeName = lightMode.name;
			if (modeName == "SRPDefaultUnlit" ||
			    modeName == "UniversalForward" ||
			    modeName == "UniversalForwardOnly" ||
			    modeName == "LightweightForward")
			{
				return true;
			}
		}
		return false;
	}

	public static void UpgradeMaterialForURP(Material mat)
	{
		if (mat == null)
		{
			return;
		}
		string shaderName = mat.shader != null ? mat.shader.name : "";
		bool isKnownBuiltin =
			shaderName == "" ||
			shaderName == "Standard" ||
			shaderName == "Standard (Specular setup)" ||
			shaderName == "Autodesk Interactive" ||
			shaderName == "Hidden/InternalErrorShader" ||
			shaderName.StartsWith("Legacy Shaders/") ||
			shaderName.StartsWith("Mobile/") ||
			shaderName.StartsWith("Nature/");

		bool isKnownUrp =
			shaderName.StartsWith("Universal Render Pipeline/") ||
			shaderName.StartsWith("GorillaTag/") ||
			shaderName == "Sprites/Default" ||
			shaderName.StartsWith("TextMeshPro/") ||
			shaderName.StartsWith("Unlit/");

		if (mat.shader != null && mat.shader.isSupported && !isKnownBuiltin && (isKnownUrp || HasUrpRenderablePass(mat.shader)))
		{
			Plugin.Log($"GorillaCosmetics: Keeping original shader '{shaderName}' on material '{mat.name}'");
			return;
		}

		Plugin.Log($"GorillaCosmetics: Upgrading shader '{shaderName}' on material '{mat.name}' to URP Lit");

		Shader urpShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("GorillaTag/UberShader");
		if (urpShader == null)
		{
			return;
		}

		Texture mainTex = null;
		Vector2 texScale = Vector2.one;
		Vector2 texOffset = Vector2.zero;

		string[] preferredTexProps = ["_BaseMap", "_MainTex", "_Albedo", "_MainTexture"];
		foreach (string prop in preferredTexProps)
		{
			if (mat.HasProperty(prop))
			{
				Texture t = mat.GetTexture(prop);
				if (t != null)
				{
					mainTex = t;
					texScale = mat.GetTextureScale(prop);
					texOffset = mat.GetTextureOffset(prop);
					break;
				}
			}
		}

		if (mainTex == null)
		{
			foreach (string prop in mat.GetTexturePropertyNames())
			{
				if (string.IsNullOrEmpty(prop)) continue;
				string lower = prop.ToLowerInvariant();
				if (lower.Contains("bump") || lower.Contains("normal")) continue;
				Texture t = mat.GetTexture(prop);
				if (t != null)
				{
					mainTex = t;
					texScale = mat.GetTextureScale(prop);
					texOffset = mat.GetTextureOffset(prop);
					break;
				}
			}
		}

		Color col = Color.white;
		string[] preferredColorProps = ["_BaseColor", "_Color", "_TintColor"];
		foreach (string cprop in preferredColorProps)
		{
			if (mat.HasProperty(cprop))
			{
				col = mat.GetColor(cprop);
				break;
			}
		}
		if (col.a < 0.05f)
		{
			col.a = 1f;
		}

		bool hasMetallic = mat.HasProperty("_Metallic");
		float metallic = hasMetallic ? mat.GetFloat("_Metallic") : 0f;
		bool hasSmoothness = mat.HasProperty("_Smoothness");
		bool hasGlossiness = mat.HasProperty("_Glossiness");
		float smoothness = hasSmoothness ? mat.GetFloat("_Smoothness") : (hasGlossiness ? mat.GetFloat("_Glossiness") : 0.5f);
		Texture metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
		Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
		bool hasEmission = mat.IsKeywordEnabled("_EMISSION") || (mat.HasProperty("_EmissionColor") && mat.GetColor("_EmissionColor").maxColorComponent > 0.01f);
		Color emissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
		Texture emissionMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;

		mat.shader = urpShader;
		if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
		if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
		if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
		if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
		if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
		mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
		mat.DisableKeyword("_ALPHABLEND_ON");
		mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
		mat.DisableKeyword("_ALPHATEST_ON");
		mat.renderQueue = -1;

		if (mainTex != null && mat.HasProperty("_BaseMap"))
		{
			mat.SetTexture("_BaseMap", mainTex);
			mat.SetTextureScale("_BaseMap", texScale);
			mat.SetTextureOffset("_BaseMap", texOffset);
		}
		if (mat.HasProperty("_BaseColor"))
		{
			mat.SetColor("_BaseColor", col);
		}
		if (mainTex != null && mat.HasProperty("_MainTex"))
		{
			mat.SetTexture("_MainTex", mainTex);
			mat.SetTextureScale("_MainTex", texScale);
			mat.SetTextureOffset("_MainTex", texOffset);
		}
		if (mat.HasProperty("_Color"))
		{
			mat.SetColor("_Color", col);
		}

		if (mat.HasProperty("_WorkflowMode"))
		{
			mat.SetFloat("_WorkflowMode", 1f);
		}
		if (hasMetallic && mat.HasProperty("_Metallic"))
		{
			mat.SetFloat("_Metallic", metallic);
		}
		if ((hasSmoothness || hasGlossiness) && mat.HasProperty("_Smoothness"))
		{
			mat.SetFloat("_Smoothness", smoothness);
		}
		if (metallicMap != null && mat.HasProperty("_MetallicGlossMap"))
		{
			mat.SetTexture("_MetallicGlossMap", metallicMap);
			mat.EnableKeyword("_METALLICSPECGLOSSMAP");
		}
		if (bumpMap != null && mat.HasProperty("_BumpMap"))
		{
			mat.SetTexture("_BumpMap", bumpMap);
			mat.EnableKeyword("_NORMALMAP");
		}
		mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
		mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
		if (hasEmission && emissionMap != null)
		{
			mat.EnableKeyword("_EMISSION");
			if (mat.HasProperty("_EmissionColor"))
				mat.SetColor("_EmissionColor", emissionColor);
			if (mat.HasProperty("_EmissionMap"))
				mat.SetTexture("_EmissionMap", emissionMap);
		}
		else
		{
			mat.DisableKeyword("_EMISSION");
		}
	}
}
