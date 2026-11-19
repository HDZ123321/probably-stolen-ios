using UnityEngine;

/// <summary>
/// Display and quality setup for the iPad port.
///
/// The PC build was authored for 1920x1080 windowed play with six quality levels and
/// a fixed 60 Hz vsync. On iPadOS three things need to be pinned down once, before the
/// first scene loads: the frame rate (Unity defaults to 30 on iOS), the quality tier
/// (Ultra on an A-series iPad will thermal-throttle within minutes), and whether the
/// touch UI should exist at all.
/// </summary>
public static class MDisplay
{
	public const string QUALITY_PREF_KEY = "m_quality_chosen";

	/// <summary>Quality level used on first launch. Index into QualitySettings.names.</summary>
	public const int DEFAULT_MOBILE_QUALITY = 2;

	private static bool applied;

	/// <summary>True when the touch UI (virtual keys, gesture hints) should be built.</summary>
	public static bool TouchUIEnabled
	{
		get
		{
			if (Application.isMobilePlatform)
			{
				return true;
			}
			return HasCommandLineFlag("-mtouch");
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Bootstrap()
	{
		Apply();
	}

	public static void Apply()
	{
		if (applied)
		{
			return;
		}
		applied = true;
		if (!Application.isMobilePlatform && !HasCommandLineFlag("-mtouch"))
		{
			return;
		}
		ApplyFrameRate();
		ApplyQuality();
		ApplySleepTimeout();
	}

	private static void ApplyFrameRate()
	{
		QualitySettings.vSyncCount = 0;
		// MPortSettings.TargetFrameRate reads the panel's refresh rate and asks for 120 on
		// ProMotion iPads, 60 everywhere else. Hard-coding 60 left ProMotion panels running
		// at half rate for no reason; iPad Air 7 is 60 Hz so it is unaffected either way.
		Application.targetFrameRate = MPortSettings.TargetFrameRate;
	}

	private static void ApplyQuality()
	{
		int num = QualitySettings.names.Length;
		if (num == 0)
		{
			return;
		}
		int value = DEFAULT_MOBILE_QUALITY;
		if (PlayerPrefs.HasKey(QUALITY_PREF_KEY))
		{
			value = PlayerPrefs.GetInt(QUALITY_PREF_KEY);
		}
		else
		{
			PlayerPrefs.SetInt(QUALITY_PREF_KEY, value);
			PlayerPrefs.Save();
		}
		value = Mathf.Clamp(value, 0, num - 1);
		if (QualitySettings.GetQualityLevel() != value)
		{
			QualitySettings.SetQualityLevel(value, applyExpensiveChanges: true);
		}
		Debug.Log("[MDisplay] quality=" + QualitySettings.names[value] + " targetFrameRate=" + Application.targetFrameRate);
	}

	private static void ApplySleepTimeout()
	{
		Screen.sleepTimeout = SleepTimeout.SystemSetting;
	}

	private static bool HasCommandLineFlag(string flag)
	{
		string[] commandLineArgs = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < commandLineArgs.Length; i++)
		{
			if (commandLineArgs[i] == flag)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Visible screen rectangle in pixels, inset by the notch / rounded corners / home
	/// indicator. Falls back to the full screen when the platform reports nothing useful.
	/// </summary>
	public static Rect SafeArea
	{
		get
		{
			Rect safeArea = Screen.safeArea;
			if (safeArea.width <= 0f || safeArea.height <= 0f)
			{
				return new Rect(0f, 0f, Screen.width, Screen.height);
			}
			return safeArea;
		}
	}

	/// <summary>Safe area expressed as normalised anchors (0..1) for a RectTransform.</summary>
	public static void GetSafeAreaAnchors(out Vector2 min, out Vector2 max)
	{
		Rect rect = SafeArea;
		float num = Mathf.Max(1f, Screen.width);
		float num2 = Mathf.Max(1f, Screen.height);
		min = new Vector2(rect.xMin / num, rect.yMin / num2);
		max = new Vector2(rect.xMax / num, rect.yMax / num2);
	}

	/// <summary>Extra inset in reference-resolution units for the current device.</summary>
	public static float SafeAreaInsetTop(float referenceHeight)
	{
		Rect rect = SafeArea;
		float num = Mathf.Max(1f, Screen.height);
		return (num - rect.yMax) / num * referenceHeight;
	}

	public static float SafeAreaInsetBottom(float referenceHeight)
	{
		Rect rect = SafeArea;
		float num = Mathf.Max(1f, Screen.height);
		return rect.yMin / num * referenceHeight;
	}

	/// <summary>True on iPad-sized screens (shortest side at least 1024 points).</summary>
	public static bool IsTablet
	{
		get
		{
			int num = Mathf.Min(Screen.width, Screen.height);
			return num >= 1024;
		}
	}
}
