using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class AlarmWindow
{
	private const string Id = "realtimeclock_alarm";

	private const int MinSeconds = 5;

	private const int MaxSeconds = 86400;

	private static CustomUIWindow _win;

	private static RectTransform _rt;

	private static Canvas _canvas;

	private static Texture2D _tex;

	private static readonly uint[] _buf = new uint[148480];

	private static readonly Color32[] _px = (Color32[])(object)new Color32[148480];

	private static readonly AlarmArt.View _view = new AlarmArt.View();

	private static int _owner = -1;

	private static int _tab;

	private static int _prevTab;

	private static int _hour;

	private static int _minute;

	private static int _secs;

	private static AlarmArt.Hit _held = AlarmArt.Hit.None;

	private static float _nextRepeat;

	private static float _heldSince;

	private static float _nextRefresh;

	private static int _openedFrame;

	private static string _lastSig;

	private static GameObject _artGo;

	private static PointerEventData _pointer;

	private static readonly List<RaycastResult> _hits = new List<RaycastResult>();

	private static bool _loggedClick;

	private static EscapeUIManager _escape;

	private static bool _wasOpen;

	private static bool _menuWasOpen;

	private static bool _optionsWasOpen;

	public static bool IsOpen => _win != null && _win.IsAlive;

	public static void Open(int clock)
	{
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Expected O, but got Unknown
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Expected O, but got Unknown
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Expected O, but got Unknown
		//IL_0379: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_039f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		CustomUIManager instance = CustomUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return;
		}
		Close();
		_owner = clock;
		if (_tab == 2)
		{
			_tab = _prevTab;
		}
		DateTime now = DateTime.Now;
		DateTime? dateTime = ((clock >= 0 && clock < ClockAlarm.RingAt.Length) ? ClockAlarm.RingAt[clock] : ((DateTime?)null));
		bool flag = dateTime.HasValue && dateTime.Value > now;
		DateTime dateTime2 = (flag ? dateTime.Value : now.AddMinutes(10.0));
		_hour = dateTime2.Hour;
		_minute = dateTime2.Minute;
		_secs = (flag ? RoundUp5((dateTime2 - now).TotalSeconds) : 600);
		string text = (((Object)(object)StoreUIManager.Instance != (Object)null) ? "meta" : "menu");
		CustomUIBuilder val = CustomUIManager.Window("realtimeclock_alarm", "", text);
		if (val == null)
		{
			return;
		}
		val.SetCloseOnEscape(false).OnClose((Action)OnClosed);
		_win = val.Show();
		if (_win == null || (Object)(object)_win.root == (Object)null)
		{
			_win = null;
			return;
		}
		Graphic[] componentsInChildren = _win.root.GetComponentsInChildren<Graphic>(true);
		foreach (Graphic val2 in componentsInChildren)
		{
			((Behaviour)val2).enabled = false;
		}
		_canvas = _win.root.GetComponentInParent<Canvas>();
		float num = (((Object)(object)_canvas != (Object)null) ? _canvas.rootCanvas.scaleFactor : 1f);
		if (num <= 0f)
		{
			num = 1f;
		}
		float num2 = (float)Screen.height / 1080f;
		bool flag2 = Mathf.Abs(num2 - Mathf.Round(num2)) < 0.05f && num2 >= 0.95f;
		if (flag2)
		{
			num2 = Mathf.Round(num2);
		}
		Vector2 sizeDelta = default(Vector2);
		sizeDelta = new Vector2(464f * num2 / num, 320f * num2 / num);
		_win.SetSize(sizeDelta.x, sizeDelta.y);
		_win.Center();
		if ((Object)(object)_tex == (Object)null)
		{
			_tex = new Texture2D(464, 320, (TextureFormat)4, false);
			((Texture)_tex).wrapMode = (TextureWrapMode)1;
		}
		((Texture)_tex).filterMode = flag2 ? FilterMode.Point : FilterMode.Bilinear;
		if ((Object)(object)_escape == (Object)null)
		{
			_escape = Object.FindObjectOfType<EscapeUIManager>();
		}
		GameObject val3 = (_artGo = new GameObject("RealTimeClockAlarmArt", new Type[1] { typeof(RectTransform) }));
		val3.transform.SetParent(_win.root.transform, false);
		_rt = (RectTransform)val3.transform;
		RectTransform rt = _rt;
		RectTransform rt2 = _rt;
		Vector2 val4 = (_rt.pivot = new Vector2(0.5f, 0.5f));
		val4 = (rt2.anchorMax = val4);
		rt.anchorMin = val4;
		_rt.anchoredPosition = Vector2.zero;
		_rt.sizeDelta = sizeDelta;
		val3.AddComponent<LayoutElement>().ignoreLayout = true;
		RawImage val7 = val3.AddComponent<RawImage>();
		val7.texture = (Texture)(object)_tex;
		((Graphic)val7).raycastTarget = true;
		((Transform)_rt).SetAsLastSibling();
		_held = AlarmArt.Hit.None;
		_view.Hover = AlarmArt.Hit.None;
		_openedFrame = Time.frameCount;
		_lastSig = null;
		Redraw();
	}

	public static void Close()
	{
		CustomUIWindow win = _win;
		_win = null;
		_rt = null;
		_artGo = null;
		_held = AlarmArt.Hit.None;
		try
		{
			if (win != null && win.IsAlive)
			{
				win.Close();
			}
		}
		catch (Exception)
		{
		}
	}

	private static void OnClosed()
	{
		_win = null;
		_rt = null;
		_artGo = null;
		_held = AlarmArt.Hit.None;
	}

	public static void Tick()
	{
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		if (_win == null)
		{
			return;
		}
		if (!_win.IsAlive || (Object)(object)_rt == (Object)null)
		{
			OnClosed();
			return;
		}
		if (Time.frameCount - ClockAlarm.ClockShownFrame > 5)
		{
			Close();
			return;
		}
		AlarmArt.Hit hit = MouseHit();
		bool flag = false;
		if (hit != _view.Hover)
		{
			_view.Hover = hit;
			flag = true;
		}
		float unscaledTime = Time.unscaledTime;
		if (MInput.GetMouseButtonDown(0) && !_loggedClick)
		{
			_loggedClick = true;
			object[] array = new object[10]
			{
				"[RealTimeClock] alarm window click: screen=",
				Screen.width,
				"x",
				Screen.height,
				" canvas=",
				((Object)(object)_canvas != (Object)null) ? string.Concat(_canvas.rootCanvas.renderMode, "/", _canvas.rootCanvas.scaleFactor.ToString("0.##")) : "none",
				" raycastTop=",
				null,
				null,
				null
			};
			object obj;
			if (_hits.Count <= 0)
			{
				obj = "none";
			}
			else
			{
				RaycastResult val = _hits[0];
				obj = ((Object)val.gameObject).name;
			}
			array[7] = obj;
			array[8] = " hit=";
			array[9] = hit;
			Debug.Log((object)string.Concat(array));
		}
		if (MInput.GetMouseButtonDown(0) && Time.frameCount != _openedFrame && hit != AlarmArt.Hit.None)
		{
			if (Press(hit))
			{
				return;
			}
			flag = true;
			if (IsArrow(hit))
			{
				_held = hit;
				_heldSince = unscaledTime;
				_nextRepeat = unscaledTime + 0.4f;
			}
		}
		if (!MInput.GetMouseButton(0))
		{
			_held = AlarmArt.Hit.None;
		}
		if (_held != AlarmArt.Hit.None && hit == _held && unscaledTime >= _nextRepeat)
		{
			Press(_held);
			_nextRepeat = unscaledTime + ((unscaledTime - _heldSince > 2f) ? 0.03f : 0.08f);
			flag = true;
		}
		if (flag || unscaledTime >= _nextRefresh)
		{
			Redraw();
		}
	}

	public static void LateTick()
	{
		if (!_wasOpen && _win == null)
		{
			return;
		}
		bool flag = MenuOpen();
		bool optionsWasOpen = OptionsOpen();
		if (_wasOpen && !_menuWasOpen && !_optionsWasOpen && BackPressed())
		{
			if (flag)
			{
				_escape.menuPanel.SetActive(false);
			}
			flag = false;
			Close();
		}
		_wasOpen = IsOpen;
		_menuWasOpen = flag;
		_optionsWasOpen = optionsWasOpen;
	}

	private static bool MenuOpen()
	{
		try
		{
			return (Object)(object)_escape != (Object)null && (Object)(object)_escape.menuPanel != (Object)null && _escape.menuPanel.activeSelf;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool OptionsOpen()
	{
		try
		{
			GameOptionUIManager instance = GameOptionUIManager.Instance;
			return (Object)(object)instance != (Object)null && instance.IsOpen;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool OtherWindowOnTop()
	{
		return OptionsOpen() || MenuOpen();
	}

	private static bool BackPressed()
	{
		try
		{
			return KeyBindHelper.GetBackDown();
		}
		catch (Exception)
		{
			return MInput.GetKeyDown((KeyCode)27);
		}
	}

	private static AlarmArt.Hit MouseHit()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = (Vector2)(MInput.mousePosition);
		EventSystem current = EventSystem.current;
		if ((Object)(object)current != (Object)null && (Object)(object)_artGo != (Object)null)
		{
			if (_pointer == null)
			{
				_pointer = new PointerEventData(current);
			}
			_pointer.position = val;
			_hits.Clear();
			current.RaycastAll(_pointer, _hits);
			for (int i = 0; i < _hits.Count; i++)
			{
				RaycastResult val2 = _hits[i];
				if (!((Object)(object)val2.gameObject != (Object)(object)_artGo))
				{
					if (OtherWindowOnTop())
					{
						return AlarmArt.Hit.None;
					}
					BaseRaycaster module = _hits[i].module;
					return HitAt(val, ((Object)(object)module != (Object)null) ? module.eventCamera : FallbackCamera());
				}
			}
		}
		if (OtherWindowOnTop())
		{
			return AlarmArt.Hit.None;
		}
		return HitAt(val, FallbackCamera());
	}

	private static Camera FallbackCamera()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		return ((Object)(object)_canvas == (Object)null || (int)_canvas.rootCanvas.renderMode == 0) ? null : _canvas.rootCanvas.worldCamera;
	}

	private static AlarmArt.Hit HitAt(Vector2 screen, Camera cam)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = default(Vector2);
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, screen, cam, out val))
		{
			return AlarmArt.Hit.None;
		}
		Rect rect = _rt.rect;
		if (rect.width <= 0f || rect.height <= 0f)
		{
			return AlarmArt.Hit.None;
		}
		int num = Mathf.FloorToInt((val.x - rect.xMin) / rect.width * 232f);
		int num2 = Mathf.FloorToInt((rect.yMax - val.y) / rect.height * 160f);
		if (num < 0 || num2 < 0 || num >= 232 || num2 >= 160)
		{
			return AlarmArt.Hit.None;
		}
		return AlarmArt.HitTest(_tab, num, num2);
	}

	private static bool IsArrow(AlarmArt.Hit h)
	{
		return h >= AlarmArt.Hit.Up0 && h <= AlarmArt.Hit.Down2;
	}

	private static bool Press(AlarmArt.Hit h)
	{
		switch (h)
		{
		case AlarmArt.Hit.Close:
			Close();
			return true;
		case AlarmArt.Hit.Ok:
			if (_tab == 2)
			{
				Close();
				return true;
			}
			Confirm();
			return true;
		case AlarmArt.Hit.Off:
			if (_tab == 2)
			{
				ClockSettings.SetFrameColor(_owner, null);
				return false;
			}
			ClockAlarm.Clear(_owner);
			Close();
			return true;
		case AlarmArt.Hit.Tab0:
			if (_tab == 2 && _prevTab == 0)
			{
				_tab = 0;
			}
			else if (_tab != 0)
			{
				DateTime dateTime = DateTime.Now.AddSeconds(_secs);
				_hour = dateTime.Hour;
				_minute = dateTime.Minute;
				_tab = 0;
			}
			return false;
		case AlarmArt.Hit.Tab1:
			if (_tab == 2 && _prevTab == 1)
			{
				_tab = 1;
			}
			else if (_tab != 1)
			{
				_secs = Clamp(RoundUp5((TargetFromClock() - DateTime.Now).TotalSeconds));
				_tab = 1;
			}
			return false;
		case AlarmArt.Hit.Tab2:
			if (_tab != 2)
			{
				_prevTab = _tab;
				_tab = 2;
			}
			return false;
		default:
		{
			if (h >= (AlarmArt.Hit)100)
			{
				int num = (int)(h - 100);
				if (num < AlarmArt.Palette.Length)
				{
					ClockSettings.SetFrameColor(_owner, AlarmArt.Palette[num]);
				}
				return false;
			}
			int num2 = ((h == AlarmArt.Hit.Up0 || h == AlarmArt.Hit.Up1 || h == AlarmArt.Hit.Up2) ? 1 : (-1));
			int num3;
			switch (h)
			{
			default:
				num3 = 2;
				break;
			case AlarmArt.Hit.Up1:
			case AlarmArt.Hit.Down1:
				num3 = 1;
				break;
			case AlarmArt.Hit.Up0:
			case AlarmArt.Hit.Down0:
				num3 = 0;
				break;
			}
			int num4 = num3;
			if (_tab == 0)
			{
				switch (num4)
				{
				case 0:
					_hour = (_hour + num2 + 24) % 24;
					break;
				case 1:
					_minute = (_minute + num2 + 60) % 60;
					break;
				}
			}
			else
			{
				_secs = Clamp(_secs + num2 * num4 switch
				{
					1 => 60, 
					0 => 3600, 
					_ => 5, 
				});
			}
			return false;
		}
		}
	}

	private static void Confirm()
	{
		DateTime at = ((_tab == 0) ? TargetFromClock() : DateTime.Now.AddSeconds(_secs));
		ClockAlarm.Set(_owner, at);
		Close();
	}

	private static DateTime TargetFromClock()
	{
		DateTime now = DateTime.Now;
		DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, _hour, _minute, 0, DateTimeKind.Local);
		if (dateTime <= now)
		{
			return dateTime.AddDays(1.0);
		}
		return dateTime;
	}

	private static int RoundUp5(double seconds)
	{
		return Clamp((int)Math.Ceiling(seconds / 5.0) * 5);
	}

	private static int Clamp(int s)
	{
		return Mathf.Clamp(s, 5, 86400);
	}

	private static void Redraw()
	{
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		_nextRefresh = Time.unscaledTime + 0.5f;
		try
		{
			Fill(_view);
			string text = _view.Tab + "|" + (int)_view.Hover + "|" + _view.Status + "|" + _view.Clock[0] + _view.Clock[1] + _view.AmPm + "|" + _view.Timer[0] + _view.Timer[1] + _view.Timer[2] + "|" + _view.Title + "|" + _view.Selected;
			if (text == _lastSig)
			{
				return;
			}
			_lastSig = text;
			AlarmArt.Render(_buf, _view);
			for (int i = 0; i < 320; i++)
			{
				int num = i * 464;
				int num2 = (319 - i) * 464;
				for (int j = 0; j < 464; j++)
				{
					uint num3 = _buf[num + j];
					ref Color32 reference = ref _px[num2 + j];
					reference = new Color32((byte)(num3 >> 16), (byte)(num3 >> 8), (byte)num3, (byte)(num3 >> 24));
				}
			}
			_tex.SetPixels32(_px);
			_tex.Apply(false);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 畫鬧鐘視窗失敗：" + ex.Message));
		}
	}

	private static void Fill(AlarmArt.View v)
	{
		DateTime now = DateTime.Now;
		v.Tab = _tab;
		v.Title = T("鬧鐘", "闹钟", "Alarm");
		v.Tab0 = T("幾點響", "几点响", "Ring at");
		v.Tab1 = T("幾分鐘後", "几分钟后", "Timer");
		v.Tab2 = T("外觀", "外观", "Look");
		bool flag = _tab == 2;
		v.Off = (flag ? T("恢復原本", "恢复原本", "Reset") : T("關閉鬧鐘", "关闭闹钟", "Turn off"));
		v.Ok = (flag ? T("完成", "完成", "Done") : T("確定", "确定", "OK"));
		v.Selected = -1;
		if (flag && _owner >= 0 && _owner < ClockSpot.All.Length)
		{
			ClockSpot clockSpot = ClockSpot.All[_owner];
			if (clockSpot.Custom)
			{
				v.Selected = Array.IndexOf(AlarmArt.Palette, clockSpot.Color);
			}
			v.Status = ClockSettings.SpotName(_owner) + T("：點顏色套用", "：点颜色套用", ": click a colour");
			return;
		}
		bool hour = ClockSettings.Hour12;
		int num = ((!hour) ? _hour : ((_hour % 12 == 0) ? 12 : (_hour % 12)));
		v.Clock[0] = (hour ? num.ToString() : num.ToString("00"));
		v.Clock[1] = _minute.ToString("00");
		v.AmPm = ((!hour) ? "" : ((_hour >= 12) ? T("下午", "下午", "PM") : T("上午", "上午", "AM")));
		v.Timer[0] = (_secs / 3600).ToString();
		v.Timer[1] = (_secs / 60 % 60).ToString("00");
		v.Timer[2] = (_secs % 60).ToString("00");
		v.Units[0] = T("時", "时", "h");
		v.Units[1] = T("分", "分", "m");
		v.Units[2] = T("秒", "秒", "s");
		if (_tab == 0)
		{
			string text = Duration((TargetFromClock() - now).TotalSeconds);
			v.Status = T("還有 " + text, "还有 " + text, "In " + text);
		}
		else
		{
			string text2 = TimeText(now.AddSeconds(_secs), _secs % 60 != 0);
			v.Status = T(text2 + " 響", text2 + " 响", "Rings at " + text2);
		}
	}

	private static string Duration(double seconds)
	{
		int num = Math.Max(1, (int)Math.Ceiling(seconds));
		if (num < 60)
		{
			return T(num + " 秒", num + " 秒", num + " s");
		}
		int num2 = (num + 59) / 60;
		if (num2 < 60)
		{
			return T(num2 + " 分鐘", num2 + " 分钟", num2 + " min");
		}
		int num3 = num2 / 60;
		num2 %= 60;
		if (num2 == 0)
		{
			return T(num3 + " 小時", num3 + " 小时", num3 + " h");
		}
		return T(num3 + " 小時 " + num2 + " 分", num3 + " 小时 " + num2 + " 分", num3 + " h " + num2 + " min");
	}

	private static string TimeText(DateTime t, bool seconds)
	{
		string text = (seconds ? (":" + t.Second.ToString("00")) : "");
		if (!ClockSettings.Hour12)
		{
			return t.ToString("HH:mm") + text;
		}
		int num = ((t.Hour % 12 == 0) ? 12 : (t.Hour % 12));
		string text2 = num + ":" + t.Minute.ToString("00") + text;
		bool flag = t.Hour >= 12;
		return T((flag ? "下午 " : "上午 ") + text2, (flag ? "下午 " : "上午 ") + text2, text2 + (flag ? " PM" : " AM"));
	}

	private static string T(string zhHant, string zhHans, string en)
	{
		return ClockSettings.T(zhHant, zhHans, en);
	}
}
