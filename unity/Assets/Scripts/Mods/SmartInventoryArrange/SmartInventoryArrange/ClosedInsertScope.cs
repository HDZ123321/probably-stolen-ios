using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SmartInventoryArrange.Core;
using UnityEngine;

namespace SmartInventoryArrange;

internal sealed class ClosedInsertScope
{
	internal sealed record Page(GameGridInventory Grid, int Tab);

	private static readonly FieldInfo? InsideBorder = AccessTools.Field(typeof(GameGridInventory), "insideBorder");

	private readonly GameInventory _ownerParent;

	private readonly string _ownerPose;

	private readonly PixelElement _root;

	private readonly bool _visible;

	private readonly int _selected;

	internal GameItem Owner { get; }

	internal PixelWindow Window { get; }

	internal Page[] Pages { get; }

	internal Page[] NativeOrder { get; }

	internal bool Specified { get; }

	internal bool Facility { get; }

	private static bool Ready(GameGridInventory grid)
	{
		if ((Object)(object)grid.handler != (Object)null && (object)grid.handler.element == grid)
		{
			return InsideBorder?.GetValue(grid) != null;
		}
		return false;
	}

	private ClosedInsertScope(GameItem owner, GameInventory parent, PixelWindow window, PixelElement root, Page[] pages, int selected, GameGridInventory? exact, bool facility)
	{
		Owner = owner;
		_ownerParent = parent;
		Window = window;
		_root = root;
		Pages = pages;
		_selected = selected;
		_ownerPose = UndoInventory.Geometry(owner.modifiedShape);
		_visible = window.IsVisible();
		Specified = exact != null;
		Facility = facility;
		NativeOrder = ((exact != null) ? pages.Where((Page p) => p.Grid == exact).ToArray() : (from i in ClosedInsertSelection.NativeTabOrder(pages.Length, selected)
			select pages[i]).ToArray());
	}

	internal static ClosedInsertScope? Capture(GameItem owner, GameGridInventory? exact = null, bool facility = false)
	{
		NativeIdentity.AssertMainThread();
		GameInventory parentInventory = owner.parentInventory;
		if (parentInventory != null)
		{
			PixelWindow contentWindow = owner.contentWindow;
			if (contentWindow != null)
			{
				PixelElement childElement = contentWindow.childElement;
				if (childElement != null && GeneralHelper.MayPlayerInsertInto(owner))
				{
					if (facility && (exact != null || !IsFacilityCandidate(owner) || owner.examineWindow != null || contentWindow.IsVisible()))
					{
						return null;
					}
					if (!FindPages(childElement, exact != null, facility, out Page[] pages, out int selected))
					{
						return null;
					}
					if (exact != null)
					{
						if (!pages.Any((Page x) => x.Grid == exact) || OpenInventories.Contains(exact, requireSortable: false))
						{
							return null;
						}
						if (!Legal(owner, exact))
						{
							return null;
						}
					}
					else if (pages.All((Page x) => OpenInventories.Contains(x.Grid, requireSortable: false)) || pages.Any((Page x) => !Legal(owner, x.Grid)))
					{
						return null;
					}
					return new ClosedInsertScope(owner, parentInventory, contentWindow, childElement, pages, selected, exact, facility);
				}
			}
		}
		return null;
	}

	internal bool Owns(GameGridInventory grid)
	{
		if (Owner.parentInventory != _ownerParent || Owner.contentWindow != Window || Window.childElement != _root || !FindPages(_root, Specified, Facility, out Page[] pages, out int _) || !NativeOrder.Any((Page p) => p.Grid == grid) || !pages.Any((Page p) => p.Grid == grid))
		{
			return false;
		}
		if (Legal(Owner, grid))
		{
			return Ready(grid);
		}
		return false;
	}

