using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AppraisalAssistant;

internal static class AuthenticityExplainer
{
	private static readonly HashSet<int> Recalled = new HashSet<int> { 250, 251, 301, 355, 385, 386, 421 };

	internal const string Company = "Carmicheal Pharmaceutical";

	internal const string Model = "Immunivax";

	internal static AuthenticityDetail Explain(int type, string issue, bool? bad, AuthenticityReadings data)
	{
		data = data ?? new AuthenticityReadings();
		AuthenticityDetail authenticityDetail = new AuthenticityDetail();
		switch (type)
		{
		case 0:
			Injector(authenticityDetail, issue, data, bad == true);
			break;
		case 1:
			Cigarette(authenticityDetail, issue, data, bad == true);
			break;
		case 2:
			Stamp(authenticityDetail, issue, data, bad == true);
			break;
		}
		if (bad == true && authenticityDetail.Reasons.Count == 0)
		{
			authenticityDetail.Reasons.Add(new AuthenticityText("游戏判定该项异常，具体表现待核验。", "The game flags this check; the specific cause is pending verification.", verified: false));
		}
		else if (!bad.HasValue)
		{
			authenticityDetail.Reasons.Add(new AuthenticityText("本项判定暂时读不到。", "This check could not be read.", verified: false));
		}
		return authenticityDetail;
	}

	private static void Rule(AuthenticityDetail r, string zh, string en)
	{
		r.Standard = new AuthenticityText(zh, en);
	}

	private static void Reason(AuthenticityDetail r, string zh, string en)
	{
		r.Reasons.Add(new AuthenticityText(zh, en));
	}

	private static string N(int value)
	{
		return value.ToString(CultureInfo.InvariantCulture);
	}

