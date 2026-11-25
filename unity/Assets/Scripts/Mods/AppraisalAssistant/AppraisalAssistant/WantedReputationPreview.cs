namespace AppraisalAssistant;

internal readonly struct WantedReputationPreview
{
	internal readonly int Current;

	internal readonly int AfterReport;

	internal readonly int Change;

	internal WantedReputationPreview(int current, int afterReport, int change)
	{
		Current = current;
		AfterReport = afterReport;
		Change = change;
	}
}
