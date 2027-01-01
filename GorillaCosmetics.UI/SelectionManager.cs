using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GorillaCosmetics.Data;
using GorillaNetworking;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GorillaCosmetics.UI;

public class SelectionManager : ISelectionManager
{
	private const string PlayerPrefsPrefix = "MOD_";

	private const int PageSize = 3;

	private const string HatPlayerPrefKey = "hatCosmetic";

	private const string MaterialPlayerPrefKey = "materialCosmetic";

	private const string BadgePlayerPrefKey = "GC_Badge";

	private const string LeftHoldablePlayerPrefKey = "GC_LeftHoldable";

	private const string RightHoldablePlayerPrefKey = "GC_RightHoldable";

	private const string ShirtPlayerPrefKey = "GC_Shirt";

	private ISelectionManager.SelectionView view;

	private ICustomCosmeticsController offlineCustomCosmeticsController;

	private CosmeticWardrobe wardrobe;

	private List<GorillaHat> hats;

	private List<GorillaMaterial> materials;

	private List<GorillaCustomAsset> badges;

	private List<GorillaCustomAsset> holdables;

	private List<GorillaCustomAsset> shirts;

	internal List<HatButton> hatButtons = new List<HatButton>();

	internal List<MaterialButton> materialButtons = new List<MaterialButton>();

	internal List<CustomAssetButton> customAssetButtons = new List<CustomAssetButton>();

	private List<PageButton> pageButtons = new List<PageButton>();

	private List<ViewButton> viewButtons = new List<ViewButton>();

	private List<GameObject> hiddenVanillaObjects = new List<GameObject>();

	private List<GameObject> spawnedCustomObjects = new List<GameObject>();

	private GameObject previewHat;

	private GameObject previewOrb;

	private int page;

	public Action OnCosmeticsUpdated { get; set; }

	public GorillaHat CurrentHat { get; private set; }

	public GorillaMaterial CurrentMaterial { get; private set; }

	public GorillaCustomAsset CurrentBadge { get; private set; }

	public GorillaCustomAsset CurrentHoldable => CurrentRightHoldable ?? CurrentLeftHoldable;

	public GorillaCustomAsset CurrentLeftHoldable { get; private set; }

	public GorillaCustomAsset CurrentRightHoldable { get; private set; }

	public GorillaCustomAsset CurrentShirt { get; private set; }

	private ICustomCosmeticsController onlineCustomCosmeticsController { get; set; }

	private CosmeticWardrobe.CosmeticWardrobeSelection[] GetDisplays(CosmeticWardrobe w) =>
		w != null ? Traverse.Create(w).Field("cosmeticCollectionDisplays").GetValue<CosmeticWardrobe.CosmeticWardrobeSelection[]>() : null;

	private CosmeticWardrobe.CosmeticWardrobeCategory[] GetCategories(CosmeticWardrobe w) =>
		w != null ? Traverse.Create(w).Field("cosmeticCategoryButtons").GetValue<CosmeticWardrobe.CosmeticWardrobeCategory[]>() : null;

	private GorillaPressableButton GetPrevSelection(CosmeticWardrobe w) =>
		w != null ? Traverse.Create(w).Field("prevSelection").GetValue<GorillaPressableButton>() : null;

	private GorillaPressableButton GetNextSelection(CosmeticWardrobe w) =>
		w != null ? Traverse.Create(w).Field("nextSelection").GetValue<GorillaPressableButton>() : null;

	private HeadModel GetEquippedDisplay(CosmeticWardrobe w) =>
		w != null ? Traverse.Create(w).Field("currentEquippedDisplay").GetValue<HeadModel>() : null;

	private int PageSizeUsed
	{
		get
		{
			var displays = GetDisplays(wardrobe);
			return (displays != null && displays.Length > 0) ? displays.Length : PageSize;
		}
	}

	private int CurrentItemCount => view switch
	{
		ISelectionManager.SelectionView.Hat => hats?.Count ?? 0,
		ISelectionManager.SelectionView.Material => materials?.Count ?? 0,
		ISelectionManager.SelectionView.Badge => badges?.Count ?? 0,
		ISelectionManager.SelectionView.Holdable => holdables?.Count ?? 0,
		ISelectionManager.SelectionView.Shirt => shirts?.Count ?? 0,
		_ => 0
	};

	private int PageCount => Mathf.Max(1, Mathf.CeilToInt((float)CurrentItemCount / (float)PageSizeUsed));

