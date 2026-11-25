using System;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class ReleaseNotice
{
	internal const string MarkerFile = "release-notice-tab-names-31772-v1.txt";

	private const double Duration = 8.0;

	private static bool _loaded;

	private static bool _checked;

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

	private static bool Surface
	{
		get
		{
			if (_loaded && SettingsRuntime.ShowReleaseNotices && OrientationIntro.SurfaceAvailable)
			{
				ItemMultiSelectHandler current = ItemMultiSelectHandler.current;
				if ((current == null || !current.IsGroupDragging) && PostInsertArrange.PendingCount == 0 && !PostInsertArrange.Active)
				{
					ArrangeNotice? currentNotice = ArrangeFeedback.CurrentNotice;
					if (currentNotice == null)
					{
						return true;
					}
					return currentNotice.Outcome != ArrangeOutcome.Running;
				}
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

	private static bool CanClose
	{
		get
		{
			if (_active && Surface && _width == Screen.width && _height == Screen.height && _close.width > 0f && _lastPaintFrame >= 0)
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
				if (CanClose)
				{
					return _close.Contains(Mouse());
				}
				return false;
			}
			return true;
		}
	}

	internal static void GameLoaded()
	{
		_loaded = true;
	}

	internal static void SceneChanged()
	{
		_loaded = false;
		Cancel();
	}

	internal static void Initialize()
	{
		_checked = false;
		SceneChanged();
	}

	internal static void ManualArrangementFinished(ArrangeOutcome outcome)
	{
		bool flag = _loaded && SettingsRuntime.ShowReleaseNotices && !_checked;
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

	internal static void Cancel()
	{
		_pending = false;
		Preempt();
	}

	internal static string TryGetText(double now)
	{
		if (!Surface || (!_active && (!_pending || _checked)))
		{
			return "";
		}
		if (!_active)
		{
			_pending = false;
			_checked = true;
			try
			{
				if (ModHelper.ModDataFileExists("smart_inventory_arrange", "release-notice-tab-names-31772-v1.txt"))
				{
					return "";
				}
				ModHelper.WriteModDataFileText("smart_inventory_arrange", "release-notice-tab-names-31772-v1.txt", "seen");
				if (ModHelper.ReadModDataFileText("smart_inventory_arrange", "release-notice-tab-names-31772-v1.txt") != "seen")
				{
					return "";
				}
			}
			catch (Exception ex)
			{
				MonoLog.Warning("Release notice suppressed: " + ex.GetType().Name);
				return "";
			}
			_active = true;
			_remaining = 8.0;
			_lastNow = now;
		}
		if (!GameLanguage.Russian)
		{
			if (!GameLanguage.Chinese)
			{
				return "New: Use tab names when dropping items into storage\nName a tab “Food” or “Ammo” and matching items will try that tab first. Off by default. Enable “Use tab names” under F6 → Automatic features → “Choose storage tabs by contents”.\nThis feature is new, and some names may not be recognized correctly. If an item lands on the wrong tab, please tell me the tab name and item name!";
			}
			return "新功能：放入仓库时可参考标签页名字\n把页命名为「食物」或「弹药」，拖入对应物品时就会优先尝试放进那一页。默认关闭，可在 F6 → 自动功能 →「放入仓库时按内容选页」下开启「参考标签页名字」。\n功能刚上线，个别页名可能识别不准。遇到放错页，欢迎留言告诉我页名和物品名！";
		}
		return "Новое: выбор вкладки по её названию\nНазовите вкладку «Еда» или «Боеприпасы», и игра сначала попробует поместить подходящие предметы туда. По умолчанию выключено: F6 → Автоматические функции → «Выбирать вкладку по содержимому» → «Учитывать названия вкладок».\nФункция только появилась, и некоторые названия могут распознаваться неточно. Если предмет попал не туда, напишите название вкладки и предмета!";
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
		if (!Surface)
		{
			Preempt();
			return;
		}
		if (_painted)
		{
			_remaining -= num;
		}
		_painted = false;
		if (_remaining <= 0.0)
		{
			Preempt();
			return;
		}
		if (!CanClose)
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
				Preempt();
			}
		}
	}

	internal static void Preempt()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		_active = (_painted = (_pressed = false));
		_remaining = 0.0;
		_lastNow = -1.0;
		_lastPaintFrame = -1;
		_close = default(Rect);
	}
}
