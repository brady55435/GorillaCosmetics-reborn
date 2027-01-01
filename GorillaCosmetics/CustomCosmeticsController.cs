using System.Collections.Generic;
using GorillaCosmetics.Data;
using GorillaNetworking;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace GorillaCosmetics;

public class CustomCosmeticsController : MonoBehaviourPunCallbacks, ICustomCosmeticsController
{
	private GameObject currentHatObject;

	private GameObject currentBadgeObject;

	private GameObject currentLeftHoldableObject;

	private GameObject currentRightHoldableObject;

	private List<GameObject> currentShirtObjects = new List<GameObject>();

	private Material defaultMaterial;

	private Material[] _origBodyDefaultMats;

	private Material[] _origBodyNoHeadMats;

	private Material[] _origMainSkinMats;

	private bool _cachedOriginals;

	public bool HasAppliedCustomMaterial { get; private set; }

	private VRRig rig;

	private Player currentPlayer;

	private float _nextStaticFlickerTime;

	public int MatIndex { get; private set; }

	public GorillaHat CurrentHat { get; private set; }

	public GorillaMaterial CurrentMaterial { get; private set; }

	public GorillaCustomAsset CurrentBadge { get; private set; }

	public GorillaCustomAsset CurrentHoldable => CurrentRightHoldable ?? CurrentLeftHoldable;

	public GorillaCustomAsset CurrentLeftHoldable { get; private set; }

	public GorillaCustomAsset CurrentRightHoldable { get; private set; }

	public GorillaCustomAsset CurrentShirt { get; private set; }

	private static readonly (string ChildName, string BoneName)[] ShirtBoneMap =
	[
		("Body", "body"),
		("BodyObject", "body"),
		("Head", "head"),
		("HeadObject", "head"),
		("LeftUpper", "upper_arm.L"),
		("LeftUpperArm", "upper_arm.L"),
		("LUpperArm", "upper_arm.L"),
		("RightUpper", "upper_arm.R"),
		("RightUpperArm", "upper_arm.R"),
		("RUpperArm", "upper_arm.R"),
		("LeftLower", "forearm.L"),
		("LeftLowerArm", "forearm.L"),
		("LLowerArm", "forearm.L"),
		("RightLower", "forearm.R"),
		("RightLowerArm", "forearm.R"),
		("RLowerArm", "forearm.R"),
		("LeftHand", "hand.L"),
		("LHand", "hand.L"),
		("RightHand", "hand.R"),
		("RHand", "hand.R")
	];

	private void Start()
	{
		rig = GetComponent<VRRig>();
		Material[] materialsToChangeTo = rig.materialsToChangeTo;
		rig.materialsToChangeTo = new Material[materialsToChangeTo.Length + 1];
		for (int i = 0; i < materialsToChangeTo.Length; i++)
		{
			rig.materialsToChangeTo[i] = materialsToChangeTo[i];
		}
		MatIndex = rig.materialsToChangeTo.Length - 1;
		defaultMaterial = rig.materialsToChangeTo[0];
		rig.materialsToChangeTo[MatIndex] = materialsToChangeTo[0];
		CacheOriginalMaterials();
		currentPlayer = (rig.Creator != null && PhotonNetwork.CurrentRoom != null)
			? PhotonNetwork.CurrentRoom.GetPlayer(rig.Creator.ActorNumber)
			: null;
		if (currentPlayer != null && Plugin.CosmeticsNetworker != null)
		{
			Plugin.CosmeticsNetworker.ApplyCachedForRig(rig);
		}
	}

