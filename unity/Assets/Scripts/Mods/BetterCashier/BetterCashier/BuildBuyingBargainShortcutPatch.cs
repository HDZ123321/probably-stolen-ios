using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBuying")]
internal static class BuildBuyingBargainShortcutPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		Attach(__instance, BargainShortcutMode.SellSide);
	}

	internal static void Attach(NegociationUIManager manager, BargainShortcutMode mode)
	{
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
			{
				return;
			}
			NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).buttonHost == (Object)null)
			{
				return;
			}
			Transform transform = ((Component)component).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			if ((Object)(object)((Component)val).GetComponent<BargainPreviewTicker>() == (Object)null)
			{
				((Component)val).gameObject.AddComponent<BargainPreviewTicker>();
			}
			Transform obj = ((Transform)val).Find("BetterCashierShortcuts");
			RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if (BargainShortcutRow.Suppressed)
			{
				if ((Object)(object)val2 != (Object)null)
				{
					((Component)val2).gameObject.SetActive(false);
				}
				BargainPreview.Clear();
				return;
			}
			if ((Object)(object)val2 == (Object)null)
			{
				val2 = TabletUI.NewRect((Transform)(object)val, "BetterCashierShortcuts", 32f, 706f, 562f, 42f);
				if ((Object)(object)val2 == (Object)null)
				{
					return;
				}
				((Transform)val2).SetAsLastSibling();
			}
			if (!((Component)val2).gameObject.activeSelf)
			{
				((Component)val2).gameObject.SetActive(true);
			}
			BargainShortcutRow bargainShortcutRow = ((Component)val2).GetComponent<BargainShortcutRow>();
			if ((Object)(object)bargainShortcutRow == (Object)null)
			{
				bargainShortcutRow = ((Component)val2).gameObject.AddComponent<BargainShortcutRow>();
			}
			bargainShortcutRow.Rebuild(component, mode);
			bargainShortcutRow.SynchronizeVisibility();
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价快捷按钮创建失败: " + ex);
		}
	}

	internal static void ApplyVisibility()
	{
		try
		{
			if (!((Object)(object)NegociationUIManager.Instance == (Object)null) && !((Object)(object)NegociationUIManager.Instance.uiObject == (Object)null))
			{
				Transform val = NegociationUIManager.Instance.uiObject.transform.Find("BetterCashierShortcuts");
				BargainShortcutRow bargainShortcutRow = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<BargainShortcutRow>() : null);
				if ((Object)(object)bargainShortcutRow != (Object)null)
				{
					bargainShortcutRow.SynchronizeVisibility();
				}
				else if ((Object)(object)val != (Object)null)
				{
					((Component)val).gameObject.SetActive(!BargainShortcutRow.Suppressed);
				}
				if (!BargainShortcutRow.RowWouldShow())
				{
					BargainPreview.Clear();
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("快捷按钮显隐失败: " + ex);
		}
	}
}