	internal bool Current(bool requireReady = false)
	{
		NativeIdentity.AssertMainThread();
		if (Owner.parentInventory != _ownerParent || Owner.contentWindow != Window || Window.childElement != _root || Window.IsVisible() != _visible || UndoInventory.Geometry(Owner.modifiedShape) != _ownerPose || !GeneralHelper.MayPlayerInsertInto(Owner))
		{
			return false;
		}
		if ((Facility && (!IsFacilityCandidate(Owner) || Owner.examineWindow != null)) || !FindPages(_root, Specified, Facility, out Page[] pages, out int selected) || selected != _selected || pages.Length != Pages.Length)
		{
			return false;
		}
		for (int i = 0; i < pages.Length; i++)
		{
			if (Pages[i].Grid != pages[i].Grid)
			{
				return false;
			}
		}
		Page[] nativeOrder = NativeOrder;
		foreach (Page page in nativeOrder)
		{
			if (!Legal(Owner, page.Grid) || (requireReady && !Ready(page.Grid)))
			{
				return false;
			}
		}
		return true;
	}

	private static bool Legal(GameItem owner, GameGridInventory grid)
	{
		if (((GameInventory)grid).GetParentItem() == owner && BatchInventoryPolicy.Allows(grid))
		{
			return GeneralHelper.MayPlayerInsertInto((GameInventory)(object)grid);
		}
		return false;
	}

	internal static bool IsFacilityCandidate(GameItem owner)
	{
		List<string> itemTypes = owner.itemTypes;
		if (itemTypes != null && itemTypes.Contains("STORAGE"))
		{
			PixelWindow contentWindow = owner.contentWindow;
			PixelElement obj = ((contentWindow != null) ? contentWindow.childElement : null);
			return ((obj is MachineryPanelRow) ? (MachineryPanelRow)obj : null)?.searchUsingPriority ?? false;
		}
		return false;
	}

	internal static bool CanDeferFacilityPreview(GameItem owner)
	{
		if (IsFacilityCandidate(owner) && owner.parentInventory != null && owner.examineWindow == null)
		{
			PixelWindow contentWindow = owner.contentWindow;
			if (contentWindow != null && !contentWindow.IsVisible() && FindPages(contentWindow.childElement, specified: false, facility: true, out Page[] pages, out int _))
			{
				return pages.All((Page p) => ((GameInventory)p.Grid).GetParentItem() == owner && Ready(p.Grid) && BatchInventoryPolicy.Allows(p.Grid));
			}
		}
		return false;
	}

	private static bool FindPages(PixelElement? root, bool specified, bool facility, out Page[] pages, out int selected)
	{
		pages = Array.Empty<Page>();
		selected = -1;
		GameGridInventory val = (GameGridInventory)(object)((root is GameGridInventory) ? root : null);
		if (val != null)
		{
			pages = new Page[1]
			{
				new Page(val, 1)
			};
			selected = 0;
			return true;
		}
		MachineryPanelRow val2 = (MachineryPanelRow)(object)((root is MachineryPanelRow) ? root : null);
		if (val2 != null && (specified || val2.searchUsingPriority == facility))
		{
			MachineryPanel panel = val2.GetPanel("storage");
			PixelElement obj = ((panel != null) ? panel.content : null);
			MachineryTabs val3 = (MachineryTabs)(object)((obj is MachineryTabs) ? obj : null);
			if (val3 != null)
			{
				if (facility && ((object)val2).GetType() != typeof(MachineryPanelRow))
				{
					return false;
				}
				List<Page> result = new List<Page>(val3.count);
				HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
				for (int i = 0; i < val3.count; i++)
				{
					GameInventory tabInventory = val3.GetTabInventory(i);
					GameGridInventory val4 = (GameGridInventory)(object)((tabInventory is GameGridInventory) ? tabInventory : null);
					if (val4 == null || !hashSet.Add(NativeIdentity.Of(val4)) || (facility && (((object)val4).GetType() != typeof(GameGridInventory) || ((GameInventoryFunc)val4).slotPriorityFunc != null)))
					{
						return false;
					}
					result.Add(new Page(val4, i + 1));
				}
				if (facility)
				{
					List<GraphNodeStorage> children = val2.children;
					if (children.Count != result.Count || children.Where((GraphNodeStorage node, int index) => (object)node != result[index].Grid).Any())
					{
						return false;
					}
				}
				pages = result.ToArray();
				selected = val3.selected;
				return pages.Length != 0;
			}
		}
		return false;
	}
}
