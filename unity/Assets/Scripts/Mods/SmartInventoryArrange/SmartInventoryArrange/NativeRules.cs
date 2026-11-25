using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

internal static class NativeRules
{
	private static readonly MethodInfo Anchored = AccessTools.Method(typeof(InventorySortHelper), "IsAnchored", new Type[1] { typeof(GameItem) }, (Type[])null) ?? throw new MissingMethodException("InventorySortHelper.IsAnchored");

	internal static bool IsAnchored(GameItem item)
	{
		return (bool)Anchored.Invoke(null, new object[1] { item });
	}
}