	public SelectionManager()
	{
		offlineCustomCosmeticsController = GorillaTagger.Instance.offlineVRRig.GetComponent<ICustomCosmeticsController>();
		if (offlineCustomCosmeticsController == null)
		{
			offlineCustomCosmeticsController = GorillaTagger.Instance.offlineVRRig.gameObject.AddComponent<CustomCosmeticsController>();
		}
		hats = Plugin.AssetLoader.GetAssets<GorillaHat>() ?? new List<GorillaHat>();
		materials = Plugin.AssetLoader.GetAssets<GorillaMaterial>() ?? new List<GorillaMaterial>();
		AssetLoader loader = Plugin.AssetLoader as AssetLoader;
		badges = loader?.GetCustomAssets(GorillaCustomAsset.AssetKind.Badge) ?? new List<GorillaCustomAsset>();
		holdables = loader?.GetCustomAssets(GorillaCustomAsset.AssetKind.Holdable) ?? new List<GorillaCustomAsset>();
		shirts = loader?.GetCustomAssets(GorillaCustomAsset.AssetKind.Shirt) ?? new List<GorillaCustomAsset>();
		CosmeticWardrobe[] allWardrobes = UnityEngine.Object.FindObjectsByType<CosmeticWardrobe>(FindObjectsSortMode.None);
		Vector3 playerPos = GorillaTagger.Instance.offlineVRRig.transform.position;
		wardrobe = allWardrobes
			.Where(w => w != null && GetDisplays(w)?.Length > 0)
			.OrderBy(w => Vector3.Distance(w.transform.position, playerPos))
			.FirstOrDefault();
		if (wardrobe != null)
		{
			Plugin.Log($"GorillaCosmetics: Selected wardrobe '{wardrobe.name}' at {wardrobe.transform.position}");
			CreateEnableButton();
		}
		else
		{
			Debug.LogError("GorillaCosmetics: Could not find any valid CosmeticWardrobe in scene");
		}
		RestorePrefItems();
	}

	private async void RestorePrefItems()
	{
		await Task.Delay(400);
		string hatString = PlayerPrefs.GetString("hatCosmetic", "NOTHING");
		string matString = PlayerPrefs.GetString("materialCosmetic", "NOTHING");
		if (hatString.StartsWith("MOD_"))
		{
			GorillaHat hat = Plugin.AssetLoader.GetAsset<GorillaHat>(hatString.Substring("MOD_".Length));
			if (hat != null)
			{
				SetHat(hat);
			}
		}
		if (matString.StartsWith("MOD_"))
		{
			GorillaMaterial mat = Plugin.AssetLoader.GetAsset<GorillaMaterial>(matString.Substring("MOD_".Length));
			if (mat != null)
			{
				SetMaterial(mat);
			}
		}

		string badgeName = PlayerPrefs.GetString(BadgePlayerPrefKey, "");
		if (!string.IsNullOrEmpty(badgeName))
		{
			GorillaCustomAsset badge = FindSavedCustomAsset(badges, badgeName);
			if (badge != null) SetBadge(badge);
		}

		string leftHoldName = PlayerPrefs.GetString(LeftHoldablePlayerPrefKey, "");
		if (!string.IsNullOrEmpty(leftHoldName))
		{
			GorillaCustomAsset leftHold = FindSavedCustomAsset(holdables, leftHoldName, GorillaCustomAsset.HandSide.Left);
			if (leftHold != null) SetHoldable(leftHold);
		}

		string rightHoldName = PlayerPrefs.GetString(RightHoldablePlayerPrefKey, "");
		if (!string.IsNullOrEmpty(rightHoldName))
		{
			GorillaCustomAsset rightHold = FindSavedCustomAsset(holdables, rightHoldName, GorillaCustomAsset.HandSide.Right);
			if (rightHold != null) SetHoldable(rightHold);
		}

		string shirtName = PlayerPrefs.GetString(ShirtPlayerPrefKey, "");
		if (!string.IsNullOrEmpty(shirtName))
		{
			GorillaCustomAsset shirt = FindSavedCustomAsset(shirts, shirtName);
			if (shirt != null) SetShirt(shirt);
		}
	}

