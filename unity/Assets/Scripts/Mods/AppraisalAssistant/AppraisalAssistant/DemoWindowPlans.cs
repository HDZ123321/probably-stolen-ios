using System;
using System.Collections.Generic;
using System.Globalization;

namespace AppraisalAssistant;

internal sealed class DemoWindowPlans
{
	private readonly ModEntry owner;

	private readonly ConfigEntry<bool> _valueExplanation;

	private readonly ConfigEntry<bool> _enabledFillEstimate;

	private readonly ConfigEntry<bool> _augExplanation;

	private const string COLOR_BAD = "#BE514C";

	private const string COLOR_OK = "#00B500";

	private const string VALUE_DETAIL_COLOR = "#BDB6B0";

	private Action toggle;

	private Action fill;

	private Action submit;

	private bool canSubmit;

	private bool expanded;

	private static readonly string[][] CHECK_SETS = new string[3][]
	{
		new string[5] { "ISSUE_INDICATOR|inspection_indicator_issues|指示灯问题|Indicator issue", "ISSUE_LABEL|inspection_label_issues|标签问题|Label issue", "ISSUE_SERIAL|inspection_serial_issues|序列号问题|Serial number issue", "ISSUE_BODY|inspection_body_issues|瓶体问题|Body issue", "ISSUE_COLOR|inspection_color_issues|颜色问题|Color issue" },
		new string[5] { "CIGARETTE_LETTERING_ISSUE|inspection_lettering_issues|字母印刷问题|Lettering issue", "CIGARETTE_COLOR_ISSUE|inspection_color_issues|颜色问题|Color issue", "CIGARETTE_SEAL_ISSUE|inspection_seal_issues|防伪标问题|Seal issue", "CIGARETTE_LOGO_ISSUE|inspection_logo_issues|商标问题|Logo issue", "CIGARETTE_BOX_ISSUE|inspection_box_issues|包装盒问题|Box issue" },
		new string[5] { "STAMP_LETTERING_ISSUE|inspection_lettering_issues|字母印刷问题|Lettering issue", "STAMP_LOGO_ISSUE|inspection_logo_issues|商标问题|Logo issue", "STAMP_SEAL_ISSUE|inspection_seal_issues|防伪标问题|Seal issue", "STAMP_AMOUNT_ISSUE|inspection_value_issues|面值问题|Value issue", "STAMP_CHIP_ISSUE|inspection_chip_issues|芯片问题|Chip issue" }
	};

	private static readonly AuthenticityCheck[][] CHECK_DEFINITIONS = AuthenticityCheck.ParseSets(CHECK_SETS);

	internal DemoWindowPlans(ModEntry entry)
	{
		owner = entry;
		_valueExplanation = owner.ValueDetails;
		_enabledFillEstimate = owner.FillEstimate;
		_augExplanation = owner.AugDetails;
	}

	private string L(string zh, string en)
	{
		return owner.Text(zh, en);
	}

	private string IssueName(string key, string zh, string en)
	{
		return L(zh, en);
	}

	internal WindowBodyPlan Authenticity(GameItem item, string itemName, float width)
	{
		int num = ((!ItemDetails.Has(item, "INS_INJECTOR_TAG")) ? (ItemDetails.Has(item, "CIGARETTE_TAG") ? 1 : 2) : 0);
		bool flag = owner.AuthDetails.Value && item != null && item.identifier == num switch
		{
			1 => "packet_red_cigarette", 
			0 => "large_purple_injector", 
			_ => "food_stamp", 
		};
		List<AuthenticityCheck> list = new List<AuthenticityCheck>(CHECK_DEFINITIONS[num]);
		List<bool?> list2 = new List<bool?>();
		List<AuthenticityDetail> list3 = new List<AuthenticityDetail>();
		AuthenticityReadings data = (flag ? ItemDetails.Appearance(item, num) : null);
		foreach (AuthenticityCheck item2 in list)
		{
			bool? flag2;
			try
			{
				flag2 = SafeReadings.IsTag(item, item2.Tag);
			}
			catch
			{
				flag2 = null;
			}
			list2.Add(flag2);
			list3.Add((flag && flag2 != false) ? AuthenticityExplainer.Explain(num, item2.Tag, flag2, data) : null);
		}
		return PlanAuthenticityBody(width, itemName, list, list2, list3);
	}

