using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BetterCashier;

internal static class ModSettings
{
	internal const float ScaleMin = 0.5f;

	internal const float ScaleMax = 1f;

	internal const float ScaleStep = 0.05f;

	internal static readonly SettingKey[] All = new SettingKey[19]
	{
		SettingKey.NarrowPanel,
		SettingKey.BargainLeft,
		SettingKey.StackCards,
		SettingKey.ExpandDetail,
		SettingKey.MergeBuyWholesale,
		SettingKey.ShowDealPnl,
		SettingKey.ShowClientFaction,
		SettingKey.ShowCrimeValue,
		SettingKey.QuickBargain,
		SettingKey.SellUseMarkup,
		SettingKey.BuyUseMarkup,
		SettingKey.ShowRepMultiplier,
		SettingKey.ShowAllBargain,
		SettingKey.AllowDoctorBargain,
		SettingKey.VanillaButtonWidth,
		SettingKey.BlockAutoOpen,
		SettingKey.AutoPanelOpen,
		SettingKey.BargainConfirm,
		SettingKey.ShowBottomBar
	};

	internal static readonly ScaleKey[] AllScales = new ScaleKey[3]
	{
		ScaleKey.Big,
		ScaleKey.Medium,
		ScaleKey.Small
	};

	private static readonly Dictionary<SettingKey, bool> values = new Dictionary<SettingKey, bool>();

	private static ButtonPos buttonPos = ButtonPos.Right;

	private static readonly Dictionary<ScaleKey, float> scales = new Dictionary<ScaleKey, float>();

	private const string ModId = "better-cashier";

	private const string ButtonPosKey = "sell_buy_button";

	private const string FileName = "better_cashier.cfg";

	internal static bool NarrowPanel => Get(SettingKey.NarrowPanel);

	internal static bool BargainLeft => Get(SettingKey.BargainLeft);

	internal static bool QuickBargain => Get(SettingKey.QuickBargain);

	internal static bool SellUseMarkup => Get(SettingKey.SellUseMarkup);

	internal static bool BuyUseMarkup => Get(SettingKey.BuyUseMarkup);

	internal static bool StackCards => Get(SettingKey.StackCards);

	internal static bool ExpandDetail => Get(SettingKey.ExpandDetail);

	internal static bool MergeBuyWholesale => Get(SettingKey.MergeBuyWholesale);

	internal static bool ShowDealPnl => Get(SettingKey.ShowDealPnl);

	internal static bool ShowRepMultiplier => Get(SettingKey.ShowRepMultiplier);

	internal static bool ShowAllBargain => Get(SettingKey.ShowAllBargain);

	internal static bool AllowDoctorBargain => Get(SettingKey.AllowDoctorBargain);

	internal static bool ShowClientFaction => Get(SettingKey.ShowClientFaction);

	internal static bool VanillaButtonWidth => Get(SettingKey.VanillaButtonWidth);

	internal static bool ShowBottomBar => Get(SettingKey.ShowBottomBar);

	internal static ButtonPos SellBuyButton => buttonPos;

	internal static float BigScale => ScaleOf(ScaleKey.Big);

	internal static float MediumScale => ScaleOf(ScaleKey.Medium);

	internal static float SmallScale => ScaleOf(ScaleKey.Small);

	internal static void CycleButtonPos()
	{
		buttonPos = (ButtonPos)((int)(buttonPos + 1) % 3);
		Save();
	}

	internal static float ScaleOf(ScaleKey key)
	{
		if (scales.TryGetValue(key, out var value))
		{
			return value;
		}
		return DefaultScale(key);
	}

	internal static void StepScale(ScaleKey key, float delta)
	{
		SetScale(key, ScaleOf(key) + delta);
	}

	internal static void SetScale(ScaleKey key, float value)
	{
		value = Mathf.Clamp(value, 0.5f, 1f);
		value = Mathf.Round(value * 100f) / 100f;
		scales[key] = value;
		Save();
	}

	private static float DefaultScale(ScaleKey key)
	{
		return key switch
		{
			ScaleKey.Big => 1f, 
			ScaleKey.Medium => 0.75f, 
			ScaleKey.Small => 0.6f, 
			_ => 1f, 
		};
	}

	private static string ScaleName(ScaleKey key)
	{
		return key switch
		{
			ScaleKey.Big => "scale_big", 
			ScaleKey.Medium => "scale_medium", 
			ScaleKey.Small => "scale_small", 
			_ => key.ToString(), 
		};
	}