	private void Update()
	{
		if (rig == null || CurrentMaterial == null || MatIndex < 0 || MatIndex >= rig.materialsToChangeTo.Length)
		{
			return;
		}
		Material activeMat = rig.materialsToChangeTo[MatIndex];
		if (activeMat == null)
		{
			return;
		}
		string matName = CurrentMaterial.Descriptor?.Name ?? "";
		if (matName.IndexOf("rainbow", System.StringComparison.OrdinalIgnoreCase) >= 0)
		{
			Color c = Color.HSVToRGB((Time.time * 0.25f) % 1f, 0.88f, 1f);
			if (activeMat.HasProperty("_BaseColor")) activeMat.SetColor("_BaseColor", c);
			if (activeMat.HasProperty("_Color")) activeMat.SetColor("_Color", c);
		}
		else if (matName.IndexOf("static", System.StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (Time.unscaledTime >= _nextStaticFlickerTime)
			{
				_nextStaticFlickerTime = Time.unscaledTime + 0.04f;
				Vector2 offset = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);
				if (activeMat.HasProperty("_BaseMap")) activeMat.SetTextureOffset("_BaseMap", offset);
				if (activeMat.HasProperty("_MainTex")) activeMat.SetTextureOffset("_MainTex", offset);
			}
		}
		else if (matName.IndexOf("matrix", System.StringComparison.OrdinalIgnoreCase) >= 0)
		{
			Vector2 offset = new Vector2(0f, (Time.time * 0.45f) % 1f);
			if (activeMat.HasProperty("_BaseMap")) activeMat.SetTextureOffset("_BaseMap", offset);
			if (activeMat.HasProperty("_MainTex")) activeMat.SetTextureOffset("_MainTex", offset);
		}
		else if (matName.IndexOf("anim", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
		         matName.IndexOf("scroll", System.StringComparison.OrdinalIgnoreCase) >= 0)
		{
			Vector2 offset = new Vector2((Time.time * 0.25f) % 1f, (Time.time * 0.12f) % 1f);
			if (activeMat.HasProperty("_BaseMap")) activeMat.SetTextureOffset("_BaseMap", offset);
			if (activeMat.HasProperty("_MainTex")) activeMat.SetTextureOffset("_MainTex", offset);
		}
	}

	private string GetPlayerName()
	{
		if (rig == null)
		{
			return "Unknown";
		}
		if (rig.playerText1 != null && !string.IsNullOrEmpty(rig.playerText1.text))
		{
			return rig.playerText1.text;
		}
		return rig.playerNameVisible ?? "Player";
	}

	public void SetHat(GorillaHat hat)
	{
		if (hat == null)
		{
			ResetHat();
			return;
		}
		Plugin.Log("Player: " + GetPlayerName() + " switching hat from " + CurrentHat?.Descriptor?.Name + " to " + hat?.Descriptor?.Name);
		CurrentHat = hat;
		if (currentHatObject != null)
		{
			Object.Destroy(currentHatObject);
		}
		currentHatObject = hat.GetAsset();
		Transform headBone = FindBone(rig, "head")
			?? (rig.headMesh != null ? rig.headMesh.transform : rig.head.rigTarget);
		currentHatObject.transform.SetParent(headBone, false);
		currentHatObject.transform.localScale = Vector3.one * 0.25f;
		currentHatObject.transform.localPosition = new Vector3(0f, 0.365f, 0.04f);
		currentHatObject.transform.localRotation = Quaternion.Euler(0f, 90f, 10f);

		int mirrorLayer = LayerMask.NameToLayer("MirrorOnly");
		if (mirrorLayer < 0) mirrorLayer = 10;
		int targetLayer = (rig.isOfflineVRRig || rig.isLocal) ? mirrorLayer : 0;
		SetLayerRecursively(currentHatObject, targetLayer);

		foreach (SkinnedMeshRenderer smr in currentHatObject.GetComponentsInChildren<SkinnedMeshRenderer>(true))
		{
			smr.updateWhenOffscreen = true;
		}
		foreach (MeshFilter mf in currentHatObject.GetComponentsInChildren<MeshFilter>(true))
		{
			if (mf.sharedMesh != null)
			{
				mf.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);
			}
		}
	}