	internal WindowBodyPlan Value(GameItem item, string realValue, float width, bool isExpanded, Action onToggle, Action onFill, bool canFill, Action onSubmit = null, bool submitAvailable = false, string itemName = null, string nativeDetailsId = null)
	{
		if (!int.TryParse(realValue, out var result) || result <= 0)
		{
			return ValueUnavailable(null, width, itemName);
		}
		expanded = isExpanded;
		toggle = onToggle;
		fill = onFill;
		submit = onSubmit;
		canSubmit = submitAvailable;
		bool flag = nativeDetailsId != null && ((item != null) ? item.identifier : null) == nativeDetailsId && ItemDetails.CanExplainValue(item);
		AppraisalValueBreakdown appraisalValueBreakdown = null;
		if (flag)
		{
			appraisalValueBreakdown = ItemDetails.Calculate(item, result);
		}
		if (appraisalValueBreakdown != null && !appraisalValueBreakdown.MatchesNative(result))
		{
			appraisalValueBreakdown = null;
		}
		return PlanValueBody(width, realValue, appraisalValueBreakdown, canFill, itemName, flag);
	}

	internal WindowBodyPlan ValueUnavailable(string reason, float width, string itemName = null)
	{
		WindowBodyPlan windowBodyPlan = new WindowBodyPlan();
		windowBodyPlan.BeginColumn(10f);
		if (!string.IsNullOrEmpty(itemName))
		{
			AddValueText(windowBodyPlan, L("物品：", "Item: ") + ResultText.Safe(itemName), width);
		}
		AddValueRow(windowBodyPlan, "<b>" + L("真实价值", "True value") + "</b>", "<b>?</b>", "#BDB6B0", width);
		AddValueText(windowBodyPlan, reason ?? L("暂时无法读取估价。", "The appraisal value is temporarily unavailable."), width, rightAligned: false, subdued: true);
		windowBodyPlan.End();
		return windowBodyPlan;
	}

	internal WindowBodyPlan Augmented(float width, AugReadings readings, List<AugReason> reasons, string hint, string presence)
	{
		return PlanAugBody(width, readings ?? new AugReadings(), reasons ?? new List<AugReason>(), hint, presence);
	}

	internal WindowBodyPlan Simple(float width, string text)
	{
		WindowBodyPlan windowBodyPlan = new WindowBodyPlan();
		windowBodyPlan.BeginColumn(6f);
		string[] array = text.Split('\n');
		foreach (string text2 in array)
		{
			if (text2.Length > 0)
			{
				AddValueText(windowBodyPlan, text2, width);
			}
		}
		windowBodyPlan.End();
		return windowBodyPlan;
	}

	private WindowBodyPlan PlanAuthenticityBody(float bodyWidth, string itemName, List<AuthenticityCheck> items, List<bool?> states, List<AuthenticityDetail> details)
	{
		WindowBodyPlan windowBodyPlan = new WindowBodyPlan();
		windowBodyPlan.BeginColumn(6f);
		AddValueText(windowBodyPlan, L("物品：", "Item: ") + AuthenticityExplainer.Display(itemName), bodyWidth);
		AddValueText(windowBodyPlan, L("检测目标：", "Checks:"), bodyWidth);
		for (int i = 0; i < items.Count; i++)
		{
			AuthenticityCheck authenticityCheck = items[i];
			bool? flag = states[i];
			string text = IssueName(authenticityCheck.LocaleKey, authenticityCheck.ChineseFallback, authenticityCheck.EnglishFallback);
			string text2 = ((!flag.HasValue) ? "#BDB6B0" : (flag.Value ? "#BE514C" : "#00B500"));
			AddValueText(windowBodyPlan, "<color=" + text2 + ">" + text + ((!flag.HasValue) ? L("（未读取）", " (unavailable)") : "") + "</color>", bodyWidth);
			AuthenticityDetail authenticityDetail = details[i];
			if (authenticityDetail == null)
			{
				continue;
			}
			float num = Math.Min(12f, Math.Max(0f, bodyWidth - 1f));
			windowBodyPlan.BeginRow(0f);
			windowBodyPlan.AddSpacer(num);
			windowBodyPlan.BeginColumn(4f);
			foreach (AuthenticityText reason in authenticityDetail.Reasons)
			{
				AddValueText(windowBodyPlan, "<color=" + (reason.Verified ? "#E4A7A0" : "#BDB6B0") + ">" + L(reason.Zh, reason.En) + "</color>", Math.Max(1f, bodyWidth - num));
			}
			if (flag == true && authenticityDetail.Standard != null)
			{
				AddValueText(windowBodyPlan, L(authenticityDetail.Standard.Zh, authenticityDetail.Standard.En), Math.Max(1f, bodyWidth - num), rightAligned: false, subdued: true);
			}
			windowBodyPlan.End();
			windowBodyPlan.End();
		}
		windowBodyPlan.End();
		return windowBodyPlan;
	}

