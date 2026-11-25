using System;
using UnityEngine;

public static class ClockAlarm
{
	public class Runner : MonoBehaviour
	{
		private float _nextCheck;

		private float _nextBeep;

		private void Awake()
		{
			_speaker = ((Component)this).gameObject.AddComponent<AudioSource>();
			_speaker.playOnAwake = false;
			_speaker.loop = false;
			_speaker.spatialBlend = 0f;
		}

		private void Update()
		{
			ClockSettings.ReopenOptionsIfNeeded();
			AlarmWindow.Tick();
			HandleOpenKey();
			float unscaledTime = Time.unscaledTime;
			bool flag = AnyRinging;
			if (!flag && !AnySet)
			{
				return;
			}
			if (unscaledTime >= _nextCheck)
			{
				_nextCheck = unscaledTime + 0.25f;
				DateTime now = DateTime.Now;
				bool flag2 = InStore();
				for (int i = 0; i < Count; i++)
				{
					if (!ClockSettings.Spots[i])
					{
						if (Ringing[i] || RingAt[i].HasValue)
						{
							Stop(i);
							RingAt[i] = null;
							Save();
						}
					}
					else if (RingAt[i].HasValue && now >= RingAt[i].Value && flag2)
					{
						if (!flag)
						{
							_nextBeep = unscaledTime;
						}
						StartRinging(i);
						flag = true;
					}
				}
			}
			if (flag && unscaledTime >= _nextBeep && InStore())
			{
				_nextBeep = unscaledTime + 1f;
				Play(Volume);
			}
		}

		private void HandleOpenKey()
		{
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			if (!Enabled || (int)OpenKey == 0 || !MInput.GetKeyDown(OpenKey) || !InStore())
			{
				return;
			}
			try
			{
				if (KeyBindHelper.SuppressHotkeys)
				{
					return;
				}
				GameOptionUIManager instance = GameOptionUIManager.Instance;
				if ((Object)(object)instance != (Object)null && instance.IsOpen)
				{
					return;
				}
				StoreUIManager instance2 = StoreUIManager.Instance;
				if ((Object)(object)instance2 != (Object)null && instance2.IsTyping())
				{
					return;
				}
			}
			catch (Exception)
			{
			}
			if (AnyRinging)
			{
				for (int i = 0; i < Count; i++)
				{
					Stop(i);
				}
				return;
			}
			if (AlarmWindow.IsOpen)
			{
				AlarmWindow.Close();
				return;
			}
			int num = RealTimeClockView.PickClock();
			if (num >= 0)
			{
				RealTimeClockView.LastClock = num;
				AlarmWindow.Open(num);
			}
		}

		private void LateUpdate()
		{
			AlarmWindow.LateTick();
		}

		private void OnDestroy()
		{
			for (int i = 0; i < Count; i++)
			{
				Ringing[i] = false;
			}
			AlarmWindow.Close();
			_speaker = null;
		}
	}

	private const string FileName = "alarm.txt";

	private const float BeepEvery = 1f;

	private static readonly int Count = ClockSpot.All.Length;

	public static bool Enabled = true;

	public static int Volume = 50;

	public static KeyCode OpenKey = (KeyCode)99;

	public static readonly DateTime?[] RingAt = new DateTime?[ClockSpot.All.Length];

	public static readonly bool[] Ringing = new bool[ClockSpot.All.Length];

	public static readonly float[] RingStartedAt = new float[ClockSpot.All.Length];

	private static string _modId;

	private static int _shownVolume = -1;

	private static float _nextPreview;

	private static AudioSource _speaker;

	private static AudioClip _clip;

	public static int ClockShownFrame = -100;

	public static bool AnyRinging
	{
		get
		{
			for (int i = 0; i < Count; i++)
			{
				if (Ringing[i])
				{
					return true;
				}
			}
			return false;
		}
	}

	private static bool AnySet
	{
		get
		{
			for (int i = 0; i < Count; i++)
			{
				if (RingAt[i].HasValue)
				{
					return true;
				}
			}
			return false;
		}
	}

