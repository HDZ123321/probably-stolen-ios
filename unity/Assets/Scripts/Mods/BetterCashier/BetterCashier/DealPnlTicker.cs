using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal sealed class DealPnlTicker : MonoBehaviour
{
	private TextMeshProUGUI value;

	private float next;

	private string last = "\0";

	private void Awake()
	{
		Transform val = ((Component)this).transform.Find("Value");
		value = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<TextMeshProUGUI>() : null);
	}

	private void Update()
	{
		if (!((Object)(object)value == (Object)null) && !(Time.unscaledTime < next))
		{
			next = Time.unscaledTime + 0.25f;
			Refresh(((Component)this).transform);
		}
	}

	internal static void Refresh(Transform block)
	{
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)block == (Object)null)
		{
			return;
		}
		Transform val = block.Find("Value");
		TextMeshProUGUI val2 = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val2 == (Object)null)
		{
			return;
		}
		Transform val3 = block.Find("Title");
		TextMeshProUGUI val4 = (((Object)(object)val3 != (Object)null) ? ((Component)val3).GetComponent<TextMeshProUGUI>() : null);
		int itemCount;
		long num = CashierItemList.DealProfit(out itemCount);
		bool flag = itemCount > 0 && CashierItemList.CurrentMode == CashierListMode.Buying && !CashierItemList.IsDonationClient();
		string text = (flag ? (((num >= 0) ? "+" : "-") + TabletUI.Credits(Math.Abs(num))) : "");
		if ((Object)(object)val4 != (Object)null)
		{
			string text2 = (flag ? LocText.DealPnl : "");
			if (!string.Equals(((TMP_Text)val4).text, text2, StringComparison.Ordinal))
			{
				((TMP_Text)val4).text = text2;
			}
		}
		DealPnlTicker component = ((Component)block).GetComponent<DealPnlTicker>();
		if ((Object)(object)component != (Object)null && string.Equals(component.last, text, StringComparison.Ordinal))
		{
			return;
		}
		if ((Object)(object)component != (Object)null)
		{
			component.last = text;
		}
		((TMP_Text)val2).text = text;
		((Graphic)val2).color = ((num >= 0) ? TabletStyle.GREEN : TabletStyle.RED);
		try
		{
			if (((Component)val2).gameObject.activeInHierarchy)
			{
				((TMP_Text)val2).ForceMeshUpdate(false, false);
			}
		}
		catch (Exception)
		{
		}
	}
}