	internal static bool Get(SettingKey key)
	{
		if (values.TryGetValue(key, out var value))
		{
			return value;
		}
		return DefaultValue(key);
	}

	private static bool DefaultValue(SettingKey key)
	{
		return key switch
		{
			SettingKey.SellUseMarkup => false, 
			SettingKey.BuyUseMarkup => true, 
			SettingKey.ShowRepMultiplier => false, 
			SettingKey.ShowAllBargain => false, 
			SettingKey.AllowDoctorBargain => false, 
			SettingKey.ShowClientFaction => false, 
			SettingKey.VanillaButtonWidth => false, 
			SettingKey.BlockAutoOpen => false, 
			SettingKey.AutoPanelOpen => false, 
			SettingKey.BargainConfirm => false, 
			SettingKey.ShowBottomBar => true, 
			_ => true, 
		};
	}

	internal static void ResetToDefaults()
	{
		values.Clear();
		scales.Clear();
		values[SettingKey.NarrowPanel] = true;
		values[SettingKey.BargainLeft] = true;
		values[SettingKey.QuickBargain] = true;
		values[SettingKey.StackCards] = true;
		values[SettingKey.ExpandDetail] = true;
		values[SettingKey.MergeBuyWholesale] = true;
		values[SettingKey.ShowDealPnl] = true;
		values[SettingKey.SellUseMarkup] = false;
		values[SettingKey.BuyUseMarkup] = true;
		values[SettingKey.ShowRepMultiplier] = false;
		values[SettingKey.ShowAllBargain] = false;
		values[SettingKey.AllowDoctorBargain] = false;
		values[SettingKey.ShowClientFaction] = false;
		values[SettingKey.VanillaButtonWidth] = false;
		values[SettingKey.BlockAutoOpen] = false;
		values[SettingKey.ShowCrimeValue] = true;
		values[SettingKey.AutoPanelOpen] = false;
		values[SettingKey.BargainConfirm] = false;
		values[SettingKey.ShowBottomBar] = true;
		buttonPos = ButtonPos.Right;
		scales[ScaleKey.Big] = 1f;
		scales[ScaleKey.Medium] = 0.75f;
		scales[ScaleKey.Small] = 0.6f;
		Save();
	}

	internal static void Set(SettingKey key, bool value)
	{
		values[key] = value;
		Save();
	}

	internal static void Toggle(SettingKey key)
	{
		Set(key, !Get(key));
	}

	internal static string KeyName(SettingKey key)
	{
		return key switch
		{
			SettingKey.NarrowPanel => "narrow_panel", 
			SettingKey.BargainLeft => "bargain_left", 
			SettingKey.QuickBargain => "quick_bargain", 
			SettingKey.SellUseMarkup => "sell_use_markup", 
			SettingKey.BuyUseMarkup => "buy_use_markup", 
			SettingKey.StackCards => "stack_cards", 
			SettingKey.ExpandDetail => "expand_detail", 
			SettingKey.ShowRepMultiplier => "show_rep_multiplier", 
			SettingKey.ShowAllBargain => "show_all_bargain", 
			SettingKey.AllowDoctorBargain => "allow_doctor_bargain", 
			SettingKey.ShowClientFaction => "show_client_faction", 
			SettingKey.VanillaButtonWidth => "vanilla_button_width", 
			SettingKey.BlockAutoOpen => "block_auto_open", 
			SettingKey.AutoPanelOpen => "auto_panel_open", 
			SettingKey.BargainConfirm => "bargain_confirm", 
			SettingKey.ShowCrimeValue => "show_crime_value", 
			SettingKey.MergeBuyWholesale => "merge_buy_wholesale", 
			SettingKey.ShowDealPnl => "show_deal_pnl", 
			SettingKey.ShowBottomBar => "show_bottom_bar", 
			_ => key.ToString(), 
		};
	}

