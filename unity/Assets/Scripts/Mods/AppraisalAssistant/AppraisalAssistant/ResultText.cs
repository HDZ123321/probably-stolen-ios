namespace AppraisalAssistant;

internal static class ResultText
{
	internal static readonly string[][] IssueKeys = new string[3][]
	{
		new string[5] { "ISSUE_INDICATOR", "ISSUE_LABEL", "ISSUE_SERIAL", "ISSUE_BODY", "ISSUE_COLOR" },
		new string[5] { "CIGARETTE_LETTERING_ISSUE", "CIGARETTE_COLOR_ISSUE", "CIGARETTE_SEAL_ISSUE", "CIGARETTE_LOGO_ISSUE", "CIGARETTE_BOX_ISSUE" },
		new string[5] { "STAMP_LETTERING_ISSUE", "STAMP_LOGO_ISSUE", "STAMP_SEAL_ISSUE", "STAMP_AMOUNT_ISSUE", "STAMP_CHIP_ISSUE" }
	};

	private static readonly string[][] IssueZh = new string[3][]
	{
		new string[5] { "指示灯问题", "标签问题", "序列号问题", "瓶体问题", "颜色问题" },
		new string[5] { "字母印刷问题", "颜色问题", "防伪标问题", "商标问题", "包装盒问题" },
		new string[5] { "字母印刷问题", "商标问题", "防伪标问题", "面值问题", "芯片问题" }
	};

	private static readonly string[][] IssueEn = new string[3][]
	{
		new string[5] { "Indicator", "Label", "Serial number", "Body", "Color" },
		new string[5] { "Lettering", "Color", "Seal", "Logo", "Box" },
		new string[5] { "Lettering", "Logo", "Seal", "Value", "Chip" }
	};

	internal static string Issues(int type, bool?[] flags, string locale)
	{
		if (type < 0 || type >= IssueKeys.Length || flags == null || flags.Length != 5)
		{
			return Pick(locale, "检查项：未知", "Checks: unknown");
		}
		string text = "";
		for (int i = 0; i < 5; i++)
		{
			string text2 = ((!flags[i].HasValue) ? "#B8B8B8" : (flags[i].Value ? "#BE514C" : "#00B500"));
			string text3 = Pick(locale, IssueZh[type][i], IssueEn[type][i] + " issue");
			text = text + "\n<color=" + text2 + ">" + text3 + ((!flags[i].HasValue) ? Pick(locale, "（未读取）", " (unavailable)") : "") + "</color>";
		}
		return text;
	}

	internal static string Pick(string locale, string chinese, string english)
	{
		return Localization.Pick(locale, chinese, english);
	}

	internal static string Safe(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "?";
		}
		if (text.Length > 80)
		{
			text = text.Substring(0, 80) + "…";
		}
		return text.Replace("<", "‹").Replace(">", "›").Replace("\n", " ")
			.Replace("\r", " ");
	}

	internal static string Condition(string id, string locale)
	{
		switch (id)
		{
		case "genuineInjector":
		case "genuineStamp":
		case "genuineCigarette":
			return Pick(locale, "真品", "Genuine");
		case "counterfeitInjector":
		case "counterfeitStamp":
		case "counterfeitCigarette":
			return Pick(locale, "假品", "Counterfeit");
		case "expiredInjector":
			return Pick(locale, "过期", "Expired");
		case "unusableInjector":
			return Pick(locale, "报废", "Unusable");
		default:
			return Pick(locale, "未知", "Unknown");
		}
	}

	internal static string Berry(int condition, int? variant, string locale)
	{
		string text = BerryQuality(condition, variant, locale);
		if (text == null)
		{
			return Pick(locale, "未知", "Unknown");
		}
		return text + Pick(locale, " · 单颗酿酒贡献 ", " · Brewing contribution ") + ((condition < 0) ? (condition + 1) : condition);
	}

	internal static string BerryQuality(int condition, int? variant, string locale)
	{
		string result = null;
		if (condition == -2)
		{
			result = Pick(locale, "发霉", "Moldy");
		}
		else if (condition == 2)
		{
			result = Pick(locale, "较小", "Small");
		}
		else if (condition == 0 || condition == 1)
		{
			result = Pick(locale, "正常", "Normal");
		}
		else if (condition == -1 && (variant == 0 || variant == 1))
		{
			result = Pick(locale, "未成熟", "Unripe");
		}
		else if (condition == -1 && variant == 2)
		{
			result = Pick(locale, "干枯", "Dried");
		}
		return result;
	}
}
