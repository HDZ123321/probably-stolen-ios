using System;

namespace AppraisalAssistant;

internal static class WantedReputationCalculator
{
	internal const string FactionBlackMarket = "FACTION_BLACK_MARKET";

	internal const string FactionSecurity = "FACTION_SECURITY";

	internal static WantedReputationPreview Calculate(double currentExact, int clientPenalty, string factionId, bool upperLevelPetitionUnlocked, bool improvesFaction = false, bool degradesFaction = true, double gainMultiplier = 1.0, double lossMultiplier = 1.0, bool blabbermouth = false, bool sycophant = false)
	{
		double num = Clamp(currentExact);
		double num2 = (improvesFaction ? Math.Abs((double)clientPenalty) : (degradesFaction ? (0.0 - Math.Abs((double)clientPenalty)) : 0.0));
		if (num2 < 0.0)
		{
			num2 = ApplyNegativeMultiplier(num2, factionId, upperLevelPetitionUnlocked) * lossMultiplier;
		}
		else if (num2 > 0.0)
		{
			if (blabbermouth && (factionId == "FACTION_BLACK_MARKET" || factionId == "FACTION_REVOLUTION"))
			{
				num2 *= 0.5;
			}
			if (sycophant && factionId == "FACTION_UPPER_LEVEL")
			{
				num2 *= 1.25;
			}
			num2 *= gainMultiplier;
		}
		if (double.IsNaN(num2) || double.IsInfinity(num2))
		{
			throw new ArgumentOutOfRangeException("multipliers");
		}
		double num3 = Clamp(num + num2);
		int num4 = (int)num;
		int num5 = (int)num3;
		return new WantedReputationPreview(num4, num5, num5 - num4);
	}

	private static double ApplyNegativeMultiplier(double delta, string factionId, bool upperLevelPetitionUnlocked)
	{
		if (delta >= 0.0)
		{
			return delta;
		}
		if (string.Equals(factionId, "FACTION_BLACK_MARKET", StringComparison.Ordinal))
		{
			return delta * 2.0;
		}
		if (upperLevelPetitionUnlocked && string.Equals(factionId, "FACTION_SECURITY", StringComparison.Ordinal))
		{
			return delta * 2.0;
		}
		return delta;
	}

	private static double Clamp(double value)
	{
		if (double.IsNaN(value))
		{
			return 0.0;
		}
		if (value > 200.0)
		{
			return 200.0;
		}
		if (value < -200.0)
		{
			return -200.0;
		}
		return value;
	}
}
