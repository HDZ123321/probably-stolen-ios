namespace AppraisalAssistant;

internal sealed class AugReason
{
	internal readonly string Kind;

	internal readonly string Zh;

	internal readonly string En;

	internal readonly int Priority;

	internal AugReason(string kind, string zh, string en, int priority = 1)
	{
		Kind = kind;
		Zh = zh;
		En = en;
		Priority = priority;
	}
}
