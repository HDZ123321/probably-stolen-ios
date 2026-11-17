using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One button of the on-screen key panel. Resolves its KeyBindHelper binding at press
/// time, so a rebind in the options menu immediately changes what the button sends.
/// </summary>
public class MKeyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
	private MVirtualKeys owner;

	private string bindId;

	private bool tapOnly;

	private bool pressed;

	private KeyCode pressedKey;

	private Image background;

	private Color idleColor;

	private Color activeColor;

	public void Init(MVirtualKeys owner, KeyCode fixedKey, bool tapOnly, string bindId)
	{
		this.owner = owner;
		this.tapOnly = tapOnly;
		this.bindId = bindId;
		background = GetComponent<Image>();
		if (background != null)
		{
			idleColor = background.color;
			activeColor = new Color(Mathf.Min(1f, idleColor.r + 0.22f), Mathf.Min(1f, idleColor.g + 0.22f), Mathf.Min(1f, idleColor.b + 0.26f), idleColor.a);
		}
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (pressed)
		{
			return;
		}
		pressed = true;
		if (bindId == null)
		{
			owner?.TogglePanel();
			SetVisual(active: false);
			return;
		}
		pressedKey = KeyBindHelper.Get(bindId);
		if (pressedKey == KeyCode.None)
		{
			return;
		}
		owner?.OnPressStart();
		if (tapOnly)
		{
			MInput.TapVirtual(pressedKey);
		}
		else
		{
			MInput.PressVirtual(pressedKey);
		}
		SetVisual(active: true);
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		Release();
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (!tapOnly)
		{
			Release();
		}
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (tapOnly)
		{
			Release();
		}
	}

	private void Release()
	{
		if (!pressed)
		{
			return;
		}
		pressed = false;
		if (bindId == null || pressedKey == KeyCode.None)
		{
			SetVisual(active: false);
			return;
		}
		if (!tapOnly)
		{
			MInput.ReleaseVirtual(pressedKey);
		}
		owner?.OnPressEnd();
		pressedKey = KeyCode.None;
		SetVisual(active: false);
	}

	private void SetVisual(bool active)
	{
		if (background != null)
		{
			background.color = (active ? activeColor : idleColor);
		}
	}

	internal void SetToggleState(bool panelVisible)
	{
		if (background != null && pressed == false)
		{
			Color color = idleColor;
			color.a = (panelVisible ? 0.75f : 0.45f);
			background.color = color;
		}
	}

	private void OnDisable()
	{
		Release();
	}
}
