using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class AlipayVoiceMod : IMod
{
	public const string ModId = "alipay_voice";

	private static ModLog log;

	private static ModConfig config;

	private static ConfigEntry<bool> enabledEntry;

	private static ConfigEntry<bool> openingEntry;

	private static ConfigEntry<string> voiceEntry;

	private static ConfigEntry<string> speedEntry;

	private static ConfigEntry<int> gapEntry;

	private static ConfigEntry<int> openGapEntry;

	private static ConfigEntry<int> volumeEntry;

	private const float PREVIEW_DEBOUNCE = 0.28f;

	private static GameObject runnerObject;

	private static AudioSource audioSource;

	private static float previewDue = -1f;

	private static int lastAudioFrame = -1;

	private static float liveVolume = -1f;

	private static float lastSliderVolume = -1f;

	private const string OPTION_SECTION = "voice_hotkey";

	private const string PREF_KEY = "alipay_voice.hotkey";

	private static KeyCode cycleKey = (KeyCode)288;

	private static bool initialized;

	private static int lastCash;

	private static readonly List<string> pending = new List<string>();

	private static float nextPlayTime;

	private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

	private static int lastHotkeyFrame = -1;

	private static float nextHotkeyTime;

	private static string currentMode = "混合";

	public void Init(ModManifest manifest)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		log = new ModLog(manifest);
		config = ModHelper.GetConfig(manifest.ID);
		if (config != null)
		{
			enabledEntry = config.Define("enabled", true, "语音播报", (Func<string>)(() => "启用收款播报"), (Func<string>)(() => "收到钱时播放到账语音。"), false);
			openingEntry = config.Define("opening", true, "语音播报", (Func<string>)(() => "播报开场白"), (Func<string>)(() => "开启时播「支付宝到账 / 微信支付收款」，关闭时只播金额和「元」。"), false);
			voiceEntry = config.Define("voice", "混合", "语音播报", (Func<string>)(() => "语音模式"), new string[3] { "混合", "支付宝", "微信" }, (Func<string>)(() => "混合 = 每次收款随机 50% 支付宝、50% 微信；支付宝 / 微信 = 固定使用其中一种。快捷键在游戏的「选项 → 语音播报」里设置。"), false);
			speedEntry = config.Define("speed", "正常", "语音播报", (Func<string>)(() => "读速"), new string[4] { "慢", "正常", "快", "很快" }, (Func<string>)(() => "语音播报的速度。"), false);
			gapEntry = config.Define("gap2_ms", 90, "语音播报", (Func<string>)(() => "片段间隔（毫秒）"), (int?)0, (int?)400, (Func<string>)(() => "数字与数位之间的停顿。支付宝原声比较从容，建议 80~120；调小会更连贯、调大会更断句。"), false);
			openGapEntry = config.Define("open_gap_ms", 300, "语音播报", (Func<string>)(() => "开场白后停顿（毫秒）"), (int?)0, (int?)1200, (Func<string>)(() => "「支付宝到账 / 微信支付收款」说完后、报金额之前的停顿，默认 300 毫秒，更接近支付宝 App 的感觉。"), false);
			volumeEntry = config.Define("volume", 80, "语音播报", (Func<string>)(() => "播报音量（%）"), (int?)0, (int?)100, (Func<string>)(() => "拖动滑块时音量实时变化，松手后会试听「支付宝到账 99 元」；试听中再次拖动会立刻停止，松手后再试听。也可以在主菜单「选项 → 语音播报」里调。"), false);
			volumeEntry.OnChanged += OnVolumeChanged;
		}
	}

	public void OnEnable()
	{
		ModHook.OnGameLoadedEarly += OnGameLoadedEarly;
		ModHook.OnNewGameStarted += OnNewGameStarted;
		EnsureAudio();
		LoadHotkeyPrefs();
		RegisterHotkeyOptions();
		Log("已启用：支付宝/微信到账语音（模式切换键：" + ((object)cycleKey).ToString() + "，音量 " + VolumePercent() + "%）。");
	}

	public void OnDisable()
	{
		ModHook.OnGameLoadedEarly -= OnGameLoadedEarly;
		ModHook.OnNewGameStarted -= OnNewGameStarted;
		ModHelper.RemoveGameOptions("alipay_voice");
		pending.Clear();
		previewDue = -1f;
		if ((Object)(object)audioSource != (Object)null)
		{
			audioSource.Stop();
		}
		if ((Object)(object)runnerObject != (Object)null)
		{
			Object.Destroy((Object)(object)runnerObject);
			runnerObject = null;
			audioSource = null;
		}
	}

	private static void EnsureAudio()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected O, but got Unknown
		if (!((Object)(object)runnerObject != (Object)null))
		{
			runnerObject = new GameObject("AlipayVoiceAudio");
			Object.DontDestroyOnLoad((Object)(object)runnerObject);
			audioSource = runnerObject.AddComponent<AudioSource>();
			audioSource.playOnAwake = false;
			audioSource.loop = false;
			audioSource.spatialBlend = 0f;
			audioSource.volume = VolumeValue();
			runnerObject.AddComponent<AlipayVoiceRunner>();
		}
	}

	private static int VolumePercent()
	{
		if (liveVolume >= 0f)
		{
			return Mathf.RoundToInt(liveVolume * 100f);
		}
		if (volumeEntry == null)
		{
			return 80;
		}
		return Mathf.Clamp(volumeEntry.Value, 0, 100);
	}

	private static float VolumeValue()
	{
		if (liveVolume >= 0f)
		{
			return liveVolume;
		}
		return (float)((volumeEntry != null) ? Mathf.Clamp(volumeEntry.Value, 0, 100) : 80) / 100f;
	}

	private static void ApplyVolume()
	{
		if ((Object)(object)audioSource != (Object)null)
		{
			audioSource.volume = VolumeValue();
		}
	}

	private static void OnVolumeChanged(int value)
	{
		liveVolume = -1f;
		lastSliderVolume = -1f;
		previewDue = -1f;
		pending.Clear();
		if ((Object)(object)audioSource != (Object)null)
		{
			audioSource.Stop();
			audioSource.volume = VolumeValue();
		}
		Log("[音量] 已应用 " + VolumePercent() + "%，试听已停止");
	}

	private static void TickVolumeSlider()
	{
		float num = -1f;
		bool flag = false;
		GameOptionUIManager instance = GameOptionUIManager.Instance;
		if ((Object)(object)instance != (Object)null && instance.IsOpen)
		{
			num = instance.GetFloat(ModHelper.GameOptionId("alipay_voice", "volume"));
			flag = true;
		}
		else
		{
			CustomUIManager instance2 = CustomUIManager.Instance;
			if ((Object)(object)instance2 != (Object)null)
			{
				CustomUIWindow window = instance2.GetWindow("mod_config:alipay_voice");
				if (window != null)
				{
					CustomUIElement val = window.Get("volume");
					if (val != null)
					{
						num = val.GetFloat();
						flag = true;
					}
				}
			}
		}
		if (!flag)
		{
			lastSliderVolume = -1f;
			if (liveVolume >= 0f)
			{
				liveVolume = -1f;
				ApplyVolume();
			}
		}
		else if (lastSliderVolume < 0f)
		{
			lastSliderVolume = num;
			Log("[音量] 面板已打开，当前滑块 = " + Mathf.RoundToInt(num * 100f) + "%");
		}
		else if (Mathf.Abs(num - lastSliderVolume) > 0.002f)
		{
			lastSliderVolume = num;
			liveVolume = Mathf.Clamp01(num);
			ApplyVolume();
			SchedulePreview();
			Log("[音量] 拖动中 = " + Mathf.RoundToInt(liveVolume * 100f) + "%");
		}
	}

	private static void SchedulePreview()
	{
		if ((Object)(object)audioSource != (Object)null)
		{
			audioSource.Stop();
		}
		pending.Clear();
		previewDue = Time.unscaledTime + 0.28f;
	}

	private static void TickPreview()
	{
		if (previewDue >= 0f && Time.unscaledTime >= previewDue)
		{
			previewDue = -1f;
			StartPreview();
		}
	}

	private static void StartPreview()
	{
		if (!((Object)(object)audioSource == (Object)null))
		{
			audioSource.Stop();
			pending.Clear();
			string text = SpeedPrefix();
			pending.Add(text + "_open");
			pending.Add(text + "_d9");
			pending.Add(text + "_ten");
			pending.Add(text + "_d9");
			pending.Add(text + "_yuan");
			nextPlayTime = 0f;
			Log("[试听] 支付宝到账九十九元（音量 " + VolumePercent() + "%）");
		}
	}

	private static float PlayKey(string key)
	{
		AudioClip clip = GetClip(key);
		if ((Object)(object)clip == (Object)null)
		{
			return 0.05f;
		}
		if ((Object)(object)audioSource != (Object)null)
		{
			audioSource.Stop();
			audioSource.volume = VolumeValue();
			audioSource.clip = clip;
			audioSource.Play();
		}
		else
		{
			ModHelper.PlaySound2("alipay_voice", key);
		}
		return clip.length;
	}

	internal static void TickAudio()
	{
		if (Time.frameCount != lastAudioFrame)
		{
			lastAudioFrame = Time.frameCount;
			TickVolumeSlider();
			TickPreview();
			PumpQueue();
		}
	}

	private unsafe static void RegisterHotkeyOptions()
	{
		ModHelper.AddGameOptionSection("alipay_voice", "voice_hotkey", (Func<string>)(() => "语音播报"));
		ModHelper.AddGameOptionKeyBind("alipay_voice", "voice_hotkey", "cycle_key", (Func<string>)(() => "模式切换快捷键"), (Func<KeyCode>)(() => cycleKey), (Action<KeyCode>)delegate(KeyCode key)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected I4, but got Unknown
			cycleKey = key;
			PlayerPrefs.SetInt("alipay_voice.hotkey", (int)key);
			PlayerPrefs.Save();
			Log("[快捷键] 模式切换 = " + ((object)(*(KeyCode*)(&key))/*cast due to constrained. prefix*/).ToString());
		}, (Func<string>)(() => "点一下这个按钮，然后按下你想用的键即可自动填上（Esc 取消）。键盘键和鼠标侧键（Mouse3~Mouse6）都可以。"));
		ModHelper.AddGameOptionSlider("alipay_voice", "voice_hotkey", "volume", (Func<string>)(() => "播报音量"), (Func<float>)(() => (float)VolumePercent() / 100f), (Action<float>)delegate(float value)
		{
			if (volumeEntry != null)
			{
				volumeEntry.Set(Mathf.RoundToInt(Mathf.Clamp01(value) * 100f));
			}
		}, 0f, 1f, false, (Func<string>)(() => "调整后松手会试听「支付宝到账 99 元」；再次调整会立刻停止，松手后重新试听。"), (Func<float, string>)((float value) => Mathf.RoundToInt(value * 100f) + "%"));
		Log("已注册快捷键选项：游戏「选项 → 语音播报」。");
	}

	private static void LoadHotkeyPrefs()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		cycleKey = (KeyCode)PlayerPrefs.GetInt("alipay_voice.hotkey", 288);
		if ((int)cycleKey == 0)
		{
			cycleKey = (KeyCode)288;
		}
	}

	internal static void Log(object message)
	{
		if (log != null)
		{
			log.Log(message);
		}
	}

	private static void OnGameLoadedEarly()
	{
		initialized = false;
		pending.Clear();
	}

	private static void OnNewGameStarted(string scenarioId)
	{
		initialized = false;
		pending.Clear();
	}

	private static bool HotkeyPressed()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Invalid comparison between Unknown and I4
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Expected I4, but got Unknown
		if (KeyBindHelper.SuppressHotkeys || (int)cycleKey == 0)
		{
			return false;
		}
		if ((int)cycleKey >= 323 && (int)cycleKey <= 329)
		{
			return MInput.GetMouseButtonDown((int)cycleKey - 323);
		}
		return MInput.GetKeyDown(cycleKey);
	}

	internal static void TickHotkey()
	{
		if (PlayerStore.Instance != null && Application.isFocused && Time.frameCount != lastHotkeyFrame && !(Time.unscaledTime < nextHotkeyTime) && !StoreUIManager.IsTextFieldFocused() && HotkeyPressed())
		{
			lastHotkeyFrame = Time.frameCount;
			nextHotkeyTime = Time.unscaledTime + 0.25f;
			CycleVoiceMode();
		}
	}

	internal static void Tick()
	{
		if (PlayerStore.Instance == null)
		{
			return;
		}
		TickHotkey();
		if (!initialized)
		{
			initialized = true;
			lastCash = PlayerStore.Instance.playerCash;
			return;
		}
		int playerCash = PlayerStore.Instance.playerCash;
		int num = playerCash - lastCash;
		lastCash = playerCash;
		if (num > 0 && IsEnabled())
		{
			Enqueue(num);
		}
		TickAudio();
	}

	private static bool IsEnabled()
	{
		if (enabledEntry != null)
		{
			return enabledEntry.Value;
		}
		return true;
	}

	private static void Enqueue(int amount)
	{
		List<string> list = BuildSequence(amount);
		if (list.Count != 0)
		{
			string text = Describe(list);
			Log("收到 " + amount + "：播报「" + text + "」（预计 " + PlannedSeconds(list).ToString("0.00") + " 秒）");
			if (pending.Count > 200)
			{
				pending.RemoveRange(0, pending.Count - 200);
			}
			pending.AddRange(list);
		}
	}

	private static void PumpQueue()
	{
		if (pending.Count != 0 && !(Time.unscaledTime < nextPlayTime))
		{
			string key = pending[0];
			pending.RemoveAt(0);
			float num = (IsOpeningKey(key) ? OpenGapSeconds() : GapSeconds());
			float num2 = PlayKey(key);
			nextPlayTime = Time.unscaledTime + num2 + num;
		}
	}

	private static bool IsOpeningKey(string key)
	{
		if (!key.EndsWith("_open"))
		{
			return key.EndsWith("_wopen");
		}
		return true;
	}

	private static float GapSeconds()
	{
		if (gapEntry == null)
		{
			return 0.09f;
		}
		return (float)Mathf.Max(0, gapEntry.Value) / 1000f;
	}

	private static float OpenGapSeconds()
	{
		if (openGapEntry == null)
		{
			return 0.3f;
		}
		return (float)Mathf.Max(0, openGapEntry.Value) / 1000f;
	}

	private static float PlannedSeconds(List<string> keys)
	{
		float num = 0f;
		for (int i = 0; i < keys.Count; i++)
		{
			AudioClip clip = GetClip(keys[i]);
			num += (((Object)(object)clip != (Object)null) ? clip.length : 0.05f);
			num += (IsOpeningKey(keys[i]) ? OpenGapSeconds() : GapSeconds());
		}
		return num;
	}

	private static AudioClip GetClip(string key)
	{
		if (clips.Count == 0)
		{
			RefreshClips();
		}
		if (clips.TryGetValue(key, out var value))
		{
			return value;
		}
		return null;
	}

	private static void RefreshClips()
	{
		try
		{
			LoadedMod val = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == "alipay_voice");
			if (val == null || val.Sounds == null || val.Sounds.Count == 0)
			{
				return;
			}
			clips.Clear();
			foreach (KeyValuePair<string, AudioClip> sound in val.Sounds)
			{
				if ((Object)(object)sound.Value != (Object)null)
				{
					clips[sound.Key] = sound.Value;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static string SpeedPrefix()
	{
		return ((speedEntry != null) ? speedEntry.Value : "正常") switch
		{
			"慢" => "s80", 
			"快" => "s120", 
			"很快" => "s150", 
			_ => "s100", 
		};
	}

	private static bool UseOpening()
	{
		if (openingEntry != null)
		{
			return openingEntry.Value;
		}
		return true;
	}

	private static string CurrentMode()
	{
		if (voiceEntry != null && !string.IsNullOrEmpty(voiceEntry.Value))
		{
			return voiceEntry.Value;
		}
		return currentMode;
	}

	private static void CycleVoiceMode()
	{
		string text = CurrentMode();
		string text2 = (currentMode = ((text == "支付宝") ? "微信" : ((!(text == "微信")) ? "支付宝" : "混合")));
		if (voiceEntry != null)
		{
			voiceEntry.Set(text2);
		}
		string text3 = ((text2 == "支付宝") ? "mode_ali" : ((text2 == "微信") ? "mode_wx" : "mode_mix"));
		string text4 = SpeedPrefix() + "_" + text3;
		pending.Clear();
		if ((Object)(object)GetClip(text4) != (Object)null)
		{
			pending.Add(text4);
		}
		nextPlayTime = 0f;
		Log("切换语音模式：" + text + " → " + text2);
	}

	private static bool PickWechat()
	{
		string text = CurrentMode();
		if (text == "支付宝")
		{
			return false;
		}
		if (text == "微信")
		{
			return true;
		}
		return Random.value < 0.5f;
	}

	private static string ResolveKey(string speedPrefix, string voicePrefix, string token)
	{
		if (voicePrefix.Length > 0)
		{
			string text = speedPrefix + "_" + voicePrefix + token;
			if ((Object)(object)GetClip(text) != (Object)null)
			{
				return text;
			}
		}
		return speedPrefix + "_" + token;
	}

	private static List<string> BuildSequence(int amount)
	{
		string text = SpeedPrefix();
		string text2 = (PickWechat() ? "w" : "");
		List<string> list = new List<string>();
		bool flag = (Object)(object)GetClip(text + "_" + text2 + "open") != (Object)null;
		if (UseOpening() && flag)
		{
			list.Add(text + "_" + text2 + "open");
		}
		List<string> list2 = ReadNumber(amount);
		for (int i = 0; i < list2.Count; i++)
		{
			list.Add(ResolveKey(text, text2, list2[i]));
		}
		list.Add(ResolveKey(text, text2, "yuan"));
		return list;
	}

	public static List<string> ReadNumber(long number)
	{
		List<string> list = new List<string>();
		if (number <= 0)
		{
			list.Add("d0");
			return list;
		}
		long num = number / 100000000;
		long num2 = number / 10000 % 10000;
		long num3 = number % 10000;
		if (num > 0)
		{
			list.AddRange(ReadSection(num, afterZero: false));
			list.Add("yi");
		}
		if (num2 > 0)
		{
			if (list.Count > 0 && num2 < 1000)
			{
				list.Add("d0");
			}
			list.AddRange(ReadSection(num2, list.Count > 0));
			list.Add("wan");
		}
		else if (list.Count > 0 && num3 > 0)
		{
			list.Add("d0");
		}
		if (num3 > 0)
		{
			if (list.Count > 0 && num3 < 1000 && num2 > 0)
			{
				list.Add("d0");
			}
			list.AddRange(ReadSection(num3, list.Count > 0 && (num3 < 1000 || num2 == 0)));
		}
		return list;
	}

	private static List<string> ReadSection(long number, bool afterZero)
	{
		List<string> list = new List<string>();
		long num = number / 1000 % 10;
		long num2 = number / 100 % 10;
		long num3 = number / 10 % 10;
		long num4 = number % 10;
		bool flag = false;
		if (num > 0)
		{
			list.Add(Digit(num));
			list.Add("thousand");
		}
		if (num2 > 0)
		{
			if (flag)
			{
				list.Add("d0");
				flag = false;
			}
			list.Add(Digit(num2));
			list.Add("hundred");
		}
		else if (num > 0)
		{
			flag = true;
		}
		if (num3 > 0)
		{
			if (flag)
			{
				list.Add("d0");
				flag = false;
			}
			if (num3 == 1 && num == 0L && num2 == 0L && !afterZero)
			{
				list.Add("ten");
			}
			else
			{
				list.Add(Digit(num3));
				list.Add("ten");
			}
		}
		else if (num > 0 || num2 > 0)
		{
			flag = true;
		}
		if (num4 > 0)
		{
			if (flag)
			{
				list.Add("d0");
			}
			list.Add(Digit(num4));
		}
		return list;
	}

	private static string Digit(long value)
	{
		return "d" + value;
	}

	private static string Describe(List<string> keys)
	{
		string text = "";
		for (int i = 0; i < keys.Count; i++)
		{
			string text2 = keys[i];
			int num = text2.IndexOf('_');
			string text3 = ((num >= 0) ? text2.Substring(num + 1) : text2);
			if (text3.Length > 1 && text3[0] == 'w')
			{
				text3 = text3.Substring(1);
				if (text3 == "open")
				{
					text += "微信支付收款";
					continue;
				}
			}
			switch (text3)
			{
			case "open":
				text += "支付宝到账";
				continue;
			case "ten":
				text += "十";
				continue;
			case "hundred":
				text += "百";
				continue;
			case "thousand":
				text += "千";
				continue;
			case "wan":
				text += "万";
				continue;
			case "yi":
				text += "亿";
				continue;
			case "yuan":
				text += "元";
				continue;
			}
			if (text3.Length == 2 && text3[0] == 'd')
			{
				text += "零一二三四五六七八九"[text3[1] - 48];
			}
		}
		return text;
	}
}
