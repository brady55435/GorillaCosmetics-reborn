using System;
using System.Linq;
using GorillaCosmetics.Utils;
using UnityEngine;

namespace GorillaCosmetics.Data;

public class GorillaMaterial : IAsset
{
	private Material material;
	private static Texture2D _matrixTex;
	private static Texture2D _staticTex;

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
				ApplyUrpFallbackVisuals(material, Descriptor?.Name ?? "");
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

	private static void ApplyUrpFallbackVisuals(Material mat, string name)
	{
		if (mat == null || string.IsNullOrEmpty(name)) return;
		string lower = name.ToLowerInvariant();

		if (lower.Contains("matrix") && (!mat.HasProperty("_BaseMap") || mat.GetTexture("_BaseMap") == null))
		{
			Texture2D tex = GetMatrixTexture();
			if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", new Vector2(3f, 3f)); }
			if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", new Vector2(3f, 3f)); }
			if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
			if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
			mat.EnableKeyword("_EMISSION");
			if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
			if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.15f, 0.9f, 0.25f, 1f));
		}
		else if (lower.Contains("static") && (!mat.HasProperty("_BaseMap") || mat.GetTexture("_BaseMap") == null))
		{
			Texture2D tex = GetStaticTexture();
			if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", new Vector2(4f, 4f)); }
			if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", new Vector2(4f, 4f)); }
		}
		else if (lower.Contains("gold"))
		{
			Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
			Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
			Texture metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;

			Shader uber = Shader.Find("GorillaTag/UberShader");
			if (uber != null)
			{
				mat.shader = uber;
			}

			Color goldCol = new Color(0.95f, 0.74f, 0.12f, 1f);
			if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", goldCol);
			if (mat.HasProperty("_Color")) mat.SetColor("_Color", goldCol);
			if (baseMap != null && mat.HasProperty("_BaseMap"))
			{
				mat.SetTexture("_BaseMap", baseMap);
				mat.EnableKeyword("_USE_TEXTURE");
			}
			if (bumpMap != null && mat.HasProperty("_BumpMap"))
			{
				mat.SetTexture("_BumpMap", bumpMap);
				mat.EnableKeyword("_NORMALMAP");
			}
			if (metallicMap != null && mat.HasProperty("_MetallicGlossMap"))
			{
				mat.SetTexture("_MetallicGlossMap", metallicMap);
				mat.EnableKeyword("_METALLICSPECGLOSSMAP");
			}

			if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.85f);
			if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
			if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
			if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
			mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
			mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
			mat.DisableKeyword("_EMISSION");

			mat.EnableKeyword("_REFLECTIONS");
			if (mat.HasProperty("_ReflectTint")) mat.SetColor("_ReflectTint", new Color(1.0f, 0.86f, 0.30f, 1f));
			if (mat.HasProperty("_ReflectOpacity")) mat.SetFloat("_ReflectOpacity", 0.85f);
			if (mat.HasProperty("_ReflectExposure")) mat.SetFloat("_ReflectExposure", 1.4f);
			if (mat.HasProperty("_ReflectTex") && mat.GetTexture("_ReflectTex") == null)
			{
				Cubemap cubemap = Resources.FindObjectsOfTypeAll<Cubemap>().FirstOrDefault();
				if (cubemap != null)
				{
					mat.SetTexture("_ReflectTex", cubemap);
				}
			}
		}
		else if (lower.Contains("ice"))
		{
			if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
		}
	}

	private static Texture2D GetMatrixTexture()
	{
		if (_matrixTex != null) return _matrixTex;
		const int size = 256;
		_matrixTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
		{
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Point
		};
		var rng = new System.Random(1337);
		Color[] px = new Color[size * size];
		for (int i = 0; i < px.Length; i++) px[i] = new Color(0.02f, 0.04f, 0.02f, 1f);

		for (int gx = 0; gx < size; gx += 16)
		{
			int trailOffset = rng.Next(size);
			for (int gy = 0; gy < size; gy += 16)
			{
				if (rng.NextDouble() < 0.30) continue;
				float brightness = (float)(((gy + trailOffset) % size) / (float)size);
				Color col = brightness > 0.85f
					? new Color(0.75f, 1f, 0.78f, 1f)
					: new Color(0.05f, 0.25f + brightness * 0.7f, 0.08f, 1f);
				for (int dy = 2; dy < 14; dy++)
				{
					for (int dx = 3; dx < 13; dx++)
					{
						if (((dx + dy) % 3 == 0 || dx == 5 || dy == 7) && rng.NextDouble() > 0.25)
						{
							px[(gy + dy) * size + (gx + dx)] = col;
						}
					}
				}
			}
		}
		_matrixTex.SetPixels(px);
		_matrixTex.Apply();
		return _matrixTex;
	}

	private static Texture2D GetStaticTexture()
	{
		if (_staticTex != null) return _staticTex;
		const int size = 256;
		_staticTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
		{
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Point
		};
		var rng = new System.Random(4242);
		Color[] px = new Color[size * size];
		for (int i = 0; i < px.Length; i++)
		{
			float v = (float)rng.NextDouble();
			px[i] = new Color(v, v, v, 1f);
		}
		_staticTex.SetPixels(px);
		_staticTex.Apply();
		return _staticTex;
	}
}
