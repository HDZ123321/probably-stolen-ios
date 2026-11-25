using System;

namespace BetterCashier;

internal static class DeliverySingleBuy
{
	private static StoreClient paused;

	private static int depth;

	private static string logged;

	internal static StoreClient Current()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return null;
			}
			return instance.currentClientInstance.GetClientBlueprint();
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static bool IsCourier(StoreClient client)
	{
		if (client == null || string.IsNullOrEmpty(client.identifier))
		{
			return false;
		}
		if (client.identifier.StartsWith("courrier", StringComparison.OrdinalIgnoreCase))
		{
			return client.isRegularSellDisable;
		}
		return false;
	}

	internal static void Begin()
	{
		StoreClient val = Current();
		if (depth > 0)
		{
			if (paused == val)
			{
				depth++;
				return;
			}
			StoreClient val2 = paused;
			depth = 0;
			paused = null;
			if (val2 != null)
			{
				try
				{
					val2.isRegularSellDisable = true;
				}
				catch (Exception)
				{
				}
			}
		}
		if (IsCourier(val))
		{
			paused = val;
			val.isRegularSellDisable = false;
			depth = 1;
			if (!string.Equals(logged, val.identifier, StringComparison.Ordinal))
			{
				logged = val.identifier;
				ModLogger.Msg("送货单件购买: 临时开放 " + val.identifier);
			}
		}
	}

	internal static void End()
	{
		if (depth <= 0)
		{
			return;
		}
		depth--;
		if (depth > 0 || paused == null)
		{
			return;
		}
		StoreClient val = paused;
		try
		{
			val.isRegularSellDisable = true;
		}
		catch (Exception ex)
		{
			ModLogger.Error("送货单件购买: 还原旗标失败 " + ex);
		}
		finally
		{
			paused = null;
		}
	}
}
