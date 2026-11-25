using System;
using System.IO;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SettingsIntro
{
	internal const string MarkerFile = "settings-intro-seen.txt";

	internal const string EnglishText = "Did you know?\nPress {0} to open this mod's settings.\nBesides Smart Arrange in the right-click menu, you can bind shortcuts for one-key arranging and undo, keep items in their vanilla orientation, and use Keep-in-Place Arrange.\nThis tip appears only once.";

	private const string ChineseText = "你知道吗\n按 {0} 打开本模组设置。\n除了右键智能排列，还可以绑定一键整理和撤销快捷键、让物品按原版方向摆放、使用“保留原位排列”。\n这条提示只出现一次。";

	private const double Duration = 8.0;

	private static bool _initialized;

	private static bool _seen;

	private static bool _pending;

	private static bool _active;

	private static bool _painted;

	private static bool _pressed;

	private static double _remaining;

	private static double _lastNow = -1.0;

	private static Rect _close;

	private static int _width;

	private static int _height;

	private static int _blockedFrame = -1;

	private static int _lastPaintFrame = -1;

	private static bool SurfaceAvailable
	{
		get
		{
			if (OrientationIntro.SurfaceAvailable)
			{
				ArrangeNotice? currentNotice = ArrangeFeedback.CurrentNotice;
				if (currentNotice == null)
				{
					return true;
				}
				return currentNotice.Outcome != ArrangeOutcome.Running;
			}
			return false;
		}
	}

	internal static float RemainingFraction
	{
		get
		{
			if (!_active)
			{
				return 0f;
			}
			return (float)Math.Clamp(_remaining / 8.0, 0.0, 1.0);
		}
	}

	private static bool CloseAvailable
	{
		get
		{
			if (_active && SurfaceAvailable && _width == Screen.width && _height == Screen.height && _close.width > 0f && _lastPaintFrame >= 0)
			{
				return Time.frameCount - _lastPaintFrame <= 2;
			}
			return false;
		}
	}

	internal static bool BlocksPointerTail
	{
		get
		{
			if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				return _blockedFrame == Time.frameCount;
			}
			return false;
		}
	}

	internal static bool BlocksPointer
	{
		get
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			if (!BlocksPointerTail)
			{
				if (CloseAvailable)
				{
					return _close.Contains(Mouse());
				}
				return false;
			}
			return true;
		}
	}

	internal static void Initialize(SettingsHotkeys keys)
	{
		ResetTransient();
		_initialized = true;
		try
		{
			_seen = ModHelper.ModDataFileExists("smart_inventory_arrange", "settings-intro-seen.txt");
			if (keys.Open != SettingsHotkey.DefaultOpen || keys.Arrange.Bound || keys.Undo.Bound)
			{
				Consume();
			}
		}
		catch (Exception ex)
		{
			Suppress(ex);
		}
	}

	private static void Suppress(Exception ex)
	{
		_seen = true;
		MonoLog.Warning("Settings introduction suppressed: persistent marker unavailable (" + ex.GetType().Name + ").");
	}

	private static bool Consume()
	{
		if (_seen)
		{
			return false;
		}
		_seen = true;
		try
		{
			if (ModHelper.ModDataFileExists("smart_inventory_arrange", "settings-intro-seen.txt"))
			{
				return false;
			}
			ModHelper.WriteModDataFileText("smart_inventory_arrange", "settings-intro-seen.txt", "seen");
			if (ModHelper.ReadModDataFileText("smart_inventory_arrange", "settings-intro-seen.txt") != "seen")
			{
				throw new IOException("Settings introduction marker was not confirmed.");
			}
			return true;
		}
		catch (Exception ex)
		{
			Suppress(ex);
			return false;
		}
	}

	internal static void SettingsOpened()
	{
		ResetTransient();
		if (_initialized)
		{
			Consume();
		}
	}

	internal static void ArrangementFinished(ArrangeOutcome outcome)
	{
		bool flag = _initialized && !_seen;
		if (flag)
		{
			bool flag2 = (uint)(outcome - 1) <= 1u;
			flag = flag2;
		}
		if (flag)
		{
			_pending = true;
		}
	}

	internal static string TryGetText(double now)
	{
		if (!_initialized || (!_active && (!_pending || _seen)) || !SurfaceAvailable)
		{
			return "";
		}
		if (!_active)
		{
			_pending = false;
			if (!Consume())
			{
				return "";
			}
			_active = true;
			_remaining = 8.0;
			_lastNow = now;
			OrientationIntro.ResetTransient();
		}
		return string.Format(GameLanguage.Text("你知道吗\n按 {0} 打开本模组设置。\n除了右键智能排列，还可以绑定一键整理和撤销快捷键、让物品按原版方向摆放、使用“保留原位排列”。\n这条提示只出现一次。", "Did you know?\nPress {0} to open this mod's settings.\nBesides Smart Arrange in the right-click menu, you can bind shortcuts for one-key arranging and undo, keep items in their vanilla orientation, and use Keep-in-Place Arrange.\nThis tip appears only once."), SettingsRuntime.Gui?.Model.Open.ToString() ?? "F6");
	}

	internal static void Painted(Rect close)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		_painted = true;
		_lastPaintFrame = Time.frameCount;
		_close = close;
		_width = Screen.width;
		_height = Screen.height;
	}

	internal static void Preempt()
	{
		if (_active)
		{
			ResetTransient();
		}
	}

	internal static void FocusChanged()
	{
		_lastNow = -1.0;
		_painted = false;
		_blockedFrame = (_lastPaintFrame = -1);
		_pressed = false;
	}

	private static Vector2 Mouse()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		Vector3 mousePosition = MInput.mousePosition;
		return new Vector2(mousePosition.x, (float)Screen.height - mousePosition.y);
	}

	internal static void Update(double now)
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		if (!_active)
		{
			return;
		}
		double num = ((_lastNow < 0.0) ? 0.0 : Math.Max(0.0, now - _lastNow));
		_lastNow = now;
		if (!Application.isFocused)
		{
			_painted = false;
			_pressed = false;
			return;
		}
		if (!SurfaceAvailable)
		{
			ResetTransient();
			return;
		}
		if (_painted)
		{
			_remaining -= num;
		}
		_painted = false;
		if (_remaining <= 0.0)
		{
			ResetTransient();
			return;
		}
		if (!CloseAvailable)
		{
			_pressed = false;
			return;
		}
		if (MInput.GetMouseButtonDown(0))
		{
			_pressed = _close.Contains(Mouse());
			if (_pressed)
			{
				_blockedFrame = Time.frameCount;
			}
		}
		else if (!MInput.GetMouseButton(0) && !MInput.GetMouseButtonUp(0))
		{
			_pressed = false;
		}
		if (MInput.GetMouseButtonUp(0) && _pressed)
		{
			_pressed = false;
			if (_close.Contains(Mouse()))
			{
				_blockedFrame = Time.frameCount;
				ResetTransient();
			}
		}
	}

	internal static void ResetTransient()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		_pending = (_active = (_painted = (_pressed = false)));
		_remaining = 0.0;
		_lastNow = -1.0;
		_lastPaintFrame = -1;
		_close = default(Rect);
	}
}
