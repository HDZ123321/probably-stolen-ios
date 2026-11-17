using System;
using System.Runtime.CompilerServices;
using UnityEngine;

internal static class ModSteamAuth
{
	[ThreadStatic]
	private static bool issuing;

	internal static bool IsIssuing => issuing;

	internal static void Install()
	{
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static bool Request(string serverIdentity, Action<byte[]> onTicket)
	{
		string text = ModLoader.CallingModId();
		if (text == null)
		{
			UnityEngine.Debug.LogError("[ModSteamAuth] RequestSteamAuthTicket was called by code that belongs to no mod; refused.");
			return false;
		}
		LoadedMod loadedMod = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == text);
		string text2 = ((loadedMod != null) ? ModLoader.GetModLabel(loadedMod.Manifest) : text);
		if (loadedMod == null || !loadedMod.IsEnabled)
		{
			UnityEngine.Debug.LogError("[" + text2 + "] RequestSteamAuthTicket refused: the mod is not running.");
			return false;
		}
		if (loadedMod.Manifest.Capabilities == null || !loadedMod.Manifest.Capabilities.Contains("steam-auth"))
		{
			UnityEngine.Debug.LogError("[" + text2 + "] RequestSteamAuthTicket refused: the manifest does not declare <Capability>steam-auth</Capability>.");
			return false;
		}
		UnityEngine.Debug.LogWarning("[" + text2 + "] RequestSteamAuthTicket: Steam is not available on this platform, no ticket.");
		return false;
	}

	internal static void Update()
	{
	}

	internal static void Cancel()
	{
	}

	internal static void CancelFor(string modId)
	{
	}

	internal static void CancelAll()
	{
	}
}
