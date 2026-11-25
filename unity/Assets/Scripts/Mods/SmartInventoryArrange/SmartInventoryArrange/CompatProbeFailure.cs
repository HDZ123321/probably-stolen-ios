using System;

namespace SmartInventoryArrange;

internal sealed class CompatProbeFailure : Exception
{
	internal string Member { get; }

	internal CompatProbeSource SourceOfFailure { get; }

	internal CompatProbeFailure(string member, CompatProbeSource source, Exception error)
		: base(error.Message, error)
	{
		Member = member;
		SourceOfFailure = source;
	}
}
