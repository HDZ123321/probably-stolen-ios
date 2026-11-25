namespace SmartInventoryArrange;

internal sealed record CompatDiagnostic(CompatFeature Feature, CompatCause Cause, string GameVersion, string Member, string ExceptionType, string Detail, string Target, string Owners, string? HarmonyProvider);
