using System;

public static class ModSteamGuard
{
	public const string HARMONY_ID = "dse.steamguard";

	public static int GuardedCount => 0;

	public static int BlockedCount => 0;

	public static void Install()
	{
		ModSteamAuth.Install();
	}

	public static void Verify()
	{
	}

	public static void Drain()
	{
	}
}
