using GorillaCosmetics.Data;

namespace GorillaCosmetics;

public interface ICustomCosmeticsController
{
	int MatIndex { get; }

	GorillaHat CurrentHat { get; }

	GorillaMaterial CurrentMaterial { get; }

	GorillaCustomAsset CurrentBadge { get; }

	GorillaCustomAsset CurrentHoldable { get; }

	GorillaCustomAsset CurrentLeftHoldable { get; }

	GorillaCustomAsset CurrentRightHoldable { get; }

	GorillaCustomAsset CurrentShirt { get; }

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

	void SetColor(float red, float green, float blue);
}
