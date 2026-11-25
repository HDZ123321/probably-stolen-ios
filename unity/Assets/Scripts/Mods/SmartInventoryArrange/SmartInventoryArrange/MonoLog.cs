namespace SmartInventoryArrange;

internal static class MonoLog
{
	internal static ModLog? Logger;

	internal static void Msg(string text)
	{
		ModLog? logger = Logger;
		if (logger != null)
		{
			logger.Log((object)text);
		}
	}

	internal static void Warning(string text)
	{
		ModLog? logger = Logger;
		if (logger != null)
		{
			logger.Warning((object)text);
		}
	}

	internal static void Error(string text)
	{
		ModLog? logger = Logger;
		if (logger != null)
		{
			logger.Error((object)text);
		}
	}
}
