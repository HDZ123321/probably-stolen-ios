using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(PlayerStore), "HandleAutoNegoUIDisplay")]
internal static class BlockAutoOpenPatch
{
	private static bool Prefix()
	{
		try
		{
			if (!ModSettings.Get(SettingKey.BlockAutoOpen))
			{
				return true;
			}
			if (ModLogger.Verbose)
			{
				ModLogger.Msg("禁止面板弹出: 跳过自动打开");
			}
			return false;
		}
		catch (Exception ex)
		{
			ModLogger.Error("禁止面板弹出判断失败: " + ex);
			return true;
		}
	}
}
