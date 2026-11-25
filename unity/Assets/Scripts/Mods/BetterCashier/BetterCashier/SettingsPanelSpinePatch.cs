using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "RefreshBargainControl")]
internal static class SettingsPanelSpinePatch
{
	private static void Postfix()
	{
		try
		{
			SettingsPanel.ApplyTabletArt(SettingsPanel.IsOpen);
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板装饰条切换失败: " + ex);
		}
	}
}
