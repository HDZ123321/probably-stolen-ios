using System;
using UnityEngine;

namespace BetterCashier;

internal static class ModLogger
{
	private const string ModId = "better-cashier";

	private const string DebugMarker = "debug.txt";

	private static ModLog log;

	private static bool verboseChecked;

	private static bool verbose;

	internal static bool Verbose
	{
		get
		{
			if (!verboseChecked)
			{
				verboseChecked = true;
				try
				{
					verbose = !string.IsNullOrEmpty(ModHelper.ReadModDataFileText("better-cashier", "debug.txt"));
				}
				catch (Exception)
				{
					verbose = false;
				}
			}
			return verbose;
		}
	}

	public static void Init(ModLog instance)
	{
		log = instance;
	}

	public static void Msg(string msg)
	{
		if (Verbose)
		{
			if (log != null)
			{
				log.Log((object)msg);
			}
			else
			{
				Debug.Log((object)("[BetterCashier] " + msg));
			}
		}
	}

	public static void Warning(string msg)
	{
		if (log != null)
		{
			log.Warning((object)msg);
		}
		else
		{
			Debug.LogWarning((object)("[BetterCashier] " + msg));
		}
	}

	public static void Error(string msg)
	{
		if (log != null)
		{
			log.Error((object)msg);
		}
		else
		{
			Debug.LogError((object)("[BetterCashier] " + msg));
		}
	}
}
