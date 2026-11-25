using UnityEngine;
using UnityEngine.EventSystems;

namespace BetterCashier;

internal sealed class BargainPreviewHover : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	private BargainPreviewKind kind;

	private int percent;

	private bool inside;

	private TabletButton tablet;

	internal bool FromShortcut { get; private set; }

	internal void Setup(BargainPreviewKind value, int magnitude, bool fromShortcut)
	{
		kind = value;
		percent = magnitude;
		FromShortcut = fromShortcut;
		if ((Object)(object)tablet == (Object)null)
		{
			tablet = ((Component)this).GetComponent<TabletButton>();
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (!((Object)(object)tablet != (Object)null) || tablet.Interactable)
		{
			inside = true;
			BargainPreview.Begin(kind, percent);
			BargainPreviewTicker.RequestRefresh();
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (inside)
		{
			inside = false;
			BargainPreview.End(kind, percent);
			BargainPreviewTicker.RequestRefresh();
		}
	}

	private void OnDisable()
	{
		if (inside)
		{
			inside = false;
			BargainPreview.End(kind, percent);
		}
	}

	private void Update()
	{
		if (inside && (Object)(object)tablet != (Object)null && !tablet.Interactable)
		{
			inside = false;
			BargainPreview.End(kind, percent);
		}
	}
}
