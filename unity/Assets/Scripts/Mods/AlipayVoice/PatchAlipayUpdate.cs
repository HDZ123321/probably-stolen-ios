using HarmonyLib;

[HarmonyPatch(typeof(EmporiumEntry), "Update")]
internal static class PatchAlipayUpdate
{
	private static void Postfix()
	{
		AlipayVoiceMod.Tick();
	}
}
