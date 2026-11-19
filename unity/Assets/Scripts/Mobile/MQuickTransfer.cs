using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Touch counterpart of the PC quick-move hotkeys.
///
/// The PC build lets the player hold Ctrl / Shift / Alt and click an item to send it
/// straight to one container without dragging it across the screen:
///
///   Ctrl  + click -> quick_move_inventory  (inventory <-> back room, the common case)
///   Shift + click -> quick_move_showcase   (put it on display)
///   Alt   + click -> quick_move_storage    (put it into storage)
///
/// A touch screen has no modifier keys, so the port exposes the same three actions in
/// two ways that do not need one:
///
///   - the item context menu (two-finger tap on an item) gains three extra entries,
///     which is the discoverable path;
///   - while an item is being dragged, a two-finger long press fires the inventory
///     variant, which is the fast path (see MGestureDriver).
///
/// The destination logic below is copied verbatim from the three PC handlers so that a
/// quick move lands in exactly the same place it would have on desktop. Those handlers
/// are driven by key edges we cannot produce, so this class re-implements only their
/// target selection and calls the same GraphUtils entry points they call.
/// </summary>
public static class MQuickTransfer
{
	public enum Mode
	{
		Inventory,
		Showcase,
		Storage
	}

	/// <summary>Last transfer outcome, kept for the UI probe log.</summary>
	public static string lastResult = "none";

	/// <summary>
	/// Localised button caption for the context menu. The three new entries are not in
	/// the shipped localization tables, so the label is picked from the active locale
	/// code here instead of adding keys to all thirteen tables.
	/// </summary>
	public static string Label(Mode mode)
	{
		bool zh = IsChinese();
		switch (mode)
		{
		case Mode.Inventory:
			return zh ? "送入背包" : "To bag";
		case Mode.Showcase:
			return zh ? "放上展柜" : "To display";
		default:
			return zh ? "收进仓库" : "To storage";
		}
	}

