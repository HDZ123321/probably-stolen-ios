using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PurchaseStayCounter;

internal static class PscDiag
{
	internal static bool On = true;

	internal static void Log(string s)
	{
		if (!On)
		{
			return;
		}
		try
		{
			Debug.Log((object)("[留柜诊断] " + s));
		}
		catch
		{
		}
	}

	internal static string Id(GameItem it)
	{
		if (it == null)
		{
			return "<null>";
		}
		try
		{
			return it.identifier + "#" + RuntimeHelpers.GetHashCode(it) + "(x" + it.unitCount + ")";
		}
		catch
		{
			return "<err>";
		}
	}

	internal static string Front()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return "front=<no-emporium>";
			}
			GameGridInventory frontInvinvElement = instance.frontInvinvElement;
			if (frontInvinvElement == null)
			{
				return "front=<null-grid>";
			}
			int num = -1;
			try
			{
				List<GameItem> childItems = ((GameInventory)frontInvinvElement).childItems;
				if (childItems != null)
				{
					num = childItems.Count;
				}
			}
			catch
			{
			}
			bool flag = false;
			try
			{
				flag = frontInvinvElement.CanTakeAnything();
			}
			catch
			{
			}
			return "front=" + num + "件/canTake=" + (flag ? "T" : "F");
		}
		catch (Exception ex)
		{
			return "front=<err:" + ex.GetType().Name + ">";
		}
	}
}
