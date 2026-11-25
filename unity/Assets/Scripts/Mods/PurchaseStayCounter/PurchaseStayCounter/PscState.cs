using System;
using UnityEngine;

namespace PurchaseStayCounter;

internal static class PscState
{
	private static int _inPurchase;

	private static int _skipped;

	private static GameItem _boughtItem;

	public static bool InWindow => _inPurchase > 0;

	public static void Enter(GameItem item)
	{
		if (_inPurchase == 0)
		{
			_boughtItem = item;
		}
		_inPurchase++;
	}

	public static void Exit()
	{
		if (_inPurchase > 0)
		{
			_inPurchase--;
		}
		if (_inPurchase == 0)
		{
			_boughtItem = null;
		}
	}

	public static bool ShouldSkip(GameItem item)
	{
		if (_inPurchase <= 0)
		{
			return false;
		}
		if (!Core.IsOn())
		{
			return false;
		}
		if (IsOutside())
		{
			return false;
		}
		if (item == null || item != _boughtItem)
		{
			return false;
		}
		_skipped++;
		if (_skipped == 1)
		{
			Debug.Log((object)"[购买留柜] 拦截器已生效（货物留在柜台；此提示只出现一次）");
		}
		else if (_skipped % 20 == 0)
		{
			Debug.Log((object)("[购买留柜] 已累计跳过 " + _skipped + " 次自动收纳"));
		}
		return true;
	}

	private static bool IsOutside()
	{
		try
		{
			MapUIManager instance = MapUIManager.Instance;
			return (Object)(object)instance != (Object)null && instance.isOutside;
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[购买留柜] 读 isOutside 失败（按在店处理）：" + ex.Message));
			return false;
		}
	}
}
