using System.Collections.Generic;
using System.Globalization;

namespace AppraisalAssistant;

internal static class AppraisalValueCalculator
{
	internal static AppraisalValueBreakdown Hand(string material, string iface, string condition, string armored, string bladed)
	{
		if (!OneOf(material, "ALUMINUM_ALLOY", "CARBON_COMPOSITE", "GOLD_PLATED") || !OneOf(iface, "EMG", "EMG_PLUS", "NEURAL", "UNSPECIFIED") || !OneOf(condition, "NONE", "WEAR", "DAMAGE") || !OneOf(armored, "NONE", "ARMORED") || !OneOf(bladed, "NONE", "BLADED"))
		{
			return null;
		}
		AppraisalValueBreakdown appraisalValueBreakdown = new AppraisalValueBreakdown();
		appraisalValueBreakdown.Add("计算起点", "Starting value", 100, isBase: true);
		if (material == "CARBON_COMPOSITE")
		{
			appraisalValueBreakdown.Add("碳复合材料", "Carbon composite", 50);
		}
		if (material == "GOLD_PLATED")
		{
			appraisalValueBreakdown.Add("镀金", "Gold plated", 200);
		}
		if (iface == "NEURAL")
		{
			appraisalValueBreakdown.Add("神经接口", "Neural interface", 120);
		}
		if (iface == "EMG_PLUS")
		{
			appraisalValueBreakdown.Add("EMG+ 接口", "EMG+ interface", 45);
		}
		if (iface == "UNSPECIFIED")
		{
			appraisalValueBreakdown.Add("规格不明接口", "Unspecified interface", -60);
		}
		if (condition == "WEAR")
		{
			appraisalValueBreakdown.Add("磨损", "Wear", -35);
		}
		if (condition == "DAMAGE")
		{
			appraisalValueBreakdown.Add("受损", "Damage", -85);
		}
		if (condition == "NONE")
		{
			appraisalValueBreakdown.Add("无磨损或受损", "No wear or damage", 0);
		}
		if (armored == "ARMORED")
		{
			appraisalValueBreakdown.Add("装甲组件", "Armored add-on", 50);
		}
		if (bladed == "BLADED")
		{
			appraisalValueBreakdown.Add("刀刃组件", "Blade add-on", 80);
		}
		if (material == "CARBON_COMPOSITE" && (iface == "EMG_PLUS" || iface == "NEURAL") && condition == "NONE" && armored == "ARMORED" && bladed == "BLADED")
		{
			appraisalValueBreakdown.Add("战术型组合", "Tactical set", 100, isBase: false, "碳复合材料、神经或 EMG+、无损、装甲与刀刃", "Carbon, neural or EMG+, intact, armored and bladed");
		}
		if (material == "GOLD_PLATED" && iface == "NEURAL" && condition == "NONE")
		{
			appraisalValueBreakdown.Add("豪华型组合", "Deluxe set", 200, isBase: false, "镀金、神经接口、无损", "Gold plated, neural interface, intact");
		}
		appraisalValueBreakdown.Finish(50);
		return appraisalValueBreakdown;
	}

