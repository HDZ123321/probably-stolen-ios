using UnityEngine;

namespace DragActivate;

internal static class Diag
{
	private const string Prefix = "[DragActivate] ";

	internal static bool AutoOpenPanel = false;

	internal static float AutoOpenAt = 8f;

	internal static bool Verbose = false;

	internal static bool RunSelfTest = false;

	internal static void Log(string message)
	{
		Debug.Log((object)("[DragActivate] " + message));
	}
}
