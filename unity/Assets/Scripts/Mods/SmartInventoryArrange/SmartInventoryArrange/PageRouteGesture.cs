using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace SmartInventoryArrange;

internal sealed class PageRouteGesture
{
	internal sealed class Conflict : OperationCanceledException
	{
		internal Conflict(int tab, string field, object? expected, object? actual)
			: base($"page={tab}; field={field}; expected={expected}; actual={actual}")
		{
		}
	}

	internal static PageRouteGesture? Active;

	internal readonly int Frame = Time.frameCount;

	internal readonly SmartInsertRequest Request;

	internal readonly PageRouteTiming Timing;

	internal readonly bool UseNames = SettingsRuntime.ReferenceTabNames;

	internal readonly bool MakeRoom = SettingsRuntime.AutoInsert && SettingsRuntime.IncludeHiddenPages;

	internal readonly Dictionary<GameGridInventory, bool> Receiving = new Dictionary<GameGridInventory, bool>();

	internal readonly HashSet<GameItem> Intercepted = new HashSet<GameItem>();

	internal readonly List<(int Tab, char Layer)> ChangedPages = new List<(int, char)>();

	internal string[]? UsedCaptions;

	internal long AcceptedUnits;

	internal long DirectWorkNs;

	internal bool Posted;

	internal bool UndoSealed;

	internal bool NativeChanged;

	internal InsertInventorySnapshot[]? DirectAfter;

	private readonly CancellationTokenSource _stop = new CancellationTokenSource();

	internal CancellationToken StopToken => _stop.Token;

	private static bool CanClaim
	{
		get
		{
			if (Active == null && NativeInsertUndoCapture.Active == null && SettingsRuntime.RouteByContents && SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if ((gui == null || !gui.Model.IsOpen) && SmartInsertController.CanQueueRoute && StartupCompatibility.Available(CompatFeature.MakeRoom))
				{
					if (SettingsRuntime.FixedPlacement)
					{
						return !InputRecovery.Read().Alt;
					}
					return true;
				}
			}
			return false;
		}
	}

	internal void Stop()
	{
		_stop.Cancel();
	}

	private PageRouteGesture(SmartInsertRequest request, long timingStart)
	{
		Request = request with
		{
			ContentRoute = this
		};
		Timing = new PageRouteTiming(timingStart, request.ClosedScope.Facility ? "facility" : "B", request.ClosedScope.Pages.Length);
	}

	internal void Received(GameGridInventory grid, bool reflow)
	{
		Receiving[grid] = reflow || Receiving.GetValueOrDefault(grid);
	}

	private static ClosedInsertScope? Scope(GameItem owner, GameItem item)
	{
		bool facility = ClosedInsertScope.IsFacilityCandidate(owner);
		PixelWindow contentWindow = owner.contentWindow;
		if (((contentWindow != null) ? contentWindow.childElement : null) is MachineryPanelRow)
		{
			GameInventory parentInventory = item.parentInventory;
			GameGridInventory val = (GameGridInventory)(object)((parentInventory is GameGridInventory) ? parentInventory : null);
			if (val != null && ((GameItemFunc)item).slotPriorityFunc == null && item != owner && !item.MayTarget(owner) && !owner.MayStack(item) && owner.MayHaveValidInventorySlot(item) && OpenInventories.Contains(val, requireSortable: false))
			{
				ClosedInsertScope closedInsertScope = ClosedInsertScope.Capture(owner, null, facility);
				if (closedInsertScope == null || closedInsertScope.Pages.Length < 2 || !closedInsertScope.Current(requireReady: true))
				{
					return null;
				}
				return closedInsertScope;
			}
		}
		return null;
	}

	internal static bool CanDeferPreview(GameItem owner, GameItem item)
	{
		if (CanClaim)
		{
			return Scope(owner, item) != null;
		}
		return false;
	}

	internal static PageRouteGesture? Begin(GameItem? owner, IReadOnlyList<(GameItem Item, int Amount)> incoming)
	{
		if (owner == null || incoming.Count == 0 || incoming.Count > 256 || !CanClaim)
		{
			return null;
		}
		long timingStart = PageRouteTiming.Start();
		ClosedInsertScope closedInsertScope = Scope(owner, incoming[0].Item);
		if (closedInsertScope == null || incoming.Any<(GameItem, int)>(((GameItem Item, int Amount) x) => x.Amount <= 0 || ((GameItemFunc)x.Item).slotPriorityFunc != null || x.Item == owner || x.Item.MayTarget(owner) || owner.MayStack(x.Item) || !owner.MayHaveValidInventorySlot(x.Item)))
		{
			return null;
		}
		SmartInsertRequest smartInsertRequest = SmartInsertController.Capture(closedInsertScope.NativeOrder[0].Grid, incoming, closedInsertScope, selectPage: true);
		if (smartInsertRequest == null || smartInsertRequest.Items.Length != incoming.Count || smartInsertRequest.Items.Where((SmartInsertItem x, int i) => x.Amount != incoming[i].Amount).Any())
		{
			return null;
		}
		PageRouteGesture pageRouteGesture = new PageRouteGesture(SmartInsertController.PrepareContent(smartInsertRequest), timingStart);
		FacilityDropPreview.Clear();
		Active = pageRouteGesture;
		return pageRouteGesture;
	}

	internal static void End(PageRouteGesture? gesture, bool originalSucceeded)
	{
		if (gesture == null || gesture != Active)
		{
			return;
		}
		Active = null;
		if (!originalSucceeded || gesture.Intercepted.Count == 0)
		{
			gesture.Timing.Done(originalSucceeded ? "native-not-intercepted" : "native-error", gesture.Request.Work);
			return;
		}
		try
		{
			SmartInsertController.QueueContent(gesture.Request with
			{
				Items = gesture.Request.Items.Where((SmartInsertItem i) => gesture.Intercepted.Contains(i.Item)).ToArray()
			});
		}
		catch (Exception error)
		{
			gesture.Timing.Done("queue-failed", gesture.Request.Work);
			InputRecovery.PatchFault("storage-routing-queue", error);
		}
	}
}
