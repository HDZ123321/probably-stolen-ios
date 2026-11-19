using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Re-tunes every CanvasScaler in a loaded scene for the tablet build.
///
/// Every canvas has to share one scale rule or the layers drift apart. The window layer
/// (WindowUICanvas / the floating overlay) is ConstantPixelSize with scaleFactor
/// = gameAreaWidth / 960, so one of its units is (gameAreaWidth / 960) screen pixels. The
/// screen layer is ScaleWithScreenSize against 1920x1080, and only matchWidthOrHeight = 0
/// gives it exactly (gameAreaWidth / 1920) pixels per unit - the same 2:1 ratio the PC build
/// has. Matching at 0.5 instead derives the factor from width AND height, which on a 2360x1640
/// iPad Air 7 yields 1.366 instead of 1.229 and breaks that 2:1 ratio, so windows and HUD
/// would grow at different rates. Width-matching also keeps the 1920-unit design width exact
/// and simply reveals more of the store vertically, which is what fill mode is for.
/// </summary>
[DefaultExecutionOrder(31500)]
public class MCanvasTuner : MonoBehaviour
{
	private const float TABLET_MATCH = 0f;

	private static MCanvasTuner instance;

	private readonly List<CanvasScaler> tuned = new List<CanvasScaler>();

	private int lastWidth = -1;

	private int lastHeight = -1;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled || instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MCanvasTuner");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MCanvasTuner>();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		tuned.Clear();
		Apply();
	}

	private void LateUpdate()
	{
		if (Screen.width == lastWidth && Screen.height == lastHeight)
		{
			return;
		}
		Apply();
	}

	private static int GameAreaWidth()
	{
		int width = LetterboxManager.GameAreaWidth;
		return width > 0 ? width : Screen.width;
	}

	private void Apply()
	{
		lastWidth = Screen.width;
		lastHeight = Screen.height;
		CanvasScaler[] array = Object.FindObjectsOfType<CanvasScaler>(includeInactive: true);
		tuned.Clear();
		foreach (CanvasScaler canvasScaler in array)
		{
			if (canvasScaler == null)
			{
				continue;
			}
			tuned.Add(canvasScaler);
			if (canvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
			{
				canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
				canvasScaler.matchWidthOrHeight = TABLET_MATCH;
			}
			else if (canvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
			{
				// The scene ships scaleFactor 2 for 1080p; recompute it from the real panel so
				// these canvases keep the 2:1 ratio against the 1920-unit screen layer. Measure
				// against the game area, not the raw panel, or a letterboxed frame would size
				// its windows for pixels that sit behind the bars.
				canvasScaler.scaleFactor = MPortSettings.UIScaleFactor(GameAreaWidth(), Screen.height);
			}
		}
	}
}
