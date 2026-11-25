using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainUIManager), "OpenUI")]
internal static class BargainOpenClosesSettingsPatch
{
	private static void Postfix()
	{
		try
		{
			SettingsPanel.Close();
			SettingsPanel.ApplyTabletArt(open: false);
		}
		catch (Exception ex)
		{
			ModLogger.Error("关闭设置面板失败: " + ex);
		}
	}
}
