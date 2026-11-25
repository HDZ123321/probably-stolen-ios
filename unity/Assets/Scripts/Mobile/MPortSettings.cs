using UnityEngine;

/// <summary>
/// Display policy for the iPad port.
///
/// The PC build hard-codes a 16:9 game area and letterboxes everything else. On a 4:3
/// iPad that would throw away a quarter of the panel as black bars, so the port offers
/// two modes:
///
///   Fill    - the game area is the whole screen. The world cameras keep the PC's
///             horizontal field of view (orthographic size is divided by the 16:9
///             projection height), so the store is framed exactly as on PC and simply
///             reveals more vertically. This is the default on device.
///   Letterbox - the original 16:9 band, for players who want the PC framing.
///
/// Everything is a runtime check rather than #if UNITY_IOS so the same sources keep
/// building and running on desktop for comparison.
/// </summary>
public static class MPortSettings
{
	public enum AspectMode
	{
		Letterbox = 0,
		Fill = 1
	}

	public const string ASPECT_PREF_KEY = "m_aspect_mode";

	public const string QUALITY_PREF_KEY = "m_quality_chosen";

	/// <summary>Design height the world cameras were tuned against.</summary>
	public const float DESIGN_WIDTH = 1920f;

	public const float DESIGN_HEIGHT = 1080f;

	private static bool loaded;

	private static AspectMode aspectMode;

	/// <summary>True when this build should behave like the tablet build.</summary>
	public static bool IsTouchPlatform
	{
		get
		{
			return MDisplay.TouchUIEnabled;
		}
	}

	/// <summary>True when the game area should cover the whole screen.</summary>
	public static bool FillScreen
	{
		get
		{
			EnsureLoaded();
			return aspectMode == AspectMode.Fill;
		}
	}

	public static AspectMode CurrentAspectMode
	{
		get
		{
			EnsureLoaded();
			return aspectMode;
		}
	}

	private static void EnsureLoaded()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		int num = IsTouchPlatform ? 1 : 0;
		aspectMode = (AspectMode)Mathf.Clamp(PlayerPrefs.GetInt(ASPECT_PREF_KEY, num), 0, 1);
	}

	public static void SetAspectMode(AspectMode mode)
	{
		EnsureLoaded();
		if (aspectMode == mode)
		{
			return;
		}
		aspectMode = mode;
		PlayerPrefs.SetInt(ASPECT_PREF_KEY, (int)mode);
		PlayerPrefs.Save();
		LetterboxManager.Refresh();
		if (EmporiumEntry.Instance != null)
		{
			EmporiumEntry.Instance.SetAspectRatio();
		}
	}

	/// <summary>
	/// Height of the 16:9 projection this width would use. In letterbox mode this equals
	/// the game area height; in fill mode it is shorter than the screen, and dividing by
	/// it keeps the world cameras at the PC's horizontal field of view.
	/// </summary>
	public static int ProjectionHeight(int width, int height)
	{
		if (width <= 0 || height <= 0)
		{
			return Mathf.Max(1, height);
		}
		int num = width * 9 / 16;
		if (num < height)
		{
			return num;
		}
		return height;
	}

	/// <summary>
	/// Hook used by LetterboxManager.ComputeGameArea. Returns the rectangle the game
	/// renders into, in screen pixels.
	/// </summary>
	public static void ComputeGameArea(int width, int height, out int x, out int y, out int areaW, out int areaH)
	{
		if (FillScreen || width <= 0 || height <= 0)
		{
			x = 0;
			y = 0;
			areaW = Mathf.Max(1, width);
			areaH = Mathf.Max(1, height);
			return;
		}
		areaW = width;
		areaH = height;
		if (width * 9 > height * 16)
		{
			areaW = height * 16 / 9;
		}
		else if (width * 9 < height * 16)
		{
			areaH = width * 9 / 16;
		}
		x = (width - areaW) / 2;
		y = (height - areaH) / 2;
	}

	/// <summary>
	/// UI scale factor for the game canvases. PC derives it from the game area height
	/// (gameAreaHeight / 540); with a filled 4:3 screen that would squeeze the horizontal
	/// layout, so on the touch build the factor is derived from the width instead, which
	/// keeps the 960-unit horizontal design width intact and adds vertical room.
	/// </summary>
	public static float UIScaleFactor(int gameAreaWidth, int gameAreaHeight)
	{
		if (IsTouchPlatform && gameAreaWidth > 0)
		{
			return (float)gameAreaWidth / (DESIGN_WIDTH / 2f);
		}
		return (float)gameAreaHeight / (DESIGN_HEIGHT / 2f);
	}

	/// <summary>
	/// False when the platform owns the render resolution and the window mode. iOS and
	/// Android ignore Screen.SetResolution, report an empty Screen.resolutions and have no
	/// notion of a fullscreen mode, so every display-switching path has to be skipped
	/// there instead of being retried until the watchdog fires.
	/// </summary>
	public static bool CanChangeResolution
	{
		get
		{
			return !Application.isMobilePlatform;
		}
	}

	/// <summary>
	/// Whether the mod system can do anything at all.
	/// </summary>
	/// <remarks>
	/// Desktop loads mod DLLs with Assembly.LoadFrom and patches them at runtime with
	/// Harmony. iOS ships IL2CPP, which is fully ahead-of-time compiled: there is no
	/// JIT, so neither works. There the mod code is baked into Assembly-CSharp instead
	/// (see Mobile/BakedModRegistry.cs), the loader reads manifests and asset folders
	/// from the Mods directory, and the patch classes are registered against the
	/// Harmony shim, which drives the compile-time wrappers. So mods work on both
	/// platforms, by two different mechanisms.
	/// </remarks>
	public static bool SupportsMods
	{
		get
		{
			return true;
		}
	}

	/// <summary>True when this build carries baked mod code rather than loadable DLLs.</summary>
	public static bool BakedMods
	{
		get
		{
			return Mobile.BakedModRegistry.Count > 0;
		}
	}

	/// <summary>Preferred frame rate: 120 on ProMotion iPads, 60 elsewhere.</summary>
	public static int TargetFrameRate
	{
		get
		{
			int refreshRate = Screen.currentResolution.refreshRate;
			if (refreshRate >= 100)
			{
				return 120;
			}
			return 60;
		}
	}
}
