using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class TabPainter
{
	private sealed class TabFrame
	{
		internal RectTransform? Plate;

		internal GameObject? Root;

		internal ItemFrameGraphic? Border;

		internal OutlineStyle Style;

		internal bool Drawn;

		internal int Thickness;

		internal int W4;

		internal int H4;
	}

	private sealed class Entry
	{
		internal int Count;

		internal readonly List<TabFrame> Frames = new List<TabFrame>();

		internal readonly List<GameInventory?> Pages = new List<GameInventory>();

		internal readonly List<OutlineStyle> Styles = new List<OutlineStyle>();

		internal StoreClient? Client;

		internal int Tick = -1073741824;

		internal int Sig = -1;

		internal object? ModShape;
	}

	private const int RefreshTicks = 8;

	private const int Radius = 2;

	private const string NodeName = "ClientDemandHighlight.Tab";

	private static readonly Dictionary<MachineryTabs, Entry> Registry = new Dictionary<MachineryTabs, Entry>();

	private static readonly HashSet<MachineryTabs> Seen = new HashSet<MachineryTabs>();

	private static readonly List<MachineryTabs> Dead = new List<MachineryTabs>();

	private static int _tick;

	internal static void BeginTick()
	{
		_tick++;
		Seen.Clear();
	}

	internal static void EndTick()
	{
		if (Registry.Count == 0)
		{
			return;
		}
		Dead.Clear();
		foreach (KeyValuePair<MachineryTabs, Entry> item in Registry)
		{
			MachineryTabs key = item.Key;
			if (key == null)
			{
				Dead.Add(key);
			}
			else if (!Seen.Contains(key))
			{
				List<TabFrame> frames = item.Value.Frames;
				for (int i = 0; i < frames.Count; i++)
				{
					Hide(frames[i]);
				}
			}
		}
		for (int j = 0; j < Dead.Count; j++)
		{
			if (Registry.TryGetValue(Dead[j], out Entry value))
			{
				DestroyEntry(value);
			}
			Registry.Remove(Dead[j]);
		}
		Dead.Clear();
		Seen.Clear();
	}

	internal static void Clear()
	{
		foreach (KeyValuePair<MachineryTabs, Entry> item in Registry)
		{
			DestroyEntry(item.Value);
		}
		Registry.Clear();
		Seen.Clear();
	}

	internal static void Refresh(GameItem container, MachineryPanelRow row, StoreClient? client)
	{
		if (container == null || row == null || client == null)
		{
			return;
		}
		MachineryTabs val;
		try
		{
			val = TabsOf(row);
		}
		catch
		{
			return;
		}
		if (val == null)
		{
			return;
		}
		int count;
		try
		{
			count = val.count;
		}
		catch
		{
			return;
		}
		if (count <= 0)
		{
			return;
		}
		if (!Registry.TryGetValue(val, out Entry value))
		{
			value = new Entry();
			Registry[val] = value;
		}
		Seen.Add(val);
		if (value.Count != count)
		{
			Rebuild(value, val, count);
		}
		if (value.Count == 0)
		{
			return;
		}
		int num = 17;
		for (int i = 0; i < count; i++)
		{
			GameInventory val2;
			try
			{
				val2 = PageInventory(val, i);
			}
			catch
			{
				val2 = null;
			}
			value.Pages[i] = val2;
			int num2 = 0;
			if (val2 != null)
			{
				try
				{
					List<GameItem> childItems = val2.childItems;
					if (childItems != null)
					{
						num2 = childItems.Count;
					}
				}
				catch
				{
					num2 = 0;
				}
			}
			num = num * 31 + num2;
		}
		object obj5 = null;
		try
		{
			obj5 = container.modifiedShape;
		}
		catch
		{
		}
		if (client != value.Client || num != value.Sig || obj5 != value.ModShape || _tick - value.Tick >= 8)
		{
			value.Client = client;
			value.Sig = num;
			value.ModShape = obj5;
			value.Tick = _tick;
			ComputeStyles(value, client, count);
		}
		for (int j = 0; j < count; j++)
		{
			TabFrame frame = value.Frames[j];
			OutlineStyle outlineStyle = value.Styles[j];
			if (outlineStyle == OutlineStyle.None)
			{
				Hide(frame);
			}
			else
			{
				Show(frame, outlineStyle);
			}
		}
	}

	private static MachineryTabs? TabsOf(MachineryPanelRow row)
	{
		MachineryPanel panel = row.GetPanel("storage");
		PixelElement obj = ((panel != null) ? panel.content : null);
		MachineryTabs val = (MachineryTabs)(object)((obj is MachineryTabs) ? obj : null);
		if (val != null)
		{
			return val;
		}
		IReadOnlyList<MachineryPanel> panels = row.Panels;
		if (panels == null)
		{
			return null;
		}
		for (int i = 0; i < panels.Count; i++)
		{
			MachineryPanel val2 = panels[i];
			if (val2 != null)
			{
				PixelElement content = val2.content;
				MachineryTabs val3 = (MachineryTabs)(object)((content is MachineryTabs) ? content : null);
				if (val3 != null)
				{
					return val3;
				}
			}
		}
		return null;
	}

	private static GameInventory? PageInventory(MachineryTabs tabs, int index)
	{
		PixelElement page = tabs.GetPage(index);
		if (page == null)
		{
			return null;
		}
		MachineryIntake val = (MachineryIntake)(object)((page is MachineryIntake) ? page : null);
		if (val != null)
		{
			PixelElement content = val.content;
			return (GameInventory?)(object)((content is GameInventory) ? content : null);
		}
		return (GameInventory?)(object)((page is GameInventory) ? page : null);
	}

	private static void ComputeStyles(Entry entry, StoreClient? client, int count)
	{
		for (int i = 0; i < count; i++)
		{
			OutlineStyle outlineStyle = OutlineStyle.None;
			GameInventory val = entry.Pages[i];
			if (val != null)
			{
				List<GameItem> list;
				try
				{
					list = val.childItems;
				}
				catch
				{
					list = null;
				}
				if (list != null)
				{
					for (int j = 0; j < list.Count; j++)
					{
						GameItem val2 = list[j];
						if (val2 != null)
						{
							OutlineStyle outlineStyle2;
							try
							{
								outlineStyle2 = DemandRules.Classify(client, val2);
							}
							catch
							{
								continue;
							}
							if (outlineStyle2 > outlineStyle)
							{
								outlineStyle = outlineStyle2;
							}
							if (outlineStyle == OutlineStyle.Contraband)
							{
								break;
							}
						}
					}
				}
			}
			entry.Styles[i] = outlineStyle;
		}
	}

	private static void Rebuild(Entry entry, MachineryTabs tabs, int count)
	{
		for (int i = 0; i < entry.Frames.Count; i++)
		{
			DestroyFrame(entry.Frames[i]);
		}
		entry.Frames.Clear();
		entry.Pages.Clear();
		entry.Styles.Clear();
		entry.Tick = -1073741824;
		entry.Sig = -1;
		List<RectTransform> list = Plates(tabs, count);
		for (int j = 0; j < count; j++)
		{
			entry.Frames.Add(new TabFrame
			{
				Plate = ((j < list.Count) ? list[j] : null)
			});
			entry.Pages.Add(null);
			entry.Styles.Add(OutlineStyle.None);
		}
		entry.Count = count;
	}

	private static List<RectTransform> Plates(MachineryTabs tabs, int count)
	{
		List<RectTransform> list = new List<RectTransform>();
		try
		{
			RectTransform rectTransform = tabs.rectTransform;
			if ((Object)(object)rectTransform == (Object)null)
			{
				return list;
			}
			Transform val = null;
			for (int i = 0; i < ((Transform)rectTransform).childCount; i++)
			{
				Transform child = ((Transform)rectTransform).GetChild(i);
				if ((Object)(object)child != (Object)null && child.childCount == count * 2)
				{
					val = child;
					break;
				}
			}
			if ((Object)(object)val == (Object)null)
			{
				return list;
			}
			for (int j = 0; j < count; j++)
			{
				Transform child2 = val.GetChild(j * 2);
				RectTransform val2 = (RectTransform)(object)((child2 is RectTransform) ? child2 : null);
				if ((Object)(object)val2 == (Object)null)
				{
					list.Clear();
					return list;
				}
				list.Add(val2);
			}
		}
		catch
		{
			list.Clear();
		}
		return list;
	}

	private static void Show(TabFrame frame, OutlineStyle style)
	{
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)frame.Plate == (Object)null || (((Object)(object)frame.Root == (Object)null || (Object)(object)frame.Border == (Object)null) && !Create(frame)))
		{
			return;
		}
		try
		{
			if (!frame.Root.activeSelf)
			{
				frame.Root.SetActive(true);
			}
		}
		catch
		{
			frame.Root = null;
			frame.Border = null;
			frame.Drawn = false;
			return;
		}
		int thickness = Config.Thickness;
		Transform transform = frame.Root.transform;
		if (BorderPainter.Measure((RectTransform?)(object)((transform is RectTransform) ? transform : null), out var w, out var h))
		{
			int num = Mathf.RoundToInt(w * 4f);
			int num2 = Mathf.RoundToInt(h * 4f);
			if (!frame.Drawn || frame.Style != style || frame.Thickness != thickness || frame.W4 != num || frame.H4 != num2)
			{
				ItemFrameGraphic? border = frame.Border;
				border.ConfigureRect(w, h, thickness, 2f);
				((Graphic)border).color = style.ColorOf();
				frame.Style = style;
				frame.Thickness = thickness;
				frame.W4 = num;
				frame.H4 = num2;
				frame.Drawn = true;
			}
		}
	}

	private static bool Create(TabFrame frame)
	{
		(GameObject, ItemFrameGraphic) tuple = BorderPainter.CreateNode(frame.Plate, "ClientDemandHighlight.Tab", "标签页按钮");
		if ((Object)(object)tuple.Item1 == (Object)null)
		{
			return false;
		}
		frame.Root = tuple.Item1;
		frame.Border = tuple.Item2;
		frame.Drawn = false;
		return true;
	}

	private static void Hide(TabFrame frame)
	{
		if ((Object)(object)frame.Root == (Object)null)
		{
			return;
		}
		frame.Drawn = false;
		try
		{
			frame.Root.SetActive(false);
		}
		catch
		{
			frame.Root = null;
			frame.Border = null;
		}
	}

	private static void DestroyEntry(Entry entry)
	{
		for (int i = 0; i < entry.Frames.Count; i++)
		{
			DestroyFrame(entry.Frames[i]);
		}
		entry.Frames.Clear();
		entry.Pages.Clear();
		entry.Styles.Clear();
		entry.Count = 0;
	}

	private static void DestroyFrame(TabFrame frame)
	{
		frame.Drawn = false;
		frame.Border = null;
		GameObject root = frame.Root;
		frame.Root = null;
		if ((Object)(object)root == (Object)null)
		{
			return;
		}
		try
		{
			Object.Destroy((Object)(object)root);
		}
		catch
		{
		}
	}
}
