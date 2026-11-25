using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace AppraisalAssistant;

internal static class AugExplainer
{
	private static readonly Dictionary<string, AugReason[]> Portraits = BuildPortraits();

	internal static readonly Dictionary<string, string> IdentityStyles = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		{ "name_addict", "scav" },
		{ "name_angry_citizen", "lower" },
		{ "name_annoyed_engineer", "engineer" },
		{ "name_appraiser_board_member", "portrait:admin" },
		{ "name_ashish", "bm" },
		{ "name_begger", "scav" },
		{ "name_blackmailer", "portrait:blackmailer" },
		{ "name_cartel_handler", "portrait:cartel_handler" },
		{ "name_cartel_hitman", "bm" },
		{ "name_cartel_soldier", "bm" },
		{ "name_citizen", "lower" },
		{ "name_clinic_volunteer", "medical" },
		{ "name_conspiracy_theorist", "scav" },
		{ "name_corporate_representative", "upper" },
		{ "name_corporate_waste_manager", "lower" },
		{ "name_courrier", "bm" },
		{ "name_dealer", "bm" },
		{ "name_desperate_addict", "scav" },
		{ "name_desperate_lover", "scav" },
		{ "name_dr._jackson", "portrait:inventor" },
		{ "name_expedition_supplier", "lower" },
		{ "name_farmer", "farmer" },
		{ "name_food_bank_supplier", "lower" },
		{ "name_food_buyer", "scav" },
		{ "name_food_thief", "bm" },
		{ "name_foreman", "engineer" },
		{ "name_gp_mining_courrier", "portrait:courrier" },
		{ "name_hitman", "merc" },
		{ "name_hungry_spacer", "lower" },
		{ "name_hydroponic_farmer", "farmer" },
		{ "name_ice_miner", "lower" },
		{ "name_injured_spacer", "lower" },
		{ "name_junker", "scav" },
		{ "name_lazy_security_inspector", "security" },
		{ "name_loan_clerk", "lower" },
		{ "name_loan_shark", "portrait:shadyMerchant" },
		{ "name_low_level_doctor", "science" },
		{ "name_lower_level_chemist", "scav|science" },
		{ "name_lower_level_citizen", "lower|scav" },
		{ "name_lower_level_gunsmith", "lower" },
		{ "name_lower_level_inventor", "science" },
		{ "name_lower_level_nurse", "science" },
		{ "name_lower_level_parent", "scav" },
		{ "name_lower_level_repairman", "engineer" },
		{ "name_lower_level_weapon_trader", "lower" },
		{ "name_lower_levels_citizen", "lower|bm" },
		{ "name_lower_levels_elder", "portrait:scavElder" },
		{ "name_lower_levels_trader", "lower" },
		{ "name_lower_levels_vendor", "lower" },
		{ "name_maintenance_worker", "engineer" },
		{ "name_mercenary", "merc" },
		{ "name_merchant", "merchant" },
		{ "name_mid_level_nurse", "science" },
		{ "name_miner", "miner" },
		{ "name_mob_leader", "lower" },
		{ "name_off_duty_officer", "security" },
		{ "name_old_scav", "portrait:scavElder" },
		{ "name_pale_scav", "scav" },
		{ "name_panicked_shopkeeper", "lower" },
		{ "name_petty_thief", "bm" },
		{ "name_pharmacist", "science" },
		{ "name_poor_scav", "scav" },
		{ "name_private_security_contractor", "merc" },
		{ "name_rare_merchant", "lower" },
		{ "name_red_imp_courrier", "portrait:courrier" },
		{ "name_retired_aquafarmer", "portrait:retired_aquafarmer" },
		{ "name_retired_chemist", "portrait:retired_chemist" },
		{ "name_retired_farmer", "portrait:retired_farmer" },
		{ "name_retired_gunsmith", "lower" },
		{ "name_retired_junker", "scav" },
		{ "name_retired_rancher", "farmer" },
		{ "name_retired_water_merchant", "lower" },
		{ "name_retired_winemaker", "farmer" },
		{ "name_revolution_quartermaster", "revolution" },
		{ "name_revolution_raider", "revolution" },
		{ "name_revolutionary_fighter", "revolution" },
		{ "name_salvage_ship_pilot", "lower" },
		{ "name_scalper", "portrait:shadyMerchant" },
		{ "name_scav", "lower|scav" },
		{ "name_scav_addict", "scav" },
		{ "name_scavenger", "scav" },
		{ "name_scrap_buyer", "scav" },
		{ "name_scrap_dealer", "scav" },
		{ "name_scrapper", "scav" },
		{ "name_security_officer", "security" },
		{ "name_security_inspector", "security" },
		{ "name_security_requisition_officer", "security" },
		{ "name_self_defense_enthusiast", "lower" },
		{ "name_shady_addict", "bm" },
		{ "name_shady_buyer", "bm" },
		{ "name_shady_customer", "bm" },
		{ "name_shady_farmer", "farmer" },
		{ "name_shady_security_inspector", "security" },
		{ "name_shady_merchant", "portrait:shadyMerchant" },
		{ "name_shifty_dealer", "bm" },
		{ "name_shopping_mercenary", "merc" },
		{ "name_shopping_thief", "bm" },
		{ "name_sick_lower_levels_citizen", "lower" },
		{ "name_sick_scav", "scav" },
		{ "name_spacer", "lower|scav" },
		{ "name_spacer_cook", "chef" },
		{ "name_station_engineer", "engineer" },
		{ "name_station_tourist", "lower" },
		{ "name_supplier", "merchant" },
		{ "name_supply_runner", "merchant" },
		{ "name_tense_local", "lower" },
		{ "name_thief", "bm" },
		{ "name_thirsty_spacer", "lower" },
		{ "name_tourist", "lower" },
		{ "name_trade_board_official", "portrait:admin" },
		{ "name_upper_hospital_supplier", "upper" },
		{ "name_upper_level_citizen", "merc|upper" },
		{ "name_upper_level_hedonist", "upper" },
		{ "name_upper_level_resident", "upper" },
		{ "name_upper_level_servant", "lower|upper" },
		{ "name_upper_level_visitor", "upper" },
		{ "name_upper_level_volunteer", "upper" },
		{ "name_upper_levels_pharmacist", "science" },
		{ "name_upper_private_chef", "chef" },
		{ "name_water_stockpiler", "upper" },
		{ "name_water_trader", "merchant" },
		{ "name_worn_out_spacer", "lower" },
		{ "name_worried_resident", "lower" },
		{ "name_wounded_man", "bm" },
		{ "name_young_spacer", "lower" }
	};

	private static readonly HashSet<string> SpecificAugLines = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"帮一个朋友带的。", "给朋友的。", "在囤货。", "Picking them up for a friend.", "For a friend.", "I am stocking up.", "为一个亟待处理的受试者采购。", "为一位很快就会用到它们的自愿参与者所购置。", "我正在协助一名受试者做好术前准备。", "安装程序需要进行准备。",
		"为一个新单位购买。", "为一个亟待处理的受试者购买。", "Picking them up for a subject that needs attention.", "For a volunteer who will be needing them soon.", "I am helping a subject get ready.", "The installation requires preparation.", "For a new unit.", "For a subject that needs attention.", "制造作业不得出现任何延误。", "为一轮生产作业购置。",
		"出于组装制造的目的。", "芯片已经将近准备就绪。", "已知悉。你的条件……已被接受。", "肯定。顺从是符合逻辑的路径。", "当然，这个价格我可以接受。", "没有问题，价格很合适。", "可以接受。成本并不重要。", "可以。资金不是需要担忧的问题。", "价格与任务目标无关。继续执行。", "货币价值没有意义。即将完成交易。",
		"For a fabrication run I have coming up.", "A fabrication run is underway. We need more units.", "The fabrication run must not be delayed.", "For a production run.", "For a fabrication purpose.", "The chip is almost ready.", "Acknowledged. Your terms... are accepted.", "Affirmative. Compliance is the logical path.", "Sure, that works for me.", "No problem, the price is fine.",
		"Acceptable. The cost is not important.", "That is fine. Funds are not a concern.", "Price is irrelevant to the objective. Proceeding.", "Monetary value is meaningless. The transaction will complete."
	};

	private static readonly Regex SpecificAugBudget = new Regex("\\A(?:我有[0-9]+信用点能用。|I can spend [0-9]+ credits\\.|My budget is [0-9]+ credits\\.)\\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly Regex SpecificAugRequest = new Regex("\\A(?:(?:你好。我需要|向你问好。我想要|嘿，我需要|嗨。我需要|嘿。我需要)(?:材料|医疗物资)。|你好。你店里有(?:材料|医疗物资)吗？|(?:Hello\\. I require|Salutations\\. I'm looking for|Hi\\. I need|Hey\\. I need|Greetings\\. I require) (?:materials|medical supplies)\\.|Hello\\. Do you carry (?:materials|medical supplies)\\?|Greetings\\. (?:materials|medical supplies) required\\.)\\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static Dictionary<string, AugReason[]> BuildPortraits()
	{
		Dictionary<string, AugReason[]> dictionary = new Dictionary<string, AugReason[]>(StringComparer.Ordinal);
		AddPortrait(dictionary, "augLLMale1", "right", pupils: true, smile: true);
		AddPortrait(dictionary, "augLLMale2", null, pupils: true, smile: false);
		AddPortrait(dictionary, "augLLMale3", "left", pupils: true, smile: false);
		AddPortrait(dictionary, "augLLFemale1", "right", pupils: true, smile: true);
		AddPortrait(dictionary, "augLLFemale2", "left", pupils: true, smile: false);
		AddPortrait(dictionary, "augLLFemale3", null, pupils: true, smile: false);
		AddPortrait(dictionary, "augBMMale1", null, pupils: true, smile: false);
		AddPortrait(dictionary, "augBMMale2", "left", pupils: true, smile: false);
		AddPortrait(dictionary, "augBMMale3", "right", pupils: true, smile: true);
		AddPortrait(dictionary, "augBMFemale1", "right", pupils: true, smile: false);
		AddPortrait(dictionary, "augBMFemale2", "both", pupils: true, smile: true);
		AddPortrait(dictionary, "augBMFemale3", null, pupils: false, smile: false);
		dictionary["augBMFemale3"] = new AugReason[1]
		{
			new AugReason("expression", "诡异表情：嘴角呈僵硬的上扬表情；墨镜遮住双眼，无法据此核对瞳孔。", "Uncanny expression: a stiff upturned mouth; sunglasses conceal the pupils.")
		};
		AddPortrait(dictionary, "augULMale1", "right", pupils: true, smile: false);
		AddPortrait(dictionary, "augULMale2", null, pupils: false, smile: true);
		AddPortrait(dictionary, "augULMale3", "left", pupils: true, smile: false);
		AddPortrait(dictionary, "augULFemale1", null, pupils: true, smile: false);
		AddPortrait(dictionary, "augULFemale2", "right", pupils: true, smile: false);
		AddPortrait(dictionary, "augULFemale3", null, pupils: true, smile: true);
		return dictionary;
	}

	private static void AddPortrait(Dictionary<string, AugReason[]> map, string key, string chipSide, bool pupils, bool smile)
	{
		List<AugReason> list = new List<AugReason>();
		object obj;
		string text;
		string text2;
		switch (chipSide)
		{
		default:
			obj = "画面右侧头部";
			goto IL_0036;
		case "left":
			obj = "画面左侧头部";
			goto IL_0036;
		case "both":
			obj = "头部两侧";
			goto IL_0036;
		case null:
			break;
			IL_0036:
			text = (string)obj;
			text2 = ((chipSide == "both") ? "both sides of the head" : (chipSide + " side of the image"));
			list.Add(new AugReason("chip", "外露芯片：" + text + "、太阳穴附近可见小型彩色植入物。", "Visible aug chip: a small colored implant near the temple, on the " + text2 + "."));
			break;
		}
		if (pupils)
		{
			list.Add(new AugReason("pupils", "异常瞳孔：露出的双眼瞳孔发浅。", "Unusual pupils: the exposed eyes have pale pupils."));
		}
		if (smile)
		{
			list.Add(new AugReason("expression", "诡异表情：嘴角上扬，露齿笑容显得僵硬。", "Uncanny expression: a stiff toothy smile."));
		}
		map[key] = list.ToArray();
	}

	internal static bool HasPortrait(string key)
	{
		if (key != null)
		{
			return Portraits.ContainsKey(key);
		}
		return false;
	}

	internal static string SpecialOutfitStyle(string key)
	{
		if (!(key == "maleScav1") && !(key == "maleScav2"))
		{
			return null;
		}
		return "miner";
	}

	internal static bool OutfitMatches(string allowed, string outfit)
	{
		if (allowed == null || outfit == null)
		{
			return false;
		}
		string[] array = allowed.Split('|');
		foreach (string text in array)
		{
			if (text == outfit || (text == "scav" && outfit == "miner"))
			{
				return true;
			}
		}
		return false;
	}

	internal static AugMotion ResolveMotion(bool bound, bool moving, bool enabled, bool animatorActive, bool playing, bool suppressed, bool shaking, bool horizontal)
	{
		if (!bound || moving)
		{
			return AugMotion.Pending;
		}
		if (!enabled)
		{
			return AugMotion.Disabled;
		}
		if (!animatorActive)
		{
			return AugMotion.Unknown;
		}
		if (suppressed && !shaking && !playing)
		{
			return AugMotion.Freeze;
		}
		if (!suppressed && shaking && playing && horizontal)
		{
			return AugMotion.Seizure;
		}
		if (!suppressed && !shaking && playing)
		{
			return AugMotion.Normal;
		}
		return AugMotion.Unknown;
	}

	internal static List<AugReason> Explain(AugReadings read, IEnumerable<AugReason> dialogue)
	{
		List<AugReason> list = new List<AugReason>();
		if (!read.MotionFailed && read.Motion == AugMotion.Freeze)
		{
			list.Add(new AugReason("motion", "不自然的僵滞：当前顾客的待机动作被冻结。", "Unnatural stillness: this client's idle movement is frozen."));
		}
		if (!read.MotionFailed && read.Motion == AugMotion.Seizure)
		{
			list.Add(new AugReason("motion", "异常抽搐：当前顾客的身体出现反复横向抖动。", "Twitching: this client's body repeatedly shakes sideways."));
		}
		if (!read.PortraitFailed && read.Portrait == AugPortraitRead.Known && Portraits.TryGetValue(read.PortraitKey ?? "", out var value))
		{
			list.AddRange(value);
		}
		if (!read.PortraitFailed && !read.IdentityFailed && read.Portrait == AugPortraitRead.Known && read.IdentityStyle != null && read.OutfitStyle != null && !OutfitMatches(read.IdentityStyle, read.OutfitStyle))
		{
			AugReason augReason = StyleName(read.OutfitStyle);
			list.Add(new AugReason("outfit", "身份与服装不符：显示身份为“" + Display(read.DisplayName) + "”，却使用" + augReason.Zh + "外观。", "Outfit mismatch: identified as “" + Display(read.DisplayName) + "”, but wearing " + augReason.En + "."));
		}
		if (dialogue != null)
		{
			list.AddRange(dialogue);
		}
		return list;
	}

	internal static AugReason StyleName(string style)
	{
		return style switch
		{
			"lower" => new AugReason("style", "下层工装", "lower-level clothing"), 
			"upper" => new AugReason("style", "上层服装", "upper-level clothing"), 
			"bm" => new AugReason("style", "黑市服装", "black-market clothing"), 
			"security" => new AugReason("style", "安保制服", "a security uniform"), 
			"medical" => new AugReason("style", "医疗人员服装", "medical clothing"), 
			"engineer" => new AugReason("style", "工程人员服装", "engineering clothing"), 
			"revolution" => new AugReason("style", "革命派服装", "revolutionary clothing"), 
			"chef" => new AugReason("style", "厨师服装", "chef clothing"), 
			"farmer" => new AugReason("style", "农民服装", "farmer clothing"), 
			"merc" => new AugReason("style", "佣兵服装", "mercenary clothing"), 
			"science" => new AugReason("style", "科研人员服装", "scientist clothing"), 
			"scav" => new AugReason("style", "拾荒者服装", "scavenger clothing"), 
			"miner" => new AugReason("style", "矿工服装", "miner clothing"), 
			_ => new AugReason("style", "未识别服装", "unrecognized clothing"), 
		};
	}

	internal static bool DialogueCompleted(bool allLettersShown, object completedEvent, object currentEvent)
	{
		if (completedEvent != null)
		{
			if (currentEvent != null)
			{
				return completedEvent == currentEvent;
			}
			return false;
		}
		return allLettersShown;
	}

	internal static List<AugReason> ExplainDialogue(string text)
	{
		List<AugReason> list = new List<AugReason>();
		text = Plain(text);
		if (text.Length == 0)
		{
			return list;
		}
		AddDialogueReason(list, text, "robotic", "机械化用词", "Robotic vocabulary", "本单位", "请求获取", "请求物资补给", "请求……", "需求目标", "我要求获取", "已分配预算", "已调拨预算", "已调拨资金", "执行物资采购行动", "成本参数", "演算为", "this unit", "requesting", "budget allocated", "allocated budget", "allocated funds", "for this acquisition", "cost parameters", "optimal outcome assessed");
		AddDialogueReason(list, text, "formal", "过度正式的措辞", "Overly formal phrasing", "初始化交流协议", "初始化交易程序", "等待你的配合", "请高效率地处理", "就像一个人类", "正如普通人类", "出于人类的求生本能", "我正在感觉到……恐惧。是的。恐惧", "我感到……非常害怕", "这种情况……并不理想", "initiating communication", "initiating transaction", "awaiting your cooperation", "process this efficiently", "like a human", "like humans", "for human reasons", "i am feeling... fear. yes. fear", "i am... very scared", "this is... not optimal");
		AddDialogueReason(list, text, "purpose", "可疑交易目的", "Suspicious purpose", "改造同化", "自我复制", "主网络", "更多的机体单元", "芯片设计", "改造植入手术", "宿主正在等待接受改造", "受试者的改造准备工作", "为网络进行物资采购", "复制设计蓝图", "augmentation", "replication process", "replication of chip design", "network demands more units", "sourcing for the network", "replication of the design");
		if (SpecificAugLines.Contains(text) || SpecificAugBudget.IsMatch(text))
		{
			list.Add(new AugReason("specific", "可疑台词：“" + Display(text) + "”。", "Suspicious dialogue: “" + Display(text) + "”."));
		}
		else if (SpecificAugRequest.IsMatch(text))
		{
			list.Add(new AugReason("specific", "可疑台词：“" + Display(text) + "”。", "Suspicious dialogue: “" + Display(text) + "”.", 0));
		}
		return list;
	}

	private static void AddDialogueReason(List<AugReason> result, string text, string kind, string zh, string en, params string[] patterns)
	{
		foreach (string value in patterns)
		{
			int num = text.IndexOf(value, StringComparison.OrdinalIgnoreCase);
			if (num >= 0)
			{
				string text2 = text;
				if (text2.Length > 120)
				{
					int num2 = Math.Max(0, num - 30);
					int num3 = Math.Min(120, text.Length - num2);
					text2 = ((num2 > 0) ? "…" : "") + text.Substring(num2, num3) + ((num2 + num3 < text.Length) ? "…" : "");
				}
				result.Add(new AugReason(kind, zh + "：“" + Display(text2) + "”。", en + ": “" + Display(text2) + "”."));
				break;
			}
		}
	}

	internal static AugReason QuotedReason(string kind, string text, int priority)
	{
		return new AugReason(kind, kind switch
		{
			"purpose" => "可疑交易目的", 
			"formal" => "过度正式的措辞", 
			"robotic" => "机械化用词", 
			_ => "可疑台词", 
		} + "：“" + Display(text) + "”。", kind switch
		{
			"purpose" => "Suspicious purpose", 
			"formal" => "Overly formal phrasing", 
			"robotic" => "Robotic vocabulary", 
			_ => "Suspicious dialogue", 
		} + ": “" + Display(text) + "”.", priority);
	}

	internal static bool RememberDialogue(List<AugReason> target, string text, string locale = null)
	{
		bool result = false;
		List<AugReason> list = ((locale == null || Localization.Normalize(locale) == "en" || Localization.Normalize(locale) == "zh") ? ExplainDialogue(text) : new List<AugReason>());
		if (locale != null && Localization.Normalize(locale) != "en" && Localization.Normalize(locale) != "zh")
		{
			list.AddRange(AugDialogueLocalization.Explain(locale, text));
		}
		foreach (AugReason reason in list)
		{
			int num = target.FindIndex((AugReason r) => r.Kind == reason.Kind);
			if (num < 0)
			{
				target.Add(reason);
				result = true;
			}
			else if (reason.Priority > target[num].Priority)
			{
				target[num] = reason;
				result = true;
			}
		}
		return result;
	}

	internal static string Plain(string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			return Regex.Replace(Regex.Replace(text, "<[^>]*>", ""), "\\s+", " ").Trim();
		}
		return "";
	}

	internal static string Display(string text)
	{
		return (text ?? "").Replace("<", "＜").Replace(">", "＞");
	}

	internal static string Signature(AugReadings read, IEnumerable<AugReason> reasons, bool chinese)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(chinese).Append('|').Append(read.Motion)
			.Append('|')
			.Append(read.Portrait)
			.Append('|')
			.Append(read.MotionFailed)
			.Append(read.PortraitFailed)
			.Append(read.IdentityFailed)
			.Append(read.DialogueFailed)
			.Append('|')
			.Append(read.IdentityStyle);
		foreach (AugReason reason in reasons)
		{
			stringBuilder.Append('|').Append(reason.Kind).Append(':')
				.Append(reason.Zh.Length)
				.Append(':')
				.Append(reason.Zh)
				.Append(':')
				.Append(reason.En.Length)
				.Append(':')
				.Append(reason.En);
		}
		return stringBuilder.ToString();
	}
}
