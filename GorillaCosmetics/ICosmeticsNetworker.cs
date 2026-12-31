namespace GorillaCosmetics;

public interface ICosmeticsNetworker
{
	void RequestSync();
	void ApplyCachedForRig(VRRig rig);
}
