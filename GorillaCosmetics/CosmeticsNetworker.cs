using System;
using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using GorillaCosmetics.Data;
using GorillaCosmetics.UI;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace GorillaCosmetics;

public class CosmeticsNetworker : MonoBehaviourPunCallbacks, IOnEventCallback, ICosmeticsNetworker
{
	private const byte CosmeticsEventCode = 187;
	private const byte OpSyncOutfit = 1;
	private const byte OpRequestSync = 2;
	private const float DebounceSeconds = 0.35f;

	private readonly Dictionary<int, string> _remoteOutfits = new Dictionary<int, string>();
	private bool _dirty;
	private float _nextSendTime;
	private string _lastSentPayload;

	public override void OnEnable()
	{
		base.OnEnable();
		PhotonNetwork.AddCallbackTarget(this);
	}

	public override void OnDisable()
	{
		PhotonNetwork.RemoveCallbackTarget(this);
		base.OnDisable();
	}

	private void Start()
	{
		if (Plugin.SelectionManager != null)
		{
			Plugin.SelectionManager.OnCosmeticsUpdated = (Action)Delegate.Combine(Plugin.SelectionManager.OnCosmeticsUpdated, new Action(MarkDirty));
		}
	}

	private void OnDestroy()
	{
		if (Plugin.SelectionManager != null)
		{
			Plugin.SelectionManager.OnCosmeticsUpdated = (Action)Delegate.Remove(Plugin.SelectionManager.OnCosmeticsUpdated, new Action(MarkDirty));
		}
	}

	private void Update()
	{
		if (_dirty && PhotonNetwork.InRoom && Time.unscaledTime >= _nextSendTime)
		{
			_dirty = false;
			SendOutfitEvent();
		}
	}

	private void MarkDirty()
	{
		_dirty = true;
		_nextSendTime = Time.unscaledTime + DebounceSeconds;
	}

	private static string Sanitize(string name)
	{
		return string.IsNullOrEmpty(name) ? "" : name.Replace("|", "");
	}

	private static string BuildLocalPayload()
	{
		ISelectionManager sm = Plugin.SelectionManager;
		if (sm == null) return "|||||";
		return string.Join("|",
			Sanitize(sm.CurrentHat?.Descriptor?.Name),
			Sanitize(sm.CurrentMaterial?.Descriptor?.Name),
			Sanitize(sm.CurrentBadge?.Descriptor?.Name),
			Sanitize(sm.CurrentLeftHoldable?.Descriptor?.Name),
			Sanitize(sm.CurrentRightHoldable?.Descriptor?.Name),
			Sanitize(sm.CurrentShirt?.Descriptor?.Name));
	}

