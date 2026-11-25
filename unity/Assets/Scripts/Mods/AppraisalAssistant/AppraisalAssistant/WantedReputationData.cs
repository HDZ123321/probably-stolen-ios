namespace AppraisalAssistant;

internal readonly struct WantedReputationData
{
	internal readonly string FactionId;

	internal readonly string FactionName;

	internal readonly bool HasReputation;

	internal readonly WantedReputationPreview Preview;

	internal WantedReputationData(string factionId, string factionName, bool hasReputation, WantedReputationPreview preview)
	{
		FactionId = factionId ?? "";
		FactionName = factionName ?? "";
		HasReputation = hasReputation;
		Preview = preview;
	}
}