	internal static void Load()
	{
		values.Clear();
		scales.Clear();
		try
		{
			string text = ModHelper.ReadModDataFileText("better-cashier", "better_cashier.cfg");
			if (string.IsNullOrEmpty(text))
			{
				Save();
				ModLogger.Msg("设置: 首次运行，已写入默认（ModData/better-cashier/better_cashier.cfg）");
				return;
			}
			bool flag = false;
			string[] array = text.Replace("\r", string.Empty).Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = array[i].Trim();
				if (text2.Length == 0 || text2.StartsWith("#", StringComparison.Ordinal))
				{
					continue;
				}
				int num = text2.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string b = text2.Substring(0, num).Trim();
				string text3 = text2.Substring(num + 1).Trim();
				bool value = text3 == "1" || string.Equals(text3, "true", StringComparison.OrdinalIgnoreCase);
				for (int j = 0; j < All.Length; j++)
				{
					if (string.Equals(KeyName(All[j]), b, StringComparison.OrdinalIgnoreCase))
					{
						values[All[j]] = value;
						break;
					}
				}
				if (string.Equals("sell_buy_button", b, StringComparison.OrdinalIgnoreCase))
				{
					flag = true;
					if (int.TryParse(text3, out var result))
					{
						buttonPos = (ButtonPos)Mathf.Clamp(result, 0, 2);
					}
					else
					{
						buttonPos = ButtonPos.Right;
					}
				}
				else
				{
					if (!float.TryParse(text3, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
					{
						continue;
					}
					for (int k = 0; k < AllScales.Length; k++)
					{
						if (string.Equals(ScaleName(AllScales[k]), b, StringComparison.OrdinalIgnoreCase))
						{
							scales[AllScales[k]] = Mathf.Clamp(result2, 0.5f, 1f);
							break;
						}
					}
				}
			}
			List<string> list = new List<string>();
			for (int l = 0; l < All.Length; l++)
			{
				if (!values.ContainsKey(All[l]))
				{
					bool flag2 = DefaultValue(All[l]);
					values[All[l]] = flag2;
					list.Add(KeyName(All[l]) + "=" + (flag2 ? 1 : 0));
				}
			}
			for (int m = 0; m < AllScales.Length; m++)
			{
				if (!scales.ContainsKey(AllScales[m]))
				{
					float value2 = DefaultScale(AllScales[m]);
					scales[AllScales[m]] = value2;
					list.Add(ScaleName(AllScales[m]) + "=" + value2.ToString("0.##", CultureInfo.InvariantCulture));
				}
			}
			if (!flag)
			{
				buttonPos = ButtonPos.Right;
				list.Add("sell_buy_button=0");
			}
			if (list.Count > 0)
			{
				Save();
				ModLogger.Msg("设置补全（旧配置缺少新键，已按默认写入）: " + string.Join(", ", list.ToArray()));
			}
			ModLogger.Msg("设置已加载: 快捷议价=" + OnOff(QuickBargain) + " 议价面板=" + (BargainLeft ? "左侧" : "右侧") + " 出售=" + (SellUseMarkup ? "加价" : "折扣") + " 购买=" + (BuyUseMarkup ? "加价" : "折扣") + " 堆叠=" + OnOff(StackCards) + " 展开明细=" + OnOff(ExpandDetail) + " 买卖按钮整合=" + OnOff(MergeBuyWholesale) + " 交易盈亏=" + OnOff(ShowDealPnl) + " 声望倍率=" + OnOff(ShowRepMultiplier) + " 全部议价=" + OnOff(ShowAllBargain) + " 博士议价=" + OnOff(AllowDoctorBargain) + " 顾客阵营=" + OnOff(ShowClientFaction) + " 原版按钮=" + OnOff(VanillaButtonWidth) + " 底部装饰条=" + (ShowBottomBar ? "显示" : "隐藏") + " 按钮位置=" + buttonPos.ToString() + " 缩放=" + BigScale.ToString("0.##") + "/" + MediumScale.ToString("0.##") + "/" + SmallScale.ToString("0.##"));
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置加载失败（按默认处理）: " + ex);
		}
	}

	private static void Save()
	{
		try
		{
			List<string> list = new List<string>();
			list.Add("# better-cashier settings (1=on, 0=off; scale 0.5~1.0)");
			for (int i = 0; i < All.Length; i++)
			{
				list.Add(KeyName(All[i]) + "=" + (Get(All[i]) ? 1 : 0));
			}
			for (int j = 0; j < AllScales.Length; j++)
			{
				list.Add(ScaleName(AllScales[j]) + "=" + ScaleOf(AllScales[j]).ToString("0.##", CultureInfo.InvariantCulture));
			}
			int num = (int)buttonPos;
			list.Add("sell_buy_button=" + num);
			ModHelper.WriteModDataFileText("better-cashier", "better_cashier.cfg", string.Join("\n", list.ToArray()));
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置保存失败: " + ex);
		}
	}

	private static string OnOff(bool value)
	{
		if (!value)
		{
			return "关";
		}
		return "开";
	}
}