	private static Transform FindBone(VRRig targetRig, string boneName)
	{
		if (targetRig == null) return null;
		foreach (Transform t in targetRig.GetComponentsInChildren<Transform>(true))
		{
			if (string.Equals(t.name, boneName, System.StringComparison.OrdinalIgnoreCase))
				return t;
		}
		return null;
	}

	private static void SetLayerRecursively(GameObject obj, int layer)
	{
		if (obj == null) return;
		obj.layer = layer;
		foreach (Transform t in obj.transform)
		{
			SetLayerRecursively(t.gameObject, layer);
		}
	}

	public void ResetHat()
	{
		Plugin.Log("Player: " + GetPlayerName() + " resetting hat");
		if (currentHatObject != null)
		{
			Object.Destroy(currentHatObject);
			currentHatObject = null;
		}
		CurrentHat = null;
	}

	public void SetMaterial(GorillaMaterial material)
	{
		if (material == null)
		{
			ResetMaterial();
			return;
		}
		Plugin.Log("Player: " + GetPlayerName() + " switching material from " + CurrentMaterial?.Descriptor?.Name + " to " + material?.Descriptor?.Name);
		CurrentMaterial = material;
		SetVRRigMaterial(material.GetMaterial());
	}

	public void ResetMaterial()
	{
		Plugin.Log("Player: " + GetPlayerName() + " resetting material");
		CurrentMaterial = null;
		if (defaultMaterial != null)
		{
			SetVRRigMaterial(defaultMaterial);
		}
	}

	public void SetBadge(GorillaCustomAsset badge)
	{
		if (badge == null) { ResetBadge(); return; }
		ResetBadge();
		CurrentBadge = badge;
		currentBadgeObject = badge.GetAsset();
		Transform bodyBone = FindBone(rig, "body") ?? rig.transform;
		currentBadgeObject.transform.SetParent(bodyBone, false);
		currentBadgeObject.transform.localPosition = Vector3.zero;
		currentBadgeObject.transform.localRotation = Quaternion.identity;
		SetLayerRecursively(currentBadgeObject, 0);
	}

	public void ResetBadge()
	{
		if (currentBadgeObject != null)
		{
			Object.Destroy(currentBadgeObject);
			currentBadgeObject = null;
		}
		CurrentBadge = null;
	}

	public void SetHoldable(GorillaCustomAsset holdable)
	{
		if (holdable == null) { ResetHoldable(); return; }
		bool isLeft = holdable.HoldableHand == GorillaCustomAsset.HandSide.Left;
		ResetHoldable(isLeft);

		Transform palm = isLeft
			? (FindBone(rig, "palm.01.L") ?? FindBone(rig, "hand.L") ?? rig.leftHandTransform)
			: (FindBone(rig, "palm.01.R") ?? FindBone(rig, "hand.R") ?? rig.rightHandTransform);

		GameObject obj = holdable.GetHoldablePart(isLeft);
		if (obj != null && palm != null)
		{
			obj.transform.SetParent(palm, false);
			if (obj.transform.localPosition.magnitude > 0.5f) obj.transform.localPosition = Vector3.zero;
			SetLayerRecursively(obj, 0);
			if (isLeft)
			{
				currentLeftHoldableObject = obj;
				CurrentLeftHoldable = holdable;
			}
			else
			{
				currentRightHoldableObject = obj;
				CurrentRightHoldable = holdable;
			}
		}
		else if (obj != null)
		{
			Object.Destroy(obj);
		}
	}

	public void ResetHoldable(bool leftHand)
	{
		if (leftHand)
		{
			if (currentLeftHoldableObject != null)
			{
				Object.Destroy(currentLeftHoldableObject);
				currentLeftHoldableObject = null;
			}
			CurrentLeftHoldable = null;
		}
		else
		{
			if (currentRightHoldableObject != null)
			{
				Object.Destroy(currentRightHoldableObject);
				currentRightHoldableObject = null;
			}
			CurrentRightHoldable = null;
		}
	}

	public void ResetHoldable()
	{
		ResetHoldable(true);
		ResetHoldable(false);
	}