	internal static AppraisalValueBreakdown Plasma(string wear, string crack, string uncovered, string reinforced, string color, string seal)
	{
		if (!OneOf(wear, "NONE", "WEAR", "WEAR_HEAVY") || !OneOf(crack, "NONE", "CRACK") || !OneOf(uncovered, "NONE", "UNCOVERED") || !OneOf(reinforced, "NONE", "REINFORCED") || !OneOf(color, "STANDARD", "POOR1", "POOR2", "HIGH_QUALITY") || !OneOf(seal, "NONE", "LL", "ZHONGHUA", "REPUBLIC", "IGNITION_LAB"))
		{
			return null;
		}
		AppraisalValueBreakdown appraisalValueBreakdown = new AppraisalValueBreakdown();
		appraisalValueBreakdown.Add("计算起点", "Starting value", 300, isBase: true);
		if (wear == "WEAR")
		{
			appraisalValueBreakdown.Add("轻度磨损", "Light wear", -45);
		}
		if (wear == "WEAR_HEAVY")
		{
			appraisalValueBreakdown.Add("重度磨损", "Heavy wear", -90);
		}
		if (crack == "CRACK")
		{
			appraisalValueBreakdown.Add("外壳破裂", "Cracked casing", -150);
		}
		if (uncovered == "UNCOVERED")
		{
			appraisalValueBreakdown.Add("螺丝外露", "Exposed screws", -30);
		}
		if (reinforced == "REINFORCED")
		{
			appraisalValueBreakdown.Add("加固处理", "Reinforced", 60);
		}
		if (color == "POOR1" || color == "POOR2")
		{
			appraisalValueBreakdown.Add("低级颜色", "Low-grade color", -150);
		}
		if (color == "HIGH_QUALITY")
		{
			appraisalValueBreakdown.Add("高级颜色", "High-grade color", 150);
		}
		if (!(seal == "LL"))
		{
			goto IL_0270;
		}
		switch (color)
		{
		case "STANDARD":
		case "POOR1":
		case "POOR2":
			break;
		default:
			goto IL_0270;
		}
		appraisalValueBreakdown.Add("王尔德载具加成", "Wild's Rides bonus", 60, isBase: false, "颜色为标准或低级", "Standard or low-grade color");
		goto IL_038d;
		IL_0270:
		if (seal == "ZHONGHUA" && wear == "NONE" && crack == "NONE" && uncovered == "NONE" && color == "STANDARD")
		{
			appraisalValueBreakdown.Add("中华船舶加成", "ZhongHua bonus", 120, isBase: false, "无磨损、裂纹或外露；标准颜色", "No wear, cracks or exposed screws; standard color");
		}
		else if (seal == "REPUBLIC" && crack != "CRACK" && color == "STANDARD")
		{
			appraisalValueBreakdown.Add("共和国海军加成", "Republic Naval bonus", 120, isBase: false, "无裂纹；标准颜色", "No cracks; standard color");
		}
		else if (seal == "IGNITION_LAB" && reinforced == "NONE" && wear == "NONE" && crack == "NONE" && uncovered == "NONE" && color == "HIGH_QUALITY")
		{
			appraisalValueBreakdown.Add("点火实验室加成", "Ignition Lab bonus", 750, isBase: false, "外壳完好、未加固；高级颜色", "Intact, unreinforced; high-grade color");
		}
		goto IL_038d;
		IL_038d:
		appraisalValueBreakdown.Finish(90);
		return appraisalValueBreakdown;
	}

	internal static AppraisalValueBreakdown Ribwich(int wrap, int nativeValue, int? meat, int? bun, int? pickles, int? month, int? year, int? facility, int? davreLogo = null, int? ribwichLogo = null, int? productionMark = null, int? facilityMark = null)
	{
		switch (wrap)
		{
		case 1:
		case 2:
			return AppraisalValueBreakdown.Fixed(40, "包装已撕开", "Packaging torn open");
		default:
			return null;
		case 0:
		{
			if (nativeValue == 40)
			{
				List<AppraisalValueLine> list = RibwichCounterfeitReasons(bun, pickles, month, year, facility, davreLogo, ribwichLogo, productionMark, facilityMark);
				if (list == null || list.Count == 0)
				{
					return null;
				}
				AppraisalValueBreakdown appraisalValueBreakdown = AppraisalValueBreakdown.Fixed(40, "判为赝品，按固定价计", "Counterfeit: fixed value applies");
				appraisalValueBreakdown.FixedDetails.AddRange(list);
				return appraisalValueBreakdown;
			}
			if (wrap != 0 || !meat.HasValue || !bun.HasValue || !pickles.HasValue || !month.HasValue || !year.HasValue || !facility.HasValue || !OneOf(meat.Value, 0, 1) || !OneOf(bun.Value, 0, 1) || !OneOf(pickles.Value, 0, 1) || month.Value < 1 || month.Value > 12 || ((year.Value < 425 || year.Value > 429) && (year.Value < 432 || year.Value > 438)) || facility.Value < 1 || facility.Value > 35)
			{
				return null;
			}
			AppraisalValueBreakdown appraisalValueBreakdown2 = new AppraisalValueBreakdown();
			appraisalValueBreakdown2.Add("计算起点", "Starting value", 150, isBase: true);
			if (meat.Value == 1)
			{
				appraisalValueBreakdown2.Add("双层肉饼", "Double meat patty", 800);
			}
			if (bun.Value == 1 && pickles.Value == 1)
			{
				appraisalValueBreakdown2.Add("豪华版", "Deluxe edition", 300);
			}
			if ((month.Value == 1 && year.Value == 425) || (month.Value == 12 && year.Value == 438))
			{
				appraisalValueBreakdown2.Add("历史首月／末月", "First / last production month", 50);
			}
			if (year.Value >= 425 && year.Value <= 429)
			{
				appraisalValueBreakdown2.Add("第一生产批次", "First production run", 80);
			}
			int value = facility.Value;
			if (OneOf(value, 1, 2, 5, 8, 21, 34))
			{
				appraisalValueBreakdown2.Add("高品质包装厂 " + value.ToString("D2"), "High-quality facility " + value.ToString("D2"), 50);
			}
			else if (OneOf(value, 7, 15, 18, 26, 31))
			{
				appraisalValueBreakdown2.Add("低品质包装厂 " + value.ToString("D2"), "Low-quality facility " + value.ToString("D2"), -50);
			}
			appraisalValueBreakdown2.Finish(40);
			return appraisalValueBreakdown2;
		}
		}
	}

