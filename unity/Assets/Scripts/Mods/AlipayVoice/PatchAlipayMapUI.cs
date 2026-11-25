using HarmonyLib;

[HarmonyPatch(typeof(MapUIManager), "Update")]
internal static class PatchAlipayMapUI
{
	private static void Postfix()
	{
		AlipayVoiceMod.TickHotkey();
		AlipayVoiceMod.TickAudio();
	}
}
