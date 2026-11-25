using System;
using UnityEngine;

namespace AppraisalAssistant;

internal static class SafeReadings
{
	internal static BasicSnapshot Read(string locale, Action<Exception> report)
	{
		BasicSnapshot result = new BasicSnapshot();
		string text = ResultText.Pick(locale, "未知", "Unknown");
		result.Customer = ResultText.Pick(locale, "当前没有到柜台的顾客", "No customer at the counter");
		result.ItemText = ResultText.Pick(locale, "用放大镜查看物品", "Inspect an item with the magnifier");
		result.Authenticity = (result.Value = (result.Berry = "—"));
		try
		{
			if (!PlayerStore.HasInstance)
			{
				return result;
			}
			result.Store = PlayerStore.Instance;
			if (result.Store.isClientArrived && result.Store.currentClientInstance != null)
			{
				result.Client = result.Store.currentClientInstance;
				StoreClient clientBlueprint = result.Client.GetClientBlueprint();
				if (clientBlueprint != null)
				{
					result.IsAug = clientBlueprint.isAug;
					result.IsWanted = clientBlueprint.isWanted;
					if (clientBlueprint.isAug)
					{
						result.AugPressure = result.Store.augPresence;
					}
				}
				if (clientBlueprint != null && clientBlueprint.isWanted)
				{
					result.WantedDetails = ResultText.Pick(locale, "姓名：", "Name: ") + ResultText.Safe(clientBlueprint.realName) + "\n<color=#F4C95D>" + ResultText.Pick(locale, "举报奖励：$", "Bounty: $") + clientBlueprint.reportReward + "</color>";
				}
				result.Customer = ((clientBlueprint == null) ? text : (ResultText.Pick(locale, "改造体：", "Augmented: ") + (clientBlueprint.isAug ? ResultText.Pick(locale, "是", "Yes") : ResultText.Pick(locale, "否", "No")) + ResultText.Pick(locale, "    通缉：", "    Wanted: ") + (clientBlueprint.isWanted ? ResultText.Pick(locale, "是", "Yes") : ResultText.Pick(locale, "否", "No"))));
			}
		}
		catch (Exception obj)
		{
			result.Customer = text;
			report(obj);
		}
		try
		{
			InspectionUIManager instance = InspectionUIManager.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.panel == (Object)null || !instance.panel.activeInHierarchy)
			{
				return result;
			}
			result.Item = instance.currentInspectingItem;
			if (result.Item == null)
			{
				return result;
			}
			result.ItemName = ResultText.Safe(result.Item.name);
			result.ItemText = ResultText.Pick(locale, "物品：", "Item: ") + result.ItemName;
		}
		catch (Exception obj2)
		{
			result.ItemText = text;
			report(obj2);
			return result;
		}
		result.Authenticity = ReadPart(delegate
		{
			int num = AuthenticityType(result.Item);
			result.AuthApplicable = num >= 0;
			if (num >= 0)
			{
				bool?[] array = new bool?[5];
				for (int i = 0; i < array.Length; i++)
				{
					try
					{
						array[i] = IsTag(result.Item, ResultText.IssueKeys[num][i]);
					}
					catch (Exception obj3)
					{
						report(obj3);
					}
				}
				result.Issues = ResultText.Issues(num, array, locale);
			}
			return Authenticity(result.Item, locale);
		}, text, report);
		result.Value = ReadPart(delegate
		{
			result.ValueApplicable = IsTag(result.Item, "APPRAISAL_ITEM");
			if (!result.ValueApplicable)
			{
				return ResultText.Pick(locale, "不适用", "Not applicable");
			}
			if (ValueReader.TryReadWithDetails(result.Item, out var value, out var reason, out result.NativeValueDetailsId))
			{
				return value.ToString();
			}
			result.ValueReadReason = ValueFailureText(reason, locale);
			report(new InvalidOperationException("Price unavailable: " + reason + "; game module=" + typeof(AppraisalItemRegistry).Module.ModuleVersionId));
			return "?";
		}, text, report);
		result.Berry = ReadPart(() => (!IsTag(result.Item, "BERRY_TAG")) ? ResultText.Pick(locale, "不适用", "Not applicable") : Berry(result.Item, locale), text, report);
		return result;
	}

	private static string ReadPart(Func<string> read, string fallback, Action<Exception> report)
	{
		try
		{
			return read();
		}
		catch (Exception obj)
		{
			report(obj);
			return fallback;
		}
	}

	private static string ValueFailureText(string reason, string locale)
	{
		if (reason != null && reason.StartsWith("unverified appraisal registration", StringComparison.Ordinal))
		{
			return ResultText.Pick(locale, "当前估价规则尚未核验。", "The current appraisal rules have not been verified.");
		}
		if (reason == "unsupported appraisal type")
		{
			return ResultText.Pick(locale, "该品类尚未适配。", "This appraisal type is not supported yet.");
		}
		return ResultText.Pick(locale, "暂时无法读取估价。", "The appraisal value is temporarily unavailable.");
	}

	internal static bool IsTag(GameItem item, string key)
	{
		if (!PriceCompatibility.TagReadVerified())
		{
			throw new InvalidOperationException("Native tag read is not verified");
		}
		if (item == null || item.modifiedState == null || item.modifiedState.dict == null)
		{
			throw new InvalidOperationException("Item state unavailable");
		}
		return item.IsTag(key);
	}

	private static int? ExistingInt(GameItem item, string key)
	{
		if (item == null || item.modifiedState == null || item.modifiedState.dict == null)
		{
			return null;
		}
		if (!item.modifiedState.dict.TryGetValue(key, out var value) || value == null)
		{
			return null;
		}
		return value.GetInt();
	}

	internal static string Berry(GameItem item, string locale)
	{
		int? num = ExistingInt(item, "BERRY_CONDITION_INT");
		if (!num.HasValue)
		{
			return ResultText.Pick(locale, "未知", "Unknown");
		}
		return ResultText.Berry(num.Value, ExistingInt(item, "BERRY_VISUAL_VARIANT_INT"), locale);
	}

	internal static string BerryTooltip(GameItem item, string locale, bool showValue)
	{
		int? num = ExistingInt(item, "BERRY_CONDITION_INT");
		if (!num.HasValue)
		{
			return null;
		}
		string text = ResultText.BerryQuality(num.Value, ExistingInt(item, "BERRY_VISUAL_VARIANT_INT"), locale);
		if (text == null)
		{
			return null;
		}
		string text2 = ResultText.Pick(locale, "品质：", "Quality: ") + text;
		if (showValue)
		{
			int num2 = ((num.Value < 0) ? (num.Value + 1) : num.Value);
			text2 = ((text2 == null) ? "" : (text2 + "\n")) + ResultText.Pick(locale, "酿酒品质值：", "Brewing quality value: ") + num2;
		}
		return text2;
	}

	private static string Authenticity(GameItem item, string locale)
	{
		string text = null;
		if (IsTag(item, "INS_INJECTOR_TAG"))
		{
			text = "CATEGORY_GENUINE_INJECTOR";
		}
		else if (IsTag(item, "CIGARETTE_TAG"))
		{
			text = "CATEGORY_GENUINE_CIGARETTE";
		}
		else if (IsTag(item, "FOOD_STAMP_TAG"))
		{
			text = "CATEGORY_GENUINE_STAMP";
		}
		if (text == null)
		{
			return ResultText.Pick(locale, "不适用", "Not applicable");
		}
		ItemFeature val = item.FindItemFeatureByCategory(text);
		if (val == null || val.isDisabled || !val.useCondition || val.realCondition == null)
		{
			return ResultText.Pick(locale, "未知", "Unknown");
		}
		return ResultText.Condition(val.realCondition.identifier, locale);
	}

	private static int AuthenticityType(GameItem item)
	{
		if (IsTag(item, "INS_INJECTOR_TAG"))
		{
			return 0;
		}
		if (IsTag(item, "CIGARETTE_TAG"))
		{
			return 1;
		}
		if (IsTag(item, "FOOD_STAMP_TAG"))
		{
			return 2;
		}
		return -1;
	}
}
