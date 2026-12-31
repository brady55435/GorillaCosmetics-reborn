using System;
using GorillaCosmetics.Data;
using UnityEngine;

namespace GorillaCosmetics.UI;

public class CustomAssetButton : BaseCosmeticButton
{
	private GameObject previewObj;

	public GorillaCustomAsset Asset { get; private set; }

	public override void ButtonActivation()
	{
		base.ButtonActivation();
		if (Asset != null)
		{
			switch (Asset.Kind)
			{
			case GorillaCustomAsset.AssetKind.Badge:
				if (Plugin.SelectionManager.CurrentBadge == Asset) Plugin.SelectionManager.ResetBadge();
				else Plugin.SelectionManager.SetBadge(Asset);
				break;
			case GorillaCustomAsset.AssetKind.Holdable:
			{
				bool isLeft = Asset.HoldableHand == GorillaCustomAsset.HandSide.Left;
				GorillaCustomAsset currentForHand = isLeft
					? Plugin.SelectionManager.CurrentLeftHoldable
					: Plugin.SelectionManager.CurrentRightHoldable;
				if (currentForHand == Asset) Plugin.SelectionManager.ResetHoldable(isLeft);
				else Plugin.SelectionManager.SetHoldable(Asset);
				break;
			}
			case GorillaCustomAsset.AssetKind.Shirt:
				if (Plugin.SelectionManager.CurrentShirt == Asset) Plugin.SelectionManager.ResetShirt();
				else Plugin.SelectionManager.SetShirt(Asset);
				break;
			}
		}
		UpdateButton();
	}

	private new void Awake()
	{
		base.Awake();
		ISelectionManager selectionManager = Plugin.SelectionManager;
		selectionManager.OnCosmeticsUpdated = (Action)Delegate.Combine(selectionManager.OnCosmeticsUpdated, new Action(UpdateButton));
	}

	public new void OnDestroy()
	{
		base.OnDestroy();
		if (Plugin.SelectionManager != null)
		{
			Plugin.SelectionManager.OnCosmeticsUpdated = (Action)Delegate.Remove(Plugin.SelectionManager.OnCosmeticsUpdated, new Action(UpdateButton));
		}
		if (previewObj != null)
		{
			UnityEngine.Object.Destroy(previewObj);
		}
	}

	public void SetAsset(GorillaCustomAsset asset)
	{
		Asset = asset;
		if (previewObj != null)
		{
			UnityEngine.Object.Destroy(previewObj);
			previewObj = null;
		}
		if (Asset != null && controlledModel != null)
		{
			GameObject preview = Asset.GetPreviewAsset();
			if (preview != null)
			{
				GameObject holder = new GameObject($"CustomWardrobePreview_{Asset.Descriptor?.Name ?? "Asset"}");
				holder.transform.SetParent(controlledModel.gameObject.transform, false);
				holder.transform.localPosition = Asset.Kind switch
				{
					GorillaCustomAsset.AssetKind.Holdable => Asset.HoldableHand == GorillaCustomAsset.HandSide.Left
						? new Vector3(0.2146f, 0.0349f, 0.0441f)
						: new Vector3(-0.2146f, 0.0349f, 0.0441f),
					GorillaCustomAsset.AssetKind.Shirt => new Vector3(0f, -0.02f, 0f),
					GorillaCustomAsset.AssetKind.Badge => new Vector3(0f, 0.16f, 0.05f),
					_ => new Vector3(0f, 0.27f, 0.04f)
				};
				if (Asset.Kind == GorillaCustomAsset.AssetKind.Shirt)
				{
					holder.transform.rotation = GetUprightMannequinWorldRotation(controlledModel.gameObject.transform);
				}
				else
				{
					holder.transform.localRotation = Quaternion.identity;
				}

				preview.transform.SetParent(holder.transform, false);
				preview.transform.localPosition = Vector3.zero;
				preview.transform.localRotation = Quaternion.identity;

				Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
				if (renderers.Length > 0)
				{
					Bounds b = renderers[0].bounds;
					for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

					if (Asset.Kind == GorillaCustomAsset.AssetKind.Holdable)
					{
						if (b.size.x > b.size.y && b.size.x >= b.size.z)
							preview.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
						else if (b.size.z > b.size.y && b.size.z >= b.size.x)
							preview.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

						b = renderers[0].bounds;
						for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
					}

					float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
					if (maxDim > 0.001f)
					{
						float targetSize = Asset.Kind == GorillaCustomAsset.AssetKind.Shirt ? 0.16f : 0.15f;
						float scaleFactor = targetSize / maxDim;
						preview.transform.localScale *= scaleFactor;

						b = renderers[0].bounds;
						for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
						Vector3 worldOffset = holder.transform.position - b.center;
						preview.transform.position += worldOffset;
					}
				}

				previewObj = holder;
			}
		}
		UpdateButton();
	}

	private static Quaternion GetUprightMannequinWorldRotation(Transform mannequin)
	{
		Vector3 flatForward = Vector3.ProjectOnPlane(-mannequin.up, Vector3.up);
		if (flatForward.sqrMagnitude < 0.001f)
			flatForward = Vector3.ProjectOnPlane(mannequin.forward, Vector3.up);
		if (flatForward.sqrMagnitude < 0.001f)
			flatForward = Vector3.forward;
		return Quaternion.LookRotation(flatForward.normalized, Vector3.up);
	}

	private void UpdateButton()
	{
		bool isSelected = Asset != null && Asset.Kind switch
		{
			GorillaCustomAsset.AssetKind.Badge => Plugin.SelectionManager.CurrentBadge == Asset,
			GorillaCustomAsset.AssetKind.Holdable => Asset.HoldableHand == GorillaCustomAsset.HandSide.Left
				? Plugin.SelectionManager.CurrentLeftHoldable == Asset
				: Plugin.SelectionManager.CurrentRightHoldable == Asset,
			GorillaCustomAsset.AssetKind.Shirt => Plugin.SelectionManager.CurrentShirt == Asset,
			_ => false
		};
		string label = Asset != null ? (Asset.Descriptor?.Name ?? "CUSTOM").ToUpper() : "";
		if (myText != null) myText.text = label;
		if (myTmpText != null) myTmpText.text = label;
		if (buttonRenderer != null) buttonRenderer.material = isSelected ? pressedMaterial : unpressedMaterial;
	}
}
