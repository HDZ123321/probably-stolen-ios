using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using SmartInventoryArrange.Core;
using SmartInventoryArrange.Migration.Compatibility;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal sealed class InventoryTransaction
{
	internal sealed record FixedPlacementTarget(GameItem Item, GridShape TargetShape, FixedPlacementSearch Search, CapturedInputContext TargetInput, IReadOnlyList<(GameItem Item, string Geometry)> OtherFixed);

	private sealed record Snap(GameItem Item, string StableId, GridShape OriginalShape, LayoutItem Model, bool Flipped);

	private readonly record struct NativeMask(ShapeMask Mask, int OffsetX, int OffsetY);

	private sealed record DiagnosticItem(string StableId, string Name, string ItemId, int Width, int Height, string Type, string[] Categories, int Orientation, bool CanRotate, bool Movable, int OriginalX, int OriginalY);

	internal sealed class LightInsertPage
	{
		private sealed record Item(GameItem Native, string Identifier, int Serial, int Units, int X, int Y, int Width, int Height, int Orientation, bool Flipped, string Mask, bool Movable, bool Host);

		internal readonly record struct Reads(int GridCells, int MaskCells, int Anchored, int Removable, int ItemTypes);

		private readonly Dictionary<string, Item> _byId;

		private readonly GameGridInventory _grid;

		private readonly Item[] _native;

		private readonly int _x;

		private readonly int _y;

		private readonly int _orientation;

		private readonly bool _flipped;

		private readonly bool _preserve;

		private readonly int _rules;

		internal LayoutProblem Problem { get; }

		internal Placement[] Originals { get; }

		internal Reads NativeReads { get; }

		private LightInsertPage(GameGridInventory grid, LayoutProblem problem, Placement[] originals, Item[] native, int x, int y, int orientation, bool flipped, bool preserve, int rules, Reads reads, Dictionary<string, Item> byId)
		{
			_grid = grid;
			Problem = problem;
			Originals = originals;
			_native = native;
			_x = x;
			_y = y;
			_orientation = orientation;
			_flipped = flipped;
			_preserve = preserve;
			_rules = rules;
			NativeReads = reads;
			_byId = byId;
		}

		internal static IEnumerable<int> Steps(GameGridInventory grid, bool preserve, Action<LightInsertPage> complete)
		{
			NativeIdentity.AssertMainThread();
			if (!InventorySortHelper.MaySort(grid) || !InventorySortHelper.CanSort(grid))
			{
				throw new InvalidOperationException("Game reports this inventory cannot be sorted.");
			}
			GridShape val = grid.inventoryShape ?? throw new InvalidOperationException("Inventory has no grid shape.");
			int width = val.width;
			int height = val.height;
			int x0 = val.minX;
			int y0 = val.minY;
			int rotation = val.orientation;
			int rules = FixedRules.Revision;
			bool flipped = val.flipped;
			bool[,] usable = new bool[width, height];
			for (int i = 0; i < height; i++)
			{
				for (int j = 0; j < width; j++)
				{
					usable[j, i] = val.Get(j + x0, i + y0) == 0;
				}
			}
			GameItem[] children = ((GameInventory)grid).childItems.ToArray();
			Dictionary<(string, int), int> counts = new Dictionary<(string, int), int>();
			GameItem[] array = children;
			foreach (GameItem val2 in array)
			{
				if (val2 == null)
				{
					throw new InvalidOperationException("Missing resident in lightweight inventory capture.");
				}
				(string, int) key = (val2.identifier, val2.uniqueId);
				counts[key] = counts.GetValueOrDefault(key) + 1;
			}
			Item[] native = new Item[children.Length];
			Dictionary<string, Item> byId = new Dictionary<string, Item>(children.Length, StringComparer.Ordinal);
			List<(LayoutItem Model, Placement Pose)> movable = new List<(LayoutItem, Placement)>(children.Length);
			List<Placement> fixedItems = new List<Placement>();
			int maskCells = 0;
			int anchors = 0;
			int removables = 0;
			int types = 0;
			for (int l = 0; l < children.Length; l++)
			{
				GameItem item = children[l];
				NativeMask? mask;
				Item item2 = (native[l] = ReadItem(grid, item, preserve, ref maskCells, ref anchors, ref removables, ref types, out mask));
				if (!item2.Host)
				{
					string text = InstanceIdentity.From(item2.Identifier, item2.Serial, l, counts[(item2.Identifier, item2.Serial)]);
					byId.Add(text, item2);
					NativeMask value = mask.Value;
					int num = item2.X + value.OffsetX - x0;
					int num2 = item2.Y + value.OffsetY - y0;
					bool rotated = value.Mask.Width > value.Mask.Height;
					if (!item2.Movable)
					{
						fixedItems.Add(new Placement(text, num, num2, item2.Orientation, value.Mask, "~fixed", Rotated: false));
					}
					else
					{
						movable.Add((new LayoutItem
						{
							StableId = text,
							ItemId = item2.Identifier,
							OriginalMask = value.Mask,
							OriginalX = num,
							OriginalY = num2,
							OriginalOrientation = item2.Orientation,
							Orientations = new Orientation[1]
							{
								new Orientation(item2.Orientation, value.Mask, rotated)
							}
						}, new Placement(text, num, num2, item2.Orientation, value.Mask, "~unknown", rotated)));
					}
				}
				yield return 0;
				NativeIdentity.AssertMainThread();
			}
			movable.Sort(((LayoutItem Model, Placement Pose) a, (LayoutItem Model, Placement Pose) b) => string.CompareOrdinal(a.Model.StableId, b.Model.StableId));
			fixedItems.Sort((Placement a, Placement b) => string.CompareOrdinal(a.StableId, b.StableId));
			LayoutProblem layoutProblem = new LayoutProblem
			{
				Width = width,
				Height = height,
				Usable = usable,
				Items = movable.Select<(LayoutItem, Placement), LayoutItem>(((LayoutItem Model, Placement Pose) m) => m.Model).ToArray(),
				Fixed = fixedItems
			};
			Placement[] array2 = movable.Select<(LayoutItem, Placement), Placement>(((LayoutItem Model, Placement Pose) m) => m.Pose).ToArray();
			DeterministicSolver.ValidateProblem(layoutProblem);
			if (!Native34Solver.ValidateLayout(layoutProblem, array2))
			{
				throw new InvalidOperationException("Lightweight inventory geometry is not a legal original layout.");
			}
			complete(new LightInsertPage(grid, layoutProblem, array2, native, x0, y0, rotation, flipped, preserve, rules, new Reads(width * height, maskCells, anchors, removables, types), byId));
		}

		internal void AssertCurrent()
		{
			NativeIdentity.AssertMainThread();
			GridShape inventoryShape = _grid.inventoryShape;
			List<GameItem> childItems = ((GameInventory)_grid).childItems;
			if (_rules != FixedRules.Revision || inventoryShape == null || inventoryShape.width != Problem.Width || inventoryShape.height != Problem.Height || inventoryShape.minX != _x || inventoryShape.minY != _y || inventoryShape.orientation != _orientation || inventoryShape.flipped != _flipped || childItems.Count != _native.Length)
			{
				throw new OperationCanceledException("Lightweight page fingerprint changed.");
			}
			for (int i = 0; i < Problem.Height; i++)
			{
				for (int j = 0; j < Problem.Width; j++)
				{
					if (inventoryShape.Get(j + _x, i + _y) == 0 != Problem.Usable[j, i])
					{
						throw new OperationCanceledException("Lightweight page usable cells changed.");
					}
				}
			}
			int scanned = 0;
			int anchors = 0;
			int removables = 0;
			int categories = 0;
			for (int k = 0; k < _native.Length; k++)
			{
				GameItem val = childItems[k];
				if (val != _native[k].Native || ReadItem(_grid, val, _preserve, ref scanned, ref anchors, ref removables, ref categories, out var _) != _native[k])
				{
					throw new OperationCanceledException("Lightweight page resident changed.");
				}
			}
		}

		internal IEnumerable<int> Expand(bool defaultOrientation, Action<LayoutProblem, Placement[]> complete)
		{
			List<LayoutItem> items = new List<LayoutItem>(Problem.Items.Count);
			HashSet<string> allCategories = new HashSet<string>(StringComparer.Ordinal);
			Dictionary<(string, int), IReadOnlyList<Orientation>> rotations = new Dictionary<(string, int), IReadOnlyList<Orientation>>();
			foreach (Placement item in Problem.Fixed)
			{
				allCategories.UnionWith(Categories(_byId[item.StableId].Native));
			}
			foreach (LayoutItem item2 in Problem.Items)
			{
				GameItem native = _byId[item2.StableId].Native;
				List<string> list = Categories(native);
				allCategories.UnionWith(list);
				string primaryCategory = list.OrderBy(CategoryRank).ThenBy<string, string>((string c) => c, StringComparer.Ordinal).First();
				ShapeMask shape = item2.OriginalMask;
				int originalOrientation = item2.OriginalOrientation;
				(string, int) key = (shape.Signature, originalOrientation);
				IReadOnlyList<Orientation> value;
				if ((originalOrientation < 0 || originalOrientation > 3) ? true : false)
				{
					value = BuildOrientations(native.modifiedShape);
				}
				else if (!rotations.TryGetValue(key, out value))
				{
					HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
					List<Orientation> list2 = new List<Orientation>();
					for (int num = 0; num < 4; num++)
					{
						int turn = (num - originalOrientation + 4) % 4;
						ShapeMask shapeMask = ((turn == 0) ? shape : new ShapeMask(shape.Cells.Select((Cell c) => turn switch
						{
							1 => new Cell(c.Y, shape.Width - 1 - c.X), 
							2 => new Cell(shape.Width - 1 - c.X, shape.Height - 1 - c.Y), 
							_ => new Cell(shape.Height - 1 - c.Y, c.X), 
						})));
						if (hashSet.Add(shapeMask.Signature))
						{
							list2.Add(new Orientation(num, shapeMask, shapeMask.Width > shapeMask.Height));
						}
					}
					value = (from o in list2
						orderby o.Mask.Height > o.Mask.Width descending, o.Mask.Height - o.Mask.Width descending, o.GameOrientation
						select o).ToArray();
					rotations.Add(key, value);
				}
				IReadOnlyList<Orientation> orientations = DefaultOrientationPolicy.Allowed(defaultOrientation, SupplyCrateOrientationPolicy.Allowed(list, value), list);
				items.Add(new LayoutItem
				{
					StableId = item2.StableId,
					ItemId = item2.ItemId,
					Categories = list,
					PrimaryCategory = primaryCategory,
					OriginalMask = shape,
					OriginalX = item2.OriginalX,
					OriginalY = item2.OriginalY,
					OriginalOrientation = originalOrientation,
					VisualPriority = VisualPriority(primaryCategory),
					Orientations = orientations
				});
				yield return 0;
				NativeIdentity.AssertMainThread();
			}
			AssertCurrent();
			Dictionary<string, int> dictionary = allCategories.OrderBy(CategoryRank).ThenBy<string, string>((string x) => x, StringComparer.Ordinal).Select((string c, int i) => (c: c, i: i))
				.ToDictionary<(string, int), string, int>(((string c, int i) x) => x.c, ((string c, int i) x) => x.i, StringComparer.Ordinal);
			if (!dictionary.ContainsKey("~unknown"))
			{
				dictionary["~unknown"] = dictionary.Count;
			}
			Placement[] arg = Originals.Select((Placement x, int i) => x with
			{
				Category = items[i].PrimaryCategory
			}).ToArray();
			complete(new LayoutProblem
			{
				Width = Problem.Width,
				Height = Problem.Height,
				Usable = Problem.Usable,
				Fixed = Problem.Fixed,
				Items = items.ToArray(),
				CategoryOrder = dictionary
			}, arg);
		}

		internal void ApplyLocal(IReadOnlyList<Placement> residents, int expectedMoves)
		{
			//IL_0112: Unknown result type (might be due to invalid IL or missing references)
			AssertCurrent();
			if (!Native34Solver.ValidateLayout(Problem, residents))
			{
				throw new InvalidOperationException("Invalid lightweight translation.");
			}
			Dictionary<string, Placement> dictionary = Originals.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
			List<GameItem> list = Originals.Select((Placement p) => _byId[p.StableId].Native).ToList();
			List<(GameItem, GridShape)> list2 = new List<(GameItem, GridShape)>();
			foreach (Placement resident in residents)
			{
				Placement placement = dictionary[resident.StableId];
				Item item = _byId[resident.StableId];
				if (placement.GameOrientation != resident.GameOrientation || placement.Mask.Signature != resident.Mask.Signature)
				{
					throw new InvalidOperationException("Lightweight translation changed a native pose.");
				}
				if (resident.X != placement.X || resident.Y != placement.Y)
				{
					GridShape val = new GridShapeBuilder(item.Native.modifiedShape).SetPosition(item.X + resident.X - placement.X, item.Y + resident.Y - placement.Y).Build();
					if (!((GameInventory)_grid).CheckShapePlacement(item.Native, val, list))
					{
						throw new InvalidOperationException("Native collision rejected local translation.");
					}
					list2.Add((item.Native, val));
				}
			}
			if (list2.Count != expectedMoves)
			{
				throw new InvalidOperationException("Local translation move count changed.");
			}
			AssertCurrent();
			foreach (var item2 in list2)
			{
				item2.Item1.modifiedShape = item2.Item2;
			}
			foreach (var item3 in list2)
			{
				if (!((GameInventory)_grid).CheckInventorySlotStillValid(item3.Item1, item3.Item2, item3.Item1.modifiedState))
				{
					throw new InvalidOperationException("Native slot rejected local translation.");
				}
			}
		}

		internal void AssertResidents(IReadOnlyList<Placement> residents)
		{
			foreach (Placement item2 in residents.Concat(Problem.Fixed))
			{
				Item item = _byId[item2.StableId];
				if ((object)item.Native.parentInventory != _grid || item.Native.modifiedShape.flipped != item.Flipped || !MatchesInsertTarget(item.Native, item2, _grid))
				{
					throw new InvalidOperationException("Lightweight commit changed an unapproved resident pose.");
				}
			}
		}

		private static Item ReadItem(GameGridInventory grid, GameItem item, bool preserve, ref int scanned, ref int anchors, ref int removables, ref int categories, out NativeMask? mask)
		{
			GridShape val = item.modifiedShape ?? throw new InvalidOperationException("Resident has no shape.");
			string identifier = item.identifier;
			int minX = val.minX;
			int minY = val.minY;
			int globalWidth = val.globalWidth;
			int globalHeight = val.globalHeight;
			List<Cell> list = new List<Cell>();
			int num = int.MaxValue;
			int num2 = int.MaxValue;
			scanned += globalWidth * globalHeight;
			for (int i = 0; i < globalHeight; i++)
			{
				for (int j = 0; j < globalWidth; j++)
				{
					if (val.Get(minX + j, minY + i) != 0)
					{
						list.Add(new Cell(j, i));
						num = Math.Min(num, j);
						num2 = Math.Min(num2, i);
					}
				}
			}
			bool flag = list.Count == 0 && ExpandedStorageHost.IsKnownId(identifier);
			if (!flag && list.Count == 0)
			{
				throw new InvalidOperationException("Item has an empty collision mask.");
			}
			mask = (flag ? ((NativeMask?)null) : new NativeMask?(new NativeMask(ShapeMask.FromScannedRows(list, num, num2), num, num2)));
			if ((object)item.parentInventory != grid)
			{
				throw new OperationCanceledException("Lightweight resident no longer has this page as parent.");
			}
			bool flag2 = false;
			if (!flag)
			{
				anchors++;
				if (!NativeRules.IsAnchored(item))
				{
					removables++;
					flag2 = item.MayRemove();
					if (flag2 && preserve)
					{
						categories++;
						flag2 = !FixedRules.PreserveGeometry(item);
					}
				}
			}
			return new Item(item, identifier, item.uniqueId, item.unitCount, minX, minY, globalWidth, globalHeight, val.orientation, val.flipped, mask?.Mask.Signature ?? "", flag2, flag);
		}
	}

	internal sealed class PostInsertSnapshot
	{
		private readonly record struct Member(GameItem Item, GameInventory? Parent, GridShape Shape, int Id, int Count, string Identifier, string[] Types, CapturedNativeState State);

		private readonly InventoryTransaction _tx;

		private readonly Member[] _members;

		internal PostInsertSnapshot(InventoryTransaction tx)
		{
			NativeIdentity.AssertMainThread();
			_tx = tx;
			_members = new Member[tx._allOriginal.Count];
			for (int i = 0; i < _members.Length; i++)
			{
				var (val, shape) = tx._allOriginal[i];
				_members[i] = new Member(val, val.parentInventory, shape, val.uniqueId, val.unitCount, val.identifier, InstanceOrderNative.ReadTypeArray(val), tx._stateBaseline[NativeIdentity.Of(val)]);
			}
		}

		internal bool Matches()
		{
			NativeIdentity.AssertMainThread();
			List<GameItem> childItems = ((GameInventory)_tx._inventory).childItems;
			if (childItems.Count != _members.Length)
			{
				return false;
			}
			GridShape inventoryShape = _tx._inventory.inventoryShape;
			if (inventoryShape == null || inventoryShape.minX != _tx._originX || inventoryShape.minY != _tx._originY || inventoryShape.width != _tx.Width || inventoryShape.height != _tx.Height)
			{
				return false;
			}
			for (int i = 0; i < _tx.Height; i++)
			{
				for (int j = 0; j < _tx.Width; j++)
				{
					if (inventoryShape.Get(j + _tx._originX, i + _tx._originY) == 0 != _tx.Problem.Usable[j, i])
					{
						return false;
					}
				}
			}
			for (int k = 0; k < childItems.Count; k++)
			{
				GameItem val = childItems[k];
				Member member = _members[k];
				if (val == null || val != member.Item || val.parentInventory != member.Parent || val.uniqueId != member.Id || val.identifier != member.Identifier || val.unitCount != member.Count)
				{
					return false;
				}
				if (!SameShape(val.modifiedShape, member.Shape) || !SameTags(val, member.State))
				{
					return false;
				}
				List<string> itemTypes = val.itemTypes;
				if ((itemTypes?.Count ?? 0) != member.Types.Length)
				{
					return false;
				}
				for (int l = 0; l < member.Types.Length; l++)
				{
					if (itemTypes[l] != member.Types[l])
					{
						return false;
					}
				}
			}
			return true;
		}

		private static bool SameShape(GridShape? shape, GridShape old)
		{
			if (shape == null || shape.minX != old.minX || shape.minY != old.minY || shape.orientation != old.orientation || shape.flipped != old.flipped || shape.globalWidth != old.globalWidth || shape.globalHeight != old.globalHeight)
			{
				return false;
			}
			int minX = old.minX;
			int minY = old.minY;
			for (int i = minY; i < minY + old.globalHeight; i++)
			{
				for (int j = minX; j < minX + old.globalWidth; j++)
				{
					if (shape.Get(j, i) != old.Get(j, i))
					{
						return false;
					}
				}
			}
			return true;
		}

		private static bool SameTags(GameItem item, CapturedNativeState expected)
		{
			ReadOnlySpan<StateTag> tags = expected.Tags;
			TagSystem state = item.state;
			Dictionary<string, TagState> dictionary = ((state != null) ? state.dict : null);
			if (dictionary == null)
			{
				return tags.Length == 0;
			}
			if (dictionary.Count != tags.Length)
			{
				return false;
			}
			ReadOnlySpan<StateTag> readOnlySpan = tags;
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				StateTag stateTag = readOnlySpan[i];
				if (!dictionary.TryGetValue(stateTag.Key, out var value))
				{
					return false;
				}
				if (value == null)
				{
					if (!stateTag.Missing)
					{
						return false;
					}
					continue;
				}
				if (stateTag.Missing || value.identifier != stateTag.Identifier || value.valueEnabled != stateTag.Enabled || value.valueInt != stateTag.Int || value.valueLong != stateTag.Long || value.valueBool != stateTag.Bool || value.valueString != stateTag.Text || BitConverter.SingleToInt32Bits(value.valueFloat) != stateTag.FloatBits)
				{
					return false;
				}
				if (BitConverter.DoubleToInt64Bits(value.valueDouble) != stateTag.DoubleBits && (!TemperatureDriftGuard.Thermal(stateTag) || !double.IsFinite(value.valueDouble)))
				{
					return false;
				}
			}
			return true;
		}
	}

	private readonly GameGridInventory _inventory;

	private readonly bool _keepContainers;

	private HashSet<GameItem>? _altPressed;

	private readonly bool _defaultOrientation;

	private readonly IReadOnlyDictionary<IntPtr, bool> _capturedWindowPresence;

	private InventoryObservation _capturedObservation;

	private readonly NativeValidationEvidence _validationEvidence;

	private Dictionary<IntPtr, CapturedNativeState> _stateBaseline;

	private readonly NativeStateReuse _stateReuse;

	private readonly Dictionary<IntPtr, CapturedInputContext> _inputBaseline;

	private readonly Lazy<InstanceOrderInfo[]> _instanceOrderValues;

	private readonly IReadOnlyDictionary<string, ModuleSeries>? _moduleSeries;

	private readonly Lazy<string> _sessionContext;

	private readonly CapturedNativeState[] _initialStates;

	private string _instanceOrderingNotes = "";

	private readonly List<Snap> _movable;

	private readonly List<(GameItem item, GridShape shape)> _allOriginal;

	private readonly int _originX;

	private readonly int _originY;

	private IReadOnlyList<DiagnosticItem>? _diagnostics;

	private readonly DetailedExport? _export;

	private readonly IReadOnlyList<(LayoutItem Model, bool Movable, GameItem Item)> _capturedModels;

	private static readonly string[] CategoryRanks = new string[20]
	{
		"container", "storage", "bag", "backpack", "machine", "device", "equipment", "appliance", "weapon", "ammo",
		"armor", "medical", "med", "food", "drink", "tool", "material", "component", "valuable", "misc"
	};

	internal bool DefaultOrientation => _defaultOrientation;

	public int PreservedContainerCount { get; }

	private InstanceOrderInfo[] _instanceOrder => _instanceOrderValues.Value;

	internal bool DetailedEnabled => _export != null;

	public string SessionContext => _sessionContext.Value;

	public LayoutProblem Problem { get; }

	public IReadOnlyList<Placement> OriginalPlacements { get; }

	public int Width => Problem.Width;

	public int Height => Problem.Height;

	public int MovableCount => _movable.Count;

	public int FixedCount => Problem.Fixed.Count;

	public int CategoryCount => Problem.Items.Select((LayoutItem i) => i.PrimaryCategory).Distinct<string>(StringComparer.Ordinal).Count();

	public int MultiCategoryCount => Problem.Items.Count((LayoutItem i) => i.Categories.Count > 1);

	public int UnknownCategoryCount => Problem.Items.Count((LayoutItem i) => i.PrimaryCategory == "~unknown");

	private IReadOnlyList<DiagnosticItem> DiagnosticItems => _diagnostics ?? (_diagnostics = _capturedModels.Select<(LayoutItem, bool, GameItem), DiagnosticItem>(delegate((LayoutItem Model, bool Movable, GameItem Item) x)
	{
		LayoutItem item = x.Model;
		ShapeMask originalMask = item.OriginalMask;
		return new DiagnosticItem(item.StableId, x.Item.GetDisplayName(true) ?? "", item.ItemId, originalMask.Width, originalMask.Height, item.PrimaryCategory, item.Categories.ToArray(), item.OriginalOrientation, item.Orientations.Count > 1, x.Movable, item.OriginalX, item.OriginalY);
	}).ToArray());

	internal string RollbackStatus { get; private set; } = "not-attempted";

	internal Exception? RollbackException { get; private set; }

	internal GameGridInventory UndoTarget => _inventory;

	internal static AltCrossTransfer? PrepareAltCross(InventoryTransaction source, InventoryTransaction target, GameItem dragged, GridShape shape, InsertInventorySnapshot originalSource, InsertInventorySnapshot originalTarget)
	{
		string id = source._capturedModels.Single<(LayoutItem, bool, GameItem)>(((LayoutItem Model, bool Movable, GameItem Item) x) => x.Item == dragged).Item1.StableId;
		HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal) { id };
		NativeMask nativeMask = ReadNativeMask(shape);
		Placement anchor = new Placement("alt-drag:" + id, shape.minX + nativeMask.OffsetX - target._originX, shape.minY + nativeMask.OffsetY - target._originY, shape.orientation, nativeMask.Mask, "~fixed", nativeMask.Mask.Width > nativeMask.Mask.Height);
		HashSet<GameItem> blocking = FixedPlacementController.Blockers(target._inventory, dragged, shape).ToHashSet();
		Dictionary<string, GameItem> dictionary = new Dictionary<string, GameItem>(StringComparer.Ordinal);
		List<LayoutItem> list = new List<LayoutItem>();
		foreach (var item in target._capturedModels.Where<(LayoutItem, bool, GameItem)>(((LayoutItem Model, bool Movable, GameItem Item) m) => blocking.Contains(m.Item)))
		{
			if (!item.Item2)
			{
				return null;
			}
			string text = "alt-return:" + item.Item1.StableId;
			var (layoutItem, _, _) = item;
			list.Add(new LayoutItem
			{
				StableId = text,
				ItemId = layoutItem.ItemId,
				PrimaryCategory = layoutItem.PrimaryCategory,
				Categories = layoutItem.Categories,
				Orientations = new Orientation[1]
				{
					new Orientation(layoutItem.OriginalOrientation, layoutItem.OriginalMask, Rotated: false)
				}
			});
			dictionary.Add(text, item.Item3);
		}
		AltCrossInput input = new AltCrossInput(AltCrossInput.Without(source.Problem, ids), source.OriginalPlacements.Where((Placement p) => p.StableId != id).ToArray(), target.Problem, target.OriginalPlacements.ToArray(), anchor, list.ToArray());
		Dictionary<string, GameItem> dictionary2 = source._capturedModels.Where<(LayoutItem, bool, GameItem)>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Movable && m.Item != dragged).ToDictionary<(LayoutItem, bool, GameItem), string, GameItem>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Model.StableId, ((LayoutItem Model, bool Movable, GameItem Item) m) => m.Item, StringComparer.Ordinal);
		foreach (KeyValuePair<string, GameItem> item2 in dictionary)
		{
			dictionary2.Add(item2.Key, item2.Value);
		}
		Dictionary<string, GameItem> targetItems = target._capturedModels.Where<(LayoutItem, bool, GameItem)>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Movable).ToDictionary<(LayoutItem, bool, GameItem), string, GameItem>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Model.StableId, ((LayoutItem Model, bool Movable, GameItem Item) m) => m.Item, StringComparer.Ordinal);
		return new AltCrossTransfer(input, originalSource, originalTarget, dictionary2, targetItems, dragged, shape.Clone());
	}

	internal FixedPlacementTarget? PrepareFixedPlacement(GameItem item, GridShape target)
	{
		NativeIdentity.AssertMainThread();
		if (!FixedPlacementController.EligibleItem(item) || (object)item.parentInventory != _inventory)
		{
			return null;
		}
		(LayoutItem, bool, GameItem) tuple = _capturedModels.SingleOrDefault<(LayoutItem, bool, GameItem)>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Item == item);
		if (tuple.Item1 == null)
		{
			return null;
		}
		string id = tuple.Item1.StableId;
		Placement placement = (tuple.Item2 ? OriginalPlacements.Single((Placement p) => p.StableId == id)with
		{
			Category = "~fixed"
		} : Problem.Fixed.Single((Placement p) => p.StableId == id));
		LayoutProblem source = (tuple.Item2 ? new LayoutProblem
		{
			Width = Width,
			Height = Height,
			Usable = Problem.Usable,
			Fixed = Problem.Fixed.Append(placement).ToArray(),
			Items = Problem.Items.Where((LayoutItem i) => i.StableId != id).ToArray(),
			CategoryOrder = Problem.CategoryOrder
		} : Problem);
		IReadOnlyList<Placement> readOnlyList;
		if (!tuple.Item2)
		{
			readOnlyList = OriginalPlacements;
		}
		else
		{
			IReadOnlyList<Placement> readOnlyList2 = OriginalPlacements.Where((Placement p) => p.StableId != id).ToArray();
			readOnlyList = readOnlyList2;
		}
		IReadOnlyList<Placement> originals = readOnlyList;
		NativeMask nativeMask = ReadNativeMask(target);
		Placement exact = placement with
		{
			X = target.minX + nativeMask.OffsetX - _originX,
			Y = target.minY + nativeMask.OffsetY - _originY,
			GameOrientation = target.orientation,
			Mask = nativeMask.Mask,
			Rotated = (nativeMask.Mask.Width > nativeMask.Mask.Height)
		};
		FixedPlacementSearch fixedPlacementSearch = FixedPlacementSearch.Create(source, originals, exact);
		if (fixedPlacementSearch == null)
		{
			return null;
		}
		(GameItem, string)[] otherFixed = (from m in _capturedModels
			where !m.Movable && m.Item != item
			select (Item: m.Item, UndoInventory.Geometry(m.Item.modifiedShape))).ToArray();
		return new FixedPlacementTarget(item, target.Clone(), fixedPlacementSearch, InputContext(item, target), otherFixed);
	}

	internal InsertUndo CreateAltPlacementUndo()
	{
		InsertUndo insertUndo = new InsertUndo
		{
			AltPlacement = true
		};
		foreach (var (val, shape) in _allOriginal)
		{
			if (UndoInventory.Geometry(val.modifiedShape) != UndoInventory.Geometry(shape))
			{
				insertUndo.Note(val, InsertUndo.Pose.Original(_inventory, val.unitCount, shape), InsertUndo.Pose.Read(val));
			}
		}
		return insertUndo;
	}

	internal FixedPlacementPlan? PlanFixedPlacement(FixedPlacementSearch search, CancellationToken token)
	{
		return search.Solve(_defaultOrientation, token, (LayoutResult result) => OrderInstances(result, search.Problem));
	}

	internal void ApplyFixedPlacement(FixedPlacementTarget target, FixedPlacementPlan plan)
	{
		if (!Native34Solver.ValidateLayout(target.Search.Problem, plan.Movables))
		{
			throw new InvalidOperationException("Fixed placement did not contain a complete legal layout.");
		}
		ApplyCore(plan.Movables, plan.LocalMoves, target, plan.KeepResidentPoses);
	}

	internal void PrepareManaged()
	{
		CapturedNativeState[] initialStates = _initialStates;
		for (int i = 0; i < initialStates.Length; i++)
		{
			_ = initialStates[i].Snapshot.Fingerprint;
		}
		_ = SessionContext;
		_ = _instanceOrder;
	}

	internal void PrepareManaged(CancellationToken cancellation)
	{
		CapturedNativeState[] initialStates = _initialStates;
		foreach (CapturedNativeState obj in initialStates)
		{
			cancellation.ThrowIfCancellationRequested();
			_ = obj.Snapshot.Fingerprint;
		}
		cancellation.ThrowIfCancellationRequested();
		_ = SessionContext;
		cancellation.ThrowIfCancellationRequested();
		_ = _instanceOrder;
	}

	private InventoryTransaction(GameGridInventory inventory, List<Snap> movable, List<(GameItem, GridShape)> allOriginal, LayoutProblem problem, IReadOnlyList<Placement> originals, int originX, int originY, IReadOnlyList<(LayoutItem Model, bool Movable, GameItem Item)> capturedModels, InventoryObservation capturedObservation, bool keepContainers, IReadOnlyDictionary<IntPtr, bool> windowPresence, int preservedContainerCount, Dictionary<IntPtr, CapturedNativeState> states, Dictionary<IntPtr, CapturedInputContext> inputs, CapturedOrder[] orderValues, IReadOnlyDictionary<string, ModuleSeries>? moduleSeries, DetailedExport? export)
	{
		InventoryTransaction inventoryTransaction = this;
		_export = export;
		_defaultOrientation = SettingsRuntime.DefaultOrientation;
		_inventory = inventory;
		_capturedObservation = capturedObservation;
		_validationEvidence = new NativeValidationEvidence(capturedObservation);
		_stateBaseline = states;
		_initialStates = states.Values.ToArray();
		_inputBaseline = inputs;
		_stateReuse = new NativeStateReuse(states);
		_keepContainers = keepContainers;
		_capturedWindowPresence = windowPresence;
		PreservedContainerCount = preservedContainerCount;
		_instanceOrderValues = new Lazy<InstanceOrderInfo[]>(() => orderValues.Select((CapturedOrder o) => o.Materialize()).ToArray());
		_moduleSeries = moduleSeries;
		_movable = movable;
		_allOriginal = allOriginal;
		Problem = problem;
		OriginalPlacements = originals;
		_originX = originX;
		_originY = originY;
		_capturedModels = capturedModels;
		string inventoryPointer = NativeIdentity.Of(inventory).ToString();
		var windows = (from x in windowPresence
			orderby x.Key.ToInt64()
			select new
			{
				pointer = x.Key.ToString(),
				exists = x.Value
			}).ToArray();
		(string Pointer, CapturedNativeState State)[] instances = allOriginal.Select<(GameItem, GridShape), (string, CapturedNativeState)>(delegate((GameItem, GridShape) x)
		{
			IntPtr key = NativeIdentity.Of(x.Item1);
			return (Pointer: key.ToString(), State: states[key]);
		}).OrderBy<(string, CapturedNativeState), string>(((string Pointer, CapturedNativeState State) x) => x.Pointer, StringComparer.Ordinal).ToArray();
		var movableIdentity = movable.Select((Snap x) => new
		{
			StableId = x.StableId,
			pointer = NativeIdentity.Of(x.Item).ToString()
		}).OrderBy(x => x.StableId, StringComparer.Ordinal).ToArray();
		_sessionContext = new Lazy<string>(() => FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(GameJson.SerializeToUtf8Bytes(new
		{
			defaultOrientation = inventoryTransaction._defaultOrientation,
			inventory = inventoryPointer,
			originX = originX,
			originY = originY,
			keepContainers = keepContainers,
			windows = windows,
			instances = instances.Select(((string Pointer, CapturedNativeState State) x) => new
			{
				pointer = x.Pointer,
				state = x.State.Snapshot.SessionToken
			}),
			movableIdentity = movableIdentity
		}))));
	}

	private static bool PreserveItem(GameItem item, bool hasContentWindow)
	{
		return FixedRules.Preserve(item, hasContentWindow);
	}

	public static InventoryTransaction Capture(GameGridInventory inventory, bool keepContainers = false)
	{
		InventoryTransaction result = null;
		foreach (int item in CaptureSteps(inventory, keepContainers, delegate(InventoryTransaction tx)
		{
			result = tx;
		}, MonoDiagnostics.CreateExport()))
		{
			_ = item;
		}
		return result ?? throw new InvalidOperationException("Capture did not produce a transaction.");
	}

	internal static IEnumerable<int> CaptureSteps(GameGridInventory inventory, bool keepContainers, Action<InventoryTransaction> complete, DetailedExport? export = null, HashSet<GameItem>? altPressed = null)
	{
		NativeIdentity.AssertMainThread();
		if (altPressed == null && (!InventorySortHelper.MaySort(inventory) || !InventorySortHelper.CanSort(inventory)))
		{
			throw new InvalidOperationException("Game reports this inventory cannot be sorted.");
		}
		GridShape val = inventory.inventoryShape ?? throw new InvalidOperationException("Inventory has no grid shape.");
		int width = val.width;
		int height = val.height;
		int originX = val.minX;
		int originY = val.minY;
		bool defaultOrientation = SettingsRuntime.DefaultOrientation;
		bool[,] usable = new bool[width, height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				usable[j, i] = val.Get(j + originX, i + originY) == 0;
			}
		}
		string capturedGeometry = Geometry(inventory);
		GameItem[] children = ((GameInventory)inventory).childItems.ToArray();
		int num = children.Length;
		Dictionary<IntPtr, bool> windowPresence = new Dictionary<IntPtr, bool>((keepContainers && altPressed == null) ? num : 0);
		int preservedContainerCount = 0;
		List<(LayoutItem Model, bool Movable, GameItem Item)> capturedModels = new List<(LayoutItem, bool, GameItem)>(num);
		List<SnapshotItem> observedItems = new List<SnapshotItem>(num);
		Dictionary<IntPtr, CapturedNativeState> states = new Dictionary<IntPtr, CapturedNativeState>(num);
		Dictionary<IntPtr, CapturedInputContext> inputs = new Dictionary<IntPtr, CapturedInputContext>(num);
		Dictionary<string, ModuleSeries> moduleSeries = null;
		List<Snap> movable = new List<Snap>(num);
		List<Placement> fixedItems = new List<Placement>();
		List<(GameItem, GridShape)> allOriginal = new List<(GameItem, GridShape)>(num);
		List<(GameItem item, string id, GridShape shape, List<string> categories, bool movable)> raw = new List<(GameItem, string, GridShape, List<string>, bool)>(num);
		CaptureValueScratch.Lifetime captureLease = CaptureValueScratch.Take(num);
		try
		{
			CaptureValueScratch captureValues = captureLease.Values;
			Dictionary<string, int> idCounts = new Dictionary<string, int>(num, StringComparer.Ordinal);
			foreach (GameItem val2 in children)
			{
				if (val2 != null && val2.modifiedShape != null)
				{
					string key = $"{val2.identifier}\u001f{val2.uniqueId:D10}";
					idCounts[key] = idCounts.GetValueOrDefault(key) + 1;
				}
			}
			for (int l = 0; l < children.Length; l++)
			{
				using (captureValues.Enter())
				{
					GameItem val3 = children[l];
					if (val3 == null || val3.modifiedShape == null)
					{
						throw new InvalidOperationException($"Snapshot capture: missing item or shape at child={l}.");
					}
					string text = StableId(val3, l, idCounts);
					List<string> list = Categories(val3);
					bool flag = !NativeRules.IsAnchored(val3) && val3.MayRemove() && SnapshotConsistency.SameNativeObject(NativeIdentity.Of(val3.parentInventory), NativeIdentity.Of(inventory));
					if (altPressed == null && keepContainers)
					{
						bool flag2 = val3.contentWindow != null;
						windowPresence.Add(NativeIdentity.Of(val3), flag2);
						if (PreserveItem(val3, flag2))
						{
							if (flag)
							{
								preservedContainerCount++;
							}
							flag = false;
						}
					}
					if (altPressed != null)
					{
						flag = flag && FixedPlacementController.EligibleItem(val3) && (!keepContainers || altPressed.Contains(val3) || !FixedPlacementController.ProtectedResident(val3));
					}
					bool num2 = ExpandedStorageHost.Is(val3);
					if (num2)
					{
						flag = false;
					}
					CapturedNativeState capturedNativeState = InstanceOrderNative.CaptureRaw(val3, forCapture: true);
					states.Add(NativeIdentity.Of(val3), capturedNativeState);
					if (flag && list.Contains("MODULE"))
					{
						ModuleSeries moduleSeries2 = ModuleVisualOrder.Classify(val3.identifier, capturedNativeState.ModuleType);
						if (moduleSeries2 != ModuleSeries.None)
						{
							Dictionary<string, ModuleSeries> dictionary = moduleSeries;
							if (dictionary == null)
							{
								Dictionary<string, ModuleSeries> dictionary2;
								moduleSeries = (dictionary2 = new Dictionary<string, ModuleSeries>(StringComparer.Ordinal));
								dictionary = dictionary2;
							}
							dictionary.Add(text, moduleSeries2);
						}
					}
					observedItems.Add(Observe(val3, text, flag, capturedNativeState));
					if (!num2)
					{
						inputs.Add(NativeIdentity.Of(val3), InputContext(val3, null, forCapture: true));
					}
					GridShape val4 = val3.modifiedShape.Clone();
					allOriginal.Add((val3, val4));
					if (!num2)
					{
						raw.Add((val3, text, val4, list, flag));
					}
				}
				yield return 0;
				NativeIdentity.AssertMainThread();
			}
			Dictionary<string, int> order = raw.SelectMany<(GameItem, string, GridShape, List<string>, bool), string>(((GameItem item, string id, GridShape shape, List<string> categories, bool movable) r) => r.categories).Distinct<string>(StringComparer.Ordinal).OrderBy(CategoryRank)
				.ThenBy<string, string>((string x) => x, StringComparer.Ordinal)
				.Select((string c, int item) => (c: c, i: item))
				.ToDictionary<(string, int), string, int>(((string c, int i) x) => x.c, ((string c, int i) x) => x.i, StringComparer.Ordinal);
			if (!order.ContainsKey("~unknown"))
			{
				order["~unknown"] = order.Count;
			}
			foreach (var item in raw.OrderBy<(GameItem, string, GridShape, List<string>, bool), string>(((GameItem item, string id, GridShape shape, List<string> categories, bool movable) x) => x.id, StringComparer.Ordinal))
			{
				using (captureValues.Enter())
				{
					string text2 = "~unknown";
					int num3 = int.MaxValue;
					foreach (string item2 in item.Item4)
					{
						int num4 = CategoryRank(item2);
						if (num4 < num3 || (num4 == num3 && string.CompareOrdinal(item2, text2) < 0))
						{
							text2 = item2;
							num3 = num4;
						}
					}
					IReadOnlyList<Orientation> orientations = DefaultOrientationPolicy.Allowed(defaultOrientation, SupplyCrateOrientationPolicy.Allowed(item.Item4, BuildOrientations(item.Item3, forCapture: true)), item.Item4);
					NativeMask nativeMask = ReadNativeMask(item.Item3, forCapture: true);
					LayoutItem layoutItem = new LayoutItem
					{
						StableId = item.Item2,
						ItemId = item.Item1.identifier,
						PrimaryCategory = text2,
						Categories = item.Item4,
						Orientations = orientations,
						OriginalMask = nativeMask.Mask,
						OriginalOrientation = item.Item3.orientation,
						OriginalX = item.Item3.minX + nativeMask.OffsetX - originX,
						OriginalY = item.Item3.minY + nativeMask.OffsetY - originY,
						VisualPriority = VisualPriority(text2)
					};
					capturedModels.Add((layoutItem, item.Item5, item.Item1));
					if (item.Item5)
					{
						movable.Add(new Snap(item.Item1, item.Item2, item.Item3, layoutItem, item.Item3.flipped));
					}
					else
					{
						fixedItems.Add(new Placement(item.Item2, layoutItem.OriginalX, layoutItem.OriginalY, item.Item3.orientation, nativeMask.Mask, "~fixed", Rotated: false));
					}
				}
				yield return 0;
				NativeIdentity.AssertMainThread();
			}
			Placement[] originals = movable.Select(delegate(Snap s)
			{
				ShapeMask originalMask = s.Model.OriginalMask;
				return new Placement(s.StableId, s.Model.OriginalX, s.Model.OriginalY, s.OriginalShape.orientation, originalMask, s.Model.PrimaryCategory, originalMask.Width > originalMask.Height);
			}).ToArray();
			LayoutProblem problem = new LayoutProblem
			{
				Width = width,
				Height = height,
				Usable = usable,
				Fixed = fixedItems,
				Items = movable.Select((Snap s) => s.Model).ToArray(),
				CategoryOrder = order
			};
			DeterministicSolver.ValidateProblem(problem);
			InventoryObservation observation = new InventoryObservation(NativeIdentity.Of(inventory), capturedGeometry, Array.AsReadOnly(observedItems.ToArray()));
			List<CapturedOrder> orderValues = new List<CapturedOrder>(movable.Count);
			foreach (Snap item3 in movable)
			{
				using (captureValues.Enter())
				{
					orderValues.Add(InstanceOrderNative.ReadRaw(item3.Item, item3.StableId, forCapture: true));
				}
				yield return 0;
				NativeIdentity.AssertMainThread();
			}
			yield return 1;
			NativeIdentity.AssertMainThread();
			if (defaultOrientation != SettingsRuntime.DefaultOrientation)
			{
				throw new OperationCanceledException("Orientation setting changed during capture.");
			}
			InventoryTransaction inventoryTransaction = new InventoryTransaction(inventory, movable, allOriginal, problem, originals, originX, originY, capturedModels, observation, keepContainers, windowPresence, preservedContainerCount, states, inputs, orderValues.ToArray(), moduleSeries, export)
			{
				_altPressed = altPressed
			};
			using (captureValues.Enter())
			{
				inventoryTransaction.AssertSnapshotCurrent("capture-complete");
			}
			complete(inventoryTransaction);
		}
		finally
		{
			((IDisposable)captureLease/*cast due to constrained. prefix*/).Dispose();
		}
	}

	internal static LayoutItem CaptureInsertModel(GameItem item, string id, bool defaultOrientation)
	{
		List<string> list = Categories(item);
		ReadNativeMask(item.modifiedShape);
		string primaryCategory = list.OrderBy(CategoryRank).ThenBy<string, string>((string c) => c, StringComparer.Ordinal).FirstOrDefault() ?? "~unknown";
		return new LayoutItem
		{
			StableId = id,
			ItemId = item.identifier,
			PrimaryCategory = primaryCategory,
			Categories = list.ToArray(),
			VisualPriority = VisualPriority(primaryCategory),
			Orientations = DefaultOrientationPolicy.Allowed(defaultOrientation, SupplyCrateOrientationPolicy.Allowed(list, BuildOrientations(item.modifiedShape)), list)
		};
	}

	internal static GridShape InsertTarget(GameItem item, Placement placement, GameGridInventory inventory)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		GridShapeBuilder obj = new GridShapeBuilder(item.modifiedShape).SetOrientation(placement.GameOrientation).SetPosition(0, 0);
		NativeMask nativeMask = ReadNativeMask(obj.Build());
		if (nativeMask.Mask.Signature != placement.Mask.Signature)
		{
			throw new InvalidOperationException("Insertion native shape differs from immutable plan.");
		}
		return obj.SetPosition(placement.X + inventory.inventoryShape.minX - nativeMask.OffsetX, placement.Y + inventory.inventoryShape.minY - nativeMask.OffsetY).Build();
	}

	internal static bool MatchesInsertTarget(GameItem item, Placement placement, GameGridInventory inventory)
	{
		NativeMask nativeMask = ReadNativeMask(item.modifiedShape);
		if (item.modifiedShape.orientation == placement.GameOrientation && nativeMask.Mask.Signature == placement.Mask.Signature && item.modifiedShape.minX + nativeMask.OffsetX == placement.X + inventory.inventoryShape.minX)
		{
			return item.modifiedShape.minY + nativeMask.OffsetY == placement.Y + inventory.inventoryShape.minY;
		}
		return false;
	}

	internal InsertPlan OrderInsertPlan(InsertPlan plan, IReadOnlyList<InstanceOrderInfo> incoming)
	{
		if (!plan.Complete || plan.Direct || plan.LocalMoves > 0)
		{
			return plan;
		}
		HashSet<string> selected = new HashSet<string>(plan.IncomingIds, StringComparer.Ordinal);
		InstanceOrderInfo[] metadata = _instanceOrder.Concat(incoming.Where((InstanceOrderInfo i) => selected.Contains(i.StableId))).ToArray();
		IReadOnlyList<Placement> placements = InstanceOrder.Apply(plan.Problem, plan.Placements, metadata);
		DefaultOrientationPolicy.Validate(_defaultOrientation, placements, plan.Problem.Items);
		return plan with
		{
			Placements = placements
		};
	}

	internal void AssertInsertResidents(IReadOnlyList<Placement> placements, bool local = false)
	{
		Dictionary<string, Placement> dictionary = placements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
		foreach (Snap item in _movable)
		{
			if (!MatchesInsertTarget(item.Item, dictionary[item.StableId], _inventory) || (local && item.Item.modifiedShape.flipped != item.OriginalShape.flipped))
			{
				throw new InvalidOperationException("Insertion changed resident candidate pose.");
			}
		}
		Dictionary<string, GameItem> dictionary2 = _capturedModels.ToDictionary<(LayoutItem, bool, GameItem), string, GameItem>(((LayoutItem Model, bool Movable, GameItem Item) m) => m.Model.StableId, ((LayoutItem Model, bool Movable, GameItem Item) m) => m.Item, StringComparer.Ordinal);
		foreach (Placement item2 in Problem.Fixed)
		{
			if (!MatchesInsertTarget(dictionary2[item2.StableId], item2, _inventory))
			{
				throw new InvalidOperationException("Insertion moved a fixed item.");
			}
		}
	}

	internal void ValidateOrientationPolicy(IReadOnlyList<Placement> placements)
	{
		DefaultOrientationPolicy.Validate(_defaultOrientation, placements, Problem.Items);
	}

	internal LayoutResult OrderLayeredInstances(LayoutResult result)
	{
		if (!result.Complete || result.UsedFallback || _movable.Count < 2)
		{
			return result;
		}
		Dictionary<string, bool> flipped = _movable.ToDictionary<Snap, string, bool>((Snap i) => i.StableId, (Snap i) => i.Flipped, StringComparer.Ordinal);
		IReadOnlyList<Placement> placements = InstanceOrder.ApplyPreservingPose(Problem, result.Placements, _instanceOrder, flipped);
		DefaultOrientationPolicy.Validate(_defaultOrientation, placements, Problem.Items);
		return result with
		{
			Placements = placements
		};
	}

	public LayoutResult OrderInstances(LayoutResult result, bool collectDiagnostics = true)
	{
		return OrderInstances(result, Problem, collectDiagnostics);
	}

	private LayoutResult OrderInstances(LayoutResult result, LayoutProblem problem, bool collectDiagnostics = true)
	{
		if (!result.Complete || result.UsedFallback || _instanceOrder.Length < 2)
		{
			return result;
		}
		InstanceOrderInfo[] array = _instanceOrder;
		if (problem.Items.Count != array.Length)
		{
			HashSet<string> ids = problem.Items.Select((LayoutItem i) => i.StableId).ToHashSet<string>(StringComparer.Ordinal);
			array = array.Where((InstanceOrderInfo i) => ids.Contains(i.StableId)).ToArray();
		}
		Dictionary<string, InstanceOrderInfo> metadata = array.ToDictionary<InstanceOrderInfo, string>((InstanceOrderInfo i) => i.StableId, StringComparer.Ordinal);
		_instanceOrderingNotes = string.Join(";", (from i in problem.Items
			group i by (ItemId: i.ItemId, Shape: InstanceOrder.ShapeClass(i)) into g
			where (from i in g
				select metadata[i.StableId].Profile into x
				where x != "name"
				select x).Distinct<string>(StringComparer.Ordinal).Skip(1).Any()
			select g.Key.ItemId + ":profile-conflict-name-only").OrderBy<string, string>((string x) => x, StringComparer.Ordinal));
		IReadOnlyList<Placement> placements = ((_moduleSeries == null) ? result.Placements : ModuleVisualOrder.Apply(problem, result.Placements, _moduleSeries));
		IReadOnlyList<Placement> readOnlyList = InstanceOrder.Apply(problem, placements, array);
		DefaultOrientationPolicy.Validate(_defaultOrientation, readOnlyList, problem.Items);
		LayoutScore score = ((!collectDiagnostics || readOnlyList == result.Placements) ? result.Score : DeterministicSolver.Evaluate(problem, readOnlyList));
		return result with
		{
			Placements = readOnlyList,
			Score = score
		};
	}

	public string WriteExactInput()
	{
		if (_export == null)
		{
			return "";
		}
		return WriteExactInputCore();
	}

	private string WriteExactInputCore()
	{
		Dictionary<string, string> state = _movable.ToDictionary<Snap, string, string>((Snap s) => s.StableId, (Snap s) => FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(Encoding.UTF8.GetBytes(_stateBaseline[NativeIdentity.Of(s.Item)].Snapshot.Fingerprint))), StringComparer.Ordinal);
		List<int[]> list = new List<int[]>();
		for (int num = 0; num < Height; num++)
		{
			for (int num2 = 0; num2 < Width; num2++)
			{
				if (!Problem.Usable[num2, num])
				{
					list.Add(new int[2] { num2, num });
				}
			}
		}
		var value = new
		{
			schemaVersion = 2,
			version = "3.17.65",
			defaultOrientation = _defaultOrientation,
			diagnosticSessionId = _export.SessionId,
			capturedAt = DateTimeOffset.Now,
			keepContainers = _keepContainers,
			preservedContainers = PreservedContainerCount,
			instanceOrderPolicy = "semantic-slots-v3:real-state-appraisal-ignored;name;empty-last;usable-sealed-rustfree;wine-2-1-0-age-desc-ferment-asc;water-grade-then-volume;food-fresh-first;absolute-remaining-desc;quality-before-quantity;stable-id",
			instanceOrder = _instanceOrder,
			wineOrder = from i in _instanceOrder
				where i.ItemId == "wine_bottle"
				select new WineBottleInfo(i.StableId, i.CurrentName, i.WineState, i.AgeDays),
			provenance = new
			{
				nativeMasks = true,
				nativeStableIds = true,
				nativeStateVerified = false
			},
			@case = new
			{
				input = new
				{
					width = Width,
					height = Height,
					disabled = list,
					items = Enumerable.Select(_capturedModels, ((LayoutItem Model, bool Movable, GameItem Item) s) => new
					{
						stableId = s.Model.StableId,
						itemId = s.Model.ItemId,
						category = (s.Movable ? s.Model.PrimaryCategory : "~fixed"),
						categories = s.Model.Categories,
						priority = s.Model.VisualPriority,
						@fixed = !s.Movable,
						orientations = s.Model.Orientations.Select((Orientation o) => new
						{
							orientation = o.GameOrientation,
							cells = o.Mask.Cells.Select((Cell c) => new int[2] { c.X, c.Y })
						})
					})
				},
				baseline = Enumerable.Select(_capturedModels, ((LayoutItem Model, bool Movable, GameItem Item) s) => new
				{
					stableId = s.Model.StableId,
					itemId = s.Model.ItemId,
					x = s.Model.OriginalX,
					y = s.Model.OriginalY,
					orientation = s.Model.OriginalOrientation,
					category = (s.Movable ? s.Model.PrimaryCategory : "~fixed"),
					@fixed = !s.Movable,
					stateToken = state.GetValueOrDefault(s.Model.StableId, "fixed-snapshot"),
					cells = s.Model.OriginalMask.Cells.Select((Cell c) => new
					{
						x = c.X,
						y = c.Y
					})
				})
			}
		};
		return _export.WriteInput(GameJson.Serialize(value));
	}

	public string WriteDiagnosticSnapshot()
	{
		if (_export == null)
		{
			return "";
		}
		return WriteDiagnosticSnapshotCore();
	}

	private string WriteDiagnosticSnapshotCore()
	{
		IReadOnlyList<DiagnosticItem> diagnosticItems = DiagnosticItems;
		StringBuilder stringBuilder = new StringBuilder(512 + diagnosticItems.Count * 160);
		stringBuilder.AppendLine("========== Smart Arrange Snapshot ==========");
		stringBuilder.Append("Time: ").AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
		stringBuilder.Append("ContainerSize: ").Append(Width).Append('x')
			.AppendLine(Height.ToString());
		stringBuilder.Append("TotalItems: ").AppendLine(diagnosticItems.Count.ToString());
		stringBuilder.Append("MovableItems: ").AppendLine(MovableCount.ToString());
		stringBuilder.Append("FixedItems: ").AppendLine(FixedCount.ToString());
		stringBuilder.Append("KeepContainers: ").AppendLine(_keepContainers.ToString());
		stringBuilder.Append("PreservedContainers: ").AppendLine(PreservedContainerCount.ToString());
		stringBuilder.AppendLine("---------- Item Details ----------");
		int num = 0;
		foreach (DiagnosticItem item in diagnosticItems)
		{
			stringBuilder.Append('[').Append((++num).ToString("D3")).Append("] Name: ")
				.Append(item.Name)
				.Append(" | ItemId: ")
				.Append(item.ItemId)
				.Append(" | Size: ")
				.Append(item.Width)
				.Append('x')
				.Append(item.Height)
				.Append(" | Type: ")
				.Append(item.Type)
				.Append(" | Categories: [")
				.Append(string.Join(",", item.Categories))
				.Append(']')
				.Append(" | Orientation: ")
				.Append(item.Orientation)
				.Append(" | CanRotate: ")
				.Append(item.CanRotate)
				.Append(" | Movable: ")
				.AppendLine(item.Movable.ToString());
		}
		stringBuilder.AppendLine("========== Snapshot End ==========");
		stringBuilder.AppendLine();
		return _export.WriteSnapshot(stringBuilder.ToString());
	}

	public void WriteResultSnapshot(IReadOnlyList<Placement> movablePlacements, string outcome)
	{
		if (_export != null)
		{
			WriteResultSnapshotCore(movablePlacements, outcome);
		}
	}

	private void WriteResultSnapshotCore(IReadOnlyList<Placement> movablePlacements, string outcome)
	{
		IReadOnlyList<DiagnosticItem> diagnosticItems = DiagnosticItems;
		Dictionary<string, Placement> positions = Problem.Fixed.Concat(movablePlacements).ToDictionary<Placement, string, Placement>((Placement x) => x.StableId, (Placement x) => x, StringComparer.Ordinal);
		StringBuilder stringBuilder = new StringBuilder(512 + diagnosticItems.Count * 150);
		stringBuilder.AppendLine("========== Smart Arrange Result ==========");
		stringBuilder.Append("Time: ").AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
		stringBuilder.Append("Outcome: ").AppendLine(outcome);
		stringBuilder.Append("ContainerSize: ").Append(Width).Append('x')
			.AppendLine(Height.ToString());
		int num = 0;
		foreach (DiagnosticItem item in diagnosticItems)
		{
			if (positions.TryGetValue(item.StableId, out var value))
			{
				stringBuilder.Append('[').Append((++num).ToString("D3")).Append("] Name: ")
					.Append(item.Name)
					.Append(" | ItemId: ")
					.Append(item.ItemId)
					.Append(" | Coordinate: (")
					.Append(value.X)
					.Append(',')
					.Append(value.Y)
					.Append(')')
					.Append(" | Size: ")
					.Append(value.Mask.Width)
					.Append('x')
					.Append(value.Mask.Height)
					.Append(" | Type: ")
					.Append(item.Type)
					.Append(" | Orientation: ")
					.AppendLine(value.GameOrientation.ToString());
			}
			else
			{
				stringBuilder.Append('[').Append((++num).ToString("D3")).Append("] Name: ")
					.Append(item.Name)
					.Append(" | ItemId: ")
					.Append(item.ItemId)
					.Append(" | Coordinate: (")
					.Append(item.OriginalX)
					.Append(',')
					.Append(item.OriginalY)
					.Append(')')
					.Append(" | Size: ")
					.Append(item.Width)
					.Append('x')
					.Append(item.Height)
					.Append(" | Type: ")
					.Append(item.Type)
					.Append(" | Orientation: ")
					.Append(item.Orientation)
					.AppendLine(" | Status: original/unresolved");
			}
		}
		if (_instanceOrder.Length != 0)
		{
			stringBuilder.AppendLine("---------- Instance slot order ----------");
			stringBuilder.Append("Policy: ").AppendLine("semantic-slots-v3:real-state-appraisal-ignored;name;empty-last;usable-sealed-rustfree;wine-2-1-0-age-desc-ferment-asc;water-grade-then-volume;food-fresh-first;absolute-remaining-desc;quality-before-quantity;stable-id");
			stringBuilder.Append("InstanceOrderingNotes: ").AppendLine(_instanceOrderingNotes);
			foreach (InstanceOrderInfo item2 in (from i in _instanceOrder
				orderby (!positions.TryGetValue(i.StableId, out var value2)) ? int.MaxValue : value2.Y, (!positions.TryGetValue(i.StableId, out var value2)) ? int.MaxValue : value2.X
				select i).ThenBy<InstanceOrderInfo, string>((InstanceOrderInfo i) => i.StableId, StringComparer.Ordinal))
			{
				stringBuilder.Append("InstanceOrder: ").AppendLine(GameJson.Serialize(item2));
			}
		}
		stringBuilder.AppendLine("========== Result End ==========");
		stringBuilder.AppendLine();
		_export.WriteResult(stringBuilder.ToString());
	}

	private static string Geometry(GameGridInventory inventory)
	{
		GridShape val = inventory.inventoryShape ?? throw new InvalidOperationException("Snapshot guard: container shape missing.");
		StringBuilder stringBuilder = new StringBuilder().Append(val.minX).Append(',').Append(val.minY)
			.Append(',')
			.Append(val.width)
			.Append(',')
			.Append(val.height)
			.Append(':');
		for (int i = 0; i < val.height; i++)
		{
			for (int j = 0; j < val.width; j++)
			{
				stringBuilder.Append((val.Get(j + val.minX, i + val.minY) == 0) ? '1' : '0');
			}
		}
		return stringBuilder.ToString();
	}

	private static SnapshotItem Observe(GameItem item, string stableId, bool movable, CapturedNativeState? state = null)
	{
		GridShape modifiedShape = item.modifiedShape;
		SnapshotPose pose = ((modifiedShape == null) ? null : new SnapshotPose(modifiedShape.minX, modifiedShape.minY, modifiedShape.orientation, modifiedShape.globalWidth, modifiedShape.globalHeight, ExpandedStorageHost.Is(item) ? UndoInventory.Geometry(modifiedShape) : Mask(modifiedShape).Signature));
		return new SnapshotItem(NativeIdentity.Of(item), NativeIdentity.Of(item.parentInventory), stableId, movable, "", pose);
	}

	private static CapturedInputContext InputContext(GameItem item, GridShape? shapeOverride = null, bool forCapture = false)
	{
		if (CaptureValueScratch.Active != null)
		{
			string[] array = InstanceOrderNative.ReadTypeArray(item);
			if (array.Length > 32)
			{
				Array.Sort(array, (IComparer<string>?)StringComparer.Ordinal);
			}
			else
			{
				for (int i = 1; i < array.Length; i++)
				{
					string text = array[i];
					int num = i;
					while (num > 0 && string.CompareOrdinal(text, array[num - 1]) < 0)
					{
						array[num] = array[num - 1];
						num--;
					}
					array[num] = text;
				}
			}
			bool mayRemove = item.MayRemove();
			IReadOnlyList<Orientation> scanned = BuildOrientations(shapeOverride ?? item.modifiedShape, forCapture);
			return CapturedInputContext.FromOwned(array, mayRemove, scanned);
		}
		string[] categories = ((item.itemTypes == null) ? Array.Empty<string>() : (from k in Enumerable.Range(0, item.itemTypes.Count)
			select item.itemTypes[k]).OrderBy<string, string>((string x) => x, StringComparer.Ordinal).ToArray());
		bool mayRemove2 = item.MayRemove();
		IEnumerable<(int, string)> orientations = from o in BuildOrientations(shapeOverride ?? item.modifiedShape, forCapture)
			select (GameOrientation: o.GameOrientation, Signature: o.Mask.Signature);
		return new CapturedInputContext(categories, mayRemove2, orientations);
	}

	private (InventoryObservation Observation, Dictionary<IntPtr, CapturedNativeState> States) ReadCurrent(string stage, FixedPlacementTarget? exact = null)
	{
		if (_altPressed == null && (!InventorySortHelper.MaySort(_inventory) || !InventorySortHelper.CanSort(_inventory)))
		{
			throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; inventory sorting eligibility changed.");
		}
		Dictionary<IntPtr, CapturedNativeState> dictionary = new Dictionary<IntPtr, CapturedNativeState>();
		List<SnapshotItem> list = new List<SnapshotItem>();
		int num = 0;
		for (int i = 0; i < ((GameInventory)_inventory).childItems.Count; i++)
		{
			GameItem val = ((GameInventory)_inventory).childItems[i];
			if (val == null)
			{
				list.Add(new SnapshotItem(0, 0, $"child-{i}", Movable: false, "null", null));
				continue;
			}
			bool flag = false;
			if (_altPressed == null && _keepContainers)
			{
				flag = val.contentWindow != null;
				if (_capturedWindowPresence.TryGetValue(NativeIdentity.Of(val), out var value) && flag != value)
				{
					throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; contentWindow presence changed for " + val.identifier + ".");
				}
			}
			SnapshotItem snapshotItem = _validationEvidence.Find(NativeIdentity.Of(val));
			if (val.modifiedShape == null)
			{
				throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; missing shape for " + (snapshotItem?.StableId ?? val.identifier) + ".");
			}
			CapturedInputContext capturedInputContext = ((exact != null && val == exact.Item) ? exact.TargetInput : _inputBaseline.GetValueOrDefault(NativeIdentity.Of(val)));
			if (capturedInputContext != null && !InputContext(val).SameValues(capturedInputContext))
			{
				throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; categories/native orientations/movement eligibility changed for " + (snapshotItem?.StableId ?? val.identifier) + ".");
			}
			GameInventory parentInventory = val.parentInventory;
			if (parentInventory != null && (object)parentInventory != _inventory && SnapshotConsistency.SameNativeObject(NativeIdentity.Of(parentInventory), NativeIdentity.Of(_inventory)))
			{
				num++;
			}
			bool flag2 = !NativeRules.IsAnchored(val) && val.MayRemove() && SnapshotConsistency.SameNativeObject(NativeIdentity.Of(parentInventory), NativeIdentity.Of(_inventory)) && (_altPressed != null || !_keepContainers || !PreserveItem(val, flag));
			if (_altPressed != null)
			{
				flag2 = flag2 && FixedPlacementController.EligibleItem(val) && (!_keepContainers || _altPressed.Contains(val) || !FixedPlacementController.ProtectedResident(val));
			}
			if (ExpandedStorageHost.Is(val))
			{
				flag2 = false;
			}
			CapturedNativeState capturedNativeState = _stateReuse.Reuse(NativeIdentity.Of(val), InstanceOrderNative.CaptureRaw(val));
			if (!dictionary.TryAdd(NativeIdentity.Of(val), capturedNativeState))
			{
				throw new InvalidOperationException($"Snapshot guard rejected stage={stage}; duplicate native member {NativeIdentity.Of(val)}.");
			}
			list.Add(Observe(val, snapshotItem?.StableId ?? val.identifier, flag2, capturedNativeState));
		}
		return (Observation: new InventoryObservation(NativeIdentity.Of(_inventory), Geometry(_inventory), Array.AsReadOnly(list.ToArray())), States: dictionary);
	}

	private void LogStateDifferences(Dictionary<IntPtr, CapturedNativeState> current, string stage, string decision)
	{
		foreach (KeyValuePair<IntPtr, CapturedNativeState> pair in current)
		{
			if (_stateBaseline.TryGetValue(pair.Key, out CapturedNativeState value) && !value.SameValues(pair.Value))
			{
				string stableId = _capturedObservation.Items.Single((SnapshotItem s) => s.Pointer == pair.Key).StableId;
				MonoLog.Msg("Smart arrange state delta: stage=" + stage + ", decision=" + decision + ", item=" + stableId + ", oldHash=" + value.Snapshot.Integrity + ", newHash=" + pair.Value.Snapshot.Integrity + ", fields=" + string.Join(" | ", TemperatureDriftGuard.Differences(value.Snapshot, pair.Value.Snapshot)));
			}
		}
	}

	private static InvalidOperationException StateRejection(IReadOnlyDictionary<IntPtr, CapturedNativeState> before, IReadOnlyDictionary<IntPtr, CapturedNativeState> after, InventoryObservation observed, string stage)
	{
		Dictionary<nint, string> names = observed.Items.ToDictionary((SnapshotItem x) => x.Pointer, (SnapshotItem x) => x.StableId);
		IEnumerable<string> values = from x in after
			where before.TryGetValue(x.Key, out CapturedNativeState value) && !value.SameValues(x.Value)
			select string.Format("item={0}, pointer={1}: ", names.GetValueOrDefault(x.Key, "unknown"), x.Key) + string.Join(" | ", TemperatureDriftGuard.Differences(before[x.Key].Snapshot, x.Value.Snapshot));
		return new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; item state changed; " + string.Join(" || ", values));
	}

	public void AssertSnapshotCurrent(string stage = "before-apply")
	{
		NativeIdentity.AssertMainThread();
		(InventoryObservation, Dictionary<IntPtr, CapturedNativeState>) tuple = ReadCurrent(stage);
		_validationEvidence.AssertSame(tuple.Item1, stage);
		KeyValuePair<IntPtr, CapturedNativeState>[] array = tuple.Item2.Where((KeyValuePair<IntPtr, CapturedNativeState> x) => !_stateBaseline[x.Key].SameValues(x.Value)).ToArray();
		if (array.Length != 0)
		{
			if (array.Any((KeyValuePair<IntPtr, CapturedNativeState> x) => !TemperatureDriftGuard.IsTemperatureOnly(_stateBaseline[x.Key].Snapshot, x.Value.Snapshot)))
			{
				LogStateDifferences(tuple.Item2, stage, "reject-nonthermal");
				throw StateRejection(_stateBaseline, tuple.Item2, tuple.Item1, stage);
			}
			foreach (var item in _allOriginal)
			{
				if (!ExpandedStorageHost.Is(item.item) && !((GameInventory)_inventory).CheckInventorySlotStillValid(item.item, item.item.modifiedShape, item.item.state))
				{
					throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; native current slot/state invalid for " + item.item.identifier + ".");
				}
			}
			(InventoryObservation Observation, Dictionary<IntPtr, CapturedNativeState> States) confirmed = ReadCurrent(stage + "-confirm");
			SnapshotConsistency.AssertSame(tuple.Item1, confirmed.Observation, stage + "-confirm");
			if (tuple.Item2.Any((KeyValuePair<IntPtr, CapturedNativeState> x) => !x.Value.SameValues(confirmed.States[x.Key])))
			{
				throw StateRejection(tuple.Item2, confirmed.States, confirmed.Observation, stage + "-confirm");
			}
			LogStateDifferences(confirmed.States, stage, "temperature-only-rebase");
			_capturedObservation = confirmed.Observation;
			_stateBaseline = confirmed.States;
		}
		_validationEvidence.AssertSame(tuple.Item1, stage);
		MonoLog.Msg($"Smart arrange snapshot guard passed: stage={stage}, members={tuple.Item1.Items.Count}, temperatureRebased={array.Length}, changedFields=0");
	}

	private void AssertStrictCurrent(string stage, bool allowMovedPoses = false, FixedPlacementTarget? exact = null)
	{
		(InventoryObservation, Dictionary<IntPtr, CapturedNativeState>) tuple = ReadCurrent(stage, exact);
		LogStateDifferences(tuple.Item2, stage, "reject-during-commit");
		var (inventoryObservation, _) = tuple;
		if (exact != null)
		{
			IntPtr pointer = NativeIdentity.Of(exact.Item);
			SnapshotItem old = _validationEvidence.Find(pointer);
			if (old?.Pose == null || UndoInventory.Geometry(exact.Item.modifiedShape) != UndoInventory.Geometry(exact.TargetShape))
			{
				throw new InvalidOperationException("Game changed the requested fixed pose.");
			}
			inventoryObservation = inventoryObservation with
			{
				Items = inventoryObservation.Items.Select((SnapshotItem i) => (!(i.Pointer == pointer)) ? i : i with
				{
					Pose = old.Pose
				}).ToArray()
			};
		}
		_validationEvidence.AssertSame(inventoryObservation, stage, allowMovedPoses);
		if (tuple.Item2.Any((KeyValuePair<IntPtr, CapturedNativeState> x) => !_stateBaseline[x.Key].SameValues(x.Value)))
		{
			throw StateRejection(_stateBaseline, tuple.Item2, tuple.Item1, stage);
		}
	}

	public void RestoreCapturedSnapshot()
	{
		Rollback();
	}

	internal UndoInventory? CreateUndo()
	{
		return UndoInventory.FromTransaction(_inventory, _allOriginal);
	}

	public void Apply(IReadOnlyList<Placement> placements)
	{
		ApplyCore(placements, 0);
	}

	internal void ApplyLocalInsert(IReadOnlyList<Placement> placements, int localMoves)
	{
		if ((localMoves < 1 || localMoves > 2) ? true : false)
		{
			throw new InvalidOperationException("Invalid local insertion move count.");
		}
		ApplyCore(placements, localMoves);
	}

	private void ApplyCore(IReadOnlyList<Placement> placements, int localMoves, FixedPlacementTarget? relocation = null, bool keepResidentPoses = false)
	{
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fc: Expected O, but got Unknown
		bool flag = localMoves > 0 || keepResidentPoses;
		List<Snap> list = ((relocation == null) ? _movable : _movable.Where((Snap s) => s.Item != relocation.Item).ToList());
		if (!flag)
		{
			DefaultOrientationPolicy.Validate(_defaultOrientation, placements, (relocation?.Search.Problem ?? Problem).Items);
		}
		else
		{
			Dictionary<string, Placement> dictionary = OriginalPlacements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
			int num = 0;
			foreach (Placement placement2 in placements)
			{
				if (!dictionary.TryGetValue(placement2.StableId, out var value) || placement2.GameOrientation != value.GameOrientation || placement2.Mask.Signature != value.Mask.Signature || placement2.Category != value.Category)
				{
					throw new InvalidOperationException("Local insertion attempted to change a captured resident pose.");
				}
				if (placement2.X != value.X || placement2.Y != value.Y)
				{
					num++;
				}
			}
			if (num != localMoves || !Native34Solver.ValidateLayout(relocation?.Search.Problem ?? Problem, placements))
			{
				throw new InvalidOperationException("Local insertion resident geometry or move count invalid.");
			}
		}
		if (placements.Count != list.Count || placements.Select((Placement p) => p.StableId).Distinct<string>(StringComparer.Ordinal).Count() != list.Count)
		{
			throw new InvalidOperationException("Candidate does not contain every movable item exactly once.");
		}
		AssertSnapshotCurrent("apply-entry");
		VerifyUnchanged();
		Dictionary<string, Placement> dictionary2 = placements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
		List<(Snap, GridShape, Placement, bool)> list2 = new List<(Snap, GridShape, Placement, bool)>();
		List<GameItem> list3 = new List<GameItem>();
		foreach (Snap item in list)
		{
			list3.Add(item.Item);
		}
		if (relocation != null)
		{
			list3.Add(relocation.Item);
		}
		foreach (Snap item2 in list.OrderBy<Snap, string>((Snap x) => x.StableId, StringComparer.Ordinal))
		{
			Placement placement = dictionary2[item2.StableId];
			GridShapeBuilder val = new GridShapeBuilder(item2.OriginalShape);
			if (!flag)
			{
				val.SetOrientation(placement.GameOrientation);
			}
			val.SetPosition(placement.X + _originX, placement.Y + _originY);
			GridShape val2 = val.Build();
			NativeMask nativeMask = ReadNativeMask(val2);
			if (nativeMask.Mask.Signature != placement.Mask.Signature)
			{
				throw new InvalidOperationException("Native target mask differs from immutable candidate for " + item2.StableId + ".");
			}
			GridShape val3 = ((nativeMask.OffsetX == 0 && nativeMask.OffsetY == 0) ? val2 : val.SetPosition(placement.X + _originX - nativeMask.OffsetX, placement.Y + _originY - nativeMask.OffsetY).Build());
			if (!((GameInventory)_inventory).CheckShapePlacement(item2.Item, val3, list3))
			{
				throw new InvalidOperationException($"Game collision precheck rejected {item2.StableId} at {placement.X},{placement.Y} orientation {placement.GameOrientation}.");
			}
			list2.Add((item2, val3, placement, !flag || val3.minX != item2.OriginalShape.minX || val3.minY != item2.OriginalShape.minY));
		}
		if (relocation != null && !((GameInventory)_inventory).CheckShapePlacement(relocation.Item, relocation.TargetShape, list3))
		{
			throw new InvalidOperationException("Game collision precheck rejected the exact fixed placement.");
		}
		AssertStrictCurrent("before-stage");
		try
		{
			if (relocation != null)
			{
				relocation.Item.modifiedShape = relocation.TargetShape.Clone();
			}
			foreach (var item3 in list2)
			{
				if (item3.Item4)
				{
					item3.Item1.Item.modifiedShape = item3.Item2;
				}
			}
			if (relocation != null && !((GameInventory)_inventory).CheckInventorySlotStillValid(relocation.Item, relocation.TargetShape, relocation.Item.state))
			{
				throw new InvalidOperationException("Game slot/state validation rejected the exact fixed placement.");
			}
			foreach (var item4 in list2)
			{
				if (!((GameInventory)_inventory).CheckInventorySlotStillValid(item4.Item1.Item, item4.Item2, item4.Item1.Item.state))
				{
					throw new InvalidOperationException($"Game slot/state validation rejected {item4.Item1.StableId} at {item4.Item3.X},{item4.Item3.Y} orientation {item4.Item3.GameOrientation}.");
				}
			}
			((GameInventory)_inventory).Validate();
			_inventory.ForceRecomputeDynamicBackground();
			AssertStrictCurrent("after-apply", allowMovedPoses: true, relocation);
			VerifyUnchanged(ignoreShape: true);
			if (relocation != null)
			{
				foreach (var item5 in relocation.OtherFixed)
				{
					if (UndoInventory.Geometry(item5.Item.modifiedShape) != item5.Geometry)
					{
						throw new InvalidOperationException("Game changed another fixed item during placement.");
					}
				}
			}
			foreach (var item6 in list2)
			{
				GridShape modifiedShape = item6.Item1.Item.modifiedShape;
				NativeMask nativeMask2 = ReadNativeMask(modifiedShape);
				if (modifiedShape.minX + nativeMask2.OffsetX != item6.Item3.X + _originX || modifiedShape.minY + nativeMask2.OffsetY != item6.Item3.Y + _originY || modifiedShape.orientation != item6.Item3.GameOrientation || nativeMask2.Mask.Signature != item6.Item3.Mask.Signature || (flag && modifiedShape.flipped != item6.Item1.OriginalShape.flipped))
				{
					throw new InvalidOperationException("Post-apply shape verification failed for " + item6.Item1.Item.identifier);
				}
			}
		}
		catch
		{
			try
			{
				Rollback();
			}
			catch (Exception rollbackException)
			{
				RollbackException = rollbackException;
			}
			throw;
		}
	}

	private void Rollback()
	{
		NativeIdentity.AssertMainThread();
		RollbackStatus = "in-progress";
		try
		{
			foreach (var item in _allOriginal)
			{
				if (_inputBaseline.ContainsKey(NativeIdentity.Of(item.item)))
				{
					item.item.modifiedShape = item.shape.Clone();
				}
			}
			((GameInventory)_inventory).Validate();
			_inventory.ForceRecomputeDynamicBackground();
			foreach (var item2 in _allOriginal)
			{
				if ((object)item2.item.parentInventory != _inventory || !((GameInventory)_inventory).childItems.Contains(item2.item) || UndoInventory.Geometry(item2.item.modifiedShape) != UndoInventory.Geometry(item2.shape))
				{
					throw new InvalidOperationException("Rollback verification failed for " + item2.item.identifier);
				}
			}
			RollbackStatus = "restored-verified";
		}
		catch (Exception rollbackException)
		{
			RollbackStatus = "failed";
			RollbackException = rollbackException;
			throw;
		}
		MonoLog.Warning("Smart arrange transaction rolled back to the captured layout.");
	}

	private void VerifyUnchanged(bool ignoreShape = false)
	{
		if (((GameInventory)_inventory).childItems.Count != _allOriginal.Count)
		{
			throw new InvalidOperationException("Inventory item count changed during arrangement.");
		}
		foreach (Snap item in _movable)
		{
			if (Fingerprint(item.Item) != _stateBaseline[NativeIdentity.Of(item.Item)].Snapshot.Fingerprint)
			{
				throw new InvalidOperationException("Item state changed during arrangement: " + item.StableId);
			}
		}
	}

	private static string StableId(GameItem item, int index, IReadOnlyDictionary<string, int> counts)
	{
		string key = $"{item.identifier}\u001f{item.uniqueId:D10}";
		return InstanceIdentity.From(item.identifier, item.uniqueId, index, counts[key]);
	}

	private string Fingerprint(GameItem i)
	{
		return $"{i.identifier}|{i.uniqueId}|{i.unitCount}|{i.state}" + "|instance-order=" + InstanceOrderNative.FingerprintSuffixFromRaw(i, _stateReuse);
	}

	private static List<string> Categories(GameItem item)
	{
		List<string> list = new List<string>();
		try
		{
			List<string> itemTypes = item.itemTypes;
			if (itemTypes != null)
			{
				for (int i = 0; i < itemTypes.Count; i++)
				{
					string text = itemTypes[i];
					if (!string.IsNullOrWhiteSpace(text))
					{
						text = text.Trim();
						if (!list.Contains(text))
						{
							list.Add(text);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Item type read failed for " + item.identifier + ": " + ex.Message);
		}
		if (list.Count == 0)
		{
			list.Add("~unknown");
		}
		return list;
	}

	private static int VisualPriority(string primaryCategory)
	{
		int num = CategoryRank(primaryCategory);
		if (num > 3)
		{
			return 100 + num;
		}
		return 10 + num;
	}

	private static int CategoryRank(string category)
	{
		if (category == "~unknown")
		{
			return 3;
		}
		string text = category.ToLowerInvariant();
		for (int i = 0; i < CategoryRanks.Length; i++)
		{
			if (text.Contains(CategoryRanks[i], StringComparison.Ordinal))
			{
				if (i <= 1)
				{
					return 0;
				}
				if (i <= 3)
				{
					return 1;
				}
				if (i <= 7)
				{
					return 2;
				}
				return 10 + i;
			}
		}
		return 1000;
	}

	private static IReadOnlyList<Orientation> BuildOrientations(GridShape shape, bool forCapture = false)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		CaptureValueScratch active = CaptureValueScratch.Active;
		if (active != null)
		{
			return ScanOrientations(shape, active);
		}
		List<Orientation> list = new List<Orientation>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		int[] obj = new int[5] { 0, 1, 2, 3, 0 };
		obj[4] = shape.orientation;
		foreach (int item in obj.Distinct())
		{
			ShapeMask mask = ReadNativeMask(new GridShapeBuilder(shape).SetOrientation(item).SetPosition(0, 0).Build(), forCapture).Mask;
			if (hashSet.Add(mask.Signature))
			{
				list.Add(new Orientation(item, mask, mask.Width > mask.Height));
			}
		}
		return (from x in list
			orderby x.Mask.Height > x.Mask.Width descending, x.Mask.Height - x.Mask.Width descending, x.GameOrientation
			select x).ToArray();
	}

	private static IReadOnlyList<Orientation> ScanOrientations(GridShape shape, CaptureValueScratch scratch)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		int orientation = shape.orientation;
		int num = ((orientation >= 0 && orientation <= 3) ? 4 : 5);
		CaptureList<Orientation> captureList = new CaptureList<Orientation>(keep: true);
		try
		{
			List<Orientation> values = captureList.Values;
			for (int i = 0; i < num; i++)
			{
				int num2 = ((i < 4) ? i : orientation);
				ShapeMask mask = ReadNativeMask(new GridShapeBuilder(shape).SetOrientation(num2).SetPosition(0, 0).Build()).Mask;
				bool flag = false;
				for (int j = 0; j < values.Count; j++)
				{
					if (values[j].Mask.Signature == mask.Signature)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					values.Add(scratch.Orientation(num2, mask));
				}
			}
			values.Sort(delegate(Orientation a, Orientation b)
			{
				int num3 = (b.Mask.Height > b.Mask.Width).CompareTo(a.Mask.Height > a.Mask.Width);
				if (num3 != 0)
				{
					return num3;
				}
				num3 = (b.Mask.Height - b.Mask.Width).CompareTo(a.Mask.Height - a.Mask.Width);
				return (num3 == 0) ? a.GameOrientation.CompareTo(b.GameOrientation) : num3;
			});
			return scratch.Orientations(values);
		}
		finally
		{
			((IDisposable)captureList/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static NativeMask ReadNativeMask(GridShape shape, bool forCapture = false)
	{
		CaptureValueScratch active = CaptureValueScratch.Active;
		CaptureList<Cell> captureList = new CaptureList<Cell>(active != null);
		try
		{
			List<Cell> values = captureList.Values;
			int num = int.MaxValue;
			int num2 = int.MaxValue;
			for (int i = 0; i < shape.globalHeight; i++)
			{
				for (int j = 0; j < shape.globalWidth; j++)
				{
					if (shape.Get(shape.minX + j, shape.minY + i) != 0)
					{
						values.Add(new Cell(j, i));
						if (j < num)
						{
							num = j;
						}
						if (i < num2)
						{
							num2 = i;
						}
					}
				}
			}
			if (values.Count == 0)
			{
				throw new InvalidOperationException("Item has an empty collision mask.");
			}
			return new NativeMask((active != null) ? active.Mask(values, num, num2) : (forCapture ? ShapeMask.FromScannedRows(values, num, num2) : new ShapeMask(values)), num, num2);
		}
		finally
		{
			((IDisposable)captureList/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static ShapeMask Mask(GridShape shape)
	{
		return ReadNativeMask(shape).Mask;
	}

	internal static LayoutItem CaptureInsertGeometryModel(GameItem item, string id, bool defaultOrientation)
	{
		List<string> categories = Categories(item);
		return new LayoutItem
		{
			StableId = id,
			ItemId = item.identifier,
			Categories = categories,
			Orientations = DefaultOrientationPolicy.Allowed(defaultOrientation, SupplyCrateOrientationPolicy.Allowed(categories, BuildOrientations(item.modifiedShape)), categories)
		};
	}
}