	public void SetShirt(GorillaCustomAsset shirt)
	{
		if (shirt == null) { ResetShirt(); return; }
		ResetShirt();
		CurrentShirt = shirt;
		GameObject rootObj = shirt.GetAsset();
		int mirrorLayer = LayerMask.NameToLayer("MirrorOnly");
		if (mirrorLayer < 0) mirrorLayer = 10;

		bool matchedAny = false;
		foreach (var (childName, boneName) in ShirtBoneMap)
		{
			Transform part = rootObj.transform.Find(childName);
			if (part == null) continue;
			if (part.childCount == 0 && part.GetComponents<Component>().Length <= 1) continue;
			Transform bone = FindBone(rig, boneName) ?? rig.transform;
			GameObject inst = Object.Instantiate(part.gameObject, bone, false);
			inst.transform.localPosition = part.localPosition;
			inst.transform.localEulerAngles = part.localEulerAngles;
			inst.transform.localScale = part.localScale;
			if (boneName == "head" && (rig.isOfflineVRRig || rig.isLocal))
				SetLayerRecursively(inst, mirrorLayer);
			else
				SetLayerRecursively(inst, 0);
			currentShirtObjects.Add(inst);
			matchedAny = true;
		}

		if (matchedAny)
		{
			Object.Destroy(rootObj);
		}
		else
		{
			Transform bodyBone = FindBone(rig, "body") ?? rig.transform;
			rootObj.transform.SetParent(bodyBone, false);
			rootObj.transform.localPosition = Vector3.zero;
			rootObj.transform.localRotation = Quaternion.identity;
			SetLayerRecursively(rootObj, 0);
			currentShirtObjects.Add(rootObj);
		}
	}

	public void ResetShirt()
	{
		foreach (GameObject go in currentShirtObjects)
		{
			if (go != null) Object.Destroy(go);
		}
		currentShirtObjects.Clear();
		CurrentShirt = null;
	}

	public void SetColor(float red, float green, float blue)
	{
		if (rig == null)
		{
			return;
		}
		Plugin.Log($"Player: {GetPlayerName()} changing color to {red}, {green}, {blue}");
		Color color = new Color(red, green, blue);
		if (defaultMaterial != null)
		{
			defaultMaterial.color = color;
		}
		if (CurrentMaterial != null)
		{
			Material material = rig.materialsToChangeTo[MatIndex];
			if (material != null && CurrentMaterial.Descriptor.CustomColors)
			{
				if (material.HasProperty("_Color"))
				{
					material.color = color;
				}
				if (material.HasProperty("_BaseColor"))
				{
					material.SetColor("_BaseColor", color);
				}
				ApplyMaterialToRenderers(material);
			}
		}
	}

	public void ClearCustomOverrideIfActive()
	{
		if (HasAppliedCustomMaterial)
		{
			ApplyMaterialToRenderers(null);
		}
	}

	public void ApplyCurrentMaterial()
	{
		if (rig == null || CurrentMaterial == null || MatIndex < 0 || MatIndex >= rig.materialsToChangeTo.Length)
		{
			return;
		}
		ApplyMaterialToRenderers(rig.materialsToChangeTo[MatIndex]);
	}

	private void CacheOriginalMaterials()
	{
		if (_cachedOriginals || rig == null) return;
		_cachedOriginals = true;

		if (rig.bodyRenderer != null)
		{
			var tr = Traverse.Create(rig.bodyRenderer);
			SkinnedMeshRenderer bodyDefault = tr.Field("bodyDefault").GetValue<SkinnedMeshRenderer>();
			SkinnedMeshRenderer bodyNoHead = tr.Field("bodyNoHead").GetValue<SkinnedMeshRenderer>();
			if (bodyDefault != null && bodyDefault.sharedMaterials != null)
				_origBodyDefaultMats = (Material[])bodyDefault.sharedMaterials.Clone();
			if (bodyNoHead != null && bodyNoHead.sharedMaterials != null)
				_origBodyNoHeadMats = (Material[])bodyNoHead.sharedMaterials.Clone();
		}
		if (rig.mainSkin != null && rig.mainSkin.sharedMaterials != null)
		{
			_origMainSkinMats = (Material[])rig.mainSkin.sharedMaterials.Clone();
		}
	}

