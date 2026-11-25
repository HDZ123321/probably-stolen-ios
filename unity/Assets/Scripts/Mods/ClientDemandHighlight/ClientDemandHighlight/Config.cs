using System;
using System.Collections.Generic;
using ClientDemandHighlight.Extensions.DemandLine;
using UnityEngine;

namespace ClientDemandHighlight;

public static class Config
{
	private const string Section = "General";

	public const int ThicknessDefault = 1;

	public const int ThicknessMin = 1;

	public const int ThicknessMax = 6;

	public const int CornerDefault = 2;

	public const int CornerMin = 0;

	public const int CornerMax = 12;

	public const bool ClientGoodsDefault = false;

	public const bool AlwaysHighlightIllegalDefault = false;

	public const bool IgnoreMachineContentsDefault = true;

	public const bool IgnorePinnedItemsDefault = false;

	public const bool IgnoreMerchantDemandDefault = true;

	public const bool IgnoreEnergyCellsDefault = false;

	public const bool IgnoreModulesNodesDefault = false;

	public const bool IgnoreChipsDefault = true;

	private const string HotkeyKey = "ClientDemandHighlight.hotkey";

	public const int ScanUnitsDefault = 1;

	public const int ScanUnitsMin = 1;

	public const int ScanUnitsMax = 8;

	public const int HighlightDelayDefault = 2;

	public const int HighlightDelayMin = 0;

	public const int HighlightDelayMax = 10;

	public const string UserIgnoredDefault = "metal_scanner,uv_filter,gene_scanner,chem_scanner,plant_analyser,flashlight,aquascan,current_converter,25ml_cylinder,50ml_cylinder,100ml_cylinder,1ml_dropper,5ml_dropper,turbo_booster_adv,wine_yeast_infinite,module_bay_expansion_kit,storage_bay_expansion_kit";

	public const int UserIgnoredMax = 256;

	private static readonly char[] IdSeparators = new char[8] { ',', '，', ';', '；', ' ', '\t', '\r', '\n' };

	private static ConfigEntry<int>? _thickness;

	private static ConfigEntry<int>? _corner;

	private static ConfigEntry<int>? _scanUnits;

	private static ConfigEntry<int>? _highlightDelay;

	private static ConfigEntry<bool>? _clientGoods;

	private static ConfigEntry<bool>? _alwaysIllegal;

	private static ConfigEntry<bool>? _ignoreMachineContents;

	private static ConfigEntry<bool>? _ignorePinnedItems;

	private static ConfigEntry<bool>? _ignoreMerchantDemand;

	private static ConfigEntry<bool>? _ignoreEnergyCells;

	private static ConfigEntry<bool>? _ignoreModulesNodes;

	private static ConfigEntry<bool>? _ignoreChips;

	private static ConfigEntry<string>? _userIgnoredIds;

	private static KeyCode _toggleKey = (KeyCode)286;

	public static KeyCode ToggleKey => _toggleKey;

	public static int Thickness => Mathf.Clamp((_thickness == null) ? 1 : _thickness.Value, 1, 6);

	public static int CornerPx => Mathf.Clamp((_corner == null) ? 2 : _corner.Value, 0, 12);

	public static int ScanUnits => Mathf.Clamp((_scanUnits == null) ? 1 : _scanUnits.Value, 1, 8);

	public static int HighlightDelay => Mathf.Clamp((_highlightDelay == null) ? 2 : _highlightDelay.Value, 0, 10);

	public static bool HighlightClientGoods
	{
		get
		{
			if (_clientGoods != null)
			{
				return _clientGoods.Value;
			}
			return false;
		}
	}

	public static bool AlwaysHighlightIllegal
	{
		get
		{
			if (_alwaysIllegal != null)
			{
				return _alwaysIllegal.Value;
			}
			return false;
		}
	}

	public static bool IgnoreMachineContents
	{
		get
		{
			if (_ignoreMachineContents != null)
			{
				return _ignoreMachineContents.Value;
			}
			return true;
		}
	}

	public static bool IgnorePinnedItems
	{
		get
		{
			if (_ignorePinnedItems != null)
			{
				return _ignorePinnedItems.Value;
			}
			return false;
		}
	}

	public static bool IgnoreMerchantDemand
	{
		get
		{
			if (_ignoreMerchantDemand != null)
			{
				return _ignoreMerchantDemand.Value;
			}
			return true;
		}
	}

