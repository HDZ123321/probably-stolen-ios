using System;
using System.Globalization;

namespace ShutterEvents;

internal readonly struct InvestigationSummary
{
	internal bool HasData { get; }

	internal int EvidenceLevel { get; }

	internal int TotalAmount { get; }

	internal bool HasInvestigation
	{
		get
		{
			if (HasData && TotalAmount >= 100)
			{
				return EvidenceLevel >= 0;
			}
			return false;
		}
	}

	internal float ProgressFraction
	{
		get
		{
			if (!HasInvestigation)
			{
				return 0f;
			}
			return (float)Math.Max(0, Math.Min(100, EvidenceLevel)) / 100f;
		}
	}

	private InvestigationSummary(int evidenceLevel, int totalAmount)
	{
		HasData = true;
		EvidenceLevel = evidenceLevel;
		TotalAmount = totalAmount;
	}

	internal static InvestigationSummary Read(SecData data)
	{
		if (data == null || data.crimeAmount == null)
		{
			return default(InvestigationSummary);
		}
		return new InvestigationSummary(data.evidenceLevel, data.GetTotalCrimeValue());
	}

	internal string ProgressText()
	{
		if (!HasData)
		{
			return ModEntry.L("closed_unavailable");
		}
		if (!HasInvestigation)
		{
			return ModEntry.L("closed_no_investigation");
		}
		return EvidenceLevel.ToString(CultureInfo.InvariantCulture) + " / 100";
	}

	internal string AmountText()
	{
		if (!HasData)
		{
			return "--";
		}
		return ModEntry.L("closed_credits", TotalAmount.ToString("N0", CultureInfo.InvariantCulture));
	}
}