	private void SendOutfitEvent(int[] targetActors = null, bool force = false)
	{
		if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null)
		{
			return;
		}
		string payload = BuildLocalPayload();
		if (!force && targetActors == null && payload == _lastSentPayload)
		{
			return;
		}
		if (targetActors == null)
		{
			_lastSentPayload = payload;
		}
		RaiseEventOptions opts = targetActors != null
			? new RaiseEventOptions { TargetActors = targetActors }
			: new RaiseEventOptions { Receivers = ReceiverGroup.Others };
		PhotonNetwork.RaiseEvent(CosmeticsEventCode, new object[] { OpSyncOutfit, payload }, opts, SendOptions.SendReliable);
	}

	public void RequestSync()
	{
		if (!PhotonNetwork.InRoom) return;
		PhotonNetwork.RaiseEvent(
			CosmeticsEventCode,
			new object[] { OpRequestSync },
			new RaiseEventOptions { Receivers = ReceiverGroup.Others },
			SendOptions.SendReliable);
	}

	public override void OnJoinedRoom()
	{
		_remoteOutfits.Clear();
		_lastSentPayload = null;
		_dirty = false;

		ApplyLocalSelectionToLocalRig();
		SendOutfitEvent(force: true);
		RequestSync();
		StartCoroutine(DelayedJoinSync());
	}

	private IEnumerator DelayedJoinSync()
	{
		yield return new WaitForSeconds(0.8f);
		if (PhotonNetwork.InRoom)
		{
			ApplyLocalSelectionToLocalRig();
			SendOutfitEvent(force: true);
			RequestSync();
		}
	}

	private static void ApplyLocalSelectionToLocalRig()
	{
		ISelectionManager sm = Plugin.SelectionManager;
		if (sm == null || VRRig.LocalRig == null) return;
		CustomCosmeticsController ctrl = VRRig.LocalRig.GetComponent<CustomCosmeticsController>()
			?? VRRig.LocalRig.gameObject.AddComponent<CustomCosmeticsController>();
		if (sm.CurrentHat != null && ctrl.CurrentHat != sm.CurrentHat) ctrl.SetHat(sm.CurrentHat);
		if (sm.CurrentMaterial != null && ctrl.CurrentMaterial != sm.CurrentMaterial) ctrl.SetMaterial(sm.CurrentMaterial);
		if (sm.CurrentBadge != null && ctrl.CurrentBadge != sm.CurrentBadge) ctrl.SetBadge(sm.CurrentBadge);
		if (sm.CurrentLeftHoldable != null && ctrl.CurrentLeftHoldable != sm.CurrentLeftHoldable) ctrl.SetHoldable(sm.CurrentLeftHoldable);
		if (sm.CurrentRightHoldable != null && ctrl.CurrentRightHoldable != sm.CurrentRightHoldable) ctrl.SetHoldable(sm.CurrentRightHoldable);
		if (sm.CurrentShirt != null && ctrl.CurrentShirt != sm.CurrentShirt) ctrl.SetShirt(sm.CurrentShirt);
	}

	public override void OnPlayerEnteredRoom(Player newPlayer)
	{
		if (newPlayer != null && !newPlayer.IsLocal)
		{
			SendOutfitEvent(new[] { newPlayer.ActorNumber }, force: true);
		}
	}

	public override void OnPlayerLeftRoom(Player otherPlayer)
	{
		if (otherPlayer == null || otherPlayer.IsLocal) return;
		_remoteOutfits.Remove(otherPlayer.ActorNumber);
		VRRig rig = FindRigForActor(otherPlayer.ActorNumber);
		rig?.GetComponent<CustomCosmeticsController>()?.ResetAllCosmetics();
	}

	public override void OnLeftRoom()
	{
		_remoteOutfits.Clear();
		_lastSentPayload = null;
		_dirty = false;
		if (VRRigCache.ActiveRigs == null) return;
		foreach (VRRig rig in VRRigCache.ActiveRigs)
		{
			if (rig == null || rig.isOfflineVRRig || rig.isLocal) continue;
			rig.GetComponent<CustomCosmeticsController>()?.ResetAllCosmetics();
		}
	}

	public void OnEvent(EventData photonEvent)
	{
		if (photonEvent == null || photonEvent.Code != CosmeticsEventCode) return;
		int sender = photonEvent.Sender;
		if (PhotonNetwork.LocalPlayer != null && sender == PhotonNetwork.LocalPlayer.ActorNumber) return;
		if (photonEvent.CustomData is not object[] data || data.Length == 0 || data[0] is not byte op) return;

		if (op == OpRequestSync)
		{
			if (sender > 0)
			{
				SendOutfitEvent(new[] { sender }, force: true);
			}
			return;
		}

		if (op == OpSyncOutfit && data.Length >= 2 && data[1] is string packed)
		{
			_remoteOutfits[sender] = packed;
			VRRig rig = FindRigForActor(sender);
			if (rig != null)
			{
				ApplyPackedToRig(rig, packed);
			}
		}
	}

	public void ApplyCachedForRig(VRRig rig)
	{
		if (rig == null || rig.isOfflineVRRig || rig.isLocal || rig.Creator == null) return;
		if (_remoteOutfits.TryGetValue(rig.Creator.ActorNumber, out string packed))
		{
			ApplyPackedToRig(rig, packed);
		}
	}

	private static VRRig FindRigForActor(int actorNumber)
	{
		if (actorNumber <= 0 || VRRigCache.ActiveRigs == null) return null;
		foreach (VRRig rig in VRRigCache.ActiveRigs)
		{
			if (rig != null && rig.Creator != null && rig.Creator.ActorNumber == actorNumber)
			{
				return rig;
			}
		}
		return null;
	}

	private static GorillaCustomAsset FindCustomAsset(GorillaCustomAsset.AssetKind kind, string name, GorillaCustomAsset.HandSide? handSide = null)
	{
		if (string.IsNullOrWhiteSpace(name)) return null;
		AssetLoader loader = Plugin.AssetLoader as AssetLoader;
		List<GorillaCustomAsset> list = loader?.GetCustomAssets(kind);
		if (list == null) return null;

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

	private static void ApplyPackedToRig(VRRig rig, string packed)
	{
		try
		{
			if (rig == null || packed == null) return;
			CustomCosmeticsController ctrl = rig.GetComponent<CustomCosmeticsController>()
				?? rig.gameObject.AddComponent<CustomCosmeticsController>();

			string[] parts = packed.Split('|');
			string hatName = parts.Length > 0 ? parts[0] : "";
			string matName = parts.Length > 1 ? parts[1] : "";
			string badgeName = parts.Length > 2 ? parts[2] : "";
			string leftHoldName = parts.Length > 3 ? parts[3] : "";
			string rightHoldName = parts.Length > 4 ? parts[4] : "";
			string shirtName = parts.Length > 5 ? parts[5] : "";

			GorillaHat hat = !string.IsNullOrEmpty(hatName) ? Plugin.AssetLoader?.GetAsset<GorillaHat>(hatName) : null;
			if (ctrl.CurrentHat != hat)
			{
				if (hat != null) ctrl.SetHat(hat);
				else ctrl.ResetHat();
			}

			GorillaMaterial mat = !string.IsNullOrEmpty(matName) ? Plugin.AssetLoader?.GetAsset<GorillaMaterial>(matName) : null;
			if (ctrl.CurrentMaterial != mat)
			{
				if (mat != null) ctrl.SetMaterial(mat);
				else ctrl.ResetMaterial();
			}

			GorillaCustomAsset badge = FindCustomAsset(GorillaCustomAsset.AssetKind.Badge, badgeName);
			if (ctrl.CurrentBadge != badge)
			{
				if (badge != null) ctrl.SetBadge(badge);
				else ctrl.ResetBadge();
			}

			GorillaCustomAsset leftHold = FindCustomAsset(GorillaCustomAsset.AssetKind.Holdable, leftHoldName, GorillaCustomAsset.HandSide.Left);
			if (ctrl.CurrentLeftHoldable != leftHold)
			{
				if (leftHold != null) ctrl.SetHoldable(leftHold);
				else ctrl.ResetHoldable(true);
			}

			GorillaCustomAsset rightHold = FindCustomAsset(GorillaCustomAsset.AssetKind.Holdable, rightHoldName, GorillaCustomAsset.HandSide.Right);
			if (ctrl.CurrentRightHoldable != rightHold)
			{
				if (rightHold != null) ctrl.SetHoldable(rightHold);
				else ctrl.ResetHoldable(false);
			}

			GorillaCustomAsset shirt = FindCustomAsset(GorillaCustomAsset.AssetKind.Shirt, shirtName);
			if (ctrl.CurrentShirt != shirt)
			{
				if (shirt != null) ctrl.SetShirt(shirt);
				else ctrl.ResetShirt();
			}
		}
		catch (Exception ex)
		{
			Debug.LogError($"GorillaCosmetics: Error applying remote outfit: {ex}");
		}
	}
}
