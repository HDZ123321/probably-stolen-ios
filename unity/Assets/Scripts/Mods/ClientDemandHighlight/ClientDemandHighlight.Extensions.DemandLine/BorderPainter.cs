using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class BorderPainter
{
	private sealed class Frame
	{
		internal GameObject? Root;

		internal RectTransform? Anchor;

		internal ItemFrameGraphic? Border;

		internal bool Visible;

		internal DrawnState Drawn;
	}

	private struct DrawnState
	{
		internal bool Valid;

		internal OutlineStyle Style;

		internal int Thickness;

		internal int Radius;

		internal object? MaskShape;

		internal bool Rotated;

		internal bool AnchorIsRotator;

		internal int RectW4;

		internal int RectH4;

		internal bool Matches(in Geo geo, OutlineStyle style, int thickness, int radius)
		{
			if (Valid && Style == style && Thickness == thickness && Radius == radius && MaskShape == geo.MaskShape && Rotated == geo.Rotated && AnchorIsRotator == geo.AnchorIsRotator && RectW4 == Quantize(geo.W))
			{
				return RectH4 == Quantize(geo.H);
			}
			return false;
		}

		internal void Set(in Geo geo, OutlineStyle style, int thickness, int radius)
		{
			Valid = true;
			Style = style;
			Thickness = thickness;
			Radius = radius;
			MaskShape = geo.MaskShape;
			Rotated = geo.Rotated;
			AnchorIsRotator = geo.AnchorIsRotator;
			RectW4 = Quantize(geo.W);
			RectH4 = Quantize(geo.H);
		}

		private static int Quantize(float v)
		{
			return Mathf.RoundToInt(v * 4f);
		}
	}

	private readonly struct Geo
	{
		internal readonly object Key;

		internal readonly GridShape? MaskShape;

		internal readonly bool Rotated;

		internal readonly bool Flipped;

		internal readonly bool AnchorIsRotator;

		internal readonly RectTransform? Anchor;

		internal readonly float W;

		internal readonly float H;

		internal Geo(object key, GridShape? maskShape, bool rotated, bool anchorIsRotator, RectTransform? anchor, float w, float h, bool flipped)
		{
			Key = key;
			MaskShape = maskShape;
			Rotated = rotated;
			Flipped = flipped;
			AnchorIsRotator = anchorIsRotator;
			Anchor = anchor;
			W = w;
			H = h;
		}
	}

	private sealed class Entry
	{
		internal GameItemElement Element;

		internal Frame Frame;

		internal int LastSeen;
	}

	private readonly struct Verdict
	{
		internal readonly object? Client;

		internal readonly OutlineStyle Style;

		internal readonly object? Shape;

		internal readonly object? Modified;

		internal readonly object? Parent;

		internal readonly int Contents;

		internal readonly int Variety;

		internal readonly int ExpireAt;

		internal Verdict(object? client, OutlineStyle style, object? shape, object? modified, object? parent, int contents, int variety, int expireAt)
		{
			Client = client;
			Style = style;
			Shape = shape;
			Modified = modified;
			Parent = parent;
			Contents = contents;
			Variety = variety;
			ExpireAt = expireAt;
		}

		internal bool SameStateAs(object? shape, object? modified, object? parent, int contents, int variety)
		{
			if (Shape == shape && Modified == modified && Parent == parent && Contents == contents)
			{
				return Variety == variety;
			}
			return false;
		}

		internal bool NotExpired(int now)
		{
			return now < ExpireAt;
		}
	}

	private struct ShopSnapshot
	{
		internal bool Valid;

		internal GameInventory? Inv;

		internal GameInventory? FrontInv;

		internal GameInventory? BackInv;

		internal GameInventory? BackInvCounter;

		internal GameInventory? Showcase;

		internal GameInventory? BazarLeft;

		internal GameInventory? Hidden;

		internal GameInventory? Sold;

		internal GameInventory? Trashcan;

		internal GameInventory? TrashcanSlot;

		internal GameInventory? DocSlot;

		internal static ShopSnapshot Read(EmporiumEntry? entry)
		{
			ShopSnapshot result = default(ShopSnapshot);
			if ((Object)(object)entry == (Object)null)
			{
				return result;
			}
			result.Inv = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.invElement);
			result.FrontInv = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.frontInvinvElement);
			result.BackInv = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.backInvinvElement);
			result.BackInvCounter = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.backInvinvElementCounter);
			result.Showcase = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.showcaseElement);
			result.BazarLeft = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.bazarLeftinvElement);
			result.Hidden = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.hiddenElement);
			result.Sold = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.soldElement);
			result.Trashcan = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.trashcanInvElement);
			result.TrashcanSlot = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.trashInvElement);
			result.DocSlot = (GameInventory?)(object)TryGet(entry, (EmporiumEntry e) => e.docInvElement);
			result.Valid = true;
			return result;
		}

		internal bool Contains(GameInventory? inventory)
		{
			if (!Valid || inventory == null)
			{
				return false;
			}
			if (inventory != Inv && inventory != FrontInv && inventory != BackInv && inventory != BackInvCounter && inventory != Showcase && inventory != BazarLeft && inventory != Hidden && inventory != Sold && inventory != Trashcan && inventory != TrashcanSlot)
			{
				return inventory == DocSlot;
			}
			return true;
		}
	}

	private const string NodeName = "CDH_Border";

	private const int RegistryCap = 4096;

	private const float TickInterval = 0.25f;

	private const int MaxSweepDepth = 8;

	private static readonly Dictionary<object, Entry> Registry = new Dictionary<object, Entry>();

	private static readonly Dictionary<object, Verdict> Verdicts = new Dictionary<object, Verdict>();

	private const int VerdictCap = 4096;

	private const int VerdictSoftCap = 512;

	private const int VerdictSweepTicks = 4;

	private static int _lastVerdictSweep = -1000;

	private static bool _trimWarned;

	private static readonly List<object> _ExpiredKeys = new List<object>(256);

	private const int VerdictTtlTicks = 16;

	private static float _nextTick;

	private static float _delayUntil;

	private static bool _bypassDelay;

	private static StoreClient? _lastClient;

	private static bool _suppressed;

	private static int _clientFrame = -1;

	private static StoreClient? _clientCache;

	private static int _tickCount;

	private static int _varietyTick = -1;

	private static StoreClient? _varietyClient;

	private static int _varietySig;

	private static int _dupFrame = -1;

	private static readonly HashSet<object> _dupKeys = new HashSet<object>();

	private static readonly HashSet<object> _sweptThisTick = new HashSet<object>();

	private static bool _sweepDedupe;

	private static ShopSnapshot _shop;

	private const string ModularGunTag = "ADV_GUN_TAG";

	private static int _lastTrimTick = -1;

	private static int TtlTicks
	{
		get
		{
			int scanUnits = Config.ScanUnits;
			if (scanUnits <= 1)
			{
				return 16;
			}
			int num = 16 / scanUnits;
			if (num >= 4)
			{
				return num;
			}
			return 4;
		}
	}

	private static int ExpiryJitter(object? key)
	{
		if (key == null)
		{
			return 0;
		}
		return (RuntimeHelpers.GetHashCode(key) >> 4) & 7;
	}

	private static int VarietySignature(StoreClient? client)
	{
		if (_varietyTick == _tickCount && _varietyClient == client)
		{
			return _varietySig;
		}
		_varietyTick = _tickCount;
		_varietyClient = client;
		if (client == null)
		{
			_varietySig = 0;
			return 0;
		}
		try
		{
			List<string> varietyTrackingList = client.varietyTrackingList;
			_varietySig = ((varietyTrackingList != null) ? ((varietyTrackingList.Count * 397) ^ RuntimeHelpers.GetHashCode(varietyTrackingList)) : 0);
		}
		catch
		{
			_varietySig = 0;
		}
		return _varietySig;
	}

	private static OutlineStyle VerdictOf(StoreClient? client, GameItemElement element, object key, object? shape, object? modified, object? parent, out bool fresh)
	{
		int variety = VarietySignature(client);
		int contents = ContentCount(element);
		if (Verdicts.TryGetValue(key, out var value) && value.Client == client && value.NotExpired(_tickCount) && value.SameStateAs(shape, modified, parent, contents, variety))
		{
			fresh = false;
			return value.Style;
		}
		OutlineStyle outlineStyle = DemandRules.Classify(client, (GameItem)(object)element);
		if (Verdicts.Count >= 4096)
		{
			Verdicts.Clear();
		}
		Verdicts[key] = new Verdict(client, outlineStyle, shape, modified, parent, contents, variety, _tickCount + TtlTicks + ExpiryJitter(key));
		fresh = true;
		return outlineStyle;
	}

	private static int ContentCount(GameItemElement element)
	{
		try
		{
			PixelWindow contentWindow = ((GameItem)element).contentWindow;
			if (contentWindow == null)
			{
				return 0;
			}
			PixelElement childElement = contentWindow.childElement;
			GameInventory val = (GameInventory)(object)((childElement is GameInventory) ? childElement : null);
			if (val == null)
			{
				return 0;
			}
			return val.childItems?.Count ?? 0;
		}
		catch
		{
			return 0;
		}
	}

	private static void ReadShapeRefs(GameItemElement element, out GridShape? shape, out GridShape? modified)
	{
		shape = null;
		modified = null;
		try
		{
			shape = ((GameItem)element).shape;
		}
		catch
		{
		}
		try
		{
			modified = ((GameItem)element).modifiedShape;
		}
		catch
		{
		}
	}

	internal static void ForceRefresh(bool bypassDelay = false)
	{
		_lastClient = null;
		_suppressed = false;
		_nextTick = 0f;
		_varietyTick = -1;
		Verdicts.Clear();
		ShapeOutline.Clear();
		TabPainter.Clear();
		foreach (KeyValuePair<object, Entry> item in Registry)
		{
			item.Value.Frame.Drawn = default(DrawnState);
		}
		if (bypassDelay)
		{
			_delayUntil = 0f;
			_bypassDelay = true;
		}
	}

	internal static void Shutdown()
	{
		try
		{
			List<object> list = new List<object>(Registry.Keys);
			for (int i = 0; i < list.Count; i++)
			{
				try
				{
					if (Registry.TryGetValue(list[i], out Entry value))
					{
						DestroyFrame(value.Frame);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		try
		{
			Registry.Clear();
		}
		catch
		{
		}
		try
		{
			Verdicts.Clear();
		}
		catch
		{
		}
		try
		{
			_dupKeys.Clear();
		}
		catch
		{
		}
		try
		{
			_sweptThisTick.Clear();
		}
		catch
		{
		}
		try
		{
			MachineAreas.Clear();
		}
		catch
		{
		}
		_sweepDedupe = false;
		_dupFrame = -1;
		_varietyTick = -1;
		_varietyClient = null;
		_lastClient = null;
		_nextTick = 0f;
		_delayUntil = 0f;
	}

	internal static void Tick()
	{
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < _nextTick)
		{
			return;
		}
		_nextTick = unscaledTime + 0.25f * (float)Config.ScanUnits;
		_tickCount++;
		TabPainter.BeginTick();
		try
		{
			Refresh();
		}
		catch (Exception ex)
		{
			Core.WarnOnce("刷新框线失败", ex);
		}
		try
		{
			TabPainter.EndTick();
		}
		catch (Exception ex2)
		{
			Core.WarnOnce("刷新标签页高亮失败", ex2);
		}
	}

	private static void TrimVerdicts()
	{
		if (Verdicts.Count < 512 || _tickCount - _lastVerdictSweep < 4)
		{
			return;
		}
		_lastVerdictSweep = _tickCount;
		_ExpiredKeys.Clear();
		try
		{
			foreach (KeyValuePair<object, Verdict> verdict in Verdicts)
			{
				if (!verdict.Value.NotExpired(_tickCount))
				{
					_ExpiredKeys.Add(verdict.Key);
				}
			}
		}
		catch
		{
			return;
		}
		for (int i = 0; i < _ExpiredKeys.Count; i++)
		{
			try
			{
				Verdicts.Remove(_ExpiredKeys[i]);
			}
			catch
			{
			}
		}
		if (Verdicts.Count >= 4096)
		{
			Verdicts.Clear();
		}
	}

	private static void Refresh()
	{
		bool bypassDelay = _bypassDelay;
		_bypassDelay = false;
		if (!Core.IsOn)
		{
			if (!_suppressed)
			{
				HideAll();
				_suppressed = true;
			}
			_lastClient = null;
			return;
		}
		_suppressed = false;
		TrimVerdicts();
		_shop = ShopSnapshot.Read(EmporiumEntry.Instance);
		if (_shop.Valid)
		{
			StoreClient val = DemandRules.CurrentClient();
			bool flag = val != _lastClient;
			bool num = val == null && !flag && !Config.AlwaysHighlightIllegal;
			_lastClient = val;
			if (flag)
			{
				_clientFrame = -1;
			}
			if (flag)
			{
				_delayUntil = ((val == null || bypassDelay) ? 0f : (Time.unscaledTime + (float)Config.HighlightDelay));
			}
			_sweepDedupe = flag;
			if (_sweepDedupe)
			{
				_sweptThisTick.Clear();
			}
			if (!num)
			{
				SweepShopInventories(in _shop, val);
			}
			_sweepDedupe = false;
			if (flag)
			{
				RepaintAll(val);
			}
		}
	}

	private static void SweepShopInventories(in ShopSnapshot snapshot, StoreClient? client)
	{
		Sweep(snapshot.Inv, client);
		Sweep(snapshot.FrontInv, client);
		Sweep(snapshot.BackInv, client);
		Sweep(snapshot.BackInvCounter, client);
		Sweep(snapshot.Showcase, client);
		Sweep(snapshot.BazarLeft, client);
		Sweep(snapshot.Hidden, client);
		Sweep(snapshot.Sold, client);
		Sweep(snapshot.TrashcanSlot, client);
		Sweep(snapshot.DocSlot, client);
	}

	private static void Sweep(GameInventory? inventory, StoreClient? client)
	{
		if (inventory != null)
		{
			List<GameItem> childItems;
			try
			{
				childItems = inventory.childItems;
			}
			catch
			{
				return;
			}
			VisitAll(childItems, client, 0);
		}
	}

	private static void VisitAll(List<GameItem>? items, StoreClient? client, int depth)
	{
		if (items == null)
		{
			return;
		}
		int count;
		try
		{
			count = items.Count;
		}
		catch
		{
			return;
		}
		for (int i = 0; i < count; i++)
		{
			GameItem val;
			try
			{
				val = items[i];
			}
			catch
			{
				continue;
			}
			if (val != null)
			{
				Visit(val, client, depth);
			}
		}
	}

	private static void Visit(GameItem item, StoreClient? client, int depth)
	{
		GameItemElement val;
		try
		{
			val = (GameItemElement)(object)((item is GameItemElement) ? item : null);
		}
		catch
		{
			val = null;
		}
		if (val == null)
		{
			return;
		}
		EvaluateInScope(val, client);
		if (_sweepDedupe)
		{
			try
			{
				_sweptThisTick.Add(val);
			}
			catch
			{
			}
		}
		if (depth < 8 && IsOpened(item) && !VisitTabPages(item, client, depth + 1))
		{
			List<GameItem> items;
			try
			{
				items = item.FindAllChildItems();
			}
			catch
			{
				return;
			}
			VisitAll(items, client, depth + 1);
		}
	}

	private static bool VisitTabPages(GameItem container, StoreClient? client, int depth)
	{
		if (depth > 8)
		{
			return false;
		}
		MachineryPanelRow val;
		try
		{
			PixelWindow contentWindow = container.contentWindow;
			PixelElement obj = ((contentWindow != null) ? contentWindow.childElement : null);
			val = (MachineryPanelRow)(object)((obj is MachineryPanelRow) ? obj : null);
		}
		catch
		{
			return false;
		}
		if (val == null)
		{
			return false;
		}
		TabPainter.Refresh(container, val, client);
		List<GraphNodeStorage> children;
		try
		{
			children = val.children;
		}
		catch
		{
			return true;
		}
		if (children == null)
		{
			return true;
		}
		int count;
		try
		{
			count = children.Count;
		}
		catch
		{
			return true;
		}
		for (int i = 0; i < count; i++)
		{
			GameInventory val2;
			try
			{
				GraphNodeStorage obj5 = children[i];
				val2 = (GameInventory)(object)((obj5 is GameInventory) ? obj5 : null);
			}
			catch
			{
				continue;
			}
			if (val2 != null)
			{
				List<GameItem> childItems;
				try
				{
					childItems = val2.childItems;
				}
				catch
				{
					continue;
				}
				VisitAll(childItems, client, depth + 1);
			}
		}
		return true;
	}

	private static bool IsOpened(GameItem item)
	{
		try
		{
			PixelWindow contentWindow = item.contentWindow;
			return contentWindow != null && contentWindow.IsVisible();
		}
		catch
		{
			return false;
		}
	}

	private static bool InsideOpenedContainer(GameInventory? inventory)
	{
		try
		{
			if (inventory == null)
			{
				return true;
			}
			GameItem parentItem = inventory.GetParentItem();
			if (parentItem == null)
			{
				return true;
			}
			return IsOpened(parentItem);
		}
		catch
		{
			return false;
		}
	}

	internal static void Evaluate(GameItemElement element)
	{
		if (element != null && !DuplicateThisFrame(element))
		{
			Run(element, null, inScope: false);
		}
	}

	private static bool DuplicateThisFrame(object key)
	{
		int frameCount = Time.frameCount;
		if (_dupFrame != frameCount)
		{
			_dupFrame = frameCount;
			_dupKeys.Clear();
		}
		return !_dupKeys.Add(key);
	}

	private static StoreClient? ClientThisFrame()
	{
		int frameCount = Time.frameCount;
		if (frameCount != _clientFrame)
		{
			_clientFrame = frameCount;
			_clientCache = DemandRules.CurrentClient();
		}
		return _clientCache;
	}

	internal static void Evaluate(GameItemElement element, StoreClient? knownClient)
	{
		Run(element, knownClient, inScope: false);
	}

	internal static void EvaluateInScope(GameItemElement element, StoreClient? knownClient)
	{
		Run(element, knownClient, inScope: true);
	}

	private static void Run(GameItemElement element, StoreClient? knownClient, bool inScope)
	{
		if (element == null)
		{
			return;
		}
		try
		{
			EvaluateCore(element, knownClient, inScope);
		}
		catch (Exception ex)
		{
			if (IsGone(element))
			{
				Remove(element);
			}
			else
			{
				Core.Problem("绘制框线失败（本拍跳过）：", ex);
			}
		}
	}

	private static bool IsGone(GameItemElement element)
	{
		try
		{
			return element == null;
		}
		catch
		{
			return true;
		}
	}

	private static void EvaluateCore(GameItemElement element, StoreClient? knownClient, bool inScope)
	{
		if (!Core.IsOn)
		{
			Verdicts.Remove(element);
			Hide(element);
			return;
		}
		GameInventory val = TryGet(element, (GameItemElement e) => ((GameItem)e).parentInventory);
		if (!inScope && !InShopInventoryChain(val))
		{
			Verdicts.Remove(element);
			Remove(element);
			return;
		}
		if (!inScope && !InsideOpenedContainer(val))
		{
			Verdicts.Remove(element);
			Hide(element);
			return;
		}
		StoreClient client = knownClient ?? ClientThisFrame();
		ReadShapeRefs(element, out GridShape shape, out GridShape modified);
		bool fresh;
		OutlineStyle outlineStyle = VerdictOf(client, element, element, shape, modified, val, out fresh);
		Apply(element, outlineStyle);
		if (fresh && outlineStyle != OutlineStyle.None)
		{
			MarkAncestorsFrom(client, val);
		}
	}

	private static void Apply(GameItemElement element, OutlineStyle style)
	{
		if (style == OutlineStyle.None)
		{
			Hide(element);
		}
		else
		{
			Show(element, style);
		}
	}

	private static void MarkAncestorsFrom(StoreClient? client, GameInventory? parentInventory)
	{
		try
		{
			GameInventory val = parentInventory;
			int num = 0;
			while (val != null && num < 16)
			{
				GameItem val2 = ParentItemOf(val);
				if (val2 == null)
				{
					break;
				}
				if (InShopInventory(val2))
				{
					GameItemElement val3 = null;
					try
					{
						val3 = (GameItemElement)(object)((val2 is GameItemElement) ? val2 : null);
					}
					catch
					{
					}
					if (val3 != null)
					{
						object key = val3;
						ReadShapeRefs(val3, out GridShape shape, out GridShape modified);
						bool fresh;
						OutlineStyle outlineStyle = VerdictOf(client, val3, key, shape, modified, val2.parentInventory, out fresh);
						if (outlineStyle != OutlineStyle.None)
						{
							Show(val3, outlineStyle);
						}
					}
				}
				val = val2.parentInventory;
				num++;
			}
		}
		catch (Exception ex)
		{
			Core.Problem("向上标记父容器失败：", ex);
		}
	}

	private static void Show(GameItemElement element, OutlineStyle style)
	{
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		Registry.TryGetValue(element, out Entry value);
		if (value != null && !Alive(value.Frame))
		{
			Registry.Remove(element);
			DestroyFrame(value.Frame);
			value = null;
		}
		Geo geo = ReadGeo(element, element);
		if (value == null)
		{
			if (Registry.Count >= 4096)
			{
				TrimRegistry();
				if (Registry.Count >= 4096)
				{
					return;
				}
			}
			Frame frame = Create(in geo);
			if (frame == null)
			{
				return;
			}
			value = new Entry
			{
				Element = element,
				Frame = frame,
				LastSeen = _tickCount
			};
			Registry[element] = value;
		}
		else if (NeedsRebuild(in geo, value.Frame))
		{
			DestroyFrame(value.Frame);
			Frame frame2 = Create(in geo);
			if (frame2 == null)
			{
				Registry.Remove(element);
				return;
			}
			value.Frame = frame2;
		}
		value.LastSeen = _tickCount;
		Frame frame3 = value.Frame;
		if (HighlightDelay.Blocks(frame3.Visible, Time.unscaledTime, _delayUntil))
		{
			return;
		}
		if (!frame3.Visible)
		{
			try
			{
				GameObject? root = frame3.Root;
				if (root != null)
				{
					root.SetActive(true);
				}
			}
			catch
			{
			}
			frame3.Visible = true;
		}
		int thickness = Config.Thickness;
		int cornerPx = Config.CornerPx;
		ApplyMirror(element, frame3, in geo);
		if (!frame3.Drawn.Matches(in geo, style, thickness, cornerPx))
		{
			ItemFrameGraphic border = frame3.Border;
			if (!((Object)(object)border == (Object)null))
			{
				border.Configure((geo.Rotated && !geo.AnchorIsRotator) ? ShapeOutline.Unusable : ShapeOutline.GetMask(geo.Key, geo.MaskShape), geo.W, geo.H, thickness, cornerPx);
				((Graphic)border).color = style.ColorOf();
				frame3.Drawn.Set(in geo, style, thickness, cornerPx);
			}
		}
	}

	private static bool NeedsRebuild(in Geo geo, Frame frame)
	{
		if ((Object)(object)geo.Anchor != (Object)null)
		{
			return frame.Anchor != geo.Anchor;
		}
		return false;
	}

	private static Frame? Create(in Geo geo)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		RectTransform anchor = geo.Anchor;
		(GameObject, ItemFrameGraphic) tuple = CreateNode(anchor, "CDH_Border", "物品");
		if ((Object)(object)tuple.Item1 == (Object)null)
		{
			return null;
		}
		try
		{
			tuple.Item1.transform.localScale = new Vector3(MirrorFor(anchor, geo.Flipped), 1f, 1f);
		}
		catch
		{
		}
		return new Frame
		{
			Root = tuple.Item1,
			Anchor = anchor,
			Border = tuple.Item2
		};
	}

	internal static (GameObject? Root, ItemFrameGraphic? Border) CreateNode(RectTransform? parent, string nodeName, string what)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)parent == (Object)null)
		{
			return (Root: null, Border: null);
		}
		try
		{
			GameObject val = new GameObject(nodeName);
			val.transform.SetParent((Transform)(object)parent, false);
			RectTransform val2 = EnsureRect(val);
			if ((Object)(object)val2 == (Object)null)
			{
				Object.Destroy((Object)(object)val);
				return (Root: null, Border: null);
			}
			val2.anchorMin = Vector2.zero;
			val2.anchorMax = Vector2.one;
			val2.pivot = new Vector2(0.5f, 0.5f);
			val2.offsetMin = Vector2.zero;
			val2.offsetMax = Vector2.zero;
			((Transform)val2).localRotation = Quaternion.identity;
			((Transform)val2).localScale = Vector3.one;
			ItemFrameGraphic itemFrameGraphic;
			try
			{
				itemFrameGraphic = val.AddComponent<ItemFrameGraphic>();
			}
			catch
			{
				itemFrameGraphic = null;
			}
			if ((Object)(object)itemFrameGraphic == (Object)null)
			{
				Object.Destroy((Object)(object)val);
				return (Root: null, Border: null);
			}
			((Graphic)itemFrameGraphic).raycastTarget = false;
			return (Root: val, Border: itemFrameGraphic);
		}
		catch (Exception ex)
		{
			Core.WarnOnce("给" + what + "挂框线失败", ex);
			return (Root: null, Border: null);
		}
	}

	private static Geo ReadGeo(GameItemElement element, object key)
	{
		GridShape maskShape;
		bool flipped;
		bool flag = ReadTransform(element, out maskShape, out flipped);
		if (flag)
		{
			RectTransform val = TryGet(element, delegate(GameItemElement e)
			{
				TreeNodeRender rotator = e.rotator;
				return (rotator == null) ? null : rotator.rectTransform;
			});
			if (Measure(val, out var w, out var h))
			{
				return new Geo(key, maskShape, rotated: true, anchorIsRotator: true, val, w, h, flipped);
			}
		}
		RectTransform val2 = TryGet(element, (GameItemElement e) => e.rectTransform);
		Measure(val2, out var w2, out var h2);
		return new Geo(key, maskShape, flag, anchorIsRotator: false, val2, w2, h2, flipped);
	}

	private static bool ReadTransform(GameItemElement element, out GridShape? maskShape, out bool flipped)
	{
		maskShape = null;
		flipped = false;
		GridShape val = TryGet(element, (GameItemElement e) => ((GameItem)e).modifiedShape);
		GridShape val2 = TryGet(element, (GameItemElement e) => ((GameItem)e).shape);
		flipped = FlipOf(val) || FlipOf(val2);
		bool flag;
		try
		{
			flag = val2 != null && val2.orientation != 0;
		}
		catch
		{
			val2 = null;
			flag = false;
		}
		maskShape = (IsModularGun(element) ? (val ?? val2) : val2);
		if (flag)
		{
			return true;
		}
		try
		{
			return val != null && val.orientation != 0;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsModularGun(GameItemElement element)
	{
		try
		{
			return ((GameItem)element).IsTag("ADV_GUN_TAG");
		}
		catch (Exception ex)
		{
			Core.Problem("读可加装标记失败：", ex);
			return false;
		}
	}

	private static bool FlipOf(GridShape? shape)
	{
		if (shape == null)
		{
			return false;
		}
		try
		{
			return shape.flipped;
		}
		catch
		{
			return false;
		}
	}

	private static float MirrorFor(RectTransform? anchor, bool flipped)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		float num = (flipped ? (-1f) : 1f);
		float num2 = 1f;
		try
		{
			if ((Object)(object)anchor != (Object)null && ((Transform)anchor).localScale.x < 0f)
			{
				num2 = -1f;
			}
		}
		catch
		{
		}
		return num * num2;
	}

	private static void ApplyMirror(GameItemElement element, Frame frame, in Geo geo)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		GameObject root = frame.Root;
		if ((Object)(object)root == (Object)null)
		{
			return;
		}
		try
		{
			float num = MirrorFor(frame.Anchor, geo.Flipped);
			Transform transform = root.transform;
			if (!(Mathf.Abs(transform.localScale.x - num) < 0.001f))
			{
				transform.localScale = new Vector3(num, 1f, 1f);
			}
		}
		catch
		{
		}
	}

	internal static bool Measure(RectTransform? rt, out float w, out float h)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		w = -1f;
		h = -1f;
		if ((Object)(object)rt == (Object)null)
		{
			return false;
		}
		try
		{
			Rect rect = rt.rect;
			w = rect.width;
			h = rect.height;
			return w >= 1f && h >= 1f;
		}
		catch
		{
			w = -1f;
			h = -1f;
			return false;
		}
	}

	private static RectTransform? EnsureRect(GameObject go)
	{
		try
		{
			RectTransform component = go.GetComponent<RectTransform>();
			if ((Object)(object)component != (Object)null)
			{
				return component;
			}
		}
		catch
		{
		}
		try
		{
			return go.AddComponent<RectTransform>();
		}
		catch
		{
		}
		try
		{
			Component obj3 = go.AddComponent(typeof(RectTransform));
			return (RectTransform?)(object)((obj3 is RectTransform) ? obj3 : null);
		}
		catch
		{
			return null;
		}
	}

	private static void Hide(GameItemElement element)
	{
		if (element != null && Registry.TryGetValue(element, out Entry value))
		{
			HideFrame(value.Frame);
		}
	}

	private static void HideAll()
	{
		foreach (KeyValuePair<object, Entry> item in Registry)
		{
			HideFrame(item.Value.Frame);
		}
	}

	private static void HideFrame(Frame frame)
	{
		if (!frame.Visible)
		{
			return;
		}
		frame.Visible = false;
		try
		{
			GameObject? root = frame.Root;
			if (root != null)
			{
				root.SetActive(false);
			}
		}
		catch
		{
		}
	}

	internal static void Remove(GameItemElement element)
	{
		if (element != null)
		{
			try
			{
			}
			catch
			{
				return;
			}
			Verdicts.Remove(element);
			if (Registry.TryGetValue(element, out Entry value))
			{
				Registry.Remove(element);
				DestroyFrame(value.Frame);
			}
		}
	}

	private static void RepaintAll(StoreClient? client)
	{
		if (Registry.Count == 0)
		{
			return;
		}
		List<object> list = new List<object>(Registry.Keys);
		bool flag = _sweptThisTick.Count != 0;
		foreach (object item in list)
		{
			if ((!flag || !_sweptThisTick.Contains(item)) && Registry.TryGetValue(item, out Entry value))
			{
				Evaluate(value.Element, client);
			}
		}
	}

	private static void TrimRegistry()
	{
		if (_lastTrimTick == _tickCount)
		{
			return;
		}
		_lastTrimTick = _tickCount;
		List<object> list = new List<object>(Mathf.Min(Registry.Count, 512));
		foreach (KeyValuePair<object, Entry> item in Registry)
		{
			if (IsDestroyed(item.Value.Element))
			{
				list.Add(item.Key);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (Registry.TryGetValue(list[i], out Entry value))
			{
				Registry.Remove(list[i]);
				Verdicts.Remove(list[i]);
				DestroyFrame(value.Frame);
			}
		}
		list.Clear();
		if (Registry.Count < 4096)
		{
			return;
		}
		foreach (KeyValuePair<object, Entry> item2 in Registry)
		{
			if (!item2.Value.Frame.Visible)
			{
				list.Add(item2.Key);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		Dictionary<object, Entry> registry = Registry;
		list.Sort((object a, object b) => registry[a].LastSeen.CompareTo(registry[b].LastSeen));
		int num = 3072;
		int num2 = 0;
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			if (Registry.Count <= num)
			{
				break;
			}
			if (Registry.TryGetValue(list[num3], out Entry value2))
			{
				if (value2.Frame.Visible)
				{
					num2++;
					continue;
				}
				Registry.Remove(list[num3]);
				DestroyFrame(value2.Frame);
			}
		}
		if (num2 > 0 && !_trimWarned)
		{
			_trimWarned = true;
			Log.Warn("TrimRegistry 试图淘汰正在显示的框线（已拦下 " + num2 + " 条）—— 这是 bug，请反馈。");
		}
	}

	private static bool IsDestroyed(GameItemElement element)
	{
		try
		{
			return element.IsDestroyed();
		}
		catch
		{
			return true;
		}
	}

	private static bool Alive(Frame frame)
	{
		try
		{
			return (Object)(object)frame.Root != (Object)null && (Object)(object)frame.Border != (Object)null;
		}
		catch
		{
			return false;
		}
	}

	private static void DestroyFrame(Frame? frame)
	{
		try
		{
			if ((Object)(object)frame?.Root != (Object)null)
			{
				Object.Destroy((Object)(object)frame.Root);
			}
		}
		catch
		{
		}
	}

	private static TValue? TryGet<TSource, TValue>(TSource source, Func<TSource, TValue?> get) where TSource : class where TValue : class
	{
		try
		{
			return get(source);
		}
		catch
		{
			return null;
		}
	}

	private static bool InShopInventory(GameItem item)
	{
		try
		{
			return InShopInventoryChain(item.parentInventory);
		}
		catch
		{
			return false;
		}
	}

	private static bool InShopInventoryChain(GameInventory? inventory)
	{
		try
		{
			if (!_shop.Valid)
			{
				return false;
			}
			int num = 0;
			while (inventory != null && num < 16)
			{
				if (_shop.Contains(inventory))
				{
					return true;
				}
				GameItem val = ParentItemOf(inventory);
				if (val != null)
				{
					inventory = val.parentInventory;
					num++;
					continue;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Core.Problem("作用域判定失败：", ex);
		}
		return false;
	}

	private static GameItem? ParentItemOf(GameInventory inventory)
	{
		GameItem parentItem = inventory.GetParentItem();
		if (parentItem != null)
		{
			return parentItem;
		}
		try
		{
			GameInventory obj = ((inventory is PixelElement) ? inventory : null);
			object obj2;
			if (obj == null)
			{
				obj2 = null;
			}
			else
			{
				TreeNodeRender handler = ((PixelElement)obj).handler;
				obj2 = ((handler != null) ? handler.FindParentElement<PixelWindow>() : null);
			}
			List<GameItem> list = ((obj2 != null) ? ((PixelWindow)obj2).parentItems : null);
			if (list == null)
			{
				return null;
			}
			for (int i = 0; i < list.Count; i++)
			{
				GameItem val = list[i];
				if (val != null)
				{
					return val;
				}
			}
		}
		catch (Exception ex)
		{
			Core.Problem("从界面反查容器失败：", ex);
		}
		return null;
	}
}
