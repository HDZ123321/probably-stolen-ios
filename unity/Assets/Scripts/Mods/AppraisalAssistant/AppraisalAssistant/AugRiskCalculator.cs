using System;

namespace AppraisalAssistant;

internal static class AugRiskCalculator
{
	internal static AugRiskPreview Calculate(int day, int presence, int nextSpawn, int introducedDay, int killDrop, int releaseRise, bool gameOverAtFullPresence, bool augMenace)
	{
		int num = (int)Math.Min(2147483647L, Math.Max(0L, (long)presence - (long)killDrop));
		int num2 = (int)Math.Min(2147483647L, Math.Max(-2147483648L, (long)presence + (long)releaseRise));
		int num3 = introducedDay + 50;
		bool flag = day < introducedDay + 1 || day < introducedDay + 6 || ((nextSpawn < 0) ? (day < num3) : (nextSpawn < num3));
		bool extinct = !augMenace && num <= 0 && (day >= num3 || !flag);
		bool outbreak = (gameOverAtFullPresence || augMenace) && num2 >= 100;
		return new AugRiskPreview(presence, num, num2, extinct, outbreak);
	}
}
