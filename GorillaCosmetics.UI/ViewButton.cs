using UnityEngine;
using UnityEngine.Events;

namespace GorillaCosmetics.UI;

public class ViewButton : GorillaPressableButton
{
	public ISelectionManager.SelectionView View { get; private set; }

	private bool sendPress = false;

	private bool isSelected = false;

	public void Awake()
	{
		foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
		{
			if (sr != null)
			{
				UnityEngine.Object.Destroy(sr);
			}
		}
		onPressButton = new UnityEvent();
	}

	public void Initialize(Material pressedMat, Material unpressedMat, MeshRenderer renderer, float debounce, TMPro.TMP_Text tmpText, UnityEngine.UI.Text legacyText, ISelectionManager.SelectionView targetView)
	{
		pressedMaterial = pressedMat;
		unpressedMaterial = unpressedMat;
		buttonRenderer = renderer;
		debounceTime = debounce;
		myTmpText = tmpText;
		if (myTmpText != null)
		{
			myTmpText.fontSize *= 0.78f;
			myTmpText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
		}
		myText = legacyText;
		SetView(targetView);
	}

	public void Update()
	{
		if (sendPress)
		{
			sendPress = false;
			Plugin.SelectionManager.SetView(View);
		}
	}

	public void SetView(ISelectionManager.SelectionView view)
	{
		View = view;
		string label = view switch
		{
			ISelectionManager.SelectionView.Hat => "HATS\n(.hat)",
			ISelectionManager.SelectionView.Material => "MATERIAL\n(.gmat)",
			ISelectionManager.SelectionView.Badge => "BADGES\n(.badge)",
			ISelectionManager.SelectionView.Holdable => "HOLDABLE\n(.holdable)",
			ISelectionManager.SelectionView.Shirt => "SHIRTS\n(.gshirt)",
			_ => "CUSTOM"
		};
		if (myText != null)
		{
			myText.enabled = true;
			myText.text = label;
		}
		if (myTmpText != null)
		{
			myTmpText.enabled = true;
			myTmpText.text = label;
		}
	}

	public void UpdateSelectionVisual(bool selected)
	{
		isSelected = selected;
		UpdateColor();
	}

	public override void ButtonActivation()
	{
		base.ButtonActivation();
		sendPress = true;
	}

	public override void UpdateColor()
	{
		if (buttonRenderer != null)
		{
			Material targetMat = isSelected ? pressedMaterial : unpressedMaterial;
			if (targetMat != null)
			{
				buttonRenderer.material = targetMat;
			}
		}
	}
}