	private WindowBodyPlan PlanValueBody(float bodyWidth, string realVal, AppraisalValueBreakdown breakdown, bool canFill, string itemName, bool canExplain)
	{
		WindowBodyPlan windowBodyPlan = new WindowBodyPlan();
		windowBodyPlan.BeginColumn(10f);
		if (!string.IsNullOrEmpty(itemName))
		{
			AddValueText(windowBodyPlan, L("物品：", "Item: ") + ResultText.Safe(itemName), bodyWidth);
		}
		AddValueRow(windowBodyPlan, "<b>" + L("真实价值", "True value") + "</b>", "<b>" + realVal + "</b>", "#00B500", bodyWidth);
		if (canExplain && _valueExplanation.Value && expanded)
		{
			float num = Math.Min(12f, Math.Max(0f, bodyWidth - 1f));
			float width = Math.Max(1f, bodyWidth - num);
			windowBodyPlan.BeginRow(0f);
			windowBodyPlan.AddSpacer(num);
			windowBodyPlan.BeginColumn(4f);
			if (breakdown == null)
			{
				AddValueText(windowBodyPlan, L("计算说明待核验", "Calculation details pending verification"), width, rightAligned: false, subdued: true);
			}
			else if (breakdown.IsFixed)
			{
				AddValueText(windowBodyPlan, L(breakdown.FixedReasonZh, breakdown.FixedReasonEn), width, rightAligned: false, subdued: true);
				foreach (AppraisalValueLine fixedDetail in breakdown.FixedDetails)
				{
					AddValueText(windowBodyPlan, "<color=#E4A7A0>• " + L(fixedDetail.Zh, fixedDetail.En) + "</color>", width);
				}
			}
			else
			{
				foreach (AppraisalValueLine line in breakdown.Lines)
				{
					if (line.Amount != 0)
					{
						string amount = (line.IsBase ? line.Amount.ToString(CultureInfo.InvariantCulture) : (((line.Amount > 0) ? "+" : "") + line.Amount.ToString(CultureInfo.InvariantCulture)));
						string color = ((line.IsBase || line.Amount == 0) ? null : ((line.Amount > 0) ? "#A8D8A8" : "#E4A7A0"));
						string label = (line.IsBase ? L("基础价值", "Starting value") : L(line.Zh, line.En));
						AddValueRow(windowBodyPlan, label, amount, color, width, subdued: true);
					}
				}
				if (breakdown.Total != breakdown.Subtotal)
				{
					AddValueRow(windowBodyPlan, L("原始小计", "Subtotal"), breakdown.Subtotal.ToString(CultureInfo.InvariantCulture), null, width, subdued: true);
					AddValueRow(windowBodyPlan, L("最低价值保底（", "Minimum value (") + breakdown.Minimum.ToString(CultureInfo.InvariantCulture) + L("）", ")"), "+" + (breakdown.Total - breakdown.Subtotal).ToString(CultureInfo.InvariantCulture), "#A8D8A8", width, subdued: true);
				}
			}
			windowBodyPlan.End();
			windowBodyPlan.End();
		}
		AddValueActions(windowBodyPlan, bodyWidth, canFill, canExplain);
		windowBodyPlan.End();
		return windowBodyPlan;
	}

	private void AddValueText(WindowBodyPlan builder, string text, float width, bool rightAligned = false, bool subdued = false)
	{
		if (subdued)
		{
			text = "<color=#BDB6B0>" + text + "</color>";
		}
		builder.AddText(text, width, rightAligned);
	}

	private void AddValueRow(WindowBodyPlan builder, string label, string amount, string color, float width, bool subdued = false)
	{
		if (subdued)
		{
			label = "<color=#BDB6B0>" + label + "</color>";
		}
		string text = ((color == null) ? amount : ("<color=" + color + ">" + amount + "</color>"));
		if (subdued && color == null)
		{
			text = "<color=#BDB6B0>" + text + "</color>";
		}
		builder.AddPair(label, text, width);
	}

