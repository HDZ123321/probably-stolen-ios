using System.Collections.Generic;

namespace AppraisalAssistant;

internal sealed class AuthenticityDetail
{
	internal AuthenticityText Standard;

	internal readonly List<AuthenticityText> Reasons = new List<AuthenticityText>();
}