	internal static List<AppraisalValueLine> RibwichCounterfeitReasons(int? bun, int? pickles, int? month, int? year, int? facility, int? davreLogo, int? ribwichLogo, int? productionMark, int? facilityMark)
	{
		if (!bun.HasValue || !pickles.HasValue || !month.HasValue || !year.HasValue || !facility.HasValue || !davreLogo.HasValue || !ribwichLogo.HasValue || !productionMark.HasValue || !facilityMark.HasValue)
		{
			return null;
		}
		List<AppraisalValueLine> list = new List<AppraisalValueLine>();
		bool flag = year.Value >= 425 && year.Value <= 429;
		bool flag2 = year.Value >= 432 && year.Value <= 438;
		bool flag3 = month.Value >= 1 && month.Value <= 12;
		if (productionMark.Value == -1)
		{
			list.Add(new AppraisalValueLine("生产日期缺失", "Production date missing", 0));
		}
		else
		{
			if (!flag3)
			{
				list.Add(new AppraisalValueLine("生产月份 " + Number(month.Value) + "：应为 1—12 月", "Production month " + Number(month.Value) + ": must be 1–12", 0));
			}
			if (!flag && !flag2)
			{
				list.Add(new AppraisalValueLine("生产年份 " + Number(year.Value) + "：应为 425—429 或 432—438 年", "Production year " + Number(year.Value) + ": must be 425–429 or 432–438", 0));
			}
		}
		if (facilityMark.Value == -1)
		{
			list.Add(new AppraisalValueLine("包装工厂编号缺失", "Packaging facility number missing", 0));
		}
		else if (facility.Value < 1 || facility.Value > 35)
		{
			list.Add(new AppraisalValueLine("包装工厂编号 " + Number(facility.Value) + "：应为 01—35", "Packaging facility " + Number(facility.Value) + ": must be 01–35", 0));
		}
		if (davreLogo.Value != 0)
		{
			list.Add(new AppraisalValueLine((davreLogo.Value == -1) ? "达夫雷标志缺失" : "达夫雷标志图案错误", (davreLogo.Value == -1) ? "Davre logo missing" : "Incorrect Davre logo", 0));
		}
		if (flag3 && flag && ribwichLogo.Value != -1)
		{
			list.Add(new AppraisalValueLine("第一生产批次不应有 Ribwich 贴纸", "First production run must not have a Ribwich sticker", 0));
		}
		if (flag3 && flag2 && ribwichLogo.Value != 0)
		{
			list.Add(new AppraisalValueLine((ribwichLogo.Value == -1) ? "第二生产批次缺少 Ribwich 贴纸" : "第二生产批次的 Ribwich 贴纸图案错误", (ribwichLogo.Value == -1) ? "Second production run: Ribwich sticker missing" : "Second production run: incorrect Ribwich sticker", 0));
		}
		if (bun.Value == 1 && pickles.Value == 0)
		{
			list.Add(new AppraisalValueLine("有芝麻面包，但没有加量酸黄瓜；豪华版须同时具备两者", "Sesame bun without extra pickles; deluxe edition requires both", 0));
		}
		else if (bun.Value == 0 && pickles.Value == 1)
		{
			list.Add(new AppraisalValueLine("有加量酸黄瓜，但没有芝麻面包；豪华版须同时具备两者", "Extra pickles without a sesame bun; deluxe edition requires both", 0));
		}
		else if ((bun.Value != 0 || pickles.Value != 0) && (bun.Value != 1 || pickles.Value != 1))
		{
			list.Add(new AppraisalValueLine("面包与酸黄瓜组合不符合普通版或豪华版", "Bun and pickles do not match a standard or deluxe edition", 0));
		}
		return list;
	}

	private static string Number(int value)
	{
		return value.ToString(CultureInfo.InvariantCulture);
	}

	private static bool OneOf(string value, params string[] options)
	{
		if (value == null)
		{
			return false;
		}
		foreach (string text in options)
		{
			if (value == text)
			{
				return true;
			}
		}
		return false;
	}

	private static bool OneOf(int value, params int[] options)
	{
		foreach (int num in options)
		{
			if (value == num)
			{
				return true;
			}
		}
		return false;
	}
}
