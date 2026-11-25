using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class NativeSmartMenu
{
	internal static RichTextElement? Button;

	internal static RichTextElement? PreserveButton;

	private static GridPixelElement? _grid;

	private static GridPixelElement? _original;

	private static PixelWindow? _window;

	private static int _width;

	private static int _height;

	private static bool _withPreserve;

	private static bool _modsOnly;

	private static bool _onTop;

	private static bool _chinese;

	private static bool _russian;

	private static (PixelElement element, int x, int y)[] _children = Array.Empty<(PixelElement, int, int)>();

	internal static bool IsCurrent(ItemContextHandler owner)
	{
		if (_grid != null && MenuAccess.Window(owner) == _window)
		{
			PixelWindow? window = _window;
			return (object)((window != null) ? window.childElement : null) == _grid;
		}
		return false;
	}

	internal static bool TryOpen(ItemContextHandler owner)
	{
		if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.Menu))
		{
			return false;
		}
		try
		{
			if (MenuAccess.Window(owner) == null || MenuAccess.Source(owner) == null)
			{
				return false;
			}
			Open(owner);
			return IsCurrent(owner);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("menu-injection", error);
			return false;
		}
	}

	internal static void Open(ItemContextHandler owner)
	{
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		NativeIdentity.AssertMainThread();
		bool sortMenuDisabled = EmporiumOption.SortMenuDisabled;
		if (IsCurrent(owner) && _withPreserve == SettingsRuntime.PreserveMenuEnabled && _modsOnly == sortMenuDisabled && _onTop == SettingsRuntime.MenuOnTop && _chinese == GameLanguage.Chinese && _russian == GameLanguage.Russian)
		{
			return;
		}
		Restore();
		PixelWindow val = MenuAccess.Window(owner);
		PixelElement childElement = val.childElement;
		GridPixelElement val2 = (GridPixelElement)(object)(((childElement is GridPixelElement) ? childElement : null) ?? throw new InvalidOperationException("Native sort grid type changed."));
		if (val2.gridWidth != 1 || val2.gridHeight < 5)
		{
			throw new InvalidOperationException("Native five-row sort/undo grid expected.");
		}
		RichTextElement source = MenuAccess.Source(owner);
		List<(PixelElement, int, int)> list = new List<(PixelElement, int, int)>();
		for (int i = 0; i < val2.gridHeight; i++)
		{
			for (int j = 0; j < val2.gridWidth; j++)
			{
				PixelElement element = val2.GetElement(j, i);
				if (element != null)
				{
					list.Add((element, j, i));
				}
			}
		}
		int width = Math.Max(val.widthPixels, source.widthPixels);
		int rowHeight = Math.Max(1, source.heightPixels);
		bool chinese = GameLanguage.Chinese;
		RichTextElement val3 = Make(GameLanguage.Text("智能排列", "Smart Arrange"));
		RichTextElement val4 = (SettingsRuntime.PreserveMenuEnabled ? Make(GameLanguage.Text("保留原位排列", "Keep-in-Place Arrange")) : null);
		int num = ((val4 == null) ? 1 : 2);
		int num2 = (sortMenuDisabled ? 1 : val2.gridHeight);
		width = Math.Max(width, Math.Max(val3.widthPixels, (val4 != null) ? val4.widthPixels : 0));
		GridPixelElement val5 = new GridPixelElement(1, num2 + num, false).SetSpacing(MenuAccess.XSpacing(val2), MenuAccess.YSpacing(val2));
		val5.justifyWidth = val2.justifyWidth;
		val5.searchUsingPriority = val2.searchUsingPriority;
		_window = val;
		_original = val2;
		_grid = val5;
		_width = val.widthPixels;
		_height = val.heightPixels;
		_children = list.ToArray();
		try
		{
			if (!val.Detach((PixelElement)(object)val2))
			{
				throw new InvalidOperationException("Native sort grid detach failed.");
			}
			val2.DetachAll();
			int num3 = ((!SettingsRuntime.MenuOnTop) ? num2 : 0);
			int num4 = (SettingsRuntime.MenuOnTop ? num : 0);
			if (!sortMenuDisabled)
			{
				foreach (var item in list)
				{
					if (!val5.AttachPos(item.Item1, item.Item2, item.Item3 + num4))
					{
						throw new InvalidOperationException("Native button attach failed.");
					}
				}
			}
			if (sortMenuDisabled && !val5.AttachPos((PixelElement)(object)MenuAccess.Undo(owner), 0, num4))
			{
				throw new InvalidOperationException("Undo button attach failed.");
			}
			if (!val5.AttachPos((PixelElement)(object)val3, 0, num3) || (val4 != null && !val5.AttachPos((PixelElement)(object)val4, 0, num3 + 1)) || !val.Attach((PixelElement)(object)val5))
			{
				throw new InvalidOperationException("Smart rows attach failed.");
			}
			int num5 = (sortMenuDisabled ? ((num2 + num) * rowHeight + Math.Max(0, num2 + num - 1) * Math.Max(0, MenuAccess.YSpacing(val2))) : (_height + num * (rowHeight + MenuAccess.YSpacing(val2))));
			val.ResizePixels(width, num5);
			val.Validate();
			Button = val3;
			PreserveButton = val4;
			_withPreserve = val4 != null;
			_modsOnly = sortMenuDisabled;
			_onTop = SettingsRuntime.MenuOnTop;
			_chinese = chinese;
			_russian = GameLanguage.Russian;
		}
		catch (Exception ex)
		{
			try
			{
				Restore();
			}
			catch (Exception ex2)
			{
				throw new AggregateException("Menu injection and restoration both failed.", ex, ex2);
			}
			throw;
		}
		MonoLog.Msg($"Smart menu injected: nativeRows={num2}, nativeRowsRetained={val2.gridHeight}, smartRows={num}, modsOnly={sortMenuDisabled}.");
		RichTextElement Make(string text)
		{
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Expected O, but got Unknown
			RichTextElement val6 = new RichTextElement(false, width, rowHeight, true);
			val6.SetPadding(MenuAccess.leftPadding(source), MenuAccess.rightPadding(source), MenuAccess.topPadding(source), MenuAccess.bottomPadding(source));
			val6.SetText(text, Math.Max(source.maxCharWidth, text.Length), MenuAccess.Color(owner));
			val6.Validate();
			((Component)val6.handler).gameObject.tag = "ContextMenuNode";
			return val6;
		}
	}

	internal static void Restore()
	{
		NativeIdentity.AssertMainThread();
		if (_window != null && _original != null && _grid != null && (object)_window.childElement == _grid)
		{
			_window.Detach((PixelElement)(object)_grid);
			_grid.DetachAll();
			(PixelElement, int, int)[] children = _children;
			for (int i = 0; i < children.Length; i++)
			{
				(PixelElement, int, int) tuple = children[i];
				if (!_original.AttachPos(tuple.Item1, tuple.Item2, tuple.Item3))
				{
					throw new InvalidOperationException("Original sort menu restore failed.");
				}
			}
			if (!_window.Attach((PixelElement)(object)_original))
			{
				throw new InvalidOperationException("Original sort grid reattach failed.");
			}
			_window.ResizePixels(_width, _height);
			_window.Validate();
		}
		else if (_window != null && _original != null && _grid != null && _window.childElement == null)
		{
			_grid.DetachAll();
			_original.DetachAll();
			(PixelElement, int, int)[] children = _children;
			for (int i = 0; i < children.Length; i++)
			{
				(PixelElement, int, int) tuple2 = children[i];
				if (!_original.AttachPos(tuple2.Item1, tuple2.Item2, tuple2.Item3))
				{
					throw new InvalidOperationException("Partial menu restore failed.");
				}
			}
			if (!_window.Attach((PixelElement)(object)_original))
			{
				throw new InvalidOperationException("Partial sort grid reattach failed.");
			}
			_window.ResizePixels(_width, _height);
			_window.Validate();
		}
		Forget();
	}

	internal static void Forget()
	{
		Button = null;
		PreserveButton = null;
		_grid = null;
		_original = null;
		_window = null;
		_children = Array.Empty<(PixelElement, int, int)>();
	}
}
