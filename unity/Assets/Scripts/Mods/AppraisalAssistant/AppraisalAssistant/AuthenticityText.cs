namespace AppraisalAssistant;

internal sealed class AuthenticityText
{
	internal readonly string Zh;

	internal readonly string En;

	internal readonly bool Verified;

	internal AuthenticityText(string zh, string en, bool verified = true)
	{
		Zh = zh;
		En = en;
		Verified = verified;
	}
}