	internal static string Display(string value)
	{
		if (value == null)
		{
			return "?";
		}
		StringBuilder stringBuilder = new StringBuilder();
		int num = Math.Min(80, value.Length);
		for (int i = 0; i < num; i++)
		{
			char c = value[i];
			switch (c)
			{
			case '<':
				stringBuilder.Append("\\u003C");
				continue;
			case '>':
				stringBuilder.Append("\\u003E");
				continue;
			case '\n':
				stringBuilder.Append("\\n");
				continue;
			case '\r':
				stringBuilder.Append("\\r");
				continue;
			}
			if (char.IsControl(c))
			{
				stringBuilder.Append(' ');
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		if (value.Length > num)
		{
			stringBuilder.Append("...");
		}
		return stringBuilder.ToString();
	}

	private static void Injector(AuthenticityDetail r, string issue, AuthenticityReadings d, bool bad)
	{
		switch (issue)
		{
		case "ISSUE_INDICATOR":
			Rule(r, "说明：绿灯正常；橙灯表示过期，红灯表示已空，均不可使用。", "Explanation: green is normal; orange means expired and red means spent. Neither is usable.");
			if (bad)
			{
				if (d.Number("INJECTOR_INDICATOR") == 1)
				{
					Reason(r, "指示灯为橙色：注射器已过期。", "The indicator is orange: the injector has expired.");
				}
				else if (d.Number("INJECTOR_INDICATOR") == 3)
				{
					Reason(r, "指示灯为红色：注射器已空。", "The indicator is red: the injector is spent.");
				}
			}
			break;
		case "ISSUE_LABEL":
			Rule(r, "说明：公司为 " + "Carmicheal Pharmaceutical".ToUpperInvariant() + "，产品为 " + "Immunivax".ToUpperInvariant() + "；名称应完整，拼写和字体应与示例一致。", "Explanation: company " + "Carmicheal Pharmaceutical".ToUpperInvariant() + "; product " + "Immunivax".ToUpperInvariant() + ". Both names must be complete, with matching spelling and font.");
			if (bad)
			{
				Label(r, d.String("INJECTOR_COMPANY"), "Carmicheal Pharmaceutical", "公司名称", "Company name");
				Label(r, d.String("INJECTOR_MODEL"), "Immunivax", "产品名称", "Product name");
			}
			break;
		case "ISSUE_SERIAL":
			Rule(r, "说明：7位数字，范围1250000–4559999；前3位为批次，250、251、301、355、385、386、421已召回。", "Explanation: seven digits, 1250000–4559999. The first three digits are the batch; 250, 251, 301, 355, 385, 386 and 421 are recalled.");
			if (bad)
			{
				Serial(r, d.String("INJECTOR_SERIAL"));
			}
			break;
		case "ISSUE_BODY":
		{
			Rule(r, "说明：瓶体必须完好，明显裂纹或任何损坏均使注射器不可使用。", "Explanation: the body must be intact. Visible cracks or any damage make the injector unusable.");
			if (!bad)
			{
				break;
			}
			int? num = d.Number("INJECTOR_BODY");
			if (num.HasValue)
			{
				switch (num.GetValueOrDefault())
				{
				case 1:
					Reason(r, "瓶体有明显裂纹。", "The body has a visible crack.");
					break;
				case 2:
					Reason(r, "瓶体底部破损。", "The bottom of the body is damaged.");
					break;
				case 3:
					Reason(r, "瓶体上缘有缺口。", "The upper edge of the body is chipped.");
					break;
				}
			}
			break;
		}
		case "ISSUE_COLOR":
			Rule(r, "说明：主色必须与“正确主色”色卡一致。", "Explanation: the main color must match the correct-color swatch.");
			if (bad)
			{
				if (d.Number("INJECTOR_COLOR") == 0)
				{
					Reason(r, "瓶体呈异常的黄绿色，与标准色卡不符。", "The body has an incorrect yellow-green tint.");
				}
				else if (d.Number("INJECTOR_COLOR") == 1)
				{
					Reason(r, "瓶体呈异常的蓝青色，与标准色卡不符。", "The body has an incorrect blue-cyan tint.");
				}
			}
			break;
		}
	}

	private static void Label(AuthenticityDetail r, string actual, string correct, string zh, string en)
	{
		if (actual == null)
		{
			r.Reasons.Add(new AuthenticityText(zh + "读不到，对应表现待核验。", en + " could not be read; details pending verification.", verified: false));
		}
		else if (!string.Equals(actual, correct, StringComparison.OrdinalIgnoreCase))
		{
			if (actual.Length == 0)
			{
				Reason(r, zh + "缺失。", en + " is missing.");
				return;
			}
			string text = Display(actual.ToUpperInvariant());
			Reason(r, zh + "为“" + text + "”，拼写或内容不符。", en + " is \"" + text + "\": spelling or wording does not match.");
		}
	}

	private static void Serial(AuthenticityDetail r, string serial)
	{
		if (serial == null)
		{
			return;
		}
		if (serial.Length == 0)
		{
			Reason(r, "序列号缺失。", "The serial number is missing.");
			return;
		}
		bool flag = true;
		foreach (char c in serial)
		{
			if (c < '0' || c > '9')
			{
				flag = false;
			}
		}
		string text = "“" + Display(serial) + "”";
		string text2 = "\"" + Display(serial) + "\"";
		if (serial.Length != 7)
		{
			Reason(r, "序列号" + text + "共" + N(serial.Length) + "位，应为7位。", "Serial " + text2 + " has " + N(serial.Length) + " characters; seven are required.");
		}
		if (!flag)
		{
			Reason(r, "序列号" + text + "含非数字字符。", "Serial " + text2 + " contains non-digit characters.");
		}
		if (serial.Length != 7 || !flag)
		{
			return;
		}
		int num = int.Parse(serial, CultureInfo.InvariantCulture);
		if (num < 1250000 || num > 4559999)
		{
			Reason(r, "序列号" + text + "超出有效范围。", "Serial " + text2 + " is outside the valid range.");
			return;
		}
		int num2 = num / 10000;
		if (Recalled.Contains(num2))
		{
			Reason(r, "序列号" + text + "属于已召回批次" + N(num2) + "，不可使用。", "Serial " + text2 + " belongs to recalled batch " + N(num2) + " and is unusable.");
		}
	}

	private static void Cigarette(AuthenticityDetail r, string issue, AuthenticityReadings d, bool bad)
	{
		switch (issue)
		{
		case "CIGARETTE_LETTERING_ISSUE":
		{
			Rule(r, "说明：Hemingway字样的拼写、字体、颜色、位置及印刷质量应与正品一致。", "Explanation: the Hemingway spelling, font, color, placement and print quality must match the genuine example.");
			if (!bad)
			{
				break;
			}
			int? num = d.Number("CIGARETTE_LETTERING");
			if (num.HasValue)
			{
				switch (num.GetValueOrDefault())
				{
				case -1:
				case 6:
					Reason(r, "包装品牌字样缺失。", "The brand lettering is missing.");
					break;
				case 1:
					Reason(r, "品牌字样换成了全大写的方块字体。", "The brand uses an incorrect uppercase block font.");
					break;
				case 2:
				case 3:
				case 4:
				case 5:
				case 7:
					Reason(r, "品牌字样的字母缺失或被替换，与Hemingway不符。", "Letters are missing or replaced in the Hemingway name.");
					break;
				case 0:
					break;
				}
			}
			break;
		}
		case "CIGARETTE_COLOR_ISSUE":
			Rule(r, "说明：包装颜色应与海明威正品色卡一致。", "Explanation: the packaging color must match the Hemingway swatch.");
			if (bad)
			{
				CigaretteColor(r, d.Number("CIGARETTE_BOX"));
			}
			break;
		case "CIGARETTE_SEAL_ISSUE":
			Rule(r, "说明：出售时必须有完整防伪标；缺失或破损均不合格。", "Explanation: a complete security seal is required. A missing or damaged seal is invalid.");
			if (bad)
			{
				if (d.Number("CIGARETTE_SEAL") == -1)
				{
					Reason(r, "防伪标缺失。", "The security seal is missing.");
				}
				else if (d.Number("CIGARETTE_SEAL") == 1)
				{
					Reason(r, "防伪标已撕开或破损。", "The security seal is torn or damaged.");
				}
			}
			break;
		case "CIGARETTE_LOGO_ISSUE":
		{
			Rule(r, "说明：商标的图案和方向应与正品一致。", "Explanation: the logo design and orientation must match the genuine example.");
			if (!bad)
			{
				break;
			}
			int? num = d.Number("CIGARETTE_LOGO");
			if (num.HasValue)
			{
				switch (num.GetValueOrDefault())
				{
				case -1:
					Reason(r, "商标缺失。", "The logo is missing.");
					break;
				case 1:
					Reason(r, "商标被简化，缺少标准图案细节。", "The logo is simplified and lacks standard details.");
					break;
				case 2:
				case 3:
					Reason(r, "商标添加了不属于正品的装饰。", "The logo has extra decorations absent from the genuine design.");
					break;
				case 4:
					Reason(r, "商标倒置，旋转了180度。", "The logo is upside down, rotated 180 degrees.");
					break;
				case 0:
					break;
				}
			}
			break;
		}
		case "CIGARETTE_BOX_ISSUE":
			Rule(r, "说明：包装外观应与正品一致；本类样品的包装异常也可能表现为颜色偏差。", "Explanation: the package must match the genuine example. This sample's box issue may be a color difference.");
			if (bad)
			{
				CigaretteColor(r, d.Number("CIGARETTE_BOX"));
			}
			break;
		}
	}

	private static void CigaretteColor(AuthenticityDetail r, int? box)
	{
		if (box.HasValue)
		{
			switch (box.GetValueOrDefault())
			{
			case 1:
				Reason(r, "包装颜色偏浅。", "The packaging is too pale.");
				break;
			case 2:
				Reason(r, "包装颜色偏暗。", "The packaging is too dark.");
				break;
			case 3:
				Reason(r, "包装颜色偏红。", "The packaging has a red tint.");
				break;
			case 4:
				Reason(r, "包装颜色偏橙。", "The packaging has an orange tint.");
				break;
			}
		}
	}

	private static void Stamp(AuthenticityDetail r, string issue, AuthenticityReadings d, bool bad)
	{
		switch (issue)
		{
		case "STAMP_LETTERING_ISSUE":
		{
			Rule(r, "说明：应为REPUBLIC / SOCIAL / PROGRAM三行，拼写、字体、颜色及印刷应一致。", "Explanation: three lines, REPUBLIC / SOCIAL / PROGRAM, with matching spelling, font, color and print.");
			if (!bad)
			{
				break;
			}
			int? num = d.Number("STAMP_LETTERING");
			if (num.HasValue)
			{
				switch (num.GetValueOrDefault())
				{
				case -1:
					Reason(r, "票面文字全部缺失。", "All printed lettering is missing.");
					break;
				case 1:
				case 6:
				case 7:
				case 8:
					Reason(r, "票面文字字体与标准不同。", "The lettering uses a different font.");
					break;
				case 2:
					Reason(r, "错拼为SOCAL / PROGRM，分别缺少I和A。", "SOCAL / PROGRM omit I and A from SOCIAL / PROGRAM.");
					break;
				case 3:
					Reason(r, "缺少第一行REPUBLIC。", "The first line, REPUBLIC, is missing.");
					break;
				case 4:
					Reason(r, "票面文字呈紫色，与标准印刷颜色不同。", "The purple lettering does not match the standard print color.");
					break;
				case 5:
					Reason(r, "字母印刷有明显缺损、不连续。", "The printed letters have visible gaps and broken strokes.");
					break;
				case 0:
					break;
				}
			}
			break;
		}
		case "STAMP_LOGO_ISSUE":
			Rule(r, "说明：商标必须存在，且图案应与正品示例一致。", "Explanation: the logo must be present and match the genuine example.");
			if (bad)
			{
				int? num2 = d.Number("STAMP_LOGO");
				if (num2 == -1)
				{
					Reason(r, "商标缺失。", "The logo is missing.");
				}
				else if (num2 >= 1 && num2 <= 5)
				{
					Reason(r, "商标图案与正品示例不同。", "The logo design differs from the genuine example.");
				}
			}
			break;
		case "STAMP_SEAL_ISSUE":
		{
			Rule(r, "说明：印制面值≥160信用点必须有标准防伪标；低于160则不应有防伪标。", "Explanation: a printed amount of at least 160 credits requires the standard seal; lower amounts have no seal.");
			if (!bad)
			{
				break;
			}
			int? num3 = d.Number("STAMP_AMOUNT");
			int? num4 = d.Number("STAMP_SEAL");
			if (num3.HasValue && num4.HasValue)
			{
				if (num3 >= 160 && num4 == -1)
				{
					Reason(r, "面值" + N(num3.Value) + "信用点，却没有防伪标。", "The printed amount is " + N(num3.Value) + " credits, but the seal is missing.");
				}
				else if (num3 >= 160 && num4 == 1)
				{
					Reason(r, "防伪标使用了非标准的全息图案。", "The seal uses a nonstandard holographic design.");
				}
				else if (num3 < 160 && (num4 == 0 || num4 == 1))
				{
					Reason(r, "面值" + N(num3.Value) + "信用点，却印有防伪标。", "The printed amount is " + N(num3.Value) + " credits, but a seal is present.");
				}
			}
			break;
		}
		case "STAMP_AMOUNT_ISSUE":
			Rule(r, "说明：仅发行40、80、120、160、200、240信用点六种面值。", "Explanation: the only issued amounts are 40, 80, 120, 160, 200 and 240 credits.");
			if (bad)
			{
				int? num5 = d.Number("STAMP_AMOUNT");
				if (num5.HasValue && num5 != 40 && num5 != 80 && num5 != 120 && num5 != 160 && num5 != 200 && num5 != 240)
				{
					Reason(r, "印制面值" + N(num5.Value) + "信用点，不属于发行面值。", "The printed amount, " + N(num5.Value) + " credits, is not an issued denomination.");
				}
			}
			break;
		case "STAMP_CHIP_ISSUE":
		{
			Rule(r, "说明：所有食品券均有芯片；缺失或损坏，即使真券也无法使用。颜色应对照标准图。", "Explanation: every food stamp has a chip. Missing or damaged chips make even genuine stamps unusable. Compare its color with the standard image.");
			if (!bad)
			{
				break;
			}
			int? num = d.Number("STAMP_CHIP");
			if (num.HasValue)
			{
				switch (num.GetValueOrDefault())
				{
				case -1:
					Reason(r, "芯片缺失，票券无法使用。", "The chip is missing; the stamp cannot be used.");
					break;
				case 1:
					Reason(r, "芯片局部破损，票券无法使用。", "Part of the chip is damaged; the stamp cannot be used.");
					break;
				case 2:
					Reason(r, "芯片有贯穿裂纹，票券无法使用。", "The chip has a crack through it; the stamp cannot be used.");
					break;
				case 3:
					Reason(r, "芯片呈异常的深暗色，与标准颜色不符。", "The chip has an incorrect dark color.");
					break;
				case 0:
					break;
				}
			}
			break;
		}
		}
	}
}