	private void ApplyMaterialToRenderers(Material mat)
	{
		if (rig == null)
		{
			return;
		}
		CacheOriginalMaterials();
		Material chestMat = (_origBodyDefaultMats != null && _origBodyDefaultMats.Length > 1 && _origBodyDefaultMats[1] != null)
			? _origBodyDefaultMats[1]
			: mat;

		if (rig.bodyRenderer != null)
		{
			var tr = Traverse.Create(rig.bodyRenderer);
			SkinnedMeshRenderer bodyDefault = tr.Field("bodyDefault").GetValue<SkinnedMeshRenderer>();
			SkinnedMeshRenderer bodyNoHead = tr.Field("bodyNoHead").GetValue<SkinnedMeshRenderer>();
			if (mat != null)
			{
				HasAppliedCustomMaterial = true;
				rig.bodyRenderer.SetSkinMaterials(mat, chestMat, true);
				ApplyBodyAndChest(bodyDefault, mat, chestMat);
				ApplyBodyAndChest(bodyNoHead, mat, chestMat);
			}
			else if (HasAppliedCustomMaterial)
			{
				rig.bodyRenderer.ResetBodyMaterial();
				if (bodyDefault != null && _origBodyDefaultMats != null)
					bodyDefault.sharedMaterials = (Material[])_origBodyDefaultMats.Clone();
				if (bodyNoHead != null && _origBodyNoHeadMats != null)
					bodyNoHead.sharedMaterials = (Material[])_origBodyNoHeadMats.Clone();
			}
		}
		if (rig.mainSkin != null)
		{
			if (mat != null)
			{
				HasAppliedCustomMaterial = true;
				ApplyBodyAndChest(rig.mainSkin, mat, chestMat);
			}
			else if (HasAppliedCustomMaterial && _origMainSkinMats != null)
			{
				rig.mainSkin.sharedMaterials = (Material[])_origMainSkinMats.Clone();
			}
		}
		if (mat == null)
		{
			HasAppliedCustomMaterial = false;
		}
	}

	private static void ApplyBodyAndChest(SkinnedMeshRenderer smr, Material bodyMat, Material chestMat)
	{
		if (smr == null || bodyMat == null) return;
		Material[] mats = smr.sharedMaterials;
		if (mats == null || mats.Length <= 1)
		{
			smr.sharedMaterial = bodyMat;
			return;
		}
		mats[0] = bodyMat;
		mats[1] = chestMat ?? bodyMat;
		for (int i = 2; i < mats.Length; i++)
		{
			mats[i] = bodyMat;
		}
		smr.sharedMaterials = mats;
	}

	private void SetVRRigMaterial(Material material)
	{
		rig.materialsToChangeTo[MatIndex] = material;
		if (rig.setMatIndex == 0)
		{
			rig.ChangeMaterialLocal(0);
			ApplyMaterialToRenderers(CurrentMaterial != null ? material : null);
		}
		rig.InitializeNoobMaterialLocal(defaultMaterial.color.r, defaultMaterial.color.g, defaultMaterial.color.b);
	}

	public void ResetAllCosmetics()
	{
		ResetHat();
		ResetMaterial();
		ResetBadge();
		ResetHoldable();
		ResetShirt();
	}

	public override void OnLeftRoom()
	{
		base.OnLeftRoom();
		if (currentPlayer != null && !currentPlayer.IsLocal)
		{
			ResetAllCosmetics();
		}
	}

	public override void OnPlayerLeftRoom(Player otherPlayer)
	{
		base.OnPlayerLeftRoom(otherPlayer);
		if (otherPlayer == currentPlayer)
		{
			ResetAllCosmetics();
		}
	}
}
