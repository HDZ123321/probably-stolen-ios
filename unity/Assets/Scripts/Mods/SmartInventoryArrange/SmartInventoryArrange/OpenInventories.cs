using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class OpenInventories
{
	internal sealed record Target(GameGridInventory Inventory, string WindowTitle, PixelWindow? Window = null, PixelElement? Root = null);

	internal static IReadOnlyList<Target> Snapshot(PixelWindow? onlyWindow = null, bool requireSortable = true)
	{
		NativeIdentity.AssertMainThread();
		List<Target> list = new List<Target>();
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		WindowsHandler current = WindowsHandler.current;
		if ((Object)(object)current == (Object)null)
		{
			return list;
		}
		PixelWindow[] array = current.visibleWindows.ToArray();
		HashSet<IntPtr> hashSet2 = new HashSet<IntPtr>();
		PixelWindow[] array2 = array;
		foreach (PixelWindow val in array2)
		{
			if ((onlyWindow != null && val != onlyWindow) || val == null || !hashSet2.Add(NativeIdentity.Of(val)))
			{
				continue;
			}
			try
			{
				if (!val.IsVisible() || (Object)(object)val.handler == (Object)null || !((Component)val.handler).gameObject.activeInHierarchy || val.childElement == null)
				{
					continue;
				}
				Stack<GraphNodeStorage> stack = new Stack<GraphNodeStorage>();
				HashSet<IntPtr> hashSet3 = new HashSet<IntPtr>();
				List<GraphNodeStorage> children = val.children;
				for (int num = children.Count - 1; num >= 0; num--)
				{
					if (children[num] != null)
					{
						stack.Push(children[num]);
					}
				}
				while (stack.Count > 0)
				{
					GraphNodeStorage val2 = stack.Pop();
					if (val2 == null || !hashSet3.Add(NativeIdentity.Of(val2)) || val2 is GameItem)
					{
						continue;
					}
					if (val2 is GameInventory)
					{
						GameGridInventory val3 = (GameGridInventory)(object)((val2 is GameGridInventory) ? val2 : null);
						if (val3 != null && (Object)(object)val3.handler != (Object)null && ((Component)val3.handler).gameObject.activeInHierarchy && (object)val3.handler.element == val3 && !HiddenByPanel(val3) && (!requireSortable || (InventorySortHelper.MaySort(val3) && InventorySortHelper.CanSort(val3))) && hashSet.Add(NativeIdentity.Of(val3)))
						{
							list.Add(new Target(val3, val.titleString ?? "", val, val.childElement));
						}
						continue;
					}
					List<GraphNodeStorage> children2 = val2.children;
					if (children2 == null)
					{
						continue;
					}
					for (int num2 = children2.Count - 1; num2 >= 0; num2--)
					{
						if (children2[num2] != null)
						{
							stack.Push(children2[num2]);
						}
					}
				}
				TreeNodeRender[] componentsInChildren = ((Component)val.handler).gameObject.GetComponentsInChildren<TreeNodeRender>(false);
				foreach (TreeNodeRender val4 in componentsInChildren)
				{
					if (!((Object)(object)val4 == (Object)null))
					{
						PixelElement element = val4.element;
						GameGridInventory val5 = (GameGridInventory)(object)((element is GameGridInventory) ? element : null);
						if (val5 != null && val4 == val5.handler && VisibleInventoryWindow(val5) == val && (Object)(object)val5.handler != (Object)null && ((Component)val5.handler).gameObject.activeInHierarchy && (!requireSortable || (InventorySortHelper.MaySort(val5) && InventorySortHelper.CanSort(val5))) && hashSet.Add(NativeIdentity.Of(val5)))
						{
							list.Add(new Target(val5, val.titleString ?? "", val, val.childElement));
						}
					}
				}
			}
			catch (Exception exception)
			{
				SortErrorRecord.External("enumeration-window-skipped", exception, warning: true);
			}
		}
		return list;
	}

	private static bool HiddenByPanel(GameGridInventory inventory)
	{
		TreeNodeRender val = inventory.handler;
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		while ((Object)(object)val != (Object)null && hashSet.Add(NativeIdentity.Of(val)))
		{
			PixelElement element = val.element;
			MachineryPanel val2 = (MachineryPanel)(object)((element is MachineryPanel) ? element : null);
			if (val2 != null && val2.isHidden)
			{
				return true;
			}
			if (val.window != null)
			{
				break;
			}
			val = val.parent;
		}
		return false;
	}

	internal static PixelWindow? VisibleInventoryWindow(GameGridInventory inventory)
	{
		TreeNodeRender val = inventory.handler;
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeInHierarchy)
		{
			return null;
		}
		while ((Object)(object)val != (Object)null && hashSet.Add(NativeIdentity.Of(val)))
		{
			PixelElement element = val.element;
			MachineryPanel val2 = (MachineryPanel)(object)((element is MachineryPanel) ? element : null);
			if (val2 != null && val2.isHidden)
			{
				return null;
			}
			if (val.window != null)
			{
				return val.window;
			}
			val = val.parent;
		}
		return null;
	}

	private static bool RenderedIn(GameGridInventory inventory, PixelWindow window, bool requireSortable = true)
	{
		if (window.IsVisible() && (Object)(object)window.handler != (Object)null && ((Component)window.handler).gameObject.activeInHierarchy && window.childElement != null && (Object)(object)inventory.handler != (Object)null && ((Component)inventory.handler).gameObject.activeInHierarchy && (object)inventory.handler.element == inventory && VisibleInventoryWindow(inventory) == window && ((Component)inventory.handler).gameObject.transform.IsChildOf(((Component)window.handler).gameObject.transform))
		{
			if (requireSortable)
			{
				if (InventorySortHelper.MaySort(inventory))
				{
					return InventorySortHelper.CanSort(inventory);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool Contains(GameGridInventory inventory, bool requireSortable = true)
	{
		NativeIdentity.AssertMainThread();
		PixelWindow window = VisibleInventoryWindow(inventory);
		WindowsHandler current = WindowsHandler.current;
		if (window != null && (Object)(object)current != (Object)null && current.visibleWindows.Any((PixelWindow w) => w == window) && RenderedIn(inventory, window, requireSortable))
		{
			return true;
		}
		return Snapshot(null, requireSortable).Any((Target t) => t.Inventory == inventory);
	}

	internal static bool Contains(Target target, bool requireSortable = true)
	{
		NativeIdentity.AssertMainThread();
		PixelWindow window = target.Window;
		WindowsHandler current = WindowsHandler.current;
		if (window == null || (Object)(object)current == (Object)null || !current.visibleWindows.Any((PixelWindow w) => w == window) || (target.Root != null && target.Root != window.childElement))
		{
			return false;
		}
		if (!RenderedIn(target.Inventory, window, requireSortable))
		{
			return Snapshot(window, requireSortable).Any((Target t) => t.Inventory == target.Inventory);
		}
		return true;
	}
}
