using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace AppraisalAssistant;

public sealed class ModEntry : IMod
{
	internal const string ModId = "kale.appraisal_assistant";

	internal ConfigEntry<bool> ShowWindow;

	internal ConfigEntry<bool> RightClickSettings;

	internal ConfigEntry<string> Language;

	internal ConfigEntry<bool> Authenticity;

	internal ConfigEntry<bool> Value;

	internal ConfigEntry<bool> Augmented;

	internal ConfigEntry<bool> Wanted;

	internal ConfigEntry<bool> Berry;

	internal ConfigEntry<bool> AuthDetails;

	internal ConfigEntry<bool> ValueDetails;

	internal ConfigEntry<bool> AugDetails;

	internal ConfigEntry<bool> FillEstimate;

	internal ConfigEntry<bool> SubmitEstimate;

	internal ConfigEntry<bool> AugPressure;

	internal ConfigEntry<bool> BerryValue;

	internal ConfigEntry<int> WindowSize;

	internal ModConfig Config;

	private string lastLocale;

	private static float nextNativeRetry;

	private ConfigEntry<bool>[] switches;

	private GameObject root;

	private HostDriver driver;

	private AudioSource estimateAudio;

	internal string Locale
	{
		get
		{
			if (Language != null && Language.Value != "auto")
			{
				return Localization.Normalize(Language.Value);
			}
			if (!NativeLocalization.TryReadLocale(out var code))
			{
				return "en";
			}
			return Localization.Normalize(code);
		}
	}

	internal void PlayEstimateClick()
	{
		EmporiumAudioPlayer instance = EmporiumAudioPlayer.Instance;
		AudioSource val = (((Object)(object)instance == (Object)null) ? null : instance.audioButton1);
		if (!((Object)(object)root == (Object)null) && !((Object)(object)val == (Object)null) && !((Object)(object)val.clip == (Object)null))
		{
			if ((Object)(object)estimateAudio == (Object)null)
			{
				estimateAudio = root.AddComponent<AudioSource>();
			}
			estimateAudio.Stop();
			estimateAudio.playOnAwake = false;
			estimateAudio.loop = false;
			estimateAudio.spatialBlend = 0f;
			estimateAudio.outputAudioMixerGroup = val.outputAudioMixerGroup;
			estimateAudio.volume = val.volume;
			estimateAudio.pitch = val.pitch;
			estimateAudio.mute = val.mute;
			estimateAudio.clip = val.clip;
			estimateAudio.Play();
		}
	}

	public void Init(ModManifest manifest)
	{
		ModConfig val = (Config = ModHelper.GetConfig("kale.appraisal_assistant"));
		Language = val.Define("language", "auto", "General", (Func<string>)(() => Text("语言 / Language", "Language")), Localization.Choices, (Func<string>)null, false);
		ShowWindow = val.Define("show_host_window", true, "General", (Func<string>)(() => Text("显示鉴定助手", "Show Appraisal Assistant")), (Func<string>)null, false);
		RightClickSettings = val.Define("right_click_settings", true, "General", (Func<string>)(() => Text("右键放大镜打开设置", "Right-click magnifier opens settings")), (Func<string>)null, false);
		Authenticity = val.Define("authenticity", true, "Features", (Func<string>)(() => Text("真假鉴定", "Authenticity check")), (Func<string>)null, false);
		Value = val.Define("appraisal_value", true, "Features", (Func<string>)(() => Text("价值鉴定", "Correct value")), (Func<string>)null, false);
		Augmented = val.Define("augmented", true, "Features", (Func<string>)(() => Text("改造体警告", "Augmented alert")), (Func<string>)null, false);
		Wanted = val.Define("wanted", true, "Features", (Func<string>)(() => Text("通缉犯警告", "Wanted alert")), (Func<string>)null, false);
		Berry = val.Define("berry", true, "Features", (Func<string>)(() => Text("荧光莓品质显示", "Wine berry quality display")), (Func<string>)null, false);
		AuthDetails = val.Define("authenticity_explanation", true, "Details", (Func<string>)(() => Text("真假解析", "Authenticity explanations")), (Func<string>)null, false);
		ValueDetails = val.Define("value_explanation", true, "Details", (Func<string>)(() => Text("价值解析", "Value breakdown")), (Func<string>)null, false);
		AugDetails = val.Define("aug_explanation", true, "Details", (Func<string>)(() => Text("改造体解析", "Augmented explanations")), (Func<string>)null, false);
		FillEstimate = val.Define("fill_estimate", true, "Details", (Func<string>)(() => Text("启用填入估价", "Enable Fill estimate")), (Func<string>)null, false);
		SubmitEstimate = val.Define("submit_estimate", false, "Details", (Func<string>)(() => Text("启用填入并提交估价", "Enable Fill and submit estimate")), (Func<string>)null, false);
		AugPressure = val.Define("show_aug_pressure", true, "Details", (Func<string>)(() => Text("显示压力值", "Show pressure value")), (Func<string>)null, false);
		BerryValue = val.Define("show_berry_value", false, "Details", (Func<string>)(() => Text("显示酿酒品质值", "Show brewing quality value")), (Func<string>)null, false);
		WindowSize = val.Define("window_size", 1, "Window", (Func<string>)(() => Text("窗口大小：0小 / 1正常 / 2大", "Window size: 0 small / 1 normal / 2 large")), (int?)0, (int?)2, (Func<string>)null, false);
		switches = new ConfigEntry<bool>[13]
		{
			ShowWindow, Authenticity, Value, Augmented, Wanted, Berry, AuthDetails, ValueDetails, AugDetails, FillEstimate,
			SubmitEstimate, AugPressure, BerryValue
		};
		Debug.Log((object)"[Appraisal Assistant] Native inspector and explanation settings initialized.");
	}

