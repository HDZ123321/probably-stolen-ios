using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 仅用于本地排查：带 -mprobeui=x,y 启动时，在场景稳定后把该屏幕点下命中的所有
// UI Graphic 按 hierarchy 路径打印出来，用来定位「某块空白区域是谁画的」。
// 带 -mdumpui 启动时，改为把每个启用中的 Graphic 的屏幕包围盒整份打印出来，
// 并按屏幕像素取样报告实际颜色，用来反查某个矩形色块由谁绘制。
// 正常游玩不带这些参数，本类不产生任何行为。
public sealed class MDebugUIProbe : MonoBehaviour
{
	private const string Flag = "-mprobeui";
	private const string DelayFlag = "-mprobeui-delay";
	private const string DumpFlag = "-mdumpui";
	private const string OpenWantedFlag = "-mopenwanted";
	private const float DefaultDelay = 6f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		bool dump = HasFlag(DumpFlag);
		List<Vector2> points;
		if (!TryReadPoints(out points))
		{
			points = new List<Vector2>();
		}
		bool openWanted = HasFlag(OpenWantedFlag);
		if (!dump && points.Count == 0 && !openWanted)
		{
			return;
		}
		GameObject host = new GameObject("MDebugUIProbe");
		Object.DontDestroyOnLoad(host);
		MDebugUIProbe probe = host.AddComponent<MDebugUIProbe>();
		probe.probePoints = points;
		probe.dumpAll = dump;
		probe.openWanted = openWanted;
	}

	private List<Vector2> probePoints;
	private bool dumpAll;
	private bool openWanted;

	private void Start()
	{
		StartCoroutine(Run(ReadFloat(DelayFlag, DefaultDelay)));
	}

	private IEnumerator Run(float delay)
	{
		yield return new WaitForSecondsRealtime(delay);
		UnityEngine.Debug.Log("[MDebugUIProbe] screen=" + Screen.width + "x" + Screen.height);
		if (openWanted)
		{
			yield return StartCoroutine(OpenWanted());
		}
		DumpCameras();
		string shotPath = ReadString("-mshot", null);
		if (!string.IsNullOrEmpty(shotPath))
		{
			ScreenCapture.CaptureScreenshot(shotPath);
			UnityEngine.Debug.Log("[MDebugUIProbe] screenshot requested -> " + shotPath);
		}
		Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
		if (shot != null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] capture=" + shot.width + "x" + shot.height);
			for (int p = 0; p < probePoints.Count; p++)
			{
				Vector2 point = probePoints[p];
				int px = Mathf.Clamp(Mathf.RoundToInt(point.x * shot.width / Mathf.Max(1, Screen.width)), 0, shot.width - 1);
				int py = Mathf.Clamp(Mathf.RoundToInt(point.y * shot.height / Mathf.Max(1, Screen.height)), 0, shot.height - 1);
				Color color = shot.GetPixel(px, py);
				UnityEngine.Debug.Log("[MDebugUIProbe] pixel point[" + p + "]=" + point + " -> " + px + "," + py + " color=" + color.ToString("F4") + " rgb255=" + Mathf.RoundToInt(color.r * 255f) + "," + Mathf.RoundToInt(color.g * 255f) + "," + Mathf.RoundToInt(color.b * 255f));
			}
			Object.Destroy(shot);
		}
		if (dumpAll)
		{
			DumpRenderHandler();
			DumpAllGraphics();
		}
		for (int p = 0; p < probePoints.Count; p++)
		{
			ProbePoint(p, probePoints[p]);
		}
	}

	private IEnumerator OpenWanted()
	{
		PaperUIManager manager = Object.FindObjectOfType<PaperUIManager>();
		if (manager == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: no PaperUIManager in scene");
			yield break;
		}
		manager.OpenWantedPaper();
		UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: PaperUIManager.OpenWantedPaper() called");
		yield return new WaitForSecondsRealtime(1.5f);
		if (manager.wantedPanel == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: wantedPanel field is null");
			yield break;
		}
		GameObject panel = manager.wantedPanel;
		UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: panel=" + Path(panel.transform)
			+ " activeSelf=" + panel.activeSelf + " activeInHierarchy=" + panel.activeInHierarchy
			+ " layer=" + panel.layer + " sibling=" + panel.transform.GetSiblingIndex());
		RectTransform rect = panel.transform as RectTransform;
		if (rect != null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: rect sizeDelta=" + rect.sizeDelta + " anchored=" + rect.anchoredPosition
				+ " lossyScale=" + rect.lossyScale + " worldPos=" + rect.position);
		}
		Image image = panel.GetComponent<Image>();
		if (image == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: no Image on panel");
		}
		else
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: image enabled=" + image.enabled + " color=" + image.color.ToString("F3")
				+ " sprite=" + (image.sprite == null ? "null" : (image.sprite.name + " tex=" + (image.sprite.texture == null ? "null" : image.sprite.texture.name + " " + image.sprite.texture.width + "x" + image.sprite.texture.height)))
				+ " type=" + image.type + " preserveAspect=" + image.preserveAspect
				+ " raycast=" + image.raycastTarget);
		}
		Canvas canvas = panel.GetComponentInParent<Canvas>();
		UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: canvas=" + (canvas == null ? "null" : (canvas.name + " renderMode=" + canvas.renderMode + " order=" + canvas.sortingOrder + " scaleFactor=" + canvas.scaleFactor)));
		StoreUI storeUI = panel.GetComponent<StoreUI>();
		UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: storeUI=" + (storeUI == null ? "null" : ("isPaperUI=" + storeUI.isPaperUI + " id=" + storeUI.identifier + " zoomable=" + storeUI.zoomable)));
		int children = panel.transform.childCount;
		UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: children=" + children);
		for (int i = 0; i < children; i++)
		{
			Transform child = panel.transform.GetChild(i);
			Graphic childGraphic = child.GetComponent<Graphic>();
			UnityEngine.Debug.Log("[MDebugUIProbe] openWanted: child[" + i + "]=" + child.name
				+ " active=" + child.gameObject.activeSelf
				+ " graphic=" + (childGraphic == null ? "none" : (childGraphic.GetType().Name + " enabled=" + childGraphic.enabled + " color=" + childGraphic.color.ToString("F3")))
				+ " size=" + ((child as RectTransform) == null ? "n/a" : ((RectTransform)child).sizeDelta.ToString()));
		}
	}

	private void DumpCameras()
	{
		Camera[] cameras = Object.FindObjectsOfType<Camera>(includeInactive: true);
		UnityEngine.Debug.Log("[MDebugUIProbe] cameras=" + cameras.Length);
		foreach (Camera camera in cameras)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] CAM " + Path(camera.transform)
				+ " enabled=" + camera.enabled + " activeInHierarchy=" + camera.gameObject.activeInHierarchy
				+ " depth=" + camera.depth + " clearFlags=" + camera.clearFlags
				+ " bg=" + camera.backgroundColor.ToString("F4")
				+ " rect=" + camera.rect + " ortho=" + camera.orthographic
				+ " size=" + camera.orthographicSize + " fov=" + camera.fieldOfView
				+ " cullingMask=" + camera.cullingMask + " targetTexture=" + (camera.targetTexture == null ? "null" : camera.targetTexture.name));
		}
	}

	private void DumpAllGraphics()
	{
		Graphic[] all = Object.FindObjectsOfType<Graphic>(includeInactive: true);
		List<Graphic> live = new List<Graphic>();
		foreach (Graphic graphic in all)
		{
			if (graphic == null || graphic.canvas == null || !graphic.enabled || !graphic.gameObject.activeInHierarchy)
			{
				continue;
			}
			if (graphic.color.a <= 0.001f)
			{
				continue;
			}
			live.Add(graphic);
		}
		UnityEngine.Debug.Log("[MDebugUIProbe] dump graphics=" + live.Count);
		Vector3[] corners = new Vector3[4];
		foreach (Graphic graphic in live)
		{
			RectTransform rect = graphic.rectTransform;
			Canvas canvas = graphic.canvas;
			Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
			rect.GetWorldCorners(corners);
			Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
			Vector2 max = new Vector2(float.MinValue, float.MinValue);
			for (int i = 0; i < 4; i++)
			{
				Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
				min = Vector2.Min(min, screen);
				max = Vector2.Max(max, screen);
			}
			string sprite = "null";
			Image image = graphic as Image;
			RawImage raw = graphic as RawImage;
			if (image != null && image.sprite != null)
			{
				sprite = image.sprite.name;
			}
			else if (raw != null && raw.texture != null)
			{
				sprite = raw.texture.name;
			}
			UnityEngine.Debug.Log("[MDebugUIProbe] G " + Mathf.RoundToInt(min.x) + "," + Mathf.RoundToInt(min.y) + " " + Mathf.RoundToInt(max.x - min.x) + "x" + Mathf.RoundToInt(max.y - min.y)
				+ " | " + Path(rect) + " | " + graphic.GetType().Name + " color=" + graphic.color.ToString("F3")
				+ " sprite=" + sprite + " canvas=" + canvas.name + " order=" + canvas.sortingOrder + " depth=" + rect.GetSiblingIndex()
				+ " win=" + WindowOf(graphic));
		}
	}

	private void ProbePoint(int index, Vector2 probePoint)
	{
		UnityEngine.Debug.Log("[MDebugUIProbe] --- point[" + index + "]=" + probePoint);
		Graphic[] all = Object.FindObjectsOfType<Graphic>(includeInactive: true);
		List<Graphic> hits = new List<Graphic>();
		foreach (Graphic graphic in all)
		{
			if (graphic == null || graphic.canvas == null)
			{
				continue;
			}
			RectTransform rect = graphic.rectTransform;
			if (!rect.gameObject.activeInHierarchy)
			{
				continue;
			}
			Canvas canvas = graphic.canvas;
			Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
			if (!RectTransformUtility.RectangleContainsScreenPoint(rect, probePoint, cam))
			{
				continue;
			}
			hits.Add(graphic);
		}
		UnityEngine.Debug.Log("[MDebugUIProbe] hits=" + hits.Count);
		foreach (Graphic graphic in hits)
		{
			Image image = graphic as Image;
			RawImage raw = graphic as RawImage;
			string sprite = "none";
			string type = "none";
			if (image != null)
			{
				sprite = image.sprite == null ? "null" : (image.sprite.name + " tex=" + (image.sprite.texture == null ? "null" : image.sprite.texture.name + " " + image.sprite.texture.width + "x" + image.sprite.texture.height));
				type = image.type.ToString();
			}
			else if (raw != null)
			{
				sprite = raw.texture == null ? "null" : (raw.texture.name + " " + raw.texture.width + "x" + raw.texture.height);
			}
			RectTransform rect = graphic.rectTransform;
			Canvas canvas = graphic.canvas;
			UnityEngine.Debug.Log("[MDebugUIProbe] " + Path(rect) + " | " + graphic.GetType().Name + " color=" + graphic.color + " enabled=" + graphic.enabled
				+ " raycast=" + graphic.raycastTarget + " sprite=" + sprite + " imgType=" + type
				+ " sizeDelta=" + rect.sizeDelta + " worldPos=" + rect.position + " lossyScale=" + rect.lossyScale
				+ " canvas=" + canvas.name + " sortingOrder=" + canvas.sortingOrder + " depth=" + rect.GetSiblingIndex());
		}
	}

	private static string WindowOf(Graphic graphic)
	{
		TreeNodeRender node = graphic.GetComponentInParent<TreeNodeRender>();
		if (node == null || node.window == null)
		{
			return "none";
		}
		PixelWindow window = node.window;
		return "'" + window.titleString + "' " + window.widthPixels + "x" + window.heightPixels
			+ " transp=" + window.transparency.ToString("F2")
			+ " canMove=" + window.canMove + " canResize=" + window.canResize;
	}

	private void DumpRenderHandler()
	{
		RenderHandler handler = RenderHandler.current;
		if (handler == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] RenderHandler.current = null");
			return;
		}
		UnityEngine.Debug.Log("[MDebugUIProbe] SPR fill=" + Describe(handler.fill)
			+ " | outside=" + Describe(handler.outside)
			+ " | inside=" + Describe(handler.inside)
			+ " | unknown=" + Describe(RenderHandler.unknownSprite)
			+ " | topRounded=" + Describe(handler.borderOutsideTopRounded));
	}

	private static string Describe(Sprite sprite)
	{
		if (sprite == null)
		{
			return "null";
		}
		Texture2D texture = sprite.texture;
		string tex = texture == null ? "null" : (texture.name + " " + texture.width + "x" + texture.height + " wrap=" + texture.wrapMode);
		return sprite.name + " rect=" + sprite.rect + " border=" + sprite.border + " tex=" + tex;
	}

	private static string Path(Transform t)
	{
		StringBuilder sb = new StringBuilder(t.name);
		Transform parent = t.parent;
		while (parent != null)
		{
			sb.Insert(0, parent.name + "/");
			parent = parent.parent;
		}
		return sb.ToString();
	}

	private static bool HasFlag(string flag)
	{
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			if (string.Equals(args[i], flag, System.StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TryReadPoints(out List<Vector2> points)
	{
		points = null;
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			string arg = args[i];
			string value = null;
			if (arg.StartsWith(Flag + "=", System.StringComparison.OrdinalIgnoreCase))
			{
				value = arg.Substring(Flag.Length + 1);
			}
			else if (string.Equals(arg, Flag, System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
			{
				value = args[i + 1];
			}
			if (value == null)
			{
				continue;
			}
			List<Vector2> parsed = new List<Vector2>();
			string[] pairs = value.Split(';');
			foreach (string pair in pairs)
			{
				string[] parts = pair.Split(',');
				float x;
				float y;
				if (parts.Length == 2
					&& float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)
					&& float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y))
				{
					parsed.Add(new Vector2(x, y));
				}
			}
			if (parsed.Count > 0)
			{
				points = parsed;
				return true;
			}
		}
		return false;
	}

	private static string ReadString(string key, string fallback)
	{
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			string arg = args[i];
			if (arg.StartsWith(key + "=", System.StringComparison.OrdinalIgnoreCase))
			{
				return arg.Substring(key.Length + 1);
			}
			if (string.Equals(arg, key, System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
			{
				return args[i + 1];
			}
		}
		return fallback;
	}

	private static float ReadFloat(string key, float fallback)	{
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			string arg = args[i];
			if (arg.StartsWith(key + "=", System.StringComparison.OrdinalIgnoreCase))
			{
				float parsed;
				if (float.TryParse(arg.Substring(key.Length + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed))
				{
					return parsed;
				}
				return fallback;
			}
			if (string.Equals(arg, key, System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
			{
				float parsed;
				if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed))
				{
					return parsed;
				}
				return fallback;
			}
		}
		return fallback;
	}
}