	public static bool IgnoreEnergyCells
	{
		get
		{
			if (_ignoreEnergyCells != null)
			{
				return _ignoreEnergyCells.Value;
			}
			return false;
		}
	}

	public static bool IgnoreModulesNodes
	{
		get
		{
			if (_ignoreModulesNodes != null)
			{
				return _ignoreModulesNodes.Value;
			}
			return false;
		}
	}

	public static bool IgnoreChips
	{
		get
		{
			if (_ignoreChips != null)
			{
				return _ignoreChips.Value;
			}
			return true;
		}
	}

	internal static void Init(string modId)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(modId))
		{
			return;
		}
		_toggleKey = ReadHotkey();
		try
		{
			ModConfig config = ModHelper.GetConfig(modId);
			_thickness = config.Define("borderThickness", 1, "General", (Func<string>)(() => Lang.T("框线粗细（像素）", "Border Thickness (px)")), (int?)1, (int?)6, (Func<string>)(() => Lang.T("默认 " + 1 + "，最大 " + 6 + "。", "Default " + 1 + ", max " + 6 + ".")), false);
			_corner = config.Define("cornerRadius", 2, "General", (Func<string>)(() => Lang.T("框线圆角半径（像素）", "Border Corner Radius (px)")), (int?)0, (int?)12, (Func<string>)(() => Lang.T("默认 " + 2 + "，最大 " + 12 + "。0 = 直角（角上不画圆弧）。", "Default " + 2 + ", max " + 12 + ". 0 = square corners (no arc).")), false);
			_scanUnits = config.Define("scanInterval", 1, "General", (Func<string>)(() => Lang.T("刷新间隔（×0.25 秒）", "Refresh Interval (×0.25 s)")), (int?)1, (int?)8, (Func<string>)(() => Lang.T("默认 " + 1 + "（每 0.25 秒）。调大更省 CPU，但刚放上柜台的货最晚会等这么久才出现框线。", "Default " + 1 + " (every 0.25 s). Larger values save CPU, but goods just placed on the counter may take that long to get a border.")), false);
			_highlightDelay = config.Define("highlightDelay", 2, "General", (Func<string>)(() => Lang.T("延迟物品高亮（秒）", "Highlight Delay (s)")), (int?)0, (int?)10, (Func<string>)(() => Lang.T("可选 0~10 秒。客户到来时不会立刻高亮，等 " + HighlightDelay + " 秒后统一显示；0 = 立即。用快捷键开关时立即显示，不受此延迟影响。", "0-10 s. Items are not highlighted the moment a client arrives; they appear " + HighlightDelay + " s later. 0 = instantly. Toggling with the hotkey shows them immediately.")), false);
			_clientGoods = config.Define("highlightClientGoods", false, "General", (Func<string>)(() => Lang.T("高亮客户出售的违禁品 / 赃物", "Highlight Contraband / Stolen Goods from Clients")), (Func<string>)(() => Lang.T("客户卖的违禁品标红、赃物标黄。", "Contraband is outlined in red, stolen goods in amber.")), false);
			_clientGoods.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_alwaysIllegal = config.Define("alwaysHighlightIllegal", false, "General", (Func<string>)(() => Lang.T("一直高亮违禁品和赃物", "Always Highlight Contraband & Stolen Goods")), (Func<string>)(() => Lang.T("在正常客户购买物品时，会暂时失效，以免原有的需求高亮逻辑冲突。", "Temporarily disabled while a client is buying items, to avoid conflicting with the normal demand highlighting.")), false);
			_alwaysIllegal.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignoreMachineContents = config.Define("ignoreMachineContents", true, "General", (Func<string>)(() => Lang.T("忽略使用中的物品", "Ignore Items in Use")), (Func<string>)(() => Lang.T("机器、容器在使用的物品不再高亮。详细清单见创意工坊。", "Items in use by machines and containers are no longer highlighted. See the Workshop page for the full list.")), false);
			_ignoreMachineContents.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignorePinnedItems = config.Define("ignorePinnedItems", false, "General", (Func<string>)(() => Lang.T("忽略固定物品", "Ignore Pinned Items")), (Func<string>)(() => Lang.T("忽略被固定的物品，仅忽略物品本身，不包括其内容物。", "Ignores pinned items. Only the item itself is ignored, not its contents.")), false);
			_ignorePinnedItems.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignoreMerchantDemand = config.Define("ignoreMerchantDemand", true, "General", (Func<string>)(() => Lang.T("忽略商人的需求", "Ignore Merchant Demand")), (Func<string>)(() => Lang.T("商人会购买任何物品（除违禁品）", "Merchants buy any item except contraband.")), false);
			_ignoreMerchantDemand.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignoreEnergyCells = config.Define("ignoreEnergyCells", false, "General", (Func<string>)(() => Lang.T("忽略所有能量电池", "Ignore All Energy Cells")), (Func<string>)null, false);
			_ignoreEnergyCells.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignoreModulesNodes = config.Define("ignoreModulesNodes", false, "General", (Func<string>)(() => Lang.T("忽略所有模组、节点", "Ignore All Modules & Nodes")), (Func<string>)null, false);
			_ignoreModulesNodes.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_ignoreChips = config.Define("ignoreChips", true, "General", (Func<string>)(() => Lang.T("忽略所有芯片", "Ignore All Chips")), (Func<string>)(() => Lang.T("包含密码解序器芯片，3D打印机芯片", "Includes the desequencer chip and 3D printer chips.")), false);
			_ignoreChips.OnChanged += delegate
			{
				BorderPainter.ForceRefresh();
			};
			_userIgnoredIds = config.Define("userIgnoredIds", "metal_scanner,uv_filter,gene_scanner,chem_scanner,plant_analyser,flashlight,aquascan,current_converter,25ml_cylinder,50ml_cylinder,100ml_cylinder,1ml_dropper,5ml_dropper,turbo_booster_adv,wine_yeast_infinite,module_bay_expansion_kit,storage_bay_expansion_kit", "General", (Func<string>)(() => Lang.T("忽略指定物品ID", "Ignored Item IDs")), (string[])null, (Func<string>)(() => Lang.T("默认忽略该物品及其全部内容物，多个id使用英文逗号分隔填入。", "Ignores the item and all of its contents by default. Separate multiple IDs with English commas.")), false);
			DemandRules.SetUserIgnored(ParseIgnoredIds(_userIgnoredIds.Value));
			_userIgnoredIds.OnChanged += delegate(string v)
			{
				DemandRules.SetUserIgnored(ParseIgnoredIds(v));
				BorderPainter.ForceRefresh();
			};
		}
		catch (Exception ex)
		{
			Log.Warn("读配置失败，本次用默认值：" + ex.GetType().Name + " - " + ex.Message);
		}
		try
		{
			ModHelper.AddGameOptionKeyBind(modId, "keybind", "toggleKey", (Func<string>)(() => Lang.T("客户需求高亮：开关热键", "Client Demand Highlight: Toggle Hotkey")), (Func<KeyCode>)(() => ToggleKey), (Action<KeyCode>)delegate(KeyCode k)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Expected I4, but got Unknown
				_toggleKey = k;
				PlayerPrefs.SetInt("ClientDemandHighlight.hotkey", (int)k);
				PlayerPrefs.Save();
			}, (Func<string>)(() => Lang.T("默认 F5。", "Default F5.")));
		}
		catch (Exception ex2)
		{
			Log.Warn("注册热键失败（按 F5 仍然可用）：" + ex2.GetType().Name + " - " + ex2.Message);
		}
	}

	private static KeyCode ReadHotkey()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		KeyCode val = (KeyCode)PlayerPrefs.GetInt("ClientDemandHighlight.hotkey", 286);
		if ((int)val == 0)
		{
			return (KeyCode)286;
		}
		return val;
	}

	private static HashSet<string> ParseIgnoredIds(string? raw)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		if (string.IsNullOrEmpty(raw))
		{
			return hashSet;
		}
		int num = 0;
		bool flag = false;
		string[] array = raw.Split(IdSeparators, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim().ToLowerInvariant();
			if (text.Length != 0)
			{
				if (!IsPlainId(text))
				{
					num++;
				}
				else if (hashSet.Add(text) && hashSet.Count >= 256)
				{
					flag = true;
					break;
				}
			}
		}
		if (num > 0)
		{
			Log.Warn("忽略指定物品ID：有 " + num + " 项含非法字符已跳过（id 只允许小写字母 / 数字 / 下划线）。");
		}
		if (flag)
		{
			Log.Warn("忽略指定物品ID：超过上限 " + 256 + " 项，多余的已忽略。");
		}
		return hashSet;
	}

	private static bool IsPlainId(string id)
	{
		if (id.Length == 0 || id.Length > 64)
		{
			return false;
		}
		foreach (char c in id)
		{
			if ((c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '_')
			{
				return false;
			}
		}
		return true;
	}
}
