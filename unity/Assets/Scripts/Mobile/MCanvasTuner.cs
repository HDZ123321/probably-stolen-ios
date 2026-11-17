using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Re-tunes every CanvasScaler in a loaded scene for the tablet build.
///
/// The PC scenes all use ScaleWithScreenSize against 1920x1080 with matchWidthOrHeight = 0,
/// i.e. "scale by width only". That is correct for a 16:9 monitor and wrong for a 4:3 iPad
/// in fill mode: width-only scaling leaves the vertical layout at 1080 units while the panel
/// offers 2048 pixels of height, so windows end up short and off-centre. Matching at 0.5
/// splits the difference, and constant-pixel-size canvases get the width-derived factor the
/// rest of the UI uses so the two families stay visually consistent.
/// </summary>
[DefaultExecutionOrder(31500)]
public class MCanvasTuner : MonoBehaviour
{
	private const float TABLET_MATCH = 0.5f;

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
				// these canvases track the window canvases instead of sitting at a fixed size.
				canvasScaler.scaleFactor = MPortSettings.UIScaleFactor(Screen.width, Screen.height);
			}
		}
	}
}
