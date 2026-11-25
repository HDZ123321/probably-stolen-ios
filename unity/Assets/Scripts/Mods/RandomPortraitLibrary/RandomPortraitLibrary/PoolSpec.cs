namespace RandomPortraitLibrary;

internal sealed class PoolSpec
{
	internal readonly string Prefix;

	internal readonly string TemplateKey;

	internal readonly string[] Keys;

	internal PoolSpec(string prefix, string templateKey, params string[] keys)
	{
		Prefix = prefix;
		TemplateKey = templateKey;
		Keys = keys;
	}
}
