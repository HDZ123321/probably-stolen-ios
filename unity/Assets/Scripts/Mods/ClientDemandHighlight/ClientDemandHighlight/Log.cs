using UnityEngine;

namespace ClientDemandHighlight;

public static class Log
{
	private static ModLog? _sink;

	private const string FallbackTag = "[客户需求高亮] ";

	internal static void Bind(ModManifest? manifest)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Expected O, but got Unknown
		try
		{
			if (manifest != null)
			{
				_sink = new ModLog(manifest);
			}
		}
		catch
		{
		}
	}

	public static void Msg(string text)
	{
		if (_sink != null)
		{
			_sink.Log((object)text);
		}
		else
		{
			Debug.Log((object)("[客户需求高亮] " + text));
		}
	}

	public static void Warn(string text)
	{
		if (_sink != null)
		{
			_sink.Warning((object)text);
		}
		else
		{
			Debug.LogWarning((object)("[客户需求高亮] " + text));
		}
	}

	public static void Error(string text)
	{
		if (_sink != null)
		{
			_sink.Error((object)text);
		}
		else
		{
			Debug.LogError((object)("[客户需求高亮] " + text));
		}
	}
}
