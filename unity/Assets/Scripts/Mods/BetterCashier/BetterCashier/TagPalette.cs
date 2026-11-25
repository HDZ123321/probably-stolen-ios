using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal static class TagPalette
{
	private static readonly Color Blue = Hex("2E6274");

	private static readonly Color Green = Hex("4C6B33");

	private static readonly Color Red = Hex("85353D");

	private static readonly Color Yellow = Hex("85661F");

	private static readonly Color Gray = Hex("55564E");

	private static readonly Color Purple = Hex("5E3F6A");

	public static readonly Color Text = Hex("F3F0E6");

	private static Dictionary<string, Color> byDisplayName;

	private static string interestsLabel;

	public static Color? For(string displayName)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(displayName))
		{
			return null;
		}
		Dictionary<string, Color> dictionary = Map();
		if (dictionary != null && dictionary.TryGetValue(displayName, out var value))
		{
			return value;
		}
		return null;
	}

	public static bool IsInterestsLabel(string label)
	{
		if (string.IsNullOrEmpty(label))
		{
			return false;
		}
		if (interestsLabel == null)
		{
			try
			{
				interestsLabel = LocHelper.GetLocalizedUI("ui_nego_interests", Array.Empty<object>());
			}
			catch (Exception)
			{
				interestsLabel = string.Empty;
			}
		}
		if (!string.IsNullOrEmpty(interestsLabel))
		{
			return label == interestsLabel;
		}
		return false;
	}

	private static Dictionary<string, Color> Map()
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		if (byDisplayName != null)
		{
			return byDisplayName;
		}
		Dictionary<string, Color> dictionary = new Dictionary<string, Color>(StringComparer.Ordinal);
		List<string> aLL_TYPES_LIST = TypeHelper.ALL_TYPES_LIST;
		if (aLL_TYPES_LIST == null)
		{
			return byDisplayName = dictionary;
		}
		foreach (string item in aLL_TYPES_LIST)
		{
			Color? val = Family(item);
			if (val.HasValue)
			{
				string typeDisplayName;
				try
				{
					typeDisplayName = TypeHelper.GetTypeDisplayName(item);
				}
				catch (Exception)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(typeDisplayName))
				{
					dictionary[typeDisplayName] = val.Value;
				}
			}
		}
		ModLogger.Msg("标签配色: 已映射 " + dictionary.Count + " 种类型");
		return byDisplayName = dictionary;
	}

	private static Color? Family(string type)
	{
		//IL_04bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0486: Unknown result type (might be due to invalid IL or missing references)
		//IL_0491: Unknown result type (might be due to invalid IL or missing references)
		switch (type)
		{
		case "WATER":
		case "WATER_RATION":
		case "BREVAGE":
		case "HOUSEHOLD_GOOD":
			return Blue;
		case "TREAT":
		case "PROCESSED_FOOD":
		case "SEED":
		case "FOOD":
			return Green;
		case "ARMOR":
		case "MELEE_WEAPON":
		case "FIREARM":
		case "POISON":
		case "WEAPON":
		case "AMMUNITION":
		case "CONTRABAND":
		case "MUNITION":
			return Red;
		case "SUPPLY_CRATE":
		case "NODE":
		case "TOOL":
		case "MODULE":
		case "MATERIAL":
		case "ACCESS_CARD":
		case "ENERGY_CELL":
			return Yellow;
		case "LOWTECH":
		case "JUNK":
		case "MAKESHIFT":
			return Gray;
		case "ORGAN":
		case "MEDICAL":
		case "ALCOHOL":
		case "NARCOTIC":
		case "LUXURY_ITEM":
		case "SUBSTANCE":
		case "CHEMICAL_SUPPLIES":
			return Purple;
		default:
			return null;
		}
	}

	private static Color Hex(string hex)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		Color result = default(Color);
		if (ColorUtility.TryParseHtmlString("#" + hex, out result))
		{
			return result;
		}
		return Color.magenta;
	}
}
