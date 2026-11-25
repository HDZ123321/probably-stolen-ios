using System;
using UnityEngine;

namespace ClientDemandHighlight;

internal static class Lang
{
	private static int _probeFailures;

	internal static bool IsChinese
	{
		get
		{
			if (Time.frameCount >= 1)
			{
				try
				{
					string currentLocaleCode = LocHelper.GetCurrentLocaleCode();
					return !string.IsNullOrEmpty(currentLocaleCode) && IsChineseCode(currentLocaleCode);
				}
				catch (Exception ex)
				{
					if (++_probeFailures == 1)
					{
						Log.Warn("读游戏语言失败，配置面板暂按英文显示（语言包就绪后自动恢复）：" + ex.GetType().Name + " - " + ex.Message);
					}
				}
			}
			return false;
		}
	}

	internal static string T(string cn, string en)
	{
		if (!IsChinese)
		{
			return en;
		}
		return cn;
	}

	private static bool IsChineseCode(string code)
	{
		if (!code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
		{
			return code.StartsWith("cn", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
