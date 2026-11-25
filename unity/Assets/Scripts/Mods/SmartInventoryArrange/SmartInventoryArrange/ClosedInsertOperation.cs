using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class ClosedInsertOperation
{
	private sealed class Page
	{
		internal readonly ClosedInsertScope.Page Target;

		internal readonly GameItem[] Residents;

		internal readonly Dictionary<string, GameItem[]> ByType;

		internal readonly InsertWork.Page Prelude;

		internal readonly string Signature;

		internal readonly string FailureInputs;

		internal readonly bool[,] Free;

		internal readonly bool[,] CanMove;

		internal readonly int X;

		internal readonly int Y;

		internal readonly int W;

		internal readonly int H;

		internal readonly int Usable;

		private readonly Dictionary<GameItem, string>? _routingPoses;

		internal InventoryTransaction.LightInsertPage? Light;

		internal readonly List<Landing> Direct = new List<Landing>();

		internal Page(ClosedInsertScope.Page page, bool keep, InsertWork work, int incoming)
		{
			Target = page;
			GameGridInventory grid = page.Grid;
			GridShape inventoryShape = grid.inventoryShape;
			X = inventoryShape.minX;
			Y = inventoryShape.minY;
			W = inventoryShape.width;
			H = inventoryShape.height;
			Residents = ((GameInventory)grid).childItems.ToArray();
			ByType = Residents.GroupBy<GameItem, string>((GameItem x) => x.identifier, StringComparer.Ordinal).ToDictionary<IGrouping<string, GameItem>, string, GameItem[]>((IGrouping<string, GameItem> x) => x.Key, (IGrouping<string, GameItem> x) => x.ToArray(), StringComparer.Ordinal);
			Prelude = work.For((long)W * (long)H, Residents.Length + incoming, 0L);
			Free = new bool[W, H];
			CanMove = new bool[W, H];
			for (int num = 0; num < H; num++)
			{
				for (int num2 = 0; num2 < W; num2++)
				{
					Free[num2, num] = (CanMove[num2, num] = inventoryShape.Get(num2 + X, num + Y) == 0);
				}
			}
			Usable = InsertBudgetTable.Usable(Free);
			InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
			GameItem[] residents = Residents;
			foreach (GameItem val in residents)
			{
				GridShape modifiedShape = val.modifiedShape;
				bool flag = Stays(val, keep);
				AddFailureInput(insertFailureFingerprint, val, flag);
				int num4 = modifiedShape.minX - X;
				int num5 = modifiedShape.minY - Y;
				int globalWidth = modifiedShape.globalWidth;
				int globalHeight = modifiedShape.globalHeight;
				for (int num6 = 0; num6 < globalHeight; num6++)
				{
					for (int num7 = 0; num7 < globalWidth; num7++)
					{
						if (modifiedShape.Get(num7 + num4 + X, num6 + num5 + Y) != 0)
						{
							if (num7 + num4 < 0 || num6 + num5 < 0 || num7 + num4 >= W || num6 + num5 >= H || !Free[num7 + num4, num6 + num5])
							{
								throw new InvalidOperationException("Invalid native occupancy during closed-page filtering.");
							}
							Free[num7 + num4, num6 + num5] = false;
							if (flag)
							{
								CanMove[num7 + num4, num6 + num5] = false;
							}
						}
					}
				}
			}
			Signature = Fingerprint();
			FailureInputs = insertFailureFingerprint.Finish();
		}

		internal Page(ClosedInsertScope.Page page, InsertWork work, int incoming)
		{
			Target = page;
			GridShape inventoryShape = page.Grid.inventoryShape;
			X = inventoryShape.minX;
			Y = inventoryShape.minY;
			W = inventoryShape.width;
			H = inventoryShape.height;
			Signature = UndoInventory.Geometry(inventoryShape);
			FailureInputs = "";
			Residents = ((GameInventory)page.Grid).childItems.ToArray();
			ByType = Residents.GroupBy<GameItem, string>((GameItem x) => x.identifier, StringComparer.Ordinal).ToDictionary<IGrouping<string, GameItem>, string, GameItem[]>((IGrouping<string, GameItem> g) => g.Key, (IGrouping<string, GameItem> g) => g.ToArray(), StringComparer.Ordinal);
			Prelude = work.For((long)W * (long)H, Residents.Length + incoming, 0L);
			Free = new bool[W, H];
			CanMove = Free;
			for (int num = 0; num < H; num++)
			{
				for (int num2 = 0; num2 < W; num2++)
				{
					Free[num2, num] = inventoryShape.Get(num2 + X, num + Y) == 0;
				}
			}
			Usable = InsertBudgetTable.Usable(Free);
			_routingPoses = new Dictionary<GameItem, string>(Residents.Length);
		}

		internal IEnumerable<int> ReadRoutingGeometry()
		{
			GameItem[] residents = Residents;
			foreach (GameItem val in residents)
			{
				GridShape modifiedShape = val.modifiedShape;
				string text = UndoInventory.Geometry(modifiedShape);
				_routingPoses.Add(val, text);
				int num = modifiedShape.minX - X;
				int num2 = modifiedShape.minY - Y;
				int globalWidth = modifiedShape.globalWidth;
				int globalHeight = modifiedShape.globalHeight;
				for (int j = 0; j < globalHeight; j++)
				{
					for (int k = 0; k < globalWidth; k++)
					{
						if (modifiedShape.Get(k + num + X, j + num2 + Y) != 0)
						{
							if (k + num < 0 || j + num2 < 0 || k + num >= W || j + num2 >= H || !Free[k + num, j + num2])
							{
								throw new PageRouteGesture.Conflict(Target.Tab, "occupancy", "non-overlapping native geometry", text);
							}
							Free[k + num, j + num2] = false;
						}
					}
				}
				yield return 0;
			}
		}

		private string Fingerprint()
		{
			GameGridInventory grid = Target.Grid;
			return UndoInventory.Geometry(grid.inventoryShape) + "|" + string.Join("|", ((GameInventory)grid).childItems.Select((GameItem i) => $"{NativeIdentity.Of(i)}:{i.unitCount}:{UndoInventory.Geometry(i.modifiedShape)}"));
		}

		private static bool Stays(GameItem item, bool keep)
		{
			if (!NativeRules.IsAnchored(item) && item.MayRemove())
			{
				if (keep)
				{
					return FixedRules.PreserveGeometry(item);
				}
				return false;
			}
			return true;
		}

		private static void AddFailureInput(InsertFailureFingerprint content, GameItem item, bool stays)
		{
			content.Add(NativeIdentity.Of(item).ToInt64());
			content.Add(stays);
			content.AddStrings(InstanceOrderNative.ReadTypeArray(item));
		}

		internal string FailureGeometry(bool keep)
		{
			InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
			foreach (GameItem childItem in ((GameInventory)Target.Grid).childItems)
			{
				AddFailureInput(insertFailureFingerprint, childItem, Stays(childItem, keep));
			}
			return insertFailureFingerprint.Finish();
		}

		internal void AssertCurrent()
		{
			if (_routingPoses == null)
			{
				if (Fingerprint() != Signature)
				{
					throw new OperationCanceledException("Closed-page fingerprint changed before commit.");
				}
				Light?.AssertCurrent();
				return;
			}
			GameGridInventory grid = Target.Grid;
			string text = UndoInventory.Geometry(grid.inventoryShape);
			if (text != Signature)
			{
				throw new PageRouteGesture.Conflict(Target.Tab, "grid-geometry", Signature, text);
			}
			List<GameItem> childItems = ((GameInventory)grid).childItems;
			if (childItems.Count != _routingPoses.Count)
			{
				throw new PageRouteGesture.Conflict(Target.Tab, "geometry-membership-count", _routingPoses.Count, childItems.Count);
			}
			foreach (GameItem item in childItems)
			{
				string text2 = UndoInventory.Geometry(item.modifiedShape);
				if (!_routingPoses.TryGetValue(item, out string value) || text2 != value)
				{
					throw new PageRouteGesture.Conflict(Target.Tab, "pose (" + item.uniqueId + ")", value ?? "not a resident", text2);
				}
			}
		}
	}

	private sealed record Incoming(SmartInsertItem Item, LayoutItem Model, int Units);

	private sealed record Landing(Page Page, Incoming Incoming, int Units, Placement? Pose, GameItem? Receiver);

	private sealed record Choice(Page Page, InsertPlan Plan, Incoming[] Accepted, int Rank, InventoryTransaction? Full, string? ExpandedKey = null)
	{
		internal int Units => Accepted.Sum((Incoming i) => i.Units);

		internal int ActualMoved
		{
			get
			{
				Dictionary<string, Placement> byId = Plan.Placements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
				return Page.Light.Originals.Count((Placement o) => byId.TryGetValue(o.StableId, out var value) && (value.X != o.X || value.Y != o.Y || value.GameOrientation != o.GameOrientation || value.Mask.Signature != o.Mask.Signature));
			}
		}
	}

	private sealed class ContentTab
	{
		internal readonly ClosedInsertScope.Page Target;

		private readonly Dictionary<GameItem, (string Id, int UniqueId, int Units, int Area, string[] Tags)> _items = new Dictionary<GameItem, (string, int, int, int, string[])>();

		internal PageContentIndex Index { get; private set; } = new PageContentIndex();

		internal ContentTab(ClosedInsertScope.Page target)
		{
			Target = target;
		}

		internal IEnumerable<int> Read(bool reset)
		{
			if (reset)
			{
				Index = new PageContentIndex();
				_items.Clear();
			}
			GameGridInventory grid = Target.Grid;
			foreach (GameItem childItem in ((GameInventory)grid).childItems)
			{
				if ((object)childItem.parentInventory != grid)
				{
					throw new PageRouteGesture.Conflict(Target.Tab, "parent", "this page", NativeIdentity.Of(childItem.parentInventory));
				}
				int num = Area(childItem);
				string[] array = InstanceOrderNative.ReadTypeArray(childItem);
				Index.Add(childItem.identifier, childItem.unitCount, num, array);
				_items.Add(childItem, (childItem.identifier, childItem.uniqueId, childItem.unitCount, num, array));
				yield return 0;
			}
		}

		internal void AssertCurrent()
		{
			GameGridInventory grid = Target.Grid;
			List<GameItem> childItems = ((GameInventory)grid).childItems;
			if (childItems.Count != _items.Count)
			{
				Reject("membership-count", _items.Count, childItems.Count);
			}
			HashSet<GameItem> hashSet = new HashSet<GameItem>();
			foreach (GameItem item in childItems)
			{
				if (!_items.TryGetValue(item, out (string, int, int, int, string[]) value) || !hashSet.Add(item))
				{
					Reject("membership", string.Join("/", _items.Keys.Select((GameItem i) => i.uniqueId)), item.uniqueId);
				}
				if ((object)item.parentInventory != grid)
				{
					Reject("parent", NativeIdentity.Of(grid), NativeIdentity.Of(item.parentInventory));
				}
				if (value.Item1 != item.identifier)
				{
					Reject("identifier", value.Item1, item.identifier);
				}
				if (value.Item2 != item.uniqueId)
				{
					Reject("uniqueId", value.Item2, item.uniqueId);
				}
				if (value.Item3 != item.unitCount)
				{
					Reject("quantity (" + value.Item2 + ")", value.Item3, item.unitCount);
				}
				int num = Area(item);
				if (value.Item4 != num)
				{
					Reject("area (" + value.Item2 + ")", value.Item4, num);
				}
				List<string> itemTypes = item.itemTypes;
				if (value.Item5.Length != (itemTypes?.Count ?? 0))
				{
					Reject("category-count (" + value.Item2 + ")", value.Item5.Length, itemTypes?.Count ?? 0);
				}
				for (int num2 = 0; num2 < value.Item5.Length; num2++)
				{
					if (value.Item5[num2] != itemTypes[num2])
					{
						Reject("category (" + value.Item2 + ")", value.Item5[num2], itemTypes[num2]);
					}
				}
			}
			void Reject(string field, object? expected, object? actual)
			{
				throw new PageRouteGesture.Conflict(Target.Tab, field, expected, actual);
			}
		}
	}

	private readonly SmartInsertRequest _request;

	private readonly ClosedInsertScope _scope;

	private const int ContentDirectLookupMs = 25;

	internal bool Success { get; private set; }

	internal InsertPlan? Plan { get; private set; }

	internal ClosedInsertOperation(SmartInsertRequest request)
	{
		_request = request;
		_scope = request.ClosedScope;
	}

	internal IEnumerable<int> Run(Func<IEnumerable<int>, IEnumerable<int>> collect, Action check, Func<bool> eligible, Action<Task<InsertPlan>?> track)
	{
		check();
		int num = (int)(((_request.ContentRoute?.DirectWorkNs ?? 0) + 999999) / 1000000);
		_request.Work.ExtendTo(100 + num);
		PageRouteTiming profile = _request.ContentRoute?.Timing;
		long phase = ((profile == null) ? 0 : PageRouteTiming.Start());
		List<Incoming> incoming = _request.Items.Select((SmartInsertItem i) => new Incoming(i, InventoryTransaction.CaptureInsertGeometryModel(i.Item, i.Id, _request.DefaultOrientation), i.Amount)).ToList();
		List<Page> list = new List<Page>();
		ClosedInsertScope.Page[] nativeOrder = _scope.NativeOrder;
		foreach (ClosedInsertScope.Page page in nativeOrder)
		{
			if (_scope.Owns(page.Grid))
			{
				list.Add(new Page(page, _request.KeepContainers, _request.Work, incoming.Count));
			}
		}
		Page[] pages = list.ToArray();
		List<Incoming> remaining = new List<Incoming>(incoming);
		Page[] array;
		if (!_scope.Specified)
		{
			Dictionary<GameItem, int> dictionary = new Dictionary<GameItem, int>();
			array = pages;
			foreach (Page page2 in array)
			{
				check();
				Incoming[] array2 = remaining.ToArray();
				foreach (Incoming incoming2 in array2)
				{
					GameGridInventory grid = page2.Target.Grid;
					if (!page2.Prelude.Try(InsertWork.Stage.PagePrelude, 1))
					{
						break;
					}
					if (!((GameInventory)grid).MayHaveValidInventorySlot(incoming2.Item.Item))
					{
						continue;
					}
					int num4 = incoming2.Units;
					GameItem[] array3 = page2.ByType.GetValueOrDefault(incoming2.Item.Item.identifier) ?? Array.Empty<GameItem>();
					foreach (GameItem val in array3)
					{
						if (num4 == 0 || !page2.Prelude.Try(InsertWork.Stage.LandingProbe))
						{
							break;
						}
						if (!val.MayStack(incoming2.Item.Item))
						{
							continue;
						}
						SlotMarker stackSlot = val.GetStackSlot(incoming2.Item.Item);
						if (stackSlot != null && stackSlot.targetItem == val)
						{
							int num6 = Math.Min(num4, Math.Max(0, stackSlot.numTransfer - dictionary.GetValueOrDefault(val)));
							if (num6 != 0)
							{
								dictionary[val] = dictionary.GetValueOrDefault(val) + num6;
								page2.Direct.Add(new Landing(page2, incoming2, num6, null, val));
								num4 -= num6;
							}
						}
					}
					if (num4 > 0)
					{
						Placement placement = TryDirect(page2, incoming2, num4);
						if ((object)placement != null)
						{
							page2.Direct.Add(new Landing(page2, incoming2, num4, placement, null));
							foreach (Cell cell in placement.Mask.Cells)
							{
								page2.Free[placement.X + cell.X, placement.Y + cell.Y] = false;
							}
							num4 = 0;
						}
					}
					int index = remaining.IndexOf(incoming2);
					if (num4 == 0)
					{
						remaining.RemoveAt(index);
					}
					else if (num4 != incoming2.Units)
					{
						remaining[index] = incoming2 with
						{
							Units = num4
						};
					}
				}
			}
		}
		List<(Page Page, Incoming[] Items, int Same)> list2 = new List<(Page Page, Incoming[] Items, int Same)>();
		if (remaining.Count > 0)
		{
			array = pages;
			foreach (Page page3 in array)
			{
				check();
				if (!page3.Prelude.Try(InsertWork.Stage.PagePrelude, remaining.Count + page3.Residents.Length))
				{
					continue;
				}
				Incoming[] array4 = remaining.Where((Incoming i) => ((GameInventory)page3.Target.Grid).MayHaveValidInventorySlot(i.Item.Item)).ToArray();
				if (array4.Length != 0 && InventorySortHelper.CanSort(page3.Target.Grid) && array4.Any((Incoming i) => i.Model.Orientations.Any((Orientation o) => AnyFit(page3.CanMove, o.Mask, page3.Prelude))))
				{
					HashSet<string> ids = array4.Select((Incoming i) => i.Model.ItemId).ToHashSet<string>(StringComparer.Ordinal);
					list2.Add((page3, array4, page3.Residents.Count((GameItem val2) => ids.Contains(val2.identifier))));
				}
			}
		}
		(Page Page, Incoming[] Items)[] ranked = (from p in list2
			orderby p.Same descending
			select (Page: p.Page, Items: p.Items)).ToArray();
		FinishPhase("fallback-filter-and-direct", phase, main: true);
		int usable = ((ranked.Length != 0) ? ranked[0].Page.Usable : (pages.FirstOrDefault()?.Usable ?? 0));
		InsertBudgetTable.Rule rule = _request.SelectBudget(usable, _scope.NativeOrder.Length);
		if (_scope.Facility)
		{
			rule = rule with
			{
				LocalPages = 5,
				Extra = false
			};
		}
		string failureRoute = null;
		InsertFailureKey? failureKey = null;
		Func<bool> confirmFailureContent = null;
		IEnumerable<GameGridInventory> linkedGrids = pages.Select((Page p) => p.Target.Grid).Concat(incoming.Select((Incoming i) => i.Item.Source));
		long prelude = _request.Work.Used;
		bool memoizable = pages.Length == _scope.NativeOrder.Length && pages.All((Page p) => p.Direct.Count == 0) && InsertFailureMemo.Applicable(_request);
		if (memoizable && InsertFailureMemo.Cache.Count != 0)
		{
			failureRoute = MakeFailureRoute();
			if (InsertFailureMemo.Cache.HasRoute(failureRoute))
			{
				foreach (int item7 in collect(InsertFailureMemo.HiddenContent(failureRoute, linkedGrids, MemoContent)))
				{
					yield return item7;
				}
				check();
				if (failureKey.HasValue)
				{
					InsertFailureKey valueOrDefault = failureKey.GetValueOrDefault();
					if (InsertFailureMemo.Cache.Contains(valueOrDefault) && StillExact() && (confirmFailureContent?.Invoke() ?? false))
					{
						if (_request.ContentRoute == null)
						{
							SmartInsertFeedback.NoLayout(_request.Feedback);
						}
						yield break;
					}
				}
				failureKey = null;
			}
		}
		Choice best = null;
		for (int rank = 0; rank < Math.Min(rule.LocalPages, ranked.Length); rank++)
		{
			var (page4, items) = ranked[rank];
			check();
			phase = ((profile == null) ? 0 : PageRouteTiming.Start());
			foreach (int item8 in collect(InventoryTransaction.LightInsertPage.Steps(page4.Target.Grid, _request.KeepContainers, delegate(InventoryTransaction.LightInsertPage v)
			{
				page4.Light = v;
			})))
			{
				yield return item8;
			}
			FinishPhase("fallback-light-capture", phase);
			page4.AssertCurrent();
			var (board, original) = Union(page4, page4.Light.Problem, page4.Light.Originals, full: false);
			foreach (int item9 in Search(board, original, items, page4, rank, InsertPlanner.Pass.LocalOnly, null, 250000, 0L))
			{
				yield return item9;
			}
			if (best?.Accepted.Length == remaining.Count)
			{
				break;
			}
		}
		if (ranked.Length != 0 && best?.Accepted.Length != remaining.Count && _request.Work.Remaining > 0)
		{
			bool second = rule.Extra && ranked.Length > 1 && InsertBudgetTable.Tier(ranked[1].Page.Usable) == InsertBudgetTable.Tier(usable);
			foreach (int item10 in TryGlobal(0, 250000, second ? (_request.Work.Remaining / 3) : 0, second))
			{
				yield return item10;
			}
			if (second && best?.Accepted.Length != remaining.Count && _request.Work.Remaining > 0)
			{
				foreach (int item11 in TryGlobal(1, 125000, 0L, expand: true))
				{
					yield return item11;
				}
			}
		}
		string expanded = best?.ExpandedKey;
		if (expanded != null)
		{
			Page selected = best.Page;
			check();
			InventoryTransaction tx = null;
			foreach (int item12 in collect(InventoryTransaction.CaptureSteps(selected.Target.Grid, _request.KeepContainers, delegate(InventoryTransaction v)
			{
				tx = v;
			})))
			{
				yield return item12;
			}
			selected.AssertCurrent();
			(LayoutProblem Board, Placement[] Originals) tuple3 = Union(selected, tx.Problem, tx.OriginalPlacements, full: true);
			LayoutProblem item = tuple3.Board;
			Placement[] item2 = tuple3.Originals;
			string text = InsertGeometryKey.Of(item, item2);
			if (expanded != text)
			{
				throw new OperationCanceledException("Closed page full geometry no longer matches planned geometry.");
			}
			best = best with
			{
				Full = tx
			};
		}
		List<Landing> actions = pages.SelectMany((Page p) => p.Direct).ToList();
		if ((object)best != null)
		{
			Choice choice = best;
			Plan = choice.Plan;
			HashSet<string> first = choice.Accepted.Select((Incoming i) => i.Item.Id).ToHashSet<string>(StringComparer.Ordinal);
			if (choice.Full != null)
			{
				string[] incomingIds = first.Concat(from l in choice.Page.Direct
					where l.Pose != null
					select l.Incoming.Item.Id).Distinct().ToArray();
				InstanceOrderInfo[] incoming3 = (from i in choice.Accepted.Concat(from l in choice.Page.Direct
						where l.Pose != null
						select l.Incoming)
					select InstanceOrderNative.ReadRaw(i.Item.Item, i.Item.Id).Materialize()).ToArray();
				Plan = choice.Full.OrderInsertPlan(Plan with
				{
					IncomingIds = incomingIds
				}, incoming3);
			}
			Dictionary<string, Placement> dictionary2 = Plan.Placements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
			for (int num7 = 0; num7 < actions.Count; num7++)
			{
				if (actions[num7].Page == choice.Page && actions[num7].Pose != null)
				{
					actions[num7] = actions[num7]with
					{
						Pose = dictionary2[actions[num7].Incoming.Item.Id]
					};
				}
			}
			Incoming[] array2 = choice.Accepted;
			foreach (Incoming incoming4 in array2)
			{
				actions.Add(new Landing(choice.Page, incoming4, incoming4.Units, dictionary2[incoming4.Item.Id], null));
			}
		}
		if (actions.Count == 0)
		{
			if (memoizable)
			{
				foreach (int item13 in collect(InsertFailureMemo.HiddenContent(failureRoute ?? MakeFailureRoute(), linkedGrids, MemoContent)))
				{
					yield return item13;
				}
				check();
				if (failureKey.HasValue)
				{
					InsertFailureKey valueOrDefault2 = failureKey.GetValueOrDefault();
					if (StillExact() && (confirmFailureContent?.Invoke() ?? false))
					{
						InsertFailureMemo.Cache.RememberNoLayout(valueOrDefault2);
					}
				}
			}
			if (_request.ContentRoute == null)
			{
				SmartInsertFeedback.NoLayout(_request.Feedback);
			}
			yield break;
		}
		Page[] affected = actions.Select((Landing x) => x.Page).Distinct().ToArray();
		InsertInventorySnapshot[] scopes = (from g in actions.Select((Landing l) => l.Incoming.Item.Source).Concat(affected.Select((Page p) => p.Target.Grid)).Concat(_request.Undo.Inventories)
				.Distinct()
			select new InsertInventorySnapshot(g)).ToArray();
		phase = ((profile == null) ? 0 : PageRouteTiming.Start());
		InsertInventorySnapshot[] array5 = scopes;
		foreach (InsertInventorySnapshot insertInventorySnapshot in array5)
		{
			foreach (int item14 in collect(insertInventorySnapshot.Capture()))
			{
				yield return item14;
			}
		}
		FinishPhase("fallback-transaction-capture", phase);
		check();
		if (affected.Any((Page p) => !_scope.Owns(p.Target.Grid)))
		{
			throw new OperationCanceledException("Closed page not ready.");
		}
		array = affected;
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			array[num2].AssertCurrent();
		}
		SmartInsertFeedback.Advance(_request.Feedback, InsertPhase.Commit);
		phase = ((profile == null) ? 0 : PageRouteTiming.Start());
		try
		{
			Commit(actions, best, scopes, eligible);
		}
		finally
		{
			FinishPhase("fallback-commit", phase, main: true);
		}
		int num8 = actions.Sum((Landing l) => l.Units);
		PageRouteGesture contentRoute = _request.ContentRoute;
		if (contentRoute != null)
		{
			array = affected;
			foreach (Page page5 in array)
			{
				bool flag = best?.Page == page5 && best?.Full != null;
				contentRoute.Received(page5.Target.Grid, flag);
				contentRoute.Timing.Selected.Add("N:" + page5.Target.Tab + (flag ? ":full" : ((best?.Page == page5) ? ":local" : ":direct")));
			}
			contentRoute.AcceptedUnits += num8;
			Success = true;
			yield break;
		}
		array = affected;
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			PostInsertArrange.RoomMakingQueued(array[num2].Target.Grid);
		}
		SmartInsertFeedback.Stacked(_request.Feedback, num8);
		SmartInsertFeedback.ClosedSuccess(_request.Feedback, _scope.Owner.GetDisplayName(false) ?? _scope.Owner.identifier, string.Join("/", from p in affected
			select p.Target.Tab into x
			orderby x
			select x), best != null, num8 < incoming.Sum((Incoming i) => i.Units));
		Success = true;
		void FinishPhase(string name, long start, bool main = false)
		{
			if (profile != null)
			{
				profile.Phase(name, start);
				if (main)
				{
					profile.Slice(start);
				}
			}
		}
		string MakeFailureRoute()
		{
			Dictionary<Page, Incoming[]> filter = ranked.ToDictionary(((Page Page, Incoming[] Items) p) => p.Page, ((Page Page, Incoming[] Items) p) => p.Items);
			return InsertFailureMemo.Route(_request, incoming.Select((Incoming i) => i.Model).ToArray(), pages.Select(delegate(Page p)
			{
				InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
				insertFailureFingerprint.Add(p.Target.Tab);
				insertFailureFingerprint.Add(p.Signature);
				insertFailureFingerprint.Add(p.FailureInputs);
				insertFailureFingerprint.Add(prelude);
				insertFailureFingerprint.AddStrings(from i in filter.GetValueOrDefault(p, Array.Empty<Incoming>())
					select i.Item.Id);
				return insertFailureFingerprint.Finish();
			}));
		}
		void MemoContent(InsertFailureKey? key, Func<bool>? confirm)
		{
			failureKey = key;
			confirmFailureContent = confirm;
		}
		IEnumerable<int> Search(LayoutProblem layoutProblem, IReadOnlyList<Placement> originals, Incoming[] source, Page page6, int rank2, InsertPlanner.Pass pass, InventoryTransaction? full, int nodeLimit = 250000, long reserve = 0L, string? fingerprint = null)
		{
			LayoutItem[] models = ((pass == InsertPlanner.Pass.GlobalOnly) ? source.Select((Incoming i) => InventoryTransaction.CaptureInsertModel(i.Item.Item, i.Item.Id, _request.DefaultOrientation)).ToArray() : source.Select((Incoming i) => i.Model).ToArray());
			PageRouteGesture contentRoute2 = _request.ContentRoute;
			if (contentRoute2 != null && pass == InsertPlanner.Pass.LocalOnly)
			{
				contentRoute2.Timing.LocalPasses++;
			}
			InsertWork.Page work = _request.Work.For(layoutProblem, models.Length, reserve);
			SmartInsertFeedback.Advance(_request.Feedback, InsertPhase.Solve);
			long begin = ((profile == null) ? 0 : PageRouteTiming.Start());
			CancellationToken stop = _request.ContentRoute?.StopToken ?? default(CancellationToken);
			long epoch = _request.Epoch;
			Task<InsertPlan> task = GameWork.Run((CancellationToken token) => InsertPlanner.Plan(layoutProblem, originals, models, () => token.IsCancellationRequested || stop.IsCancellationRequested || !SmartInsertController.RequestCurrent(epoch), nodeLimit, null, pass, work));
			track(task);
			while (!task.IsCompleted)
			{
				check();
				yield return 0;
			}
			InsertPlan result = task.GetAwaiter().GetResult();
			track(null);
			check();
			FinishPhase((pass == InsertPlanner.Pass.GlobalOnly) ? "fallback-global-search" : "fallback-local-search", begin);
			if (result.Complete)
			{
				HashSet<string> selected2 = result.IncomingIds.ToHashSet<string>(StringComparer.Ordinal);
				Choice choice2 = new Choice(page6, result, source.Where((Incoming i) => selected2.Contains(i.Item.Id)).ToArray(), rank2, full, fingerprint);
				if (best == null || choice2.Accepted.Length > best.Accepted.Length || (choice2.Accepted.Length == best.Accepted.Length && (choice2.Units > best.Units || (choice2.Units == best.Units && (choice2.ActualMoved < best.ActualMoved || (choice2.ActualMoved == best.ActualMoved && choice2.Rank < best.Rank))))))
				{
					best = choice2;
				}
			}
		}
		bool StillExact()
		{
			try
			{
				Page[] array6 = pages;
				foreach (Page page6 in array6)
				{
					page6.AssertCurrent();
					if (page6.FailureGeometry(_request.KeepContainers) != page6.FailureInputs)
					{
						return false;
					}
				}
				return true;
			}
			catch (OperationCanceledException)
			{
				return false;
			}
		}
		IEnumerable<int> TryGlobal(int num9, int nodes, long reserve, bool expand)
		{
			var (page6, items2) = ranked[num9];
			check();
			if (page6.Light == null)
			{
				foreach (int item15 in collect(InventoryTransaction.LightInsertPage.Steps(page6.Target.Grid, _request.KeepContainers, delegate(InventoryTransaction.LightInsertPage v)
				{
					page6.Light = v;
				})))
				{
					yield return item15;
				}
				page6.AssertCurrent();
			}
			(LayoutProblem Board, Placement[] Originals) tuple5 = Union(page6, page6.Light.Problem, page6.Light.Originals, full: false);
			LayoutProblem item3 = tuple5.Board;
			Placement[] item4 = tuple5.Originals;
			InsertWork.Page work = _request.Work.For(item3, items2.Length, reserve);
			if (InsertPlanner.MightImproveCore(item3, item4, items2.Select((Incoming i) => i.Model).ToArray(), 0, work))
			{
				PageRouteGesture contentRoute2 = _request.ContentRoute;
				if (contentRoute2 != null)
				{
					contentRoute2.Timing.GlobalPasses++;
				}
				InventoryTransaction full = null;
				LayoutProblem residents = null;
				Placement[] original2 = null;
				long begin = ((profile == null) ? 0 : PageRouteTiming.Start());
				if (expand)
				{
					foreach (int item16 in collect(page6.Light.Expand(_request.DefaultOrientation, delegate(LayoutProblem p, Placement[] q)
					{
						residents = p;
						original2 = q;
					})))
					{
						yield return item16;
					}
				}
				else
				{
					foreach (int item17 in collect(InventoryTransaction.CaptureSteps(page6.Target.Grid, _request.KeepContainers, delegate(InventoryTransaction v)
					{
						full = v;
					})))
					{
						yield return item17;
					}
					residents = full.Problem;
					original2 = full.OriginalPlacements.ToArray();
				}
				FinishPhase("fallback-full-capture", begin);
				page6.AssertCurrent();
				(LayoutProblem Board, Placement[] Originals) tuple6 = Union(page6, residents, original2, full: true);
				LayoutProblem item5 = tuple6.Board;
				Placement[] item6 = tuple6.Originals;
				string fingerprint = (expand ? InsertGeometryKey.Of(item5, item6) : null);
				foreach (int item18 in Search(item5, item6, items2, page6, num9, InsertPlanner.Pass.GlobalOnly, full, nodes, reserve, fingerprint))
				{
					yield return item18;
				}
			}
		}
	}

	private (LayoutProblem Board, Placement[] Originals) Union(Page page, LayoutProblem board, IReadOnlyList<Placement> originals, bool full)
	{
		List<LayoutItem> list = board.Items.ToList();
		List<Placement> list2 = originals.ToList();
		Dictionary<string, int> dictionary = new Dictionary<string, int>(board.CategoryOrder, StringComparer.Ordinal);
		foreach (Landing item in page.Direct.Where((Landing l) => l.Pose != null))
		{
			LayoutItem layoutItem = (full ? InventoryTransaction.CaptureInsertModel(item.Incoming.Item.Item, item.Incoming.Item.Id, _request.DefaultOrientation) : item.Incoming.Model);
			Placement placement = item.Pose with
			{
				Category = layoutItem.PrimaryCategory
			};
			list.Add(layoutItem);
			list2.Add(placement);
			if (!dictionary.ContainsKey(placement.Category))
			{
				dictionary[placement.Category] = dictionary.Count;
			}
		}
		return (Board: new LayoutProblem
		{
			Width = board.Width,
			Height = board.Height,
			Fixed = board.Fixed,
			Usable = board.Usable,
			Items = list,
			CategoryOrder = dictionary
		}, Originals: list2.ToArray());
	}

	private static bool AnyFit(bool[,] free, ShapeMask m, InsertWork.Page work)
	{
		for (int y = 0; y + m.Height <= free.GetLength(1); y++)
		{
			int x;
			for (x = 0; x + m.Width <= free.GetLength(0); x++)
			{
				if (!work.Try(InsertWork.Stage.LandingProbe, m.Area))
				{
					return false;
				}
				if (m.Cells.All((Cell c) => free[x + c.X, y + c.Y]))
				{
					return true;
				}
			}
		}
		return false;
	}

	private Placement? TryDirect(Page page, Incoming i, int left)
	{
		GameGridInventory grid = page.Target.Grid;
		foreach (Orientation orientation in i.Model.Orientations)
		{
			for (int y = 0; y + orientation.Mask.Height <= page.H; y++)
			{
				int x;
				for (x = 0; x + orientation.Mask.Width <= page.W; x++)
				{
					if (!page.Prelude.Try(InsertWork.Stage.LandingProbe, orientation.Mask.Area))
					{
						return null;
					}
					if (orientation.Mask.Cells.All((Cell c) => page.Free[x + c.X, y + c.Y]))
					{
						if (!page.Prelude.Try(InsertWork.Stage.PagePrelude, orientation.Mask.Area))
						{
							return null;
						}
						Placement placement = new Placement(i.Item.Id, x, y, orientation.GameOrientation, orientation.Mask, i.Model.PrimaryCategory, orientation.Rotated);
						GridShape val = InventoryTransaction.InsertTarget(i.Item.Item, placement, grid);
						SlotMarker val2 = ((GameInventory)grid).TryInventorySlot(i.Item.Item, left, val, i.Item.Item.modifiedState);
						if (val2 != null && val2.targetItem == null && val2.numTransfer >= left)
						{
							return placement;
						}
					}
				}
			}
		}
		return null;
	}

	private void Commit(IReadOnlyList<Landing> actions, Choice? choice, InsertInventorySnapshot[] scopes, Func<bool> eligible, bool routeDirect = false, bool reuseUndo = false)
	{
		NativeIdentity.AssertMainThread();
		PageRouteTiming profile = ((!routeDirect) ? null : _request.ContentRoute?.Timing);
		long stage = ((profile == null) ? 0 : PageRouteTiming.Start());
		Dictionary<GameItem, (GameGridInventory? Grid, int Count)> expected = new Dictionary<GameItem, (GameGridInventory, int)>();
		Dictionary<GameItem, InsertUndo.Pose> dictionary = new Dictionary<GameItem, InsertUndo.Pose>();
		HashSet<GameItem> hashSet = new HashSet<GameItem>();
		Dictionary<GameItem, CapturedNativeState> exactAfter = (reuseUndo ? new Dictionary<GameItem, CapturedNativeState>() : null);
		Dictionary<GameGridInventory, List<GameItem>> observedAfter = (reuseUndo ? new Dictionary<GameGridInventory, List<GameItem>>() : null);
		Dictionary<GameItem, UndoInventory.Entry> undoEntries = (reuseUndo ? scopes.SelectMany((InsertInventorySnapshot x) => x.Entries).ToDictionary((UndoInventory.Entry e) => e.Item) : null);
		InsertInventorySnapshot[] array = scopes;
		foreach (InsertInventorySnapshot insertInventorySnapshot in array)
		{
			insertInventorySnapshot.AssertOriginal("closed-before-plan", allowTemperatureRebase: true);
			foreach (UndoInventory.Entry entry2 in insertInventorySnapshot.Entries)
			{
				expected.Add(entry2.Item, (insertInventorySnapshot.Inventory, entry2.Count));
				dictionary.Add(entry2.Item, new InsertUndo.Pose(insertInventorySnapshot.Inventory, entry2.Count, entry2.Shape, entry2.Geometry));
			}
		}
		foreach (Landing action in actions)
		{
			if (!expected.TryGetValue(action.Incoming.Item.Item, out (GameGridInventory, int) value) || value.Item1 != action.Incoming.Item.Source || !GeneralHelper.MayPlayerInsertInto((GameInventory)(object)action.Page.Target.Grid) || !((GameInventory)action.Page.Target.Grid).MayHaveValidInventorySlot(action.Incoming.Item.Item))
			{
				throw new OperationCanceledException("Closed insertion native rules changed before commit.");
			}
		}
		if ((from l in actions
			group l by l.Incoming.Item.Item).Any((IGrouping<GameItem, Landing> g) => g.Sum((Landing l) => l.Units) > expected[g.Key].Count || g.Key.MaxNumRemove() < g.Sum((Landing l) => l.Units) || !g.Key.MayRemove()))
		{
			throw new OperationCanceledException("Closed insertion source counts or permissions changed.");
		}
		if (!eligible())
		{
			throw new OperationCanceledException("Closed insertion scope changed.");
		}
		Boundary("commit-precheck");
		List<(Landing Action, SmartInsertTransaction.Move Native, int ReceiverBefore)> list = new List<(Landing Action, SmartInsertTransaction.Move Native, int ReceiverBefore)>();
		bool flag = false;
		bool flag2 = false;
		try
		{
			if (choice != null)
			{
				Page page = choice.Page;
				InventoryTransaction full = choice.Full;
				InventoryTransaction.LightInsertPage light = page.Light;
				Dictionary<string, Placement> originals = light.Originals.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
				Placement[] array2 = Plan.Placements.Where((Placement p) => originals.ContainsKey(p.StableId)).ToArray();
				if (!Native34Solver.ValidateLayout(Plan.Problem, Plan.Placements))
				{
					throw new InvalidOperationException("Invalid closed union.");
				}
				int num2 = array2.Count((Placement p) => p.X != originals[p.StableId].X || p.Y != originals[p.StableId].Y);
				if (full != null || num2 > 0)
				{
					flag = true;
					if (full != null)
					{
						full.ValidateOrientationPolicy(array2);
						full.Apply(array2);
					}
					else
					{
						light.ApplyLocal(array2, num2);
					}
				}
				if (full != null)
				{
					full.AssertInsertResidents(array2);
				}
				else
				{
					light.AssertResidents(array2);
				}
				GameItem[] residents = page.Residents;
				foreach (GameItem val in residents)
				{
					if (UndoInventory.Geometry(val.modifiedShape) != dictionary[val].Geometry)
					{
						hashSet.Add(val);
					}
				}
			}
			foreach (Landing action2 in actions)
			{
				if (!routeDirect && !eligible())
				{
					throw new OperationCanceledException("Closed insertion expired during commit.");
				}
				SmartInsertItem item = action2.Incoming.Item;
				GameItem item2 = item.Item;
				GameGridInventory grid = action2.Page.Target.Grid;
				if ((object)item2.parentInventory != item.Source || !item2.MayRemove() || item2.MaxNumRemove() < action2.Units || !((GameInventory)grid).MayHaveValidInventorySlot(item2))
				{
					throw new InvalidOperationException("Closed insertion source or target changed.");
				}
				int num3 = 0;
				GameItem receiver = action2.Receiver;
				SlotMarker val2;
				if (receiver != null)
				{
					if ((object)receiver.parentInventory != grid || !receiver.MayStack(item2))
					{
						throw new InvalidOperationException("Closed insertion stack target changed.");
					}
					num3 = receiver.unitCount;
					val2 = receiver.GetStackSlot(item2);
				}
				else
				{
					GridShape val3 = InventoryTransaction.InsertTarget(item2, action2.Pose, grid);
					val2 = ((GameInventory)grid).TryInventorySlot(item2, action2.Units, val3, item2.modifiedState);
				}
				if (val2 == null || val2.numTransfer < action2.Units || val2.targetItem != action2.Receiver)
				{
					throw new InvalidOperationException("Native slot rejected a closed insertion reservation.");
				}
				SmartInsertTransaction.Move move = new SmartInsertTransaction.Move(item)
				{
					Slot = val2
				};
				list.Add((action2, move, num3));
				try
				{
					SmartInsertSplitJournal.Active = move;
					move.Accepted = val2.TryAcceptOnce(action2.Units);
				}
				finally
				{
					SmartInsertSplitJournal.Active = null;
				}
				if (move.Accepted != action2.Units)
				{
					throw new InvalidOperationException("Native slot did not accept its reserved quantity.");
				}
				if (action2.Receiver != null)
				{
					if (move.OriginalCount - item2.unitCount != action2.Units || action2.Receiver.unitCount - num3 != action2.Units)
					{
						throw new InvalidOperationException("Closed transfer stack quantities did not balance.");
					}
					expected[action2.Receiver] = (grid, num3 + action2.Units);
					expected[item2] = ((item2.unitCount > 0) ? item.Source : null, move.OriginalCount - action2.Units);
					continue;
				}
				GameItem actual = move.Actual;
				if ((object)actual.parentInventory != grid || !InventoryTransaction.MatchesInsertTarget(actual, action2.Pose, grid))
				{
					throw new InvalidOperationException("Closed transfer did not land in its verified pose.");
				}
				if (actual != item2)
				{
					expected[item2] = (item.Source, move.OriginalCount - action2.Units);
				}
				expected[actual] = (grid, action2.Units);
			}
			Boundary("commit-native-transfer");
			if (routeDirect)
			{
				array = scopes;
				for (int num = 0; num < array.Length; num++)
				{
					((GameInventory)array[num].Inventory).Validate();
				}
			}
			Boundary("commit-refresh");
			HashSet<GameItem> hashSet2 = (routeDirect ? (from x in list
				where x.Action.Receiver == null
				select x.Native.Actual).ToHashSet() : null);
			Dictionary<GameGridInventory, int> dictionary2 = (routeDirect ? (from v in expected.Values
				where v.Grid != null
				group v by v.Grid).ToDictionary((IGrouping<GameGridInventory, (GameGridInventory Grid, int Count)> g) => g.Key, (IGrouping<GameGridInventory, (GameGridInventory Grid, int Count)> g) => g.Count()) : null);
			array = scopes;
			foreach (InsertInventorySnapshot s in array)
			{
				if (!routeDirect)
				{
					((GameInventory)s.Inventory).Validate();
					s.Inventory.ForceRecomputeDynamicBackground();
				}
				s.AssertGeometry();
				List<GameItem> childItems = ((GameInventory)s.Inventory).childItems;
				if (childItems.Count != (dictionary2?.GetValueOrDefault(s.Inventory) ?? expected.Count<KeyValuePair<GameItem, (GameGridInventory, int)>>((KeyValuePair<GameItem, (GameGridInventory Grid, int Count)> kv) => kv.Value.Grid == s.Inventory)) || (routeDirect && childItems.Count != childItems.Distinct().Count()) || childItems.Any((GameItem val4) => !expected.TryGetValue(val4, out (GameGridInventory, int) value3) || value3.Item1 != s.Inventory || (object)val4.parentInventory != s.Inventory || val4.unitCount != value3.Item2))
				{
					throw new InvalidOperationException("Closed transfer changed unexpected native membership/quantity.");
				}
				foreach (UndoInventory.Entry entry in s.Entries)
				{
					(GameGridInventory, int) tuple = expected[entry.Item];
					CapturedNativeState value2 = s.AssertContent(entry, tuple.Item2);
					exactAfter?.Add(entry.Item, value2);
					if (!hashSet.Contains(entry.Item) && !(hashSet2?.Contains(entry.Item) ?? list.Any<(Landing, SmartInsertTransaction.Move, int)>(((Landing Action, SmartInsertTransaction.Move Native, int ReceiverBefore) x) => x.Action.Receiver == null && entry.Item == x.Native.Actual)) && UndoInventory.Geometry(entry.Item.modifiedShape) != entry.Geometry)
					{
						throw new InvalidOperationException("Closed transfer moved an unrelated resident.");
					}
				}
				foreach (GameItem item3 in childItems)
				{
					if (!ExpandedStorageHost.Is(item3) && !((GameInventory)s.Inventory).CheckInventorySlotStillValid(item3, item3.modifiedShape, item3.modifiedState))
					{
						throw new InvalidOperationException("Closed transfer final native slot rejected.");
					}
				}
				observedAfter?.Add(s.Inventory, childItems);
			}
			Boundary("commit-postcheck");
			foreach (var item4 in list)
			{
				if (item4.Item1.Receiver == null && !InventoryTransaction.MatchesInsertTarget(item4.Item2.Actual, item4.Item1.Pose, item4.Item1.Page.Target.Grid))
				{
					throw new InvalidOperationException("Closed transfer pose changed during refresh.");
				}
			}
			if (choice != null)
			{
				HashSet<string> ids = choice.Page.Light.Originals.Select((Placement p) => p.StableId).ToHashSet<string>(StringComparer.Ordinal);
				Placement[] array3 = Plan.Placements.Where((Placement p) => ids.Contains(p.StableId)).ToArray();
				if (choice.Full != null)
				{
					choice.Full.AssertInsertResidents(array3);
				}
				else
				{
					choice.Page.Light.AssertResidents(array3);
				}
			}
			if (!eligible())
			{
				throw new OperationCanceledException("Closed insertion expired after native validation.");
			}
			flag2 = true;
			foreach (KeyValuePair<GameItem, (GameGridInventory, int)> item5 in expected)
			{
				GameItem key = item5.Key;
				InsertUndo.Pose valueOrDefault = dictionary.GetValueOrDefault(key, new InsertUndo.Pose(null, 0, null, ""));
				if (!routeDirect || hashSet2.Contains(key) || valueOrDefault.Count != item5.Value.Item2 || valueOrDefault.Inventory != item5.Value.Item1)
				{
					_request.Undo.Note(key, valueOrDefault, InsertUndo.Pose.Read(key), exactAfter?.GetValueOrDefault(key));
				}
			}
			if (reuseUndo)
			{
				_request.ContentRoute.DirectAfter = scopes.Select((InsertInventorySnapshot insertInventorySnapshot2) => insertInventorySnapshot2.VerifiedAfter(observedAfter[insertInventorySnapshot2.Inventory], undoEntries, exactAfter)).ToArray();
			}
			Boundary("commit-undo-journal");
			if (_request.ContentRoute == null)
			{
				_request.Undo.SealClosed(_scope, scopes.Select((InsertInventorySnapshot insertInventorySnapshot2) => insertInventorySnapshot2.Inventory));
				ArrangeUndo.RememberInsertion(_request.Undo, throwOnFailure: true);
			}
		}
		catch (Exception ex)
		{
			if (flag2)
			{
				_request.Undo.Invalidate();
			}
			try
			{
				foreach (var item6 in list.AsEnumerable().Reverse())
				{
					Restore(item6.Item1, item6.Item2, item6.Item3);
				}
				if (flag && choice != null)
				{
					GameGridInventory grid2 = choice.Page.Target.Grid;
					foreach (UndoInventory.Entry entry3 in scopes.Single((InsertInventorySnapshot insertInventorySnapshot2) => insertInventorySnapshot2.Inventory == grid2).Entries)
					{
						if (UndoInventory.Geometry(entry3.Item.modifiedShape) != entry3.Geometry)
						{
							entry3.Item.modifiedShape = entry3.Shape.Clone();
						}
					}
				}
				array = scopes;
				foreach (InsertInventorySnapshot obj in array)
				{
					((GameInventory)obj.Inventory).Validate();
					obj.Inventory.ForceRecomputeDynamicBackground();
					obj.AssertOriginal("closed-rollback");
				}
			}
			catch (Exception ex2)
			{
				array = scopes;
				for (int num = 0; num < array.Length; num++)
				{
					ArrangeUndo.Discard(array[num].Inventory);
				}
				throw new AggregateException("Closed insertion rollback=failed", ex, ex2);
			}
			throw new InvalidOperationException("Closed insertion rollback=restored-verified", ex);
		}
		void Boundary(string name)
		{
			if (profile != null)
			{
				profile.Phase(name, stage);
				stage = PageRouteTiming.Start();
			}
		}
	}

	private static void Restore(Landing l, SmartInsertTransaction.Move move, int receiverBefore)
	{
		GameItem item = move.Request.Item;
		GameGridInventory source = move.Request.Source;
		GameGridInventory grid = l.Page.Target.Grid;
		GameItem receiver = l.Receiver;
		if (receiver != null)
		{
			int num = receiver.unitCount - receiverBefore;
			if (num != move.OriginalCount - item.unitCount || num < 0)
			{
				throw new InvalidOperationException("Unjournaled closed stack delta.");
			}
			if (num > 0)
			{
				SlotMarker.StackItemUnchecked(receiver, item, num);
			}
		}
		else if (move.Actual != item)
		{
			GameItem actual = move.Actual;
			if (actual.parentInventory != null && ((object)actual.parentInventory != grid || !((GameInventory)grid).Expel(actual)))
			{
				throw new InvalidOperationException("Could not detach closed-insert split.");
			}
			if (actual.unitCount + item.unitCount != move.OriginalCount)
			{
				throw new InvalidOperationException("Closed split delta is not journaled.");
			}
			SlotMarker.StackItemUnchecked(actual, item, actual.unitCount);
		}
		else if (item.parentInventory != null && (object)item.parentInventory != source && ((object)item.parentInventory != grid || !((GameInventory)grid).Expel(item)))
		{
			throw new InvalidOperationException("Could not detach closed-insert item.");
		}
		if (item.unitCount != move.OriginalCount)
		{
			if (move.SplitAmount <= 0 || item.unitCount != move.OriginalCount - move.SplitAmount || (object)item.parentInventory != source)
			{
				throw new InvalidOperationException("Unjournaled source quantity during closed insertion.");
			}
			item.unitCount += move.SplitAmount;
			item.Validate();
			((GameItemFunc)item).onChangeAmountItemFunc?.Invoke(item);
			SlotMarker incompleteItemInventorySlot = ((GameInventory)source).GetIncompleteItemInventorySlot(item);
			((GameItemFunc)item).onSlotChangeAmountItemFunc?.Invoke(item, (GameInventory)(object)source, incompleteItemInventorySlot);
			((GameInventoryFunc)source).onSlotChangeAmountItemFunc?.Invoke(item, (GameInventory)(object)source, incompleteItemInventorySlot);
		}
		item.modifiedShape = move.OriginalShape.Clone();
		if (item.parentInventory == null && !((GameInventory)source).UncheckedAccept(item))
		{
			throw new InvalidOperationException("Source refused closed insertion rollback.");
		}
		if ((object)item.parentInventory != source)
		{
			throw new InvalidOperationException("Closed insertion rollback source changed.");
		}
	}

	private static int Area(GameItem item)
	{
		return item.GetModifiedItemSize();
	}

	internal IEnumerable<int> RunByContents(Func<IEnumerable<int>, IEnumerable<int>> collect, Action check, Func<bool> eligible, Action<Task<InsertPlan>?> track, Action<SmartInsertRequest> activate)
	{
		PageRouteGesture route = _request.ContentRoute;
		long phase = PageRouteTiming.Start();
		ContentTab[] tabs = _scope.NativeOrder.Select((ClosedInsertScope.Page p) => new ContentTab(p)).ToArray();
		Dictionary<int, ContentTab> byTab = tabs.ToDictionary((ContentTab p) => p.Target.Tab);
		(string Id, long Area, SmartInsertItem[] Items)[] groups = (from g in _request.Items.GroupBy<SmartInsertItem, string>((SmartInsertItem x) => x.Item.identifier, StringComparer.Ordinal)
			select (Id: g.Key, Area: ((IEnumerable<SmartInsertItem>)g).Sum((Func<SmartInsertItem, long>)((SmartInsertItem x) => Area(x.Item))), Items: g.OrderBy((SmartInsertItem x) => x.Item.uniqueId).ThenBy<SmartInsertItem, string>((SmartInsertItem x) => x.QueuedGeometry, StringComparer.Ordinal).ToArray()) into g
			orderby g.Area descending
			select g).ThenBy<(string, long, SmartInsertItem[]), string>(((string Id, long Area, SmartInsertItem[] Items) g) => g.Id, StringComparer.Ordinal).ToArray();
		route.Timing.GroupCount = groups.Length;
		_request.Work.ExtendTo(100);
		NamedTabCaptions.Snapshot captions = (route.UseNames ? NamedTabCaptions.Read(_scope) : null);
		long perGroup = 25000000L / (long)groups.Length;
		foreach (int item4 in collect(ReadIndexes()))
		{
			yield return item4;
		}
		route.Timing.Phase("content-index", phase);
		phase = PageRouteTiming.Start();
		List<(Landing Landing, char Layer)> direct = new List<(Landing, char)>();
		HashSet<GameItem> reserved = new HashSet<GameItem>();
		Dictionary<GameItem, string[]> routedTags = new Dictionary<GameItem, string[]>();
		InsertWork work = _request.Work;
		if (captions != null && !captions.Names.Values.Any((NamedTabCatalog.Name n) => n.Fallback || n.Items.Any((string id) => groups.Any(((string Id, long Area, SmartInsertItem[] Items) g) => g.Id == id)) || n.Tags.Any((string tag) => _request.Items.Any((SmartInsertItem i) => i.Item.itemTypes?.Contains(tag) ?? false))))
		{
			captions = null;
		}
		if (captions != null)
		{
			long namesStart = PageRouteTiming.Start();
			InsertWork trial = new InsertWork(work.Remaining, work.Proof, work.FastShelf);
			foreach (int item5 in PlanDirect(trial, captions.Names))
			{
				yield return item5;
			}
			route.Timing.Phase("named-direct", namesStart);
			if (reserved.Count == _request.Items.Length)
			{
				work = trial;
			}
			else
			{
				captions = null;
				direct.Clear();
				reserved.Clear();
				routedTags.Clear();
				foreach (int item6 in collect(ReadIndexes(reset: true)))
				{
					yield return item6;
				}
			}
		}
		if (captions == null)
		{
			foreach (int item7 in PlanDirect(work, null))
			{
				yield return item7;
			}
		}
		route.Timing.Phase("content-direct", phase);
		route.DirectWorkNs = work.Used;
		Dictionary<GameItem, int?> original;
		if (direct.Count != 0)
		{
			original = new Dictionary<GameItem, int?>();
			phase = PageRouteTiming.Start();
			foreach (int item8 in collect(ReadNativeDestinations()))
			{
				yield return item8;
			}
			route.Timing.Phase("native-prediction", phase);
			Landing[] actions = direct.Select<(Landing, char), Landing>(((Landing Landing, char Layer) x) => x.Landing).ToArray();
			Page[] pages = actions.Select((Landing x) => x.Page).Distinct().ToArray();
			InsertInventorySnapshot[] snapshots = (from g in actions.Select((Landing l) => l.Incoming.Item.Source).Concat(pages.Select((Page p) => p.Target.Grid)).Distinct()
				select new InsertInventorySnapshot(g)).ToArray();
			phase = PageRouteTiming.Start();
			InsertInventorySnapshot[] array = snapshots;
			foreach (InsertInventorySnapshot insertInventorySnapshot in array)
			{
				foreach (int item9 in collect(insertInventorySnapshot.Capture(confirm: false)))
				{
					yield return item9;
				}
			}
			route.Timing.Phase("transaction-capture", phase);
			check();
			phase = PageRouteTiming.Start();
			if (captions != null && !captions.Current(_scope))
			{
				throw new PageRouteGesture.Conflict(0, "tab-name", "unchanged", "renamed while planning");
			}
			ContentTab[] array2 = tabs;
			for (int num2 = 0; num2 < array2.Length; num2++)
			{
				array2[num2].AssertCurrent();
			}
			Page[] array3 = pages;
			for (int num2 = 0; num2 < array3.Length; num2++)
			{
				array3[num2].AssertCurrent();
			}
			Landing[] array4 = actions;
			foreach (Landing landing in array4)
			{
				GameItem item = landing.Incoming.Item.Item;
				List<string> itemTypes = item.itemTypes;
				string[] array5 = routedTags[item];
				IReadOnlyList<string> readOnlyList = itemTypes;
				if (!(readOnlyList ?? Array.Empty<string>()).SequenceEqual(array5))
				{
					throw new PageRouteGesture.Conflict(landing.Page.Target.Tab, "incoming-categories (" + item.uniqueId + ")", string.Join("/", array5), (itemTypes == null) ? "" : string.Join("/", itemTypes));
				}
			}
			route.Timing.Phase("route-revalidation", phase);
			route.Timing.Slice(phase);
			SmartInsertFeedback.Advance(_request.Feedback, InsertPhase.Commit);
			phase = PageRouteTiming.Start();
			try
			{
				Commit(actions, null, snapshots, eligible, routeDirect: true, actions.Length == _request.Items.Length);
			}
			finally
			{
				route.Timing.Phase("commit", phase);
				route.Timing.Slice(phase);
			}
			route.UsedCaptions = captions?.Captions;
			foreach (IGrouping<(ClosedInsertScope.Page, char), (Landing, char)> group in from x in direct
				group x by (Target: x.Landing.Page.Target, Layer: x.Layer))
			{
				route.Received(group.Key.Item1.Grid, reflow: false);
				route.Timing.Selected.Add($"{group.Key.Item2}:{group.Key.Item1.Tab}:direct");
				route.AcceptedUnits += ((IEnumerable<(Landing, char)>)group).Sum((Func<(Landing, char), long>)(((Landing Landing, char Layer) x) => x.Landing.Units));
				if (group.Any<(Landing, char)>(((Landing Landing, char Layer) x) => original[x.Landing.Incoming.Item.Item] != group.Key.Item1.Tab))
				{
					route.ChangedPages.Add((group.Key.Item1.Tab, group.Key.Item2));
				}
			}
		}
		SmartInsertItem[] pending = _request.Items.Where((SmartInsertItem i) => !reserved.Contains(i.Item)).ToArray();
		SmartInsertRequest nativeRequest = _request with
		{
			Items = pending,
			Work = work
		};
		activate(nativeRequest);
		List<SmartInsertItem> remaining = new List<SmartInsertItem>(pending.Length);
		phase = PageRouteTiming.Start();
		foreach (int item10 in collect(ReceiveNative()))
		{
			yield return item10;
		}
		route.Timing.Phase("native-transfer", phase);
		if (_request.Undo.Invalid || pending.Any((SmartInsertItem i) => !_request.Undo.MatchesNativeRemainder(i)))
		{
			throw new OperationCanceledException("Native page transfers could not be verified.");
		}
		SmartInsertRequest smartInsertRequest = nativeRequest with
		{
			Items = remaining.ToArray()
		};
		activate(smartInsertRequest);
		if (route.MakeRoom && remaining.Count != 0)
		{
			ClosedInsertOperation legacy = new ClosedInsertOperation(smartInsertRequest);
			phase = PageRouteTiming.Start();
			foreach (int item11 in legacy.Run(collect, check, eligible, track))
			{
				yield return item11;
			}
			route.Timing.Phase("native-fallback", phase);
			Plan = legacy.Plan;
		}
		if (route.AcceptedUnits > 0 && !_request.Undo.Invalid && _request.Undo.Count != 0)
		{
			activate(nativeRequest with
			{
				Items = Array.Empty<SmartInsertItem>()
			});
			phase = PageRouteTiming.Start();
			InsertInventorySnapshot[] directAfter = route.DirectAfter;
			if (directAfter != null)
			{
				_request.Undo.SealVerifiedClosed(_scope, directAfter);
			}
			else
			{
				foreach (int item12 in collect(_request.Undo.SealClosedSteps(_scope, _request.Undo.Inventories.ToArray())))
				{
					yield return item12;
				}
			}
			route.Timing.Phase("undo-capture", phase);
			route.UndoSealed = true;
		}
		CompleteRouting(route, _request, completed: true);
		Success = route.AcceptedUnits > 0;
		IEnumerable<int> PlanDirect(InsertWork ledger, IReadOnlyDictionary<int, NamedTabCatalog.Name>? names)
		{
			(int Tab, PageContentIndex Index)[] rankedTabs = tabs.Select((ContentTab t) => (Tab: t.Target.Tab, Index: t.Index)).ToArray();
			Dictionary<int, Page> geometry = new Dictionary<int, Page>();
			Dictionary<GameItem, int> reservedStacks = ((names == null) ? null : new Dictionary<GameItem, int>());
			(string Id, long Area, SmartInsertItem[] Items)[] array6 = groups;
			for (int num3 = 0; num3 < array6.Length; num3++)
			{
				(string Id, long Area, SmartInsertItem[] Items) group2 = array6[num3];
				check();
				long directCeiling = ledger.Used + perGroup;
				IEnumerable<SmartInsertItem[]> enumerable;
				if (names != null)
				{
					enumerable = group2.Items.Select((SmartInsertItem i) => new SmartInsertItem[1] { i });
				}
				else
				{
					IEnumerable<SmartInsertItem[]> enumerable2 = new SmartInsertItem[1][] { group2.Items };
					enumerable = enumerable2;
				}
				IEnumerable<SmartInsertItem[]> enumerable3 = enumerable;
				foreach (SmartInsertItem[] item13 in enumerable3)
				{
					Dictionary<GameItem, string[]> itemTags = item13.ToDictionary((SmartInsertItem i) => i.Item, (SmartInsertItem i) => InstanceOrderNative.ReadTypeArray(i.Item));
					string[] tags = itemTags.Values.SelectMany((string[] t) => t).Distinct<string>(StringComparer.Ordinal).ToArray();
					(PageContentIndex.RankedTab, char)[] array7 = NamedTabPreference.Rank(group2.Id, tags, rankedTabs, names).ToArray();
					if (array7.Length != 0)
					{
						Incoming[] incoming = item13.Select((SmartInsertItem i) => new Incoming(i, InventoryTransaction.CaptureInsertGeometryModel(i.Item, i.Id, _request.DefaultOrientation), i.Amount)).ToArray();
						(PageContentIndex.RankedTab Tab, char Layer)[] array8 = array7;
						for (int num4 = 0; num4 < array8.Length; num4++)
						{
							(PageContentIndex.RankedTab, char) tuple = array8[num4];
							PageContentIndex.RankedTab item2 = tuple.Item1;
							char layer = tuple.Item2;
							ContentTab tab = byTab[item2.Tab];
							GameGridInventory grid = tab.Target.Grid;
							if (incoming.All((Incoming i) => ((GameInventory)grid).MayHaveValidInventorySlot(i.Item.Item)))
							{
								if (!geometry.TryGetValue(item2.Tab, out Page page))
								{
									int tab2 = item2.Tab;
									Page value;
									page = (value = new Page(tab.Target, ledger, _request.Items.Length));
									geometry.Add(tab2, value);
									foreach (int item14 in collect(page.ReadRoutingGeometry()))
									{
										yield return item14;
									}
								}
								InsertWork.Page charge = ledger.For((long)page.W * (long)page.H, page.Residents.Length + incoming.Length, ledger.Limit - directCeiling);
								Landing[] chosen = null;
								foreach (int item15 in collect(FindDirect(page, incoming, charge, delegate(Landing[]? a)
								{
									chosen = a;
								}, reservedStacks)))
								{
									yield return item15;
								}
								if (chosen != null)
								{
									Landing[] array9 = chosen;
									foreach (Landing landing2 in array9)
									{
										GameItem item3 = landing2.Incoming.Item.Item;
										direct.Add((landing2, layer));
										reserved.Add(item3);
										routedTags.Add(item3, itemTags[item3]);
										Placement pose = landing2.Pose;
										if ((object)pose != null)
										{
											tab.Index.Add(item3.identifier, landing2.Units, pose.Mask.Area, itemTags[item3]);
										}
									}
									break;
								}
								if (charge.Stopped)
								{
									break;
								}
							}
						}
					}
				}
			}
		}
		IEnumerable<int> ReadIndexes(bool reset = false)
		{
			ContentTab[] array6 = tabs;
			foreach (ContentTab contentTab in array6)
			{
				foreach (int item16 in contentTab.Read(reset))
				{
					yield return item16;
				}
			}
		}
		IEnumerable<int> ReadNativeDestinations()
		{
			foreach (var item17 in direct)
			{
				Landing item2 = item17.Landing;
				GameItem item3 = item2.Incoming.Item.Item;
				SlotMarker val = _scope.Owner.TryFindOneValidInventorySlot(item3);
				object obj;
				if (val == null || val.numTransfer <= 0)
				{
					obj = null;
				}
				else
				{
					GameItem targetItem = val.targetItem;
					obj = ((targetItem != null) ? targetItem.parentInventory : null) ?? val.inventory;
				}
				GameInventory grid = (GameInventory)obj;
				int? num3 = _scope.Pages.FirstOrDefault((ClosedInsertScope.Page p) => (object)p.Grid == grid)?.Tab;
				original.Add(item3, num3);
				route.Timing.Native.Add(num3?.ToString() ?? "-");
				yield return 0;
			}
		}
		IEnumerable<int> ReceiveNative()
		{
			for (int k = 0; k < pending.Length; k++)
			{
				SmartInsertItem smartInsertItem = pending[k];
				NativeInsertUndoCapture.Active = nativeRequest;
				int num3;
				try
				{
					num3 = GraphUtils.TryAcceptAll((GraphNodeStorage)(object)_scope.Owner, smartInsertItem.Item, smartInsertItem.Amount);
				}
				finally
				{
					NativeInsertUndoCapture.Active = null;
				}
				if (num3 != smartInsertItem.Amount || _request.Undo.Invalid)
				{
					route.NativeChanged = true;
				}
				if (num3 > 0 && (object)smartInsertItem.Item.parentInventory == smartInsertItem.Source && smartInsertItem.Item.unitCount > 0)
				{
					remaining.Add(smartInsertItem with
					{
						Amount = num3,
						ObservedCount = smartInsertItem.Item.unitCount,
						QueuedGeometry = UndoInventory.Geometry(smartInsertItem.Item.modifiedShape)
					});
				}
				if (_request.Undo.Invalid || !_request.Undo.MatchesNativeRemainder(smartInsertItem))
				{
					throw new OperationCanceledException("Native page transfer could not be verified.");
				}
				activate(nativeRequest with
				{
					Items = remaining.Concat(pending.Skip(k + 1)).ToArray()
				});
				yield return 0;
			}
		}
	}

	private static IEnumerable<int> FindDirect(Page page, Incoming[] items, InsertWork.Page charge, Action<Landing[]?> done, Dictionary<GameItem, int>? priorStackReservations = null)
	{
		List<Landing> slots = new List<Landing>(items.Length);
		Dictionary<GameItem, int> stackReservations = new Dictionary<GameItem, int>();
		bool accepted = false;
		try
		{
			foreach (Incoming item in items)
			{
				if (!charge.Try(InsertWork.Stage.PagePrelude, 1))
				{
					yield break;
				}
				Landing landing = null;
				GameItem[] array = page.ByType.GetValueOrDefault(item.Item.Item.identifier) ?? Array.Empty<GameItem>();
				foreach (GameItem val in array)
				{
					if (!charge.Try(InsertWork.Stage.LandingProbe))
					{
						yield break;
					}
					if (val.MayStack(item.Item.Item))
					{
						SlotMarker stackSlot = val.GetStackSlot(item.Item.Item);
						if (stackSlot != null && stackSlot.targetItem == val && stackSlot.numTransfer - (priorStackReservations?.GetValueOrDefault(val) ?? 0) - stackReservations.GetValueOrDefault(val) >= item.Units)
						{
							stackReservations[val] = stackReservations.GetValueOrDefault(val) + item.Units;
							landing = new Landing(page, item, item.Units, null, val);
							break;
						}
					}
					yield return 0;
				}
				if (landing == null)
				{
					foreach (Placement item2 in DirectSlotProbes(page, item, item.Units, charge))
					{
						if (item2 != null)
						{
							landing = new Landing(page, item, item.Units, item2, null);
							break;
						}
						yield return 0;
					}
				}
				if (landing == null)
				{
					yield break;
				}
				slots.Add(landing);
				Placement pose = landing.Pose;
				if ((object)pose != null)
				{
					foreach (Cell cell in pose.Mask.Cells)
					{
						page.Free[pose.X + cell.X, pose.Y + cell.Y] = false;
					}
				}
				yield return 0;
			}
			if (priorStackReservations != null)
			{
				foreach (KeyValuePair<GameItem, int> item3 in stackReservations)
				{
					priorStackReservations[item3.Key] = priorStackReservations.GetValueOrDefault(item3.Key) + item3.Value;
				}
			}
			accepted = true;
			done(slots.ToArray());
		}
		finally
		{
			if (!accepted)
			{
				foreach (Landing item4 in slots)
				{
					Placement pose2 = item4.Pose;
					if ((object)pose2 == null)
					{
						continue;
					}
					foreach (Cell cell2 in pose2.Mask.Cells)
					{
						page.Free[pose2.X + cell2.X, pose2.Y + cell2.Y] = true;
					}
				}
			}
		}
	}

	private static IEnumerable<Placement?> DirectSlotProbes(Page page, Incoming i, int left, InsertWork.Page charge)
	{
		GameGridInventory target = page.Target.Grid;
		foreach (Orientation o in i.Model.Orientations)
		{
			for (int y = 0; y + o.Mask.Height <= page.H; y++)
			{
				int x;
				for (x = 0; x + o.Mask.Width <= page.W; x++)
				{
					if (!charge.Try(InsertWork.Stage.LandingProbe, o.Mask.Area))
					{
						yield break;
					}
					if (o.Mask.Cells.All((Cell c) => page.Free[x + c.X, y + c.Y]))
					{
						if (!charge.Try(InsertWork.Stage.PagePrelude, o.Mask.Area))
						{
							yield break;
						}
						Placement placement = new Placement(i.Item.Id, x, y, o.GameOrientation, o.Mask, i.Model.PrimaryCategory, o.Rotated);
						GridShape val = InventoryTransaction.InsertTarget(i.Item.Item, placement, target);
						SlotMarker val2 = ((GameInventory)target).TryInventorySlot(i.Item.Item, left, val, i.Item.Item.modifiedState);
						if (val2 != null && val2.targetItem == null && val2.numTransfer >= left)
						{
							yield return placement;
							yield break;
						}
					}
					yield return null;
				}
			}
		}
	}

	internal static void CompleteRouting(PageRouteGesture route, SmartInsertRequest request, bool completed)
	{
		if (route.Posted)
		{
			return;
		}
		route.Posted = true;
		if (route.AcceptedUnits > 0)
		{
			InsertUndo undo = null;
			if (!request.Undo.Invalid && request.Undo.Count != 0)
			{
				try
				{
					if (!route.UndoSealed)
					{
						request.Undo.SealClosed(request.ClosedScope, request.Undo.Inventories.ToArray());
					}
					ArrangeUndo.RememberInsertion(request.Undo, throwOnFailure: true);
					undo = request.Undo;
				}
				catch (Exception exception)
				{
					SortErrorRecord.External("storage-routing-undo", exception, warning: true);
				}
			}
			foreach (KeyValuePair<GameGridInventory, bool> item in route.Receiving)
			{
				if (item.Value)
				{
					PostInsertArrange.RoomMakingQueued(item.Key);
				}
				else
				{
					PostInsertArrange.RoutedReceipt(item.Key, request.Lifecycle, undo);
				}
			}
			if (!completed)
			{
				return;
			}
			if (route.ChangedPages.Count == 0)
			{
				SmartInsertFeedback.Cancel(request.Feedback);
				return;
			}
			route.Timing.Prompt = ((request.Feedback != null && SettingsRuntime.ShowSmartInsertStatus && SmartInsertFeedback.Visible(request.Feedback)) ? "routed" : "none");
			string[] usedCaptions = route.UsedCaptions;
			if (usedCaptions != null)
			{
				SmartInsertFeedback.NamedRoutedSuccess(request.Feedback, route.ChangedPages, usedCaptions, route.AcceptedUnits < ((IEnumerable<SmartInsertItem>)route.Request.Items).Sum((Func<SmartInsertItem, long>)((SmartInsertItem x) => x.Amount)));
				return;
			}
			string tabs = string.Join("/", from x in route.ChangedPages.Select(((int Tab, char Layer) x) => x.Tab).Distinct()
				orderby x
				select x);
			char layer = ((route.ChangedPages.Select(((int Tab, char Layer) p) => p.Layer).Distinct().Count() == 1) ? route.ChangedPages[0].Layer : 'N');
			SmartInsertFeedback.RoutedSuccess(request.Feedback, tabs, layer, route.AcceptedUnits < ((IEnumerable<SmartInsertItem>)route.Request.Items).Sum((Func<SmartInsertItem, long>)((SmartInsertItem x) => x.Amount)));
		}
		else if (completed)
		{
			SmartInsertFeedback.Cancel(request.Feedback);
			route.Timing.Prompt = "native-failure";
			FacilityDropNotice.For(route.Request.Items[0].Item, request.ClosedScope.Owner).ShowFailure();
		}
	}
}