	public static void Load(string modId)
	{
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		_modId = modId;
		try
		{
			if (!ModHelper.ModDataFileExists(modId, "alarm.txt"))
			{
				return;
			}
			string[] array = ModHelper.ReadModDataFileText(modId, "alarm.txt").Split('\n');
			foreach (string text in array)
			{
				string[] kv = text.Trim().Split('=');
				if (kv.Length != 2 || !long.TryParse(kv[1], out var result))
				{
					continue;
				}
				if (kv[0] == "on")
				{
					Enabled = result != 0;
				}
				else if (kv[0] == "vol")
				{
					Volume = (int)Math.Max(0L, Math.Min(100L, result));
				}
				else if (kv[0] == "key")
				{
					OpenKey = (KeyCode)result;
				}
				else if (kv[0].StartsWith("at_"))
				{
					int num = Array.FindIndex(ClockSpot.All, (ClockSpot s) => "at_" + s.Id == kv[0]);
					if (num >= 0)
					{
						ref DateTime? reference = ref RingAt[num];
						reference = Future(result);
					}
				}
				else if (kv[0] == "at" && !RingAt[0].HasValue)
				{
					ref DateTime? reference2 = ref RingAt[0];
					reference2 = Future(result);
				}
			}
			if (!Enabled)
			{
				Array.Clear(RingAt, 0, Count);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 讀取鬧鐘失敗：" + ex.Message));
		}
		_shownVolume = Volume;
	}

	private static DateTime? Future(long ticks)
	{
		if (ticks <= 0)
		{
			return null;
		}
		DateTime dateTime = new DateTime(ticks, DateTimeKind.Local);
		return (dateTime > DateTime.Now) ? new DateTime?(dateTime) : ((DateTime?)null);
	}

	private static void Save()
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected I4, but got Unknown
		try
		{
			string text = "on=" + (Enabled ? 1 : 0) + "\nvol=" + Volume + "\nkey=" + (int)OpenKey + "\n";
			for (int i = 0; i < Count; i++)
			{
				if (RingAt[i].HasValue)
				{
					object obj = text;
					text = string.Concat(obj, "at_", ClockSpot.All[i].Id, "=", RingAt[i].Value.Ticks, "\n");
				}
			}
			ModHelper.WriteModDataFileText(_modId, "alarm.txt", text);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 儲存鬧鐘失敗：" + ex.Message));
		}
	}

