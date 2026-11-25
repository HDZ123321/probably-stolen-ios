using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ShutterEvents;

internal static class BoardSettings
{
	private static ConfigEntry<int> fontSizePercent;

	private static ConfigEntry<string> backgroundColor;

	private static ConfigEntry<string> fontColor;

	private static ConfigEntry<bool> hideUnrelatedEvents;

	internal static float FontScale => (float)Math.Max(50, Math.Min(200, fontSizePercent?.Value ?? 100)) / 100f;

	internal static bool HideUnrelatedEvents => hideUnrelatedEvents?.Value ?? false;

	internal static void Initialize(string modId)
	{
		ModConfig config = ModHelper.GetConfig(modId);
		fontSizePercent = config.Define("font_size_percent", 100, "告示牌 / Event board", (Func<string>)(() => ModEntry.L("setting_font_size")), (int?)50, (int?)200, (Func<string>)(() => ModEntry.L("setting_font_size_help")), false);
		backgroundColor = config.Define("background_color", "", "告示牌 / Event board", (Func<string>)(() => ModEntry.L("setting_background")), (string[])null, (Func<string>)(() => ModEntry.L("setting_background_help")), false);
		fontColor = config.Define("font_color", "", "告示牌 / Event board", (Func<string>)(() => ModEntry.L("setting_font")), (string[])null, (Func<string>)(() => ModEntry.L("setting_font_help")), false);
		hideUnrelatedEvents = config.Define("hide_unrelated_events", false, "告示牌 / Event board", (Func<string>)(() => ModEntry.L("setting_hide_unrelated")), (Func<string>)(() => ModEntry.L("setting_hide_unrelated_help")), false);
	}

	internal static bool TryGetBackgroundColor(out Color color)
	{
		return TryParseColor(backgroundColor?.Value, out color);
	}

	internal static bool TryGetFontColor(out Color color)
	{
		return TryParseColor(fontColor?.Value, out color);
	}

	internal static bool TryParseColor(string value, out Color color)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		color = default(Color);
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		string text = value.Trim();
		if (text.StartsWith("#", StringComparison.Ordinal))
		{
			text = text.Substring(1);
		}
		if ((text.Length != 6 && text.Length != 8) || !uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		if (text.Length == 6)
		{
			result = (result << 8) | 0xFF;
		}
		color = new Color((float)((result >> 24) & 0xFF) / 255f, (float)((result >> 16) & 0xFF) / 255f, (float)((result >> 8) & 0xFF) / 255f, (float)(result & 0xFF) / 255f);
		return true;
	}

	internal static bool HasPriceEffect(StoreEvent ev)
	{
		if (ev?.negociationDatas != null)
		{
			return ev.negociationDatas.Any((NegociationData d) => d != null && d.value != 0);
		}
		return false;
	}

	internal static List<StoreEvent> VisibleEvents(IEnumerable<StoreEvent> events, bool hideUnrelated)
	{
		return events.Where((StoreEvent e) => e != null && !e.isHiddenFromNewsPaper && (!hideUnrelated || HasPriceEffect(e))).ToList();
	}
}
