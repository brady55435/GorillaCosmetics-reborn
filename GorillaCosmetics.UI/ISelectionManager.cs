using System;
using GorillaCosmetics.Data;

namespace GorillaCosmetics.UI;

public interface ISelectionManager
{
	public enum SelectionView
	{
		Hat,
		Material,
		Badge,
		Holdable,
		Shirt
	}

	Action OnCosmeticsUpdated { get; set; }

	GorillaHat CurrentHat { get; }

	GorillaMaterial CurrentMaterial { get; }

	GorillaCustomAsset CurrentBadge { get; }

	GorillaCustomAsset CurrentHoldable { get; }

	GorillaCustomAsset CurrentLeftHoldable { get; }

	GorillaCustomAsset CurrentRightHoldable { get; }

	GorillaCustomAsset CurrentShirt { get; }

	void Enable();

	void Disable();

	void SetView(SelectionView view);

	void NextPage();

	void PreviousPage();

	void SetHat(GorillaHat hat);

	void ResetHat();

	void SetMaterial(GorillaMaterial material);

	void ResetMaterial();

	void SetBadge(GorillaCustomAsset badge);

	void ResetBadge();

	void SetHoldable(GorillaCustomAsset holdable);

	void ResetHoldable();

	void ResetHoldable(bool leftHand);

	void SetShirt(GorillaCustomAsset shirt);

	void ResetShirt();
}