	private static GorillaCustomAsset FindSavedCustomAsset(List<GorillaCustomAsset> list, string name, GorillaCustomAsset.HandSide? handSide = null)
	{
		if (list == null || string.IsNullOrWhiteSpace(name)) return null;
		string target = name.Trim();
		foreach (GorillaCustomAsset item in list)
		{
			if (item?.Descriptor?.Name == null) continue;
			if (handSide.HasValue && item.HoldableHand != handSide.Value) continue;
			if (string.Equals(item.Descriptor.Name.Trim(), target, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}
		return null;
	}

	private void CreateEnableButton()
	{
		var categories = GetCategories(wardrobe);
		if (wardrobe == null || categories == null)
		{
			return;
		}
		CosmeticCategoryButton templateBtn = null;
		CosmeticCategoryButton faceBtn = null;
		foreach (CosmeticWardrobe.CosmeticWardrobeCategory cat in categories)
		{
			if (cat.button != null && cat.category == CosmeticsController.CosmeticCategory.Hat)
			{
				templateBtn = cat.button;
			}
			else if (cat.button != null && cat.category == CosmeticsController.CosmeticCategory.Face)
			{
				faceBtn = cat.button;
			}
		}
		if (templateBtn == null)
		{
			templateBtn = categories.FirstOrDefault(c => c.button != null).button;
		}
		if (templateBtn == null)
		{
			Debug.LogError("GorillaCosmetics: Could not find enable button template on CosmeticWardrobe");
			return;
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(templateBtn.gameObject, templateBtn.transform.parent);
		gameObject3.name = "ToggleEnableButton";
		gameObject3.transform.localPosition = new Vector3(0.2011f, -0.066f, 0.0001f);
		gameObject3.transform.localRotation = Quaternion.identity;
		gameObject3.transform.localScale = new Vector3(0.0821f, 0.0821f, 0.0821f);
		foreach (SpriteRenderer sr in gameObject3.GetComponentsInChildren<SpriteRenderer>(true))
		{
			UnityEngine.Object.Destroy(sr);
		}
		GorillaPressableButton component2 = gameObject3.GetComponent<GorillaPressableButton>();
		if (component2 != null)
		{
			if (component2.buttonRenderer != null && component2.unpressedMaterial != null)
			{
				component2.buttonRenderer.material = component2.unpressedMaterial;
			}
			else if (gameObject3.GetComponent<Renderer>() != null && component2.unpressedMaterial != null)
			{
				gameObject3.GetComponent<Renderer>().material = component2.unpressedMaterial;
			}
		}
		Transform hide1p = wardrobe.transform.Find("UI/Hide1PButton");
		TMPro.TMP_Text hide1pText = hide1p?.GetComponent<GorillaPressableButton>()?.myTmpText
			?? wardrobe.GetComponentsInChildren<TMPro.TMP_Text>(true)
				.FirstOrDefault(t => t != null && t.text != null && t.text.ToUpper().Contains("IN VIEW"));
		Vector3 customTextWorldPos = gameObject3.transform.position;
		Quaternion customTextRot = gameObject3.transform.rotation;
		Vector3 customTextScale = new Vector3(0.0015f, 0.0015f, 0.0004f);
		bool hasSavedTextPose = false;
		if (hide1pText != null)
		{
			customTextWorldPos = hide1pText.transform.position;
			customTextRot = hide1pText.transform.rotation;
			customTextScale = hide1pText.transform.localScale;
			hasSavedTextPose = true;
		}
		if (hide1p != null)
		{
			hide1p.localPosition = new Vector3(0.5599f, 0.3132f, 0.3452f);
			hide1p.localRotation = Quaternion.Euler(345f, 0f, 0f);
			hide1p.localScale = new Vector3(0.0821f, 0.0821f, 0.0821f);
			Plugin.Log($"GorillaCosmetics: Moved Hide1PButton to worldPos={hide1p.position}");
		}
		if (hide1pText != null)
		{
			hide1pText.transform.SetParent(wardrobe.transform, true);
			hide1pText.transform.localPosition = new Vector3(0.5565f, 0.323f, 0.3876f);
			hide1pText.transform.localRotation = Quaternion.Euler(15f, 180f, 0f);
			hide1pText.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0004f);
			Plugin.Log($"GorillaCosmetics: Moved Hide1PButton text '{hide1pText.name}' to worldPos={hide1pText.transform.position}");
		}
		TMPro.TMP_Text textTemplate = hide1pText
			?? templateBtn.myTmpText
			?? wardrobe.GetComponentInChildren<TMPro.TMP_Text>(true);
		if (textTemplate != null)
		{
			Transform textParent = hide1pText != null ? hide1pText.transform.parent : wardrobe.transform;
			TMPro.TMP_Text tmpText = UnityEngine.Object.Instantiate(textTemplate, textParent);
			tmpText.gameObject.name = "CustomButtonText";
			foreach (Component c in tmpText.GetComponents<Component>())
			{
				if (c != null && c.GetType().Name == "ReparentOnAwakeWithRenderer")
				{
					UnityEngine.Object.Destroy(c);
				}
			}
			if (hasSavedTextPose)
			{
				tmpText.transform.position = customTextWorldPos;
				tmpText.transform.rotation = customTextRot;
				tmpText.transform.localScale = customTextScale;
			}
			else
			{
				tmpText.transform.localPosition = new Vector3(0.5565f, 0.223f, 0.3876f);
				tmpText.transform.localRotation = Quaternion.Euler(15f, 180f, 0f);
				tmpText.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0004f);
			}
			tmpText.text = "CUSTOM";
			tmpText.enabled = true;
			tmpText.gameObject.SetActive(true);
			if (component2 != null)
			{
				component2.myTmpText = tmpText;
			}
			Plugin.Log($"GorillaCosmetics: Created CustomButtonText at worldPos={tmpText.transform.position}");
		}
		gameObject3.AddComponent<ToggleEnableButton>();
		Plugin.Log($"GorillaCosmetics: Created ToggleEnableButton at localPos={gameObject3.transform.localPosition}, worldPos={gameObject3.transform.position}");
	}

	public void Disable()
	{
		var displays = GetDisplays(wardrobe);
		if (displays != null)
		{
			foreach (CosmeticWardrobe.CosmeticWardrobeSelection display in displays)
			{
				if (display.selectButton == null) continue;
				BaseCosmeticButton component = display.selectButton.GetComponent<BaseCosmeticButton>();
				if (component != null)
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
			}
		}
		foreach (PageButton pageButton in pageButtons)
		{
			if (pageButton != null) UnityEngine.Object.Destroy(pageButton);
		}
		pageButtons = new List<PageButton>();
		foreach (ViewButton viewButton in viewButtons)
		{
			if (viewButton != null) UnityEngine.Object.Destroy(viewButton);
		}
		viewButtons = new List<ViewButton>();
		foreach (GameObject obj in spawnedCustomObjects)
		{
			if (obj != null) UnityEngine.Object.Destroy(obj);
		}
		spawnedCustomObjects.Clear();
		foreach (GameObject obj in hiddenVanillaObjects)
		{
			if (obj != null) obj.SetActive(true);
		}
		hiddenVanillaObjects.Clear();
		if (wardrobe != null)
		{
			Traverse.Create(wardrobe).Method("HandleCosmeticsUpdated").GetValue();
		}
		CosmeticsController.instance?.UpdateShoppingCart();
	}

	public void Enable()
	{
		if (wardrobe == null)
		{
			return;
		}
		try
		{
			var prev = GetPrevSelection(wardrobe);
			if (prev != null)
			{
				SpawnPageButton(prev, false, "CustomPrevPageButton");
			}
			var next = GetNextSelection(wardrobe);
			if (next != null)
			{
				SpawnPageButton(next, true, "CustomNextPageButton");
			}
			var categories = GetCategories(wardrobe);
			List<(ISelectionManager.SelectionView View, string Name)> activeCategories = new List<(ISelectionManager.SelectionView, string)>();
			if (hats != null && hats.Count > 0) activeCategories.Add((ISelectionManager.SelectionView.Hat, "CustomHatsButton"));
			if (materials != null && materials.Count > 0) activeCategories.Add((ISelectionManager.SelectionView.Material, "CustomMaterialButton"));
			if (badges != null && badges.Count > 0) activeCategories.Add((ISelectionManager.SelectionView.Badge, "CustomBadgesButton"));
			if (holdables != null && holdables.Count > 0) activeCategories.Add((ISelectionManager.SelectionView.Holdable, "CustomHoldablesButton"));
			if (shirts != null && shirts.Count > 0) activeCategories.Add((ISelectionManager.SelectionView.Shirt, "CustomShirtsButton"));

			if (categories != null)
			{
				List<CosmeticCategoryButton> validButtons = new List<CosmeticCategoryButton>();

				foreach (CosmeticWardrobe.CosmeticWardrobeCategory cat in categories)
				{
					if (cat.button == null) continue;
					validButtons.Add(cat.button);
					HideVanillaCategoryButton(cat.button);
				}

				if (validButtons.Count > 0)
				{
					Vector3 leftToRight = (next != null && prev != null)
						? (next.transform.position - prev.transform.position).normalized
						: wardrobe.transform.right;
					float avgY = validButtons.Average(b => b.transform.position.y);
					List<CosmeticCategoryButton> orderedSlots = validButtons
						.Where(b => b.transform.position.y >= avgY)
						.OrderBy(b => Vector3.Dot(b.transform.position, leftToRight))
						.Concat(validButtons
							.Where(b => b.transform.position.y < avgY)
							.OrderBy(b => Vector3.Dot(b.transform.position, leftToRight)))
						.ToList();

					for (int i = 0; i < activeCategories.Count && i < orderedSlots.Count; i++)
					{
						SpawnCustomCategoryButton(orderedSlots[i], activeCategories[i].View, activeCategories[i].Name);
					}
				}
			}
			SetView(activeCategories.Count > 0 ? activeCategories[0].View : ISelectionManager.SelectionView.Hat);
			return;
		}
		catch (Exception arg)
		{
			Debug.LogError($"GorillaCosmetics: Failed to create direction buttons: {arg}");
		}
		SetView(ISelectionManager.SelectionView.Hat);
	}

	private void SpawnPageButton(GorillaPressableButton slotBtn, bool forward, string objectName)
	{
		if (slotBtn == null) return;
		HideVanillaObject(slotBtn.gameObject);

		GameObject clonedBtn = UnityEngine.Object.Instantiate(slotBtn.gameObject, slotBtn.transform.parent);
		clonedBtn.name = objectName;
		clonedBtn.transform.localPosition = slotBtn.transform.localPosition;
		clonedBtn.transform.localRotation = slotBtn.transform.localRotation;
		clonedBtn.transform.localScale = slotBtn.transform.localScale;
		clonedBtn.SetActive(true);

		foreach (GorillaPressableButton existingBtn in clonedBtn.GetComponents<GorillaPressableButton>())
		{
			UnityEngine.Object.DestroyImmediate(existingBtn);
		}

		MeshRenderer clonedRenderer = clonedBtn.GetComponent<MeshRenderer>() ?? clonedBtn.GetComponentInChildren<MeshRenderer>();
		spawnedCustomObjects.Add(clonedBtn);

		Material litMat = GetDisplays(wardrobe)?.FirstOrDefault().selectButton?.pressedMaterial ?? slotBtn.pressedMaterial;
		Material offMat = Traverse.Create(slotBtn).Field("disabledMaterial").GetValue<Material>() ?? slotBtn.unpressedMaterial ?? clonedRenderer?.sharedMaterial;

		PageButton pageBtn = clonedBtn.AddComponent<PageButton>();
		pageBtn.Initialize(litMat, offMat, clonedRenderer, slotBtn.debounceTime, forward);
		pageButtons.Add(pageBtn);
	}

	private void HideVanillaObject(GameObject obj)
	{
		if (obj != null && obj.activeSelf && !hiddenVanillaObjects.Contains(obj))
		{
			obj.SetActive(false);
			hiddenVanillaObjects.Add(obj);
		}
	}

	private void HideVanillaCategoryButton(CosmeticCategoryButton btn)
	{
		if (btn == null) return;
		HideVanillaObject(btn.gameObject);
		HideVanillaObject(btn.myTmpText?.gameObject);
		HideVanillaObject(btn.myText?.gameObject);

		var tr = Traverse.Create(btn);
		HideVanillaObject(tr.Field("equippedIcon").GetValue<SpriteRenderer>()?.gameObject);
		HideVanillaObject(tr.Field("equippedLeftIcon").GetValue<SpriteRenderer>()?.gameObject);
		HideVanillaObject(tr.Field("equippedRightIcon").GetValue<SpriteRenderer>()?.gameObject);
	}

	private void SpawnCustomCategoryButton(CosmeticCategoryButton slotBtn, ISelectionManager.SelectionView targetView, string objectName)
	{
		if (slotBtn == null) return;

		GameObject clonedBtn = UnityEngine.Object.Instantiate(slotBtn.gameObject, slotBtn.transform.parent);
		clonedBtn.name = objectName;
		clonedBtn.transform.localPosition = slotBtn.transform.localPosition;
		clonedBtn.transform.localRotation = slotBtn.transform.localRotation;
		clonedBtn.transform.localScale = slotBtn.transform.localScale;
		clonedBtn.SetActive(true);

		foreach (SpriteRenderer sr in clonedBtn.GetComponentsInChildren<SpriteRenderer>(true))
		{
			UnityEngine.Object.Destroy(sr);
		}
		foreach (Component c in clonedBtn.GetComponentsInChildren<Component>(true))
		{
			if (c != null && c.GetType().Name == "ReparentOnAwakeWithRenderer")
			{
				UnityEngine.Object.Destroy(c);
			}
		}

		TMPro.TMP_Text clonedText = null;
		if (slotBtn.myTmpText != null)
		{
			clonedText = UnityEngine.Object.Instantiate(slotBtn.myTmpText, slotBtn.myTmpText.transform.parent);
			clonedText.gameObject.name = objectName + "_Text";
			foreach (Component c in clonedText.GetComponents<Component>())
			{
				if (c != null && c.GetType().Name == "ReparentOnAwakeWithRenderer")
				{
					UnityEngine.Object.Destroy(c);
				}
			}
			clonedText.transform.position = slotBtn.myTmpText.transform.position;
			clonedText.transform.rotation = slotBtn.myTmpText.transform.rotation;
			clonedText.transform.localScale = slotBtn.myTmpText.transform.localScale;
			clonedText.gameObject.SetActive(true);
			clonedText.enabled = true;
			spawnedCustomObjects.Add(clonedText.gameObject);
		}

		foreach (GorillaPressableButton existingBtn in clonedBtn.GetComponents<GorillaPressableButton>())
		{
			UnityEngine.Object.DestroyImmediate(existingBtn);
		}

		MeshRenderer clonedRenderer = clonedBtn.GetComponent<MeshRenderer>() ?? clonedBtn.GetComponentInChildren<MeshRenderer>();
		spawnedCustomObjects.Add(clonedBtn);

		ViewButton viewButton = clonedBtn.AddComponent<ViewButton>();
		viewButton.Initialize(slotBtn.pressedMaterial, slotBtn.unpressedMaterial, clonedRenderer, slotBtn.debounceTime, clonedText, null, targetView);
		viewButtons.Add(viewButton);
	}

	public void NextPage()
	{
		if (page < PageCount - 1)
		{
			page++;
		}
		UpdateView();
	}

	public void PreviousPage()
	{
		if (page > 0)
		{
			page--;
		}
		UpdateView();
	}

	public void SetView(ISelectionManager.SelectionView view)
	{
		this.view = view;
		page = 0;
		foreach (ViewButton vb in viewButtons)
		{
			if (vb != null)
			{
				vb.UpdateSelectionVisual(vb.View == view);
			}
		}
		hatButtons = new List<HatButton>();
		materialButtons = new List<MaterialButton>();
		customAssetButtons = new List<CustomAssetButton>();
		var displays = GetDisplays(wardrobe);
		if (displays != null)
		{
			foreach (CosmeticWardrobe.CosmeticWardrobeSelection display in displays)
			{
				if (display.selectButton == null) continue;
				BaseCosmeticButton component = display.selectButton.GetComponent<BaseCosmeticButton>();
				if (component != null)
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
				switch (view)
				{
				case ISelectionManager.SelectionView.Hat:
				{
					HatButton item2 = display.selectButton.gameObject.AddComponent<HatButton>();
					item2.Initialize(display.selectButton, display.displayHead);
					hatButtons.Add(item2);
					break;
				}
				case ISelectionManager.SelectionView.Material:
				{
					MaterialButton item = display.selectButton.gameObject.AddComponent<MaterialButton>();
					item.Initialize(display.selectButton, display.displayHead);
					materialButtons.Add(item);
					break;
				}
				case ISelectionManager.SelectionView.Badge:
				case ISelectionManager.SelectionView.Holdable:
				case ISelectionManager.SelectionView.Shirt:
				{
					CustomAssetButton cab = display.selectButton.gameObject.AddComponent<CustomAssetButton>();
					cab.Initialize(display.selectButton, display.displayHead);
					customAssetButtons.Add(cab);
					break;
				}
				}
			}
		}
		UpdateView();
	}

	private void UpdateView()
	{
		switch (view)
		{
		case ISelectionManager.SelectionView.Hat:
			UpdateHatView();
			break;
		case ISelectionManager.SelectionView.Material:
			UpdateMaterialView();
			break;
		case ISelectionManager.SelectionView.Badge:
			UpdateCustomAssetView(badges);
			break;
		case ISelectionManager.SelectionView.Holdable:
			UpdateCustomAssetView(holdables);
			break;
		case ISelectionManager.SelectionView.Shirt:
			UpdateCustomAssetView(shirts);
			break;
		}
		UpdateHeadModel();
		UpdatePageButtons();
	}

	private void UpdatePageButtons()
	{
		bool hasPrev = page > 0;
		bool hasNext = page < PageCount - 1;
		foreach (PageButton pb in pageButtons)
		{
			if (pb != null)
			{
				pb.SetHasMore(pb.Forward ? hasNext : hasPrev);
			}
		}
	}

	private void UpdateCustomAssetView(List<GorillaCustomAsset> source)
	{
		List<GorillaCustomAsset> list = (source ?? new List<GorillaCustomAsset>()).Skip(page * PageSizeUsed).Take(PageSizeUsed).ToList();
		for (int i = 0; i < customAssetButtons.Count; i++)
		{
			customAssetButtons[i].SetAsset((i < list.Count) ? list[i] : null);
		}
	}

	private void UpdateHatView()
	{
		List<GorillaHat> list = hats.Skip(page * PageSizeUsed).Take(PageSizeUsed).ToList();
		for (int i = 0; i < hatButtons.Count; i++)
		{
			hatButtons[i].SetHat((i < list.Count) ? list[i] : null);
		}
	}

	private void UpdateMaterialView()
	{
		List<GorillaMaterial> list = materials.Skip(page * PageSizeUsed).Take(PageSizeUsed).ToList();
		for (int i = 0; i < materialButtons.Count; i++)
		{
			materialButtons[i].SetMaterial((i < list.Count) ? list[i] : null);
		}
	}

	private void UpdateHeadModel()
	{
		HeadModel equipped = GetEquippedDisplay(wardrobe);
		if (equipped == null)
		{
			return;
		}
		Transform transform = equipped.gameObject.transform;
		if (previewHat != null)
		{
			UnityEngine.Object.Destroy(previewHat);
		}
		if (CurrentHat != null)
		{
			previewHat = CurrentHat.GetCleanAsset();
			previewHat.transform.parent = transform;
			previewHat.transform.localPosition = Constants.PreviewHatLocalPosition;
			previewHat.transform.localRotation = Constants.PreviewHatLocalRotation;
			previewHat.transform.localScale = Constants.PreviewHatLocalScale;
		}
		if (previewOrb != null)
		{
			UnityEngine.Object.Destroy(previewOrb);
			previewOrb = null;
		}
	}

	public void SetHat(GorillaHat hat)
	{
		ResetGameHat();
		if (hat == null)
		{
			ResetHat();
			return;
		}
		PlayerPrefs.SetString("hatCosmetic", "MOD_" + hat.Descriptor.Name);
		PlayerPrefs.Save();
		CurrentHat = hat;
		offlineCustomCosmeticsController?.SetHat(hat);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.SetHat(hat);
		}
		UpdateHeadModel();
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetHat()
	{
		PlayerPrefs.SetString("hatCosmetic", CosmeticsController.instance.nullItem.itemName);
		PlayerPrefs.Save();
		CurrentHat = null;
		offlineCustomCosmeticsController?.ResetHat();
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetHat();
		}
		UpdateHeadModel();
		OnCosmeticsUpdated?.Invoke();
	}