	public void OnEnable()
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		if ((Object)(object)root != (Object)null)
		{
			return;
		}
		try
		{
			root = new GameObject("kale.appraisal_assistant.host");
			Object.DontDestroyOnLoad((Object)(object)root);
			driver = root.AddComponent<HostDriver>();
			driver.Initialize(this);
			ConfigEntry<bool>[] array = switches;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].OnChanged += OnVisibilityChanged;
			}
			Language.OnChanged += OnLanguageChanged;
			WindowSize.OnChanged += OnSizeChanged;
			Debug.Log((object)"[Appraisal Assistant] Host enabled.");
		}
		catch (Exception ex)
		{
			OnDisable();
			Debug.LogError((object)("[Appraisal Assistant] Host enable failed: " + ex.Message));
			throw;
		}
	}

	public void OnDisable()
	{
		if (switches != null)
		{
			ConfigEntry<bool>[] array = switches;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].OnChanged -= OnVisibilityChanged;
			}
		}
		if (Language != null)
		{
			Language.OnChanged -= OnLanguageChanged;
		}
		if (WindowSize != null)
		{
			WindowSize.OnChanged -= OnSizeChanged;
		}
		try
		{
			if ((Object)(object)driver != (Object)null)
			{
				driver.Shutdown();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Appraisal Assistant] Cleanup: " + ex.Message));
		}
		finally
		{
			driver = null;
			if ((Object)(object)estimateAudio != (Object)null)
			{
				estimateAudio.Stop();
			}
			estimateAudio = null;
			if ((Object)(object)root != (Object)null)
			{
				Object.Destroy((Object)(object)root);
			}
			root = null;
		}
	}

	private void OnVisibilityChanged(bool value)
	{
		if ((Object)(object)driver != (Object)null)
		{
			driver.Refresh();
		}
	}

	private void OnLanguageChanged(string value)
	{
		if ((Object)(object)driver != (Object)null)
		{
			driver.RefreshLanguage();
		}
	}

	private void OnSizeChanged(int value)
	{
		if ((Object)(object)driver != (Object)null)
		{
			driver.Resize();
		}
	}

	internal bool PollLocale()
	{
		if (NativeLocalization.TryReadLocale(out var _))
		{
			Localization.BindNative(ReadNativeText);
		}
		else
		{
			Localization.ResetNative();
		}
		string locale = Locale;
		if (lastLocale == locale)
		{
			return false;
		}
		lastLocale = locale;
		return true;
	}

	private static string ReadNativeText(string locale, string table, string key)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (Time.unscaledTime < nextNativeRetry)
		{
			return null;
		}
		try
		{
			Locale locale2 = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(locale));
			object result;
			if (!((Object)(object)locale2 == (Object)null))
			{
				StringTable table2 = ((LocalizedDatabase<StringTable, StringTableEntry>)(object)LocalizationSettings.StringDatabase).GetTable((TableReference)(table), locale2);
				if (table2 == null)
				{
					result = null;
				}
				else
				{
					StringTableEntry entry = ((DetailedLocalizationTable<StringTableEntry>)(object)table2).GetEntry(key);
					result = ((entry != null) ? entry.Value : null);
				}
			}
			else
			{
				result = null;
			}
			return (string)result;
		}
		catch (Exception ex)
		{
			nextNativeRetry = Time.unscaledTime + 2f;
			Debug.LogWarning((object)("[Appraisal Assistant] Native localization unavailable: " + ex.Message));
			return null;
		}
	}

	internal string Text(string zh, string en)
	{
		return Localization.Pick(Locale, zh, en);
	}
}
