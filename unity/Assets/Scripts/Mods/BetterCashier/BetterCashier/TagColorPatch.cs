using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static TabletUI;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "InfoRow")]
internal static class TagColorPatch
{
	private static string lastLog;

	private static readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);

	private static void ReportUnmapped(string text)
	{
		if (!string.IsNullOrEmpty(text) && reported.Add(text))
		{
			ModLogger.Msg("标签未映射（保持原色）: " + text);
		}
	}

	private static void Postfix(Transform host, string label, IList<TagSpec> tags)
	{
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)host == (Object)null || tags == null || tags.Count == 0 || !TagPalette.IsInterestsLabel(label))
			{
				return;
			}
			int num = -1;
			for (int i = 0; i < host.childCount; i++)
			{
				Transform child = host.GetChild(i);
				if (!(((Object)child).name == "Probe") && ((Object)child).name == "InfoLabel")
				{
					num = i;
				}
			}
			if (num < 0)
			{
				return;
			}
			int num2 = 0;
			for (int j = num + 1; j < host.childCount; j++)
			{
				Transform child2 = host.GetChild(j);
				if ((Object)(object)child2 == (Object)null || ((Object)child2).name != "Tag")
				{
					continue;
				}
				Transform val = child2.Find("Plate");
				Transform val2 = child2.Find("Text");
				Image val3 = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<Image>() : null);
				TextMeshProUGUI val4 = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<TextMeshProUGUI>() : null);
				if (!((Object)(object)val3 == (Object)null) && !((Object)(object)val4 == (Object)null) && !string.IsNullOrEmpty(((TMP_Text)val4).text) && !((Object)(object)((Component)val3).GetComponent<TabletTooltipTrigger>() != (Object)null))
				{
					Color? val5 = TagPalette.For(((TMP_Text)val4).text);
					if (!val5.HasValue)
					{
						ReportUnmapped(((TMP_Text)val4).text);
						continue;
					}
					((Graphic)val3).color = val5.Value;
					((Graphic)val4).color = TagPalette.Text;
					num2++;
				}
			}
			if (num2 > 0)
			{
				string text = "标签配色: 本次上色 " + num2 + " 个";
				if (text != lastLog)
				{
					lastLog = text;
					ModLogger.Msg(text);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Warning("标签配色跳过: " + ex.Message);
		}
	}
}