	public static void RegisterOptions(string modId, string section)
	{
		ModHelper.AddGameOptionToggle(modId, section, "alarm", (Func<string>)(() => T("鬧鐘", "闹钟", "Alarm")), (Func<bool>)(() => Enabled), (Action<bool>)SetEnabled, (Func<string>)(() => T("點店裡的時鐘就能設鬧鐘，每台可以各設一個。時間到了那台時鐘會抖、會嗶嗶叫，點它一下或按鬧鐘按鍵（預設 C）就停。", "点店里的时钟就能设闹钟，每台可以各设一个。时间到了那台时钟会抖、会哔哔叫，点它一下或按闹钟按键（默认 C）就停。", "Click a clock in the store to set an alarm; each clock can have its own. When it goes off, that clock shakes and beeps. Click it or press the alarm key (C by default) to stop.")));
		ModHelper.AddGameOptionSlider(modId, section, "alarm_volume", (Func<string>)(() => T("鬧鐘音量", "闹钟音量", "Alarm volume")), (Func<float>)GetVolume, (Action<float>)delegate(float v)
		{
			int num = Mathf.RoundToInt(v);
			if (Volume != num)
			{
				Volume = num;
				Save();
			}
		}, 0f, 100f, true, (Func<string>)(() => T("拖動時會嗶一聲試聽。遊戲的主音量也會影響。", "拖动时会哔一声试听。游戏的主音量也会影响。", "Beeps while you drag so you can hear it. The game's master volume also applies.")), (Func<float, string>)VolumeText);
		ModHelper.AddGameOptionKeyBind(modId, section, "alarm_open", (Func<string>)(() => T("鬧鐘按鍵", "闹钟按键", "Alarm key")), (Func<KeyCode>)(() => OpenKey), (Action<KeyCode>)delegate(KeyCode k)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			if (OpenKey != k)
			{
				OpenKey = k;
				Save();
			}
		}, (Func<string>)(() => T("打開滑鼠指著的那台時鐘的鬧鐘視窗，再按一次關掉。鬧鐘在響的時候按它就停。", "打开鼠标指着的那台时钟的闹钟窗口，再按一次关掉。闹钟在响的时候按它就停。", "Opens the alarm window of the clock under the mouse; press again to close. Press it while an alarm rings to stop it.")));
	}

	private static float GetVolume()
	{
		_shownVolume = Volume;
		return Volume;
	}

	private static string VolumeText(float v)
	{
		int num = Mathf.RoundToInt(v);
		if (num != _shownVolume)
		{
			_shownVolume = num;
			if (Time.unscaledTime >= _nextPreview && !AnyRinging)
			{
				_nextPreview = Time.unscaledTime + 0.15f;
				Play(num);
			}
		}
		return (num <= 0) ? T("靜音", "静音", "Mute") : (num + "%");
	}

	private static void SetEnabled(bool on)
	{
		if (Enabled == on)
		{
			return;
		}
		Enabled = on;
		if (!on)
		{
			for (int i = 0; i < Count; i++)
			{
				Stop(i);
			}
			Array.Clear(RingAt, 0, Count);
			AlarmWindow.Close();
		}
		Save();
	}

	public static void Set(int clock, DateTime at)
	{
		if (clock >= 0 && clock < Count)
		{
			Stop(clock);
			ref DateTime? reference = ref RingAt[clock];
			reference = at;
			Save();
		}
	}

	public static void Clear(int clock)
	{
		if (clock >= 0 && clock < Count)
		{
			Stop(clock);
			RingAt[clock] = null;
			Save();
		}
	}

	private static string T(string zhHant, string zhHans, string en)
	{
		return ClockSettings.T(zhHant, zhHans, en);
	}

	private static void StartRinging(int clock)
	{
		RingAt[clock] = null;
		Ringing[clock] = true;
		RingStartedAt[clock] = Time.unscaledTime;
		Save();
	}

	public static void Stop(int clock)
	{
		if (clock >= 0 && clock < Count && Ringing[clock])
		{
			Ringing[clock] = false;
			if (!AnyRinging && (Object)(object)_speaker != (Object)null)
			{
				_speaker.Stop();
			}
		}
	}

	private static void Play(int volume)
	{
		if (volume <= 0 || (Object)(object)_speaker == (Object)null)
		{
			return;
		}
		try
		{
			if ((Object)(object)_clip == (Object)null)
			{
				_clip = MakeBeep();
			}
			_speaker.volume = (float)volume / 100f;
			_speaker.clip = _clip;
			_speaker.Play();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[RealTimeClock] 播鬧鐘聲音失敗：" + ex.Message));
		}
	}

	private static AudioClip MakeBeep()
	{
		int num = 1984;
		int num2 = 1543;
		int num3 = 1102;
		float[] array = new float[num * 2 + num2 + num3];
		for (int i = 0; i < 2; i++)
		{
			int num4 = i * (num + num2);
			for (int j = 0; j < num; j++)
			{
				float num5 = (float)j / 22050f;
				float num6 = Mathf.Sin((float)Math.PI * 2093f * num5);
				float num7 = 0.7f * ((num6 >= 0f) ? 1f : (-1f)) + 0.3f * num6;
				float num8 = Mathf.Min(1f, Mathf.Min(num5 / 0.004f, (0.09f - num5) / 0.004f));
				array[num4 + j] = num7 * num8 * 0.6f;
			}
		}
		AudioClip val = AudioClip.Create("RealTimeClockAlarm", array.Length, 1, 22050, false);
		val.SetData(array, 0);
		return val;
	}

	private static bool InStore()
	{
		return Time.frameCount - ClockShownFrame <= 2;
	}
}
