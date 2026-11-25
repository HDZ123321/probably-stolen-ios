using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace SmartInventoryArrange;

internal static class NamedTabCaptions
{
	private sealed class Cache
	{
		internal readonly Dictionary<int, (string Caption, NamedTabCatalog.Name Name)> Pages = new Dictionary<int, (string, NamedTabCatalog.Name)>();
	}

	internal sealed record Snapshot(string[] Captions, Dictionary<int, NamedTabCatalog.Name> Names)
	{
		internal bool Current(ClosedInsertScope scope)
		{
			MachineryTabs val = Tabs(scope);
			if (val == null)
			{
				return false;
			}
			for (int i = 0; i < Captions.Length; i++)
			{
				if (!string.Equals(val.GetCaption(i) ?? "", Captions[i], StringComparison.Ordinal))
				{
					return false;
				}
			}
			return true;
		}
	}

	private static readonly ConditionalWeakTable<GameItem, Cache> WarehouseNames = new ConditionalWeakTable<GameItem, Cache>();

	private static MachineryTabs? Tabs(ClosedInsertScope scope)
	{
		if (!scope.Specified)
		{
			PixelElement childElement = scope.Window.childElement;
			MachineryPanelRow val = (MachineryPanelRow)(object)((childElement is MachineryPanelRow) ? childElement : null);
			if (val != null)
			{
				MachineryPanel panel = val.GetPanel("storage");
				PixelElement obj = ((panel != null) ? panel.content : null);
				MachineryTabs val2 = (MachineryTabs)(object)((obj is MachineryTabs) ? obj : null);
				if (val2 != null && val2.count == scope.Pages.Length)
				{
					return val2;
				}
			}
		}
		return null;
	}

	internal static Snapshot? Read(ClosedInsertScope scope)
	{
		NativeIdentity.AssertMainThread();
		MachineryTabs val = Tabs(scope);
		if (val == null)
		{
			return null;
		}
		Cache value = WarehouseNames.GetValue(scope.Owner, (GameItem _) => new Cache());
		if (value.Pages.Count > val.count)
		{
			value.Pages.Clear();
		}
		string[] array = new string[val.count];
		Dictionary<int, NamedTabCatalog.Name> dictionary = new Dictionary<int, NamedTabCatalog.Name>(val.count);
		bool flag = false;
		for (int num = 0; num < val.count; num++)
		{
			string text = (array[num] = val.GetCaption(num) ?? "");
			int key = num + 1;
			if (!value.Pages.TryGetValue(key, out (string, NamedTabCatalog.Name) value2) || !string.Equals(value2.Item1, text, StringComparison.Ordinal))
			{
				NamedTabCatalog.Name item = (NamedTabCatalog.IsDefault(NamedTabCatalog.Normalize(text)) ? NamedTabCatalog.Name.Empty : NamedTabCatalog.Default.Parse(text));
				value2 = (value.Pages[key] = (text, item));
			}
			dictionary.Add(key, value2.Item2);
			flag |= value2.Item2.Useful;
		}
		if (!flag)
		{
			return null;
		}
		return new Snapshot(array, dictionary);
	}
}
