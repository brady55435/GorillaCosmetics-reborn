using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaCosmetics.UI;

public class PageButton : GorillaPressableButton
{
	private GorillaPressableButton originalButton;

	private bool canPage;

	private Material litMaterial;

	private Material offMaterial;

	public bool Forward { get; set; } = true;

	public void Awake()
	{
		originalButton = GetComponents<GorillaPressableButton>().FirstOrDefault((GorillaPressableButton b) => b != this);
		if (originalButton != null)
		{
			originalButton.enabled = false;
			pressedMaterial = originalButton.pressedMaterial;
			unpressedMaterial = originalButton.unpressedMaterial;
			buttonRenderer = originalButton.buttonRenderer;
			debounceTime = originalButton.debounceTime;
			myText = originalButton.myText;
			myTmpText = originalButton.myTmpText;
		}
		onPressButton = new UnityEvent();
	}

	public void Initialize(Material litMat, Material offMat, MeshRenderer renderer, float debounce, bool forward)
	{
		litMaterial = litMat;
		offMaterial = offMat;
		pressedMaterial = litMat;
		unpressedMaterial = offMat;
		buttonRenderer = renderer;
		debounceTime = debounce;
		Forward = forward;
		UpdateColor();
	}

	public void SetHasMore(bool hasMore)
	{
		canPage = hasMore;
		isOn = hasMore;
		UpdateColor();
	}

	public override void UpdateColor()
	{
		if (buttonRenderer != null)
		{
			Material targetMat = canPage ? litMaterial : offMaterial;
			if (targetMat != null)
			{
				buttonRenderer.material = targetMat;
			}
		}
	}

	public void OnDestroy()
	{
		if (originalButton != null)
		{
			originalButton.enabled = true;
		}
	}

	public override void ButtonActivation()
	{
		base.ButtonActivation();
		if (Forward)
		{
			Plugin.SelectionManager.NextPage();
		}
		else
		{
			Plugin.SelectionManager.PreviousPage();
		}
	}
}
