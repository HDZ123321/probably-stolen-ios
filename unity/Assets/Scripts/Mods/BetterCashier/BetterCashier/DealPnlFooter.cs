using TMPro;
using UnityEngine;

namespace BetterCashier;

internal static class DealPnlFooter
{
	internal const string ObjectName = "BetterCashierPnl";

	internal const float Width = 104f;

	private const float DividerGap = 10f;

	private const float FooterHeight = 70f;

	internal static bool ReserveSpace()
	{
		if (!ModSettings.ShowDealPnl)
		{
			return false;
		}
		return CashierItemList.CurrentMode == CashierListMode.Buying;
	}

	internal static void CompressRow(RectTransform row, float factor)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)row == (Object)null))
		{
			float x = row.sizeDelta.x;
			float num = x - 126f;
			if (num < 110f * factor)
			{
				num = Mathf.Max(60f, x * 0.5f);
			}
			Transform obj = ((Transform)row).Find("Value");
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val != (Object)null)
			{
				float num2 = Mathf.Max(110f * factor, num - 150f * factor);
				float num3 = Mathf.Max(0f, num - num2);
				val.anchoredPosition = new Vector2(num3, val.anchoredPosition.y);
				val.sizeDelta = new Vector2(Mathf.Min(num2, num - num3), val.sizeDelta.y);
			}
			Transform obj2 = ((Transform)row).Find("Dots");
			RectTransform val2 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
			if ((Object)(object)val2 != (Object)null)
			{
				val2.anchoredPosition = new Vector2(2f * factor, val2.anchoredPosition.y);
				val2.sizeDelta = new Vector2(Mathf.Max(20f, num - 2f * factor), val2.sizeDelta.y);
			}
		}
	}

	internal static void Apply(TabletFrame frame, bool reserve, float rowX, float rowWidth)
	{
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)frame == (Object)null || (Object)(object)frame.footer == (Object)null)
		{
			return;
		}
		for (int num = ((Transform)frame.footer).childCount - 1; num >= 0; num--)
		{
			Transform child = ((Transform)frame.footer).GetChild(num);
			if (!((Object)(object)child == (Object)null) && !(((Object)child).name != "BetterCashierPnl"))
			{
				((Component)child).gameObject.SetActive(false);
				Object.Destroy((Object)(object)((Component)child).gameObject);
			}
		}
		if (!reserve)
		{
			return;
		}
		RectTransform val = TabletUI.NewRect((Transform)(object)frame.footer, "BetterCashierPnl", 0f, 0f, 104f, 70f);
		if (!((Object)(object)val == (Object)null))
		{
			TabletUI.NewFlat((Transform)(object)val, "Divider", -12f, 6f, 2f, 58f, TabletStyle.INK, false);
			TextMeshProUGUI val2 = TabletUI.NewText((TabletSkin)(object)frame, (Transform)(object)val, "Title", 0f, 3f, 104f, 30f, (FontRole)0, 16f, TabletStyle.INK, (TextAlignmentOptions)514, false);
			if ((Object)(object)val2 != (Object)null)
			{
				((TMP_Text)val2).text = LocText.DealPnl;
			}
			TabletUI.NewText((TabletSkin)(object)frame, (Transform)(object)val, "Value", 0f, 31f, 104f, 34f, (FontRole)0, 22f, TabletStyle.GREEN, (TextAlignmentOptions)514, false);
			((Component)val).gameObject.AddComponent<DealPnlTicker>();
			val.anchoredPosition = new Vector2(rowX + rowWidth - 104f, 0f);
			val.sizeDelta = new Vector2(104f, 70f);
			((Transform)val).SetAsLastSibling();
			DealPnlTicker.Refresh((Transform)(object)val);
		}
	}
}
