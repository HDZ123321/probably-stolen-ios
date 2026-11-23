using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps edge-hugging HUD elements inside the panel's safe area.
///
/// iPad Air 7 reports a 2360x1640 panel. iPadOS still reserves a strip along the bottom edge
/// for the home indicator and rounds the corners, so HUD elements that were authored flush
/// against the bezel end up under it: the autosave toast gets clipped by the rounded corner,
/// and the bottom-centre swipe-up gesture steals touches from the hint overlay's close button.
///
/// Which edge an element is pinned to comes from its anchors, not from where it happens to sit
/// on the current panel: an element with anchorMin.y == anchorMax.y == 0 rides down with the
/// bottom of the canvas and therefore slides into the home-indicator strip on a taller panel,
/// while a centre-anchored element keeps its distance from the bezel as the canvas grows. An
/// element that is not pinned to an edge is never moved, so a centred label like the key hint
/// stays exactly where it was authored. Each element remembers the anchoredPosition it had when
/// it was first seen, so Apply() is idempotent and a desktop build (where MDisplay.SafeArea
/// covers the whole panel) restores the authored layout exactly.
///
/// The window and paper layers are deliberately not tracked. Those are draggable, they are
/// already clamped by PixelWindow.FixBounds against the full pixel rect, and re-anchoring a
/// container above them would change the parent chain that FixBounds and the dock/undock code
/// walk.
/// </summary>
[DefaultExecutionOrder(31600)]
public class MSafeArea : MonoBehaviour
{
	private class Target
	{
		public RectTransform rect;
		public Vector2 origin;
		public bool measured;
		public bool hugLeft;
		public bool hugRight;
		public bool hugTop;
		public bool hugBottom;
	}

	private static MSafeArea instance;

	private readonly List<Target> targets = new List<Target>();

	/// <summary>
	/// Rects registered at runtime by other components (see <see cref="Track"/>). They survive a
	/// scene load, unlike <see cref="targets"/>: the authored list is rebuilt per scene, but a
	/// runtime registration is made again by its owner only after the new scene is up, so dropping
	/// it here would leave the element untracked for one frame - or for good, if the owner's own
	/// sceneLoaded handler happens to run before this one.
	/// </summary>
	private readonly List<RectTransform> runtimeRects = new List<RectTransform>();

	private int lastWidth = -1;

	private int lastHeight = -1;

	private bool hookedLayout;

	/// <summary>
	/// Set when something changed that Apply() has to react to but the change did not come from
	/// a resolution switch. LateUpdate() is the single place that drains it, so a caller that
	/// registers several rects in one frame (MDragActionBar clones four buttons in a row) pays
	/// for one Apply() instead of one per registration.
	/// </summary>
	private bool dirty;

	/// <summary>
	/// Apply() runs on every resolution change, scene load and runtime registration, so an
	/// unconditional dump would spam a real device's log with a line per element per call.
	/// [Conditional] is the right tool here rather than an `if (const)`: the call site — and
	/// with it the string concatenation — is removed by the compiler when neither symbol is
	/// defined, so a release build pays neither the log nor the boxing. Two attributes mean
	/// "emit the call if either symbol is present", which is exactly the editor-or-probe rule
	/// the rest of the port layer uses.
	/// </summary>
	[System.Diagnostics.Conditional("UNITY_EDITOR")]
	[System.Diagnostics.Conditional("PS_PROBE")]
	private static void Verbose(string message)
	{
		UnityEngine.Debug.Log(message);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled || instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MSafeArea");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MSafeArea>();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
		HookLayout();
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		UnhookLayout();
	}

	private void HookLayout()
	{
		if (hookedLayout)
		{
			return;
		}
		LetterboxManager.LayoutChanged += OnLayoutChanged;
		hookedLayout = true;
	}

	private void UnhookLayout()
	{
		if (!hookedLayout)
		{
			return;
		}
		LetterboxManager.LayoutChanged -= OnLayoutChanged;
		hookedLayout = false;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		targets.Clear();
		// Runtime registrations whose owner survived the load are still alive and still need
		// tracking; the ones whose owner died come back as a destroyed RectTransform, which the
		// Unity null check below drops.
		for (int i = runtimeRects.Count - 1; i >= 0; i--)
		{
			RectTransform rect = runtimeRects[i];
			if (rect == null)
			{
				runtimeRects.RemoveAt(i);
				continue;
			}
			targets.Add(new Target
			{
				rect = rect,
				origin = rect.anchoredPosition,
				measured = false
			});
		}
		lastWidth = -1;
		lastHeight = -1;
		dirty = true;
	}

	private void OnLayoutChanged()
	{
		HookLayout();
		Apply();
	}

	private void LateUpdate()
	{
		if (!dirty && Screen.width == lastWidth && Screen.height == lastHeight)
		{
			return;
		}
		dirty = false;
		Apply();
	}

