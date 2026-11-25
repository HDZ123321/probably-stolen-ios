using System;
using SmartInventoryArrange.Core;

namespace SiaTemplate63.Core;

internal static class TemplateAccounting
{
	[ThreadStatic]
	internal static GenerationWork? Active;

	internal static void Step(long ns)
	{
		Active?.Debit(WorkStage.Template, ns);
	}
}
