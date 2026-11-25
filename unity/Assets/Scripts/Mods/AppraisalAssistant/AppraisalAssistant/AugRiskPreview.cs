namespace AppraisalAssistant;

internal readonly struct AugRiskPreview
{
	internal readonly int Presence;

	internal readonly int AfterKill;

	internal readonly int AfterRelease;

	internal readonly bool ExtinctionOnKill;

	internal readonly bool OutbreakOnRelease;

	internal AugRiskPreview(int presence, int afterKill, int afterRelease, bool extinct, bool outbreak)
	{
		Presence = presence;
		AfterKill = afterKill;
		AfterRelease = afterRelease;
		ExtinctionOnKill = extinct;
		OutbreakOnRelease = outbreak;
	}
}
