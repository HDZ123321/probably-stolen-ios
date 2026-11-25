using System;
using System.IO;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class OrientationIntro
{
	internal const string MarkerFile = "default-orientation-intro-seen.txt";

	private const double Duration = 8.0;

	private static bool _initialized;

	private static bool _seen;

	private static bool _blocked;

	private static bool _pending;

	private static bool _active;

	private static bool _painted;

	private static bool _closePressed;

	private static double _remaining;

	private static double _lastNow = -1.0;

	private static Rect _closeBounds;

	private static int _closeWidth;

	private static int _closeHeight;

	private static int _blockedPointerFrame = -1;

	private static int _lastPaintFrame = -1;

	private const string ChineseText = "你知道吗：除枪械外，所有物品（比如肉块、针剂）都可以按原版方向摆放，不会被转成竖放。这次更新还大幅优化了这种排列方式的效果。\n按 {0} 打开设置，勾选\"物品不旋转，保持原版方向\"即可开启。\n这条提示只出现一次。\n这个功能还在完善中，欢迎试用并留言反馈，谢谢！";

	private const string EnglishText = "Did you know? Except for firearms, all items (such as meat and syringes) can keep their vanilla orientation instead of being turned upright. This update greatly improves the results of this arrangement mode.\nPress {0} to open settings and enable \"Do not rotate items; keep vanilla orientation\".\nThis tip appears only once. This feature is still being improved. Please try it and leave your feedback. Thank you!";

	internal static float RemainingFraction
	{
		get
		{
			if (!_active)
			{
				return 0f;
			}
			return (float)Math.Max(0.0, Math.Min(1.0, _remaining / 8.0));
		}
	}

	private static bool WorkActive
	{
		get
		{
			if (!SmartArrangeMod.Busy && SmartInsertController.PendingCount <= 0 && OpenInventoryBatch.PendingCount <= 0 && !ArrangeUndo.Running)
			{
				return ArrangeUndo.NativeSorting;
			}
			return true;
		}
	}

	internal static bool SurfaceAvailable
	{
		get
		{
			if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if ((gui == null || !gui.Model.IsOpen) && !WorkActive)
				{
					ItemMouseDragHandler current = ItemMouseDragHandler.current;
					return current == null || !current.IsDraggingItem;
				}
			}
			return false;
		}
	}

	private static bool CloseAvailable
	{
		get
		{
			if (_active && SurfaceAvailable && _closeWidth == Screen.width && _closeHeight == Screen.height && _closeBounds.width > 0f && _lastPaintFrame >= 0)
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
				return _blockedPointerFrame == Time.frameCount;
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
					return _closeBounds.Contains(Mouse());
				}
				return false;
			}
			return true;
		}
	}

	internal static void Initialize()
	{
		ResetTransient();
		_initialized = true;
		if (!_seen && !_blocked)
		{
			try
			{
				_seen = ModHelper.ModDataFileExists("smart_inventory_arrange", "default-orientation-intro-seen.txt");
			}
			catch (Exception error)
			{
				Block(error);
			}
		}
		if (SettingsRuntime.DefaultOrientation)
		{
			Acknowledge();
		}
	}

	private static void Block(Exception error)
	{
		_seen = (_blocked = true);
		MonoLog.Warning("Orientation introduction suppressed: persistent marker unavailable (" + error.GetType().Name + ").");
	}

	private static bool Consume()
	{
		if (_seen || _blocked)
		{
			return false;
		}
		_seen = true;
		try
		{
			if (ModHelper.ModDataFileExists("smart_inventory_arrange", "default-orientation-intro-seen.txt"))
			{
				return false;
			}
			ModHelper.WriteModDataFileText("smart_inventory_arrange", "default-orientation-intro-seen.txt", "seen");
			if (!ModHelper.ModDataFileExists("smart_inventory_arrange", "default-orientation-intro-seen.txt") || ModHelper.ReadModDataFileText("smart_inventory_arrange", "default-orientation-intro-seen.txt") != "seen")
			{
				throw new IOException("Introduction marker was not confirmed.");
			}
			return true;
		}
		catch (Exception error)
		{
			Block(error);
			return false;
		}
	}

	internal static void Acknowledge()
	{
		ResetTransient();
		if (_initialized)
		{
			Consume();
		}
	}

	internal static void ArrangementFinished(bool defaultOrientation, ArrangeOutcome outcome)
	{
		if (_initialized)
		{
			if (defaultOrientation || SettingsRuntime.DefaultOrientation)
			{
				Acknowledge();
			}
			else if ((uint)(outcome - 1) > 1u)
			{
				_pending = false;
			}
			else if (!_seen && !_blocked)
			{
				_pending = true;
			}
		}
	}

	internal static void Preempt()
	{
		if (_active)
		{
			ResetTransient();
		}
	}

	internal static string TryGetText(double now)
	{
		if (!_initialized || _blocked || (!_active && (!_pending || _seen)) || !SurfaceAvailable)
		{
			return "";
		}
		if (SettingsRuntime.DefaultOrientation)
		{
			Acknowledge();
			return "";
		}
		if (!_active)
		{
			if (!_pending || !Consume())
			{
				_pending = false;
				return "";
			}
			_pending = false;
			_active = true;
			_painted = false;
			_remaining = 8.0;
			_lastNow = now;
		}
		string arg = SettingsRuntime.Gui?.Model.Open.ToString() ?? "F6";
		return string.Format(GameLanguage.Text("你知道吗：除枪械外，所有物品（比如肉块、针剂）都可以按原版方向摆放，不会被转成竖放。这次更新还大幅优化了这种排列方式的效果。\n按 {0} 打开设置，勾选\"物品不旋转，保持原版方向\"即可开启。\n这条提示只出现一次。\n这个功能还在完善中，欢迎试用并留言反馈，谢谢！", "Did you know? Except for firearms, all items (such as meat and syringes) can keep their vanilla orientation instead of being turned upright. This update greatly improves the results of this arrangement mode.\nPress {0} to open settings and enable \"Do not rotate items; keep vanilla orientation\".\nThis tip appears only once. This feature is still being improved. Please try it and leave your feedback. Thank you!"), arg);
	}

	internal static void Painted(Rect closeBounds)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (_active)
		{
			_painted = true;
			_lastPaintFrame = Time.frameCount;
			_closeBounds = closeBounds;
			_closeWidth = Screen.width;
			_closeHeight = Screen.height;
		}
	}

	internal static void FocusChanged(bool focused)
	{
		_lastNow = -1.0;
		_painted = false;
		_lastPaintFrame = (_blockedPointerFrame = -1);
		_closePressed = false;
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
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		if (!_initialized)
		{
			return;
		}
		double num = ((_lastNow < 0.0) ? 0.0 : Math.Max(0.0, now - _lastNow));
		_lastNow = now;
		if (!_seen && SettingsRuntime.DefaultOrientation)
		{
			Acknowledge();
		}
		else
		{
			if (!_active)
			{
				return;
			}
			if (SmartArrangeMod.Lifecycle.Enabled)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if ((gui == null || !gui.Model.IsOpen) && !WorkActive)
				{
					ItemMouseDragHandler current = ItemMouseDragHandler.current;
					if (current == null || !current.IsDraggingItem)
					{
						if (!Application.isFocused)
						{
							_painted = false;
							_closePressed = false;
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
							_closePressed = false;
							return;
						}
						if (MInput.GetMouseButtonDown(0))
						{
							_closePressed = _closeBounds.Contains(Mouse());
							if (_closePressed)
							{
								_blockedPointerFrame = Time.frameCount;
							}
						}
						else if (!MInput.GetMouseButton(0) && !MInput.GetMouseButtonUp(0))
						{
							_closePressed = false;
						}
						if (MInput.GetMouseButtonUp(0) && _closePressed)
						{
							bool num2 = _closeBounds.Contains(Mouse());
							_closePressed = false;
							if (num2)
							{
								_blockedPointerFrame = Time.frameCount;
								ResetTransient();
							}
						}
						return;
					}
				}
			}
			ResetTransient();
		}
	}

	internal static void ResetTransient()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		_pending = (_active = (_painted = (_closePressed = false)));
		_remaining = 0.0;
		_lastNow = -1.0;
		_lastPaintFrame = -1;
		_closeBounds = default(Rect);
	}
}