	private static bool IsChinese()
	{
		Locale locale = LocalizationSettings.SelectedLocale;
		if (locale == null)
		{
			return false;
		}
		string code = locale.Identifier.Code;
		return code != null && code.StartsWith("zh", System.StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>True when the item can be moved at all; used to grey out the menu entries.</summary>
	public static bool MayTransfer(GameItem item)
	{
		return item != null && item.MayRemove();
	}

	/// <summary>
	/// Transfers whatever sits under the pointer. Called by the drag long-press gesture,
	/// where the dragged item follows the finger and is therefore the raycast hit.
	/// </summary>
	public static bool Transfer(Mode mode)
	{
		GameItemElement element = RenderHandler.RaycastElement<GameItemElement>(MInput.mousePosition);
		if (element == null)
		{
			lastResult = mode + ":no-item";
			return false;
		}
		return Transfer(element, mode);
	}

	public static bool Transfer(GameItem item, Mode mode)
	{
		if (item == null)
		{
			lastResult = mode + ":no-item";
			return false;
		}
		GameItemElement element = item as GameItemElement;
		if (element == null)
		{
			element = RenderHandler.RaycastElement<GameItemElement>(MInput.mousePosition);
		}
		if (element == null)
		{
			lastResult = mode + ":no-element";
			return false;
		}
		if (!element.MayRemove())
		{
			lastResult = mode + ":locked";
			return false;
		}
		EmporiumEntry entry = EmporiumEntry.Instance;
		if (entry == null)
		{
			lastResult = mode + ":no-store";
			return false;
		}
		PixelWindow parentWindow = element.handler.FindParentWindow();
		if (parentWindow == null)
		{
			lastResult = mode + ":no-window";
			return false;
		}
		AudioManager.Instance.TryPlayOne(element.soundDragStart, element.soundDragEnd);
		bool moved;
		switch (mode)
		{
		case Mode.Inventory:
			moved = MoveToInventory(entry, element, parentWindow);
			break;
		case Mode.Showcase:
			moved = MoveToShowcase(entry, element, parentWindow);
			break;
		default:
			moved = MoveToStorage(entry, element, parentWindow);
			break;
		}
		lastResult = mode + (moved ? ":ok" : ":no-target");
		string windowName = parentWindow.handler != null ? parentWindow.handler.gameObject.name : "?";
		Debug.Log("[MQuickTransfer] " + lastResult + " item=" + element.identifier + " from=" + windowName);
		return moved;
	}

	/// <summary>Ctrl + click on desktop.</summary>
	private static bool MoveToInventory(EmporiumEntry entry, GameItemElement item, PixelWindow parentWindow)
	{
		if (item.IsTag(GameCharacterItem.TAG_NOT_PURCHASED))
		{
			return MoveToSiblingInventory(item, parentWindow);
		}
		if (CanInsertToActiveContainer(parentWindow, item, entry.invWindow))
		{
			return MoveToActiveContainer(item, parentWindow);
		}
		if (entry.invWindow == parentWindow)
		{
			return Accepted(entry.backInvWindow, item);
		}
		if (entry.backInvWindow == parentWindow)
		{
			if (GeneralHelper.IsItemOwned(item))
			{
				return Accepted(MapUIManager.Instance.isOutside ? entry.afterhourWindow : entry.invWindow, item);
			}
			return Accepted(entry.frontInvWindow, item);
		}
		if (entry.frontInvWindow == parentWindow)
		{
			if (GeneralHelper.IsItemOwned(item))
			{
				return Accepted(MapUIManager.Instance.isOutside ? entry.afterhourWindow : entry.invWindow, item);
			}
			return Accepted(entry.backInvWindow, item);
		}
		if (entry.showcaseWindow == parentWindow)
		{
			return Accepted(entry.invWindow, item);
		}
		if (entry.afterhourWindow == parentWindow)
		{
			if (entry.backInvWindow != null && entry.backInvWindow.IsVisible())
			{
				return Accepted(entry.backInvWindow, item);
			}
			return false;
		}
		if (!MapUIManager.Instance.isOutside)
		{
			return Accepted(entry.invWindow, item);
		}
		return Accepted(entry.afterhourWindow, item);
	}

	/// <summary>Shift + click on desktop.</summary>
	private static bool MoveToShowcase(EmporiumEntry entry, GameItemElement item, PixelWindow parentWindow)
	{
		if (item.IsTag(GameCharacterItem.TAG_NOT_PURCHASED))
		{
			return MoveToSiblingInventory(item, parentWindow);
		}
		if (entry.invWindow == parentWindow)
		{
			return Accepted(entry.showcaseWindow, item);
		}
		if (entry.backInvWindow == parentWindow)
		{
			if (GeneralHelper.IsItemOwned(item) && !MapUIManager.Instance.isOutside)
			{
				return Accepted(entry.showcaseWindow, item);
			}
			return false;
		}
		if (entry.frontInvWindow == parentWindow)
		{
			if (GeneralHelper.IsItemOwned(item) && !MapUIManager.Instance.isOutside)
			{
				return Accepted(entry.showcaseWindow, item);
			}
			return false;
		}
		if (CanInsertToActiveContainer(parentWindow, item, entry.showcaseWindow))
		{
			return MoveToActiveContainer(item, parentWindow);
		}
		if (entry.afterhourWindow != parentWindow && GeneralHelper.IsItemOwned(item) && !MapUIManager.Instance.isOutside)
		{
			return Accepted(entry.showcaseWindow, item);
		}
		return false;
	}

	/// <summary>Alt + click on desktop.</summary>
	private static bool MoveToStorage(EmporiumEntry entry, GameItemElement item, PixelWindow parentWindow)
	{
		if (item.IsTag(GameCharacterItem.TAG_NOT_PURCHASED))
		{
			return MoveToSiblingInventory(item, parentWindow);
		}
		if (entry.invWindow == parentWindow)
		{
			return Accepted(entry.backInvinvElement, item);
		}
		if (CanInsertToActiveContainer(parentWindow, item, entry.backInvWindow) && GeneralHelper.IsItemOwned(item) && !MapUIManager.Instance.isOutside)
		{
			return MoveToActiveContainer(item, parentWindow);
		}
		if (entry.frontInvWindow == parentWindow)
		{
			return Accepted(entry.backInvinvElement, item);
		}
		if (entry.showcaseWindow == parentWindow)
		{
			return Accepted(entry.backInvinvElement, item);
		}
		if (entry.afterhourWindow == parentWindow && entry.backInvWindow != null && entry.backInvWindow.IsVisible())
		{
			return Accepted(entry.backInvinvElement, item);
		}
		if (!MapUIManager.Instance.isOutside)
		{
			return Accepted(entry.backInvinvElement, item);
		}
		return false;
	}

	/// <summary>
	/// Null-safe copy of GraphUtils.CanInsertToActiveContainer. The original dereferences
	/// the FindLast result before testing it, so it throws a NullReferenceException on the
	/// perfectly ordinary case of "no other window has room for this item"; the three PC
	/// handlers never hit that because their hotkey path only reaches this branch while a
	/// compatible window happens to be open. Touch has no such precondition, so the check
	/// has to be honest about failing.
	/// </summary>
	private static bool CanInsertToActiveContainer(PixelWindow parentWindow, GameItem item, PixelWindow compareWindow)
	{
		if (parentWindow == null || compareWindow == null || compareWindow != parentWindow)
		{
			return false;
		}
		if (WindowsHandler.current == null || StoreUIManager.Instance == null)
		{
			return false;
		}
		PixelWindow target = WindowsHandler.current.visibleWindows.FindLast((PixelWindow w) => w != null && w != parentWindow && (w.TryFindOneValidInventorySlot(item)?.IsValid() ?? false));
		return target != null && target.canMove && !StoreUIManager.Instance.IsInnateWindow(target);
	}

	/// <summary>
	/// GraphUtils.TryAcceptOnce reports how many units could NOT be accepted, so a
	/// fully accepted item returns 0. The PC handlers ignore the return value entirely,
	/// which makes it easy to read the wrong way round; every target branch here has to
	/// test for 0 rather than for a positive number.
	/// </summary>
	private static bool Accepted(GraphNodeStorage node, GameItem item)
	{
		if (node == null || item == null)
		{
			return false;
		}
		return GraphUtils.TryAcceptOnce(node, item) == 0;
	}

	/// <summary>
	/// Items the player has not bought yet belong to a customer: move them to any other
	/// inventory inside the same window instead of to the shop containers.
	/// </summary>
	private static bool MoveToSiblingInventory(GameItemElement item, PixelWindow parentWindow)
	{
		if (parentWindow == null)
		{
			return false;
		}
		foreach (GameInventory inventory in GraphUtils.FindChildrenType<GameInventory>(parentWindow))
		{
			if (inventory != item.parentInventory && inventory.TryFindOneValidInventorySlot(item) != null)
			{
				return Accepted(inventory, item);
			}
		}
		return false;
	}

	/// <summary>Falls back to the topmost other window that has room for the item.</summary>
	private static bool MoveToActiveContainer(GameItemElement item, PixelWindow parentWindow)
	{
		if (WindowsHandler.current == null)
		{
			return false;
		}
		PixelWindow target = WindowsHandler.current.visibleWindows.FindLast((PixelWindow w) => w != null && w != parentWindow && (w.TryFindOneValidInventorySlot(item)?.IsValid() ?? false));
		if (target == null)
		{
			return false;
		}
		GraphUtils.InsertToActiveContainer(target, item);
		return true;
	}
}
