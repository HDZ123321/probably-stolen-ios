using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(StoreUI), "ApplyZoom")]
internal static class ZoomScalePatch
{
	private const string CashierId = "negociation_ui";

	private static void Prefix(StoreUI __instance)
	{
		try
		{
			ApplyScales(__instance);
		}
		catch (Exception ex)
		{
			ModLogger.Error("缩放设置应用失败: " + ex);
		}
	}

	internal static void ApplyScales(StoreUI ui)
	{
		if (!((Object)(object)ui == (Object)null) && !(ui.identifier != "negociation_ui"))
		{
			ui.zoomScaleNormal = ModSettings.BigScale;
			ui.zoomScaleAlt2 = ModSettings.MediumScale;
			ui.zoomScaleAlt = ModSettings.SmallScale;
		}
	}

	internal static void Reapply()
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			StoreUI val = Current();
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			ApplyScales(val);
			int num = SavedLevel(val.identifier);
			float num2 = num switch
			{
				2 => val.zoomScaleAlt, 
				3 => val.zoomScaleAlt2, 
				_ => val.zoomScaleNormal, 
			};
			if (num2 <= 0.01f)
			{
				num2 = 1f;
			}
			Transform val2 = (((Object)(object)val.zoomRoot != (Object)null) ? val.zoomRoot : ((Component)val).transform);
			if (!((Object)(object)val2 == (Object)null))
			{
				UIDragHandler component = ((Component)val2).GetComponent<UIDragHandler>();
				if ((Object)(object)component != (Object)null)
				{
					component.SetHomeScale(num2);
				}
				float num3 = (((Object)(object)component != (Object)null) ? (num2 * component.DockScaleRatio) : num2);
				val2.localScale = new Vector3(num3, num3, val2.localScale.z);
				ModLogger.Msg("缩放重排: 档位=" + num + " 基准=" + num2.ToString("0.##") + " 实际=" + num3.ToString("0.###"));
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("缩放重排失败: " + ex);
		}
	}

	internal static StoreUI Current()
	{
		if ((Object)(object)NegociationUIManager.Instance == (Object)null || (Object)(object)NegociationUIManager.Instance.uiObject == (Object)null)
		{
			return null;
		}
		return NegociationUIManager.Instance.uiObject.GetComponent<StoreUI>();
	}

	private static int SavedLevel(string identifier)
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.storeUIZoomLevels == null || string.IsNullOrEmpty(identifier))
			{
				return 1;
			}
			int value;
			return (!instance.storeUIZoomLevels.TryGetValue(identifier, out value)) ? 1 : value;
		}
		catch (Exception)
		{
			return 1;
		}
	}
}