	public void SetMaterial(GorillaMaterial material)
	{
		if (material == null)
		{
			ResetMaterial();
			return;
		}
		PlayerPrefs.SetString("materialCosmetic", "MOD_" + material.Descriptor.Name);
		PlayerPrefs.Save();
		CurrentMaterial = material;
		offlineCustomCosmeticsController?.SetMaterial(material);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.SetMaterial(material);
		}
		UpdateHeadModel();
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetMaterial()
	{
		PlayerPrefs.SetString("materialCosmetic", CosmeticsController.instance.nullItem.itemName);
		PlayerPrefs.Save();
		CurrentMaterial = null;
		offlineCustomCosmeticsController?.ResetMaterial();
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetMaterial();
		}
		UpdateHeadModel();
		OnCosmeticsUpdated?.Invoke();
	}

	public void SetBadge(GorillaCustomAsset badge)
	{
		if (badge == null) { ResetBadge(); return; }
		PlayerPrefs.SetString(BadgePlayerPrefKey, badge.Descriptor?.Name ?? "");
		PlayerPrefs.Save();
		CurrentBadge = badge;
		offlineCustomCosmeticsController?.SetBadge(badge);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.SetBadge(badge);
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetBadge()
	{
		PlayerPrefs.SetString(BadgePlayerPrefKey, "");
		PlayerPrefs.Save();
		CurrentBadge = null;
		offlineCustomCosmeticsController?.ResetBadge();
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetBadge();
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void SetHoldable(GorillaCustomAsset holdable)
	{
		if (holdable == null) { ResetHoldable(); return; }
		if (holdable.HoldableHand == GorillaCustomAsset.HandSide.Left)
		{
			CurrentLeftHoldable = holdable;
			PlayerPrefs.SetString(LeftHoldablePlayerPrefKey, holdable.Descriptor?.Name ?? "");
		}
		else
		{
			CurrentRightHoldable = holdable;
			PlayerPrefs.SetString(RightHoldablePlayerPrefKey, holdable.Descriptor?.Name ?? "");
		}
		PlayerPrefs.Save();
		offlineCustomCosmeticsController?.SetHoldable(holdable);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.SetHoldable(holdable);
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetHoldable(bool leftHand)
	{
		if (leftHand)
		{
			CurrentLeftHoldable = null;
			PlayerPrefs.SetString(LeftHoldablePlayerPrefKey, "");
		}
		else
		{
			CurrentRightHoldable = null;
			PlayerPrefs.SetString(RightHoldablePlayerPrefKey, "");
		}
		PlayerPrefs.Save();
		offlineCustomCosmeticsController?.ResetHoldable(leftHand);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetHoldable(leftHand);
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetHoldable()
	{
		CurrentLeftHoldable = null;
		CurrentRightHoldable = null;
		PlayerPrefs.SetString(LeftHoldablePlayerPrefKey, "");
		PlayerPrefs.SetString(RightHoldablePlayerPrefKey, "");
		PlayerPrefs.Save();
		offlineCustomCosmeticsController?.ResetHoldable();
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetHoldable();
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void SetShirt(GorillaCustomAsset shirt)
	{
		if (shirt == null) { ResetShirt(); return; }
		PlayerPrefs.SetString(ShirtPlayerPrefKey, shirt.Descriptor?.Name ?? "");
		PlayerPrefs.Save();
		CurrentShirt = shirt;
		offlineCustomCosmeticsController?.SetShirt(shirt);
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.SetShirt(shirt);
		}
		OnCosmeticsUpdated?.Invoke();
	}

	public void ResetShirt()
	{
		PlayerPrefs.SetString(ShirtPlayerPrefKey, "");
		PlayerPrefs.Save();
		CurrentShirt = null;
		offlineCustomCosmeticsController?.ResetShirt();
		if (PhotonNetwork.InRoom && VRRig.LocalRig != null)
		{
			onlineCustomCosmeticsController = VRRig.LocalRig.GetComponent<ICustomCosmeticsController>() ?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
			onlineCustomCosmeticsController?.ResetShirt();
		}
		OnCosmeticsUpdated?.Invoke();
	}

	private void ResetGameHat()
	{
		try
		{
			bool flag = false;
			CosmeticsController.CosmeticItem nullItem = CosmeticsController.instance.nullItem;
			CosmeticsController.CosmeticItem[] items = CosmeticsController.instance.currentWornSet.items;
			for (int i = 0; i < items.Length; i++)
			{
				if (items[i].itemCategory == CosmeticsController.CosmeticCategory.Hat && !items[i].isNullItem)
				{
					flag = true;
					items[i] = nullItem;
				}
			}
			items = CosmeticsController.instance.tryOnSet.items;
			for (int j = 0; j < items.Length; j++)
			{
				if (items[j].itemCategory == CosmeticsController.CosmeticCategory.Hat && !items[j].isNullItem)
				{
					flag = true;
					items[j] = nullItem;
				}
			}
			if (flag)
			{
				CosmeticsController.instance.UpdateShoppingCart();
				PlayerPrefs.SetString(CosmeticsController.CosmeticSet.SlotPlayerPreferenceName(CosmeticsController.CosmeticSlots.Hat), nullItem.itemName);
				PlayerPrefs.Save();
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"GorillaCosmetics: Failed to remove game hat: {arg}");
		}
	}
}