	private void Apply()
	{
		lastWidth = Screen.width;
		lastHeight = Screen.height;
		if (targets.Count == 0)
		{
			BuildTargets();
		}
		Rect safe = MDisplay.SafeArea;
		float num = Mathf.Max(0f, safe.xMin);
		float num2 = Mathf.Max(0f, safe.yMin);
		float num3 = Mathf.Max(0f, (float)Screen.width - safe.xMax);
		float num4 = Mathf.Max(0f, (float)Screen.height - safe.yMax);
		Verbose("[MSafeArea] panel=" + Screen.width + "x" + Screen.height + " safe=" + safe + " insets L=" + num + " B=" + num2 + " R=" + num3 + " T=" + num4);
		foreach (Target target in targets)
		{
			if (target.rect == null)
			{
				continue;
			}
			Canvas canvas = target.rect.GetComponentInParent<Canvas>();
			float num5 = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
			if (!target.measured)
			{
				Measure(target, num5);
				target.measured = true;
			}
			Vector2 vector = target.origin;
			if (target.hugLeft)
			{
				vector.x += num / num5;
			}
			if (target.hugRight)
			{
				vector.x -= num3 / num5;
			}
			if (target.hugBottom)
			{
				vector.y += num2 / num5;
			}
			if (target.hugTop)
			{
				vector.y -= num4 / num5;
			}
			if ((target.rect.anchoredPosition - vector).sqrMagnitude > 0.0001f)
			{
				target.rect.anchoredPosition = vector;
			}
		}
	}

	/// <summary>
	/// Records which panel edges the element is pinned to. The anchor is the authority here,
	/// not a pixel measurement: an element authored with anchorMin.y == anchorMax.y == 0 is
	/// pinned to the bottom of the canvas and therefore rides down into the home-indicator
	/// strip on a taller panel, while a centre-anchored element keeps its distance from the
	/// bezel as the canvas grows. A pixel test cannot tell those apart - it only sees where
	/// the element happens to sit on the current panel.
	/// </summary>
	private static void Measure(Target target, float scaleFactor)
	{
		Vector2 anchorMin = target.rect.anchorMin;
		Vector2 anchorMax = target.rect.anchorMax;
		target.hugLeft = Mathf.Approximately(anchorMin.x, 0f) && Mathf.Approximately(anchorMax.x, 0f);
		target.hugRight = Mathf.Approximately(anchorMin.x, 1f) && Mathf.Approximately(anchorMax.x, 1f);
		target.hugBottom = Mathf.Approximately(anchorMin.y, 0f) && Mathf.Approximately(anchorMax.y, 0f);
		target.hugTop = Mathf.Approximately(anchorMin.y, 1f) && Mathf.Approximately(anchorMax.y, 1f);
		Verbose("[MSafeArea] " + target.rect.name + " anchor=" + anchorMin + "-" + anchorMax + " pos=" + target.origin + " hugs L=" + target.hugLeft + " B=" + target.hugBottom + " R=" + target.hugRight + " T=" + target.hugTop + " scale=" + scaleFactor);
	}

	private void BuildTargets()
	{
		Add("CanvasScreenLayer2/_ControlOverLay/Autosave");
		Add("CanvasScreenLayer2/_ControlOverLay/Shortcut");
		Add("CanvasScreenLayer2/_ControlOverLay/CloseOverlayButton");
		Add("CanvasScreenLayer2/_ControlOverLay/KeyHint");
		Add("CanvasScreenLayer2/_ControlOverLay/Phone");
		Add("CanvasScreenLayer2/_ControlOverLay/Reputation");
		Add("CanvasScreenLayer2/_ControlOverLay/Sleeping Bag");
		Add("CanvasScreenLayer2/_ControlOverLay/VoiceRecorder");
		Verbose("[MSafeArea] tracked " + targets.Count + " HUD elements");
	}

	private void Add(string path)
	{
		Transform transform = MUITree.FindByPath(path);
		if (transform == null)
		{
			return;
		}
		RectTransform component = transform.GetComponent<RectTransform>();
		if (component == null)
		{
			return;
		}
		targets.Add(new Target
		{
			rect = component,
			origin = component.anchoredPosition,
			measured = false
		});
	}

	/// <summary>
	/// Registers a runtime-created HUD element (one that is not in the authored list built by
	/// <see cref="BuildTargets"/>) so it also rides inside the safe area. The caller gets the
	/// layout on the next LateUpdate() rather than inside this call: MDragActionBar clones four
	/// buttons in one frame and MHintButton clones a fifth, and applying eagerly made that five
	/// full re-layouts of every tracked element to reach the same end state. LateUpdate runs in
	/// the same frame (this component's execution order is 31600, ahead of the UI ones), so the
	/// clones are still positioned before they are ever drawn.
	/// </summary>
	public static void Track(RectTransform rect)
	{
		if (instance == null || rect == null)
		{
			return;
		}
		foreach (RectTransform tracked in instance.runtimeRects)
		{
			if (tracked == rect)
			{
				return;
			}
		}
		instance.runtimeRects.Add(rect);
		instance.targets.Add(new Target
		{
			rect = rect,
			origin = rect.anchoredPosition,
			measured = false
		});
		instance.dirty = true;
	}
}
