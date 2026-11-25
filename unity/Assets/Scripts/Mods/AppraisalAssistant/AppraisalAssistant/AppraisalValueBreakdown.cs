using System;
using System.Collections.Generic;

namespace AppraisalAssistant;

internal sealed class AppraisalValueBreakdown
{
	internal readonly List<AppraisalValueLine> Lines = new List<AppraisalValueLine>();

	internal readonly List<AppraisalValueLine> FixedDetails = new List<AppraisalValueLine>();

	internal int Subtotal;

	internal int Minimum;

	internal int Total;

	internal string FixedReasonZh;

	internal string FixedReasonEn;

	internal bool IsFixed => FixedReasonZh != null;

	internal bool MatchesNative(int nativeValue)
	{
		return Total == nativeValue;
	}

	internal void Add(string zh, string en, int amount, bool isBase = false, string noteZh = null, string noteEn = null)
	{
		Lines.Add(new AppraisalValueLine(zh, en, amount, isBase, noteZh, noteEn));
		Subtotal += amount;
	}

	internal void Finish(int minimum)
	{
		Minimum = minimum;
		Total = Math.Max(minimum, Subtotal);
	}

	internal static AppraisalValueBreakdown Fixed(int value, string zh, string en)
	{
		return new AppraisalValueBreakdown
		{
			Subtotal = value,
			Total = value,
			Minimum = value,
			FixedReasonZh = zh,
			FixedReasonEn = en
		};
	}
}
