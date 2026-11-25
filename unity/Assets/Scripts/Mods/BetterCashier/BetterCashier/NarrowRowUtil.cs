using UnityEngine;

namespace BetterCashier;

internal static class NarrowRowUtil
{
	internal static bool InTablet(Transform transform)
	{
		if ((Object)(object)transform != (Object)null)
		{
			return (Object)(object)((Component)transform).GetComponentInParent<NegotiationTabletFrame>() != (Object)null;
		}
		return false;
	}

	internal static void SetWidth(Transform parent, string child, float width)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)parent == (Object)null))
		{
			Transform obj = parent.Find(child);
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val != (Object)null)
			{
				val.sizeDelta = new Vector2(width, val.sizeDelta.y);
			}
		}
	}

	internal static void SetX(Transform parent, string child, float x, float width)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)parent == (Object)null))
		{
			Transform obj = parent.Find(child);
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if (!((Object)(object)val == (Object)null))
			{
				val.anchoredPosition = new Vector2(x, val.anchoredPosition.y);
				val.sizeDelta = new Vector2(width, val.sizeDelta.y);
			}
		}
	}
}
