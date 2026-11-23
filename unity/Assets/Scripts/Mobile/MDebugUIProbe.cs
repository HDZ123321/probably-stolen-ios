// 探针只在编辑器与 PS_PROBE 构建里存在；正式包由 iOSBuilder 摘掉 PS_PROBE 符号后整段消失。
#if UNITY_EDITOR || PS_PROBE
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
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
	private const string TestQuickFlag = "-mtestquick";
	private const string TestDragBarFlag = "-mtestdragbar";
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
		bool testQuick = HasFlag(TestQuickFlag);
		bool testDragBar = HasFlag(TestDragBarFlag);
		if (!dump && points.Count == 0 && !openWanted && !testQuick && !testDragBar)
		{
			return;
		}
		GameObject host = new GameObject("MDebugUIProbe");
		Object.DontDestroyOnLoad(host);
		MDebugUIProbe probe = host.AddComponent<MDebugUIProbe>();
		probe.probePoints = points;
		probe.dumpAll = dump;
		probe.openWanted = openWanted;
		probe.testQuick = testQuick;
		probe.testDragBar = testDragBar;
	}

	private List<Vector2> probePoints;
	private bool dumpAll;
	private bool openWanted;
	private bool testQuick;
	private bool testDragBar;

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
		if (testDragBar)
		{
			// 操作条只在拖拽时出现，静态截图抓不到，这里让它常显一次。
			MDragActionBar.ForceVisible = true;
			UnityEngine.Debug.Log("[MDebugUIProbe] dragbar: forced visible");
			yield return new WaitForSecondsRealtime(1f);
			DumpButtonClicks();
		}
		if (testQuick)
		{
			TestQuickMove();
		}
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
			DumpFonts();
			DumpRenderHandler();
			DumpAllGraphics();
		}
		for (int p = 0; p < probePoints.Count; p++)
		{
			ProbePoint(p, probePoints[p]);
		}
	}

	/// <summary>
	/// -mtestquick: drives the touch quick-move without any pointer input.
	///
	/// The context menu is built lazily by a right click, so no screenshot ever contains
	/// it and the extra touch-only rows cannot be checked by eye. This dumps the menu
	/// button set straight off the live grid, then finds a movable item in the emporium
	/// inventories and runs all three transfers, so the destination chains report
	/// themselves in the log.
	///
	/// The drag long-press path still needs real two-finger input and is not covered here.
	/// </summary>
	private void TestQuickMove()
	{
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: --- begin --- touchPlatform=" + MPortSettings.IsTouchPlatform);
		ItemContextHandler context = ItemContextHandler.current;
		if (context == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: ItemContextHandler.current = null");
		}
		else
		{
			DumpContextButtons(context);
		}
		EmporiumEntry entry = EmporiumEntry.Instance;
		if (entry == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: EmporiumEntry.Instance = null");
			return;
		}
		GameItem item = FirstMovable(entry.invElement, "invElement");
		if (item == null)
		{
			item = FirstMovable(entry.frontInvinvElement, "frontInvinvElement");
		}
		if (item == null)
		{
			item = FirstMovable(entry.showcaseElement, "showcaseElement");
		}
		if (item == null)
		{
			item = FirstMovable(entry.backInvinvElement, "backInvinvElement");
		}
		if (item == null)
		{
			item = SpawnProbeItem(entry);
		}
		if (item == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: no movable item found in any emporium inventory");
			return;
		}
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: candidate=" + item.identifier
			+ " type=" + item.GetType().Name
			+ " mayTransfer=" + MQuickTransfer.MayTransfer(item));
		DumpWindows(entry, item);
		RunTransfer(item, MQuickTransfer.Mode.Inventory);
		RunTransfer(item, MQuickTransfer.Mode.Showcase);
		RunTransfer(item, MQuickTransfer.Mode.Storage);
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: --- end ---");
	}

	/// <summary>
	/// Prints every window the transfer chains compare against, plus the window the
	/// candidate item currently reports, so a "no-target" result can be traced to the
	/// comparison that failed instead of guessed at.
	/// </summary>
	private static void DumpWindows(EmporiumEntry entry, GameItem item)
	{
		PixelWindow parent = (item is GameItemElement element && element.handler != null)
			? element.handler.FindParentWindow()
			: null;
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: item parentWindow=" + WindowName(parent));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: invWindow=" + WindowName(entry.invWindow)
			+ " sameAsParent=" + (entry.invWindow == parent)
			+ " visible=" + Visible(entry.invWindow));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: frontInvWindow=" + WindowName(entry.frontInvWindow)
			+ " sameAsParent=" + (entry.frontInvWindow == parent)
			+ " visible=" + Visible(entry.frontInvWindow));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: showcaseWindow=" + WindowName(entry.showcaseWindow)
			+ " sameAsParent=" + (entry.showcaseWindow == parent)
			+ " visible=" + Visible(entry.showcaseWindow));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: backInvWindow=" + WindowName(entry.backInvWindow)
			+ " sameAsParent=" + (entry.backInvWindow == parent)
			+ " visible=" + Visible(entry.backInvWindow));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: afterhourWindow=" + WindowName(entry.afterhourWindow)
			+ " sameAsParent=" + (entry.afterhourWindow == parent)
			+ " visible=" + Visible(entry.afterhourWindow));
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: isOutside=" + (MapUIManager.Instance != null && MapUIManager.Instance.isOutside)
			+ " owned=" + GeneralHelper.IsItemOwned(item)
			+ " visibleWindows=" + (WindowsHandler.current != null ? WindowsHandler.current.visibleWindows.Count : -1));
	}

	private static string WindowName(PixelWindow window)
	{
		if (window == null)
		{
			return "null";
		}
		return window.handler != null ? window.handler.gameObject.name : "(no-handler)";
	}

	private static string Visible(PixelWindow window)
	{
		return window == null ? "n/a" : window.IsVisible().ToString();
	}

	private static void RunTransfer(GameItem item, MQuickTransfer.Mode mode)
	{
		bool moved = MQuickTransfer.Transfer(item, mode);
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: " + mode + " moved=" + moved
			+ " lastResult=" + MQuickTransfer.lastResult
			+ " parent=" + (item.parentInventory == null ? "null" : item.parentInventory.GetType().Name));
	}

	private static GameItem FirstMovable(GameInventory inventory, string label)
	{
		if (inventory == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: " + label + " = null");
			return null;
		}
		List<GameItem> items = inventory.childItems;
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: " + label + " count=" + items.Count);
		for (int i = 0; i < items.Count; i++)
		{
			GameItem item = items[i];
			if (item == null)
			{
				continue;
			}
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: " + label + "[" + i + "]=" + item.identifier
				+ " type=" + item.GetType().Name + " mayRemove=" + item.MayRemove());
			if (item is GameItemElement && item.MayRemove())
			{
				return item;
			}
		}
		return null;
	}

	/// <summary>
	/// Puts one throwaway item into the front inventory so the transfer chains have
	/// something to move. A fresh save starts with empty containers, which is why the
	/// first run of this probe found nothing to test.
	/// </summary>
	private static GameItem SpawnProbeItem(EmporiumEntry entry)
	{
		GameInventory host = entry.frontInvinvElement;
		if (host == null)
		{
			host = entry.invElement;
		}
		if (host == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: spawn: no host inventory");
			return null;
		}
		GameItem item = ItemDirectory.CreateEmptyItem("probe_quick_move_item");
		if (item == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: spawn: CreateEmptyItem returned null");
			return null;
		}
		bool accepted = host.UncheckedAccept(item);
		// The showcase and storage chains both gate on the item being owned, which the
		// PC hotkeys get for free because the player only ever quick-moves their own
		// goods. A synthetic probe item has to be marked owned or those two branches are
		// never reached and the probe reports a false negative.
		GeneralHelper.SetItemOwned(item, true);
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: spawn: host=" + host.GetType().Name
			+ " accepted=" + accepted
			+ " parent=" + (item.parentInventory == null ? "null" : item.parentInventory.GetType().Name)
			+ " owned=" + GeneralHelper.IsItemOwned(item)
			+ " mayRemove=" + item.MayRemove());
		if (!accepted)
		{
			return null;
		}
		return item;
	}

	/// <summary>
	/// 操作条的按钮是从 CloseOverlayButton 克隆的，而模板的 onClick 里有一条序列化的
	/// 持久化调用（StoreUIManager.ToggleControlHintOverlay）。UnityEvent.RemoveAllListeners()
	/// 清不掉持久化调用，所以克隆件点一下会同时转物品和切提示面板 —— 这条 dump 用来确认
	/// 每个按钮的持久化监听器数量真的是 0。
	/// </summary>
	private static void DumpButtonClicks()
	{
		FieldInfo instanceField = typeof(MDragActionBar).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
		MDragActionBar bar = instanceField == null ? null : instanceField.GetValue(null) as MDragActionBar;
		if (bar == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] dragbar: instance unavailable");
			return;
		}
		FieldInfo buttonsField = typeof(MDragActionBar).GetField("buttons", BindingFlags.Instance | BindingFlags.NonPublic);
		Button[] buttons = buttonsField == null ? null : buttonsField.GetValue(bar) as Button[];
		if (buttons == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] dragbar: buttons field unavailable");
			return;
		}
		for (int i = 0; i < buttons.Length; i++)
		{
			Button button = buttons[i];
			if (button == null)
			{
				UnityEngine.Debug.Log("[MDebugUIProbe] dragbar: button[" + i + "]=null");
				continue;
			}
			int persistent = button.onClick.GetPersistentEventCount();
			string targets = string.Empty;
			for (int k = 0; k < persistent; k++)
			{
				targets += " " + button.onClick.GetPersistentTarget(k) + "." + button.onClick.GetPersistentMethodName(k);
			}
			UnityEngine.Debug.Log("[MDebugUIProbe] dragbar: button[" + i + "] name=" + button.gameObject.name
				+ " active=" + button.gameObject.activeInHierarchy
				+ " persistent=" + persistent + targets);
		}
	}

	private static void DumpContextButtons(ItemContextHandler context)
	{
		FieldInfo gridField = typeof(ItemContextHandler).GetField("contextButtons", BindingFlags.Instance | BindingFlags.NonPublic);
		GridPixelElement grid = gridField == null ? null : gridField.GetValue(context) as GridPixelElement;
		if (grid == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: contextButtons field unavailable");
			return;
		}
		UnityEngine.Debug.Log("[MDebugUIProbe] quick: contextButtons grid=" + grid.gridWidth + "x" + grid.gridHeight);
		FieldInfo childField = typeof(GridPixelElement).GetField("childElements", BindingFlags.Instance | BindingFlags.NonPublic);
		PixelElement[] children = childField == null ? null : childField.GetValue(grid) as PixelElement[];
		if (children == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: childElements field unavailable");
			return;
		}
		for (int i = 0; i < children.Length; i++)
		{
			RichTextElement element = children[i] as RichTextElement;
			if (element == null || element.handler == null)
			{
				UnityEngine.Debug.Log("[MDebugUIProbe] quick: button[" + i + "]=empty");
				continue;
			}
			GameObject go = element.handler.gameObject;
			TreeNodeRender textNode = element.GetText();
			string caption = (textNode == null || textNode.text == null) ? "?" : textNode.text.text;
			UnityEngine.Debug.Log("[MDebugUIProbe] quick: button[" + i + "] name=" + go.name
				+ " activeSelf=" + go.activeSelf
				+ " text='" + caption + "'"
				+ " w=" + element.widthPixels + " h=" + element.heightPixels);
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

	// 字体诊断：确认目标汉字到底在不在 SDF 图集里，以及 Dynamic 补字能不能成功。
	// 只在 -mdumpui 时跑，正常游玩无行为。
	private void DumpFonts()
	{
		FontLoader loader = FontLoader.Instance;
		if (loader == null)
		{
			UnityEngine.Debug.Log("[MDebugUIProbe] FONT FontLoader.Instance = null");
			return;
		}
		string probe = "触摸操作滚动列表屏幕";
		TMP_FontAsset[] assets = new TMP_FontAsset[6]
		{
			loader.simplifiedChineseFont, loader.notoSans, loader.westernFont,
			loader.lubrifont, loader.simplifiedChineseHandwrittenFont, loader.japaneseFont
		};
		for (int i = 0; i < assets.Length; i++)
		{
			TMP_FontAsset asset = assets[i];
			if (asset == null)
			{
				UnityEngine.Debug.Log("[MDebugUIProbe] FONT[" + i + "] null");
				continue;
			}
			StringBuilder sb = new StringBuilder();
			for (int c = 0; c < probe.Length; c++)
			{
				char ch = probe[c];
				bool hasGlyph = asset.HasCharacter(ch, searchFallbacks: false, tryAddCharacter: false);
				bool hasAfterAdd = asset.HasCharacter(ch, searchFallbacks: false, tryAddCharacter: true);
				sb.Append(ch).Append("=").Append(hasGlyph ? "1" : "0").Append(hasAfterAdd ? "A" : "-").Append(' ');
			}
			UnityEngine.Debug.Log("[MDebugUIProbe] FONT[" + i + "] " + asset.name
				+ " mode=" + asset.atlasPopulationMode
				+ " src=" + (asset.sourceFontFile == null ? "null" : asset.sourceFontFile.name)
				+ " atlases=" + asset.atlasTextures.Length
				+ " glyphs=" + asset.characterTable.Count
				+ " | " + sb.ToString().Trim());
			for (int a = 0; a < asset.atlasTextures.Length; a++)
			{
				Texture2D atlas = asset.atlasTextures[a];
				UnityEngine.Debug.Log("[MDebugUIProbe] FONT[" + i + "].atlas[" + a + "] " + (atlas == null ? "null" : atlas.name + " " + atlas.width + "x" + atlas.height));
			}
			for (int c = 0; c < probe.Length; c++)
			{
				char ch = probe[c];
				TMP_Character character;
				if (asset.characterLookupTable != null && asset.characterLookupTable.TryGetValue(ch, out character) && character != null)
				{
					TMP_GlyphValueRecord dummy = default(TMP_GlyphValueRecord);
					UnityEngine.Debug.Log("[MDebugUIProbe] FONT[" + i + "] char '" + ch + "' U+" + ((int)ch).ToString("X4") + " glyphIndex=" + character.glyphIndex);
					break;
				}
			}
			for (int c = 0; c < probe.Length; c++)
			{
				char ch = probe[c];
				if (asset.HasCharacter(ch, searchFallbacks: false, tryAddCharacter: false))
				{
					UnityEngine.Debug.Log("[MDebugUIProbe] FONT[" + i + "] firstPresent='" + ch + "' material=" + (asset.material == null ? "null" : (asset.material.name + " tex=" + (asset.material.mainTexture == null ? "null" : asset.material.mainTexture.name))));
					break;
				}
			}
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
				+ " win=" + WindowOf(graphic) + TextOf(graphic));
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

	/// <summary>
	/// 文本类 Graphic 的补充信息：内容和实际排版宽度。
	/// 标题被裁成只剩一个字时，靠这一行分辨是「文案没写进去」还是「Rect 太窄」。
	/// </summary>
	private static string TextOf(Graphic graphic)
	{
		TextMeshProUGUI label = graphic as TextMeshProUGUI;
		if (label == null)
		{
			return string.Empty;
		}
		RectTransform rect = label.rectTransform;
		return " text='" + label.text + "' font=" + (label.font == null ? "null" : label.font.name)
			+ " size=" + label.fontSize.ToString("F1") + " autoSize=" + label.enableAutoSizing
			+ " fsMin=" + label.fontSizeMin.ToString("F1") + " fsMax=" + label.fontSizeMax.ToString("F1")
			+ " scale=" + rect.localScale.x.ToString("F2")
			+ " preferredW=" + label.preferredWidth.ToString("F1") + " rectW=" + rect.rect.width.ToString("F1")
			+ " sizeDelta=" + rect.sizeDelta.x.ToString("F1");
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
#endif