	private void AddValueActions(WindowBodyPlan builder, float availableWidth, bool canFill, bool canExplain)
	{
		Action click = fill;
		Action toggleCurrent = toggle;
		Action click2 = submit;
		bool flag = canExplain && _valueExplanation.Value;
		bool flag2 = owner.SubmitEstimate?.Value ?? false;
		bool flag3 = !flag2 && _enabledFillEstimate.Value;
		if (!flag && !flag3 && !flag2)
		{
			return;
		}
		string text = (expanded ? L("收起计算过程", "Hide calculation") : L("查看计算过程", "Show calculation"));
		float width = Math.Max(1f, (flag && (flag3 || flag2)) ? ((availableWidth - 8f) / 2f) : availableWidth);
		builder.BeginRow(8f, equalHeights: true);
		if (flag)
		{
			builder.AddButton(text, delegate
			{
				toggleCurrent?.Invoke();
			}, "value_details_toggle", width, 132f);
		}
		if (flag3)
		{
			builder.AddButton(L("填入估价", "Fill estimate"), click, "value_fill_estimate", width, 100f, canFill, canFill ? L("将真实价值填入估价框，再由你提交估价", "Fill the estimate with the true value, then submit it yourself") : L("鉴定服务估价框可用时才能填写", "Available when the appraisal service input is open"));
		}
		if (flag2)
		{
			builder.AddButton(L("填入并提交", "Fill and submit"), click2, "value_submit_estimate", width, 132f, canSubmit, canSubmit ? L("填入真实价值并立即提交本次估价", "Fill the true value and immediately submit this appraisal") : L("当前无法安全提交估价", "Appraisal submission is currently unavailable"));
		}
		builder.End();
	}

	private WindowBodyPlan PlanAugBody(float bodyWidth, AugReadings read, List<AugReason> reasons, string hint, string presence)
	{
		WindowBodyPlan windowBodyPlan = new WindowBodyPlan();
		windowBodyPlan.BeginColumn(6f);
		AddValueText(windowBodyPlan, "<color=#BE514C>" + L("检测到改造体", "Augmented client detected") + "</color>", bodyWidth);
		if (presence != null)
		{
			AddValueText(windowBodyPlan, L("改造体压力：", "Augmented pressure: ") + presence, bodyWidth);
		}
		if (!string.IsNullOrWhiteSpace(hint))
		{
			AddValueText(windowBodyPlan, hint, bodyWidth);
		}
		if (_augExplanation.Value)
		{
			AddValueText(windowBodyPlan, L("检测依据：", "Detection evidence:"), bodyWidth);
			foreach (AugReason reason in reasons)
			{
				AddValueText(windowBodyPlan, "<color=#E4A7A0>" + L(reason.Zh, reason.En) + "</color>", bodyWidth);
			}
			if (reasons.Count == 0)
			{
				AddValueText(windowBodyPlan, L("暂未发现可核实的明显异常；身份依据为游戏内部判定。", "No obvious clue verified so far; identity is confirmed by the game's internal verdict."), bodyWidth, rightAligned: false, subdued: true);
			}
			AddAugPendingText(windowBodyPlan, read, bodyWidth);
		}
		windowBodyPlan.End();
		return windowBodyPlan;
	}

	private void AddAugPendingText(WindowBodyPlan builder, AugReadings read, float width)
	{
		if (read.Motion == AugMotion.Disabled)
		{
			AddValueText(builder, L("顾客待机动画已关闭，动作特征暂无法观察。", "Client idle animation is disabled; movement clues cannot be observed."), width, rightAligned: false, subdued: true);
		}
		if (read.Motion == AugMotion.Pending && !read.MotionFailed && read.Portrait == AugPortraitRead.Pending && !read.PortraitFailed)
		{
			AddValueText(builder, L("等待顾客到达柜台后核对可见特征。", "Waiting for the client to reach the counter before checking visible clues."), width, rightAligned: false, subdued: true);
			return;
		}
		List<string> list = new List<string>();
		if (read.MotionFailed || read.Motion == AugMotion.Unknown)
		{
			list.Add(L("动作", "movement"));
		}
		if (read.PortraitFailed || read.Portrait == AugPortraitRead.Unknown || (read.PortraitKey != null && read.PortraitKey.StartsWith("aug", StringComparison.Ordinal) && !AugExplainer.HasPortrait(read.PortraitKey)))
		{
			list.Add(L("外观", "appearance"));
		}
		if (read.IdentityFailed || read.IdentityStyle == null)
		{
			list.Add(L("身份与服装", "identity/outfit"));
		}
		if (read.DialogueFailed)
		{
			list.Add(L("台词", "dialogue"));
		}
		if (list.Count > 0)
		{
			AddValueText(builder, L("暂无法可靠核验：", "Not yet reliably verified: ") + string.Join(L("、", ", "), list) + L("。", "."), width, rightAligned: false, subdued: true);
		}
	}
}
