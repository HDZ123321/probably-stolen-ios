using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// On-screen key panel for iPad.
///
/// The PC build binds 18 actions to the keyboard plus nine toolbox slots, and the
/// gameplay code reads them through KeyBindHelper -> MInput.GetKeyDown. Rather than
/// rewriting every call site, this panel presses virtual KeyCodes into MInput, so the
/// same code path fires whether the key came from a physical keyboard or a fingertip.
///
/// Every button also suppresses the emulated mouse while it is held: on iOS a touch
/// generates both a UI pointer event and a synthetic left mouse button, and without
/// suppression a tap on "rotate" would also click whatever item sits under the button.
/// </summary>
[DefaultExecutionOrder(31000)]
public class MVirtualKeys : MonoBehaviour
{
	private class KeySpec
	{
		public string bindId;

		public KeyCode key;

		public string label;

		public bool tapOnly;

		public bool big;
	}

	private const float REF_W = 1920f;

	private const float REF_H = 1080f;

	private const float BTN = 104f;

	private const float BTN_SMALL = 84f;

	private const float GAP = 14f;

	private static MVirtualKeys instance;

	private Canvas canvas;

	private RectTransform safeRoot;

	private RectTransform panelRoot;

	private CanvasGroup panelGroup;

	private bool visible = true;

	private int activePresses;

	private readonly List<GameObject> built = new List<GameObject>();

	private GameObject toggleButton;

	private static Sprite roundedSprite;

	private static readonly KeySpec[] Specs = new KeySpec[]
	{
		new KeySpec { bindId = KeyBindHelper.ROTATE_CCW, label = "\u21BA", big = true },
		new KeySpec { bindId = KeyBindHelper.ROTATE_CW, label = "\u21BB", big = true },
		new KeySpec { bindId = KeyBindHelper.FLIP_ITEM, label = "FLIP", big = true },
		new KeySpec { bindId = KeyBindHelper.RESET_ORIENTATION, label = "RESET", big = true },
		new KeySpec { bindId = KeyBindHelper.TRASH_ITEM, label = "TRASH", big = true },
		new KeySpec { bindId = KeyBindHelper.PIN_MODE, label = "PIN", big = true },
		new KeySpec { bindId = KeyBindHelper.QUICK_MOVE_INVENTORY, label = "INV", big = true },
		new KeySpec { bindId = KeyBindHelper.QUICK_MOVE_SHOWCASE, label = "SHOW", big = true },
		new KeySpec { bindId = KeyBindHelper.QUICK_MOVE_STORAGE, label = "STORE", big = true },
		new KeySpec { bindId = KeyBindHelper.SORT_MENU, label = "SORT", tapOnly = true },
		new KeySpec { bindId = KeyBindHelper.OPEN_OPTIONS, label = "OPT", tapOnly = true },
		new KeySpec { bindId = KeyBindHelper.CONTROL_HINTS, label = "HELP", tapOnly = true },
		new KeySpec { bindId = KeyBindHelper.ADVANCE_DIALOGUE, label = "NEXT", tapOnly = true },
		new KeySpec { bindId = KeyBindHelper.CALL_NEXT_CUSTOMER, label = "BELL", tapOnly = true }
	};

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled)
		{
			return;
		}
		if (instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MVirtualKeys");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MVirtualKeys>();
	}

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		instance = this;
		BuildCanvas();
		BuildPanel();
	}

	private void BuildCanvas()
	{
		GameObject gameObject = new GameObject("Canvas");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 32000;
		CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(REF_W, REF_H);
		canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		canvasScaler.matchWidthOrHeight = 0.5f;
		gameObject.AddComponent<GraphicRaycaster>();
		GameObject gameObject2 = new GameObject("SafeRoot");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		safeRoot = gameObject2.AddComponent<RectTransform>();
		safeRoot.anchorMin = Vector2.zero;
		safeRoot.anchorMax = Vector2.one;
		safeRoot.offsetMin = Vector2.zero;
		safeRoot.offsetMax = Vector2.zero;
		ApplySafeArea();
	}

	private void ApplySafeArea()
	{
		if (!(safeRoot == null))
		{
			MDisplay.GetSafeAreaAnchors(out var min, out var max);
			safeRoot.anchorMin = min;
			safeRoot.anchorMax = max;
			safeRoot.offsetMin = Vector2.zero;
			safeRoot.offsetMax = Vector2.zero;
		}
	}

	private void BuildPanel()
	{
		GameObject gameObject = new GameObject("Panel");
		gameObject.transform.SetParent(safeRoot, worldPositionStays: false);
		panelRoot = gameObject.AddComponent<RectTransform>();
		panelRoot.anchorMin = Vector2.zero;
		panelRoot.anchorMax = Vector2.one;
		panelRoot.offsetMin = Vector2.zero;
		panelRoot.offsetMax = Vector2.zero;
		panelGroup = gameObject.AddComponent<CanvasGroup>();
		panelGroup.alpha = 0.92f;
		panelGroup.blocksRaycasts = true;
		BuildItemCluster();
		BuildQuickMoveColumn();
		BuildToolboxRow();
		BuildTopRow();
		BuildToggle();
	}

	private void BuildItemCluster()
	{
		RectTransform rectTransform = MakeGroup("ItemCluster", new Vector2(1f, 0f), new Vector2(-28f, 28f), 2, 3, BTN, GAP);
		MakeButton(rectTransform, Specs[0], 0, 2);
		MakeButton(rectTransform, Specs[1], 1, 2);
		MakeButton(rectTransform, Specs[2], 0, 1);
		MakeButton(rectTransform, Specs[3], 1, 1);
		MakeButton(rectTransform, Specs[4], 0, 0);
		MakeButton(rectTransform, Specs[5], 1, 0);
	}

	private void BuildQuickMoveColumn()
	{
		RectTransform rectTransform = MakeGroup("QuickMove", new Vector2(0f, 0f), new Vector2(28f, 28f), 1, 3, BTN, GAP);
		MakeButton(rectTransform, Specs[6], 0, 2);
		MakeButton(rectTransform, Specs[7], 0, 1);
		MakeButton(rectTransform, Specs[8], 0, 0);
	}

	private void BuildToolboxRow()
	{
		GameObject gameObject = new GameObject("ToolboxRow");
		gameObject.transform.SetParent(panelRoot, worldPositionStays: false);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = new Vector2(0.5f, 0f);
		rectTransform.anchorMax = new Vector2(0.5f, 0f);
		rectTransform.pivot = new Vector2(0.5f, 0f);
		float num = 9f * BTN_SMALL + 8f * GAP;
		rectTransform.sizeDelta = new Vector2(num, BTN_SMALL);
		rectTransform.anchoredPosition = new Vector2(0f, 28f);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = GetRoundedSprite();
		image.type = Image.Type.Sliced;
		image.color = new Color(0.05f, 0.05f, 0.06f, 0.55f);
		image.raycastTarget = true;
		built.Add(gameObject);
		for (int i = 0; i < 9; i++)
		{
			KeySpec keySpec = new KeySpec
			{
				bindId = KeyBindHelper.ToolboxSlot(i),
				label = (i + 1).ToString(),
				tapOnly = true
			};
			MakeButton(rectTransform, keySpec, i, 0, BTN_SMALL);
		}
	}

	private void BuildTopRow()
	{
		RectTransform rectTransform = MakeGroup("TopRow", new Vector2(1f, 1f), new Vector2(-28f, -28f), 5, 1, BTN_SMALL, GAP);
		for (int i = 9; i < Specs.Length; i++)
		{
			MakeButton(rectTransform, Specs[i], i - 9, 0, BTN_SMALL);
		}
	}

	private void BuildToggle()
	{
		GameObject gameObject = new GameObject("Toggle");
		gameObject.transform.SetParent(safeRoot, worldPositionStays: false);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(84f, 84f);
		rectTransform.anchoredPosition = new Vector2(28f, -28f);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = GetRoundedSprite();
		image.type = Image.Type.Sliced;
		image.color = new Color(0.1f, 0.1f, 0.12f, 0.75f);
		image.raycastTarget = true;
		MakeLabel(rectTransform, "\u2327", 44f);
		MKeyButton mKeyButton = gameObject.AddComponent<MKeyButton>();
		mKeyButton.Init(this, KeyCode.None, tapOnly: true, null);
		toggleButton = gameObject;
	}

	private RectTransform MakeGroup(string name, Vector2 anchor, Vector2 offset, int cols, int rows, float cell, float gap)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(panelRoot, worldPositionStays: false);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = anchor;
		rectTransform.anchorMax = anchor;
		rectTransform.pivot = new Vector2((anchor.x > 0.5f) ? 1f : 0f, (anchor.y > 0.5f) ? 1f : 0f);
		float num = cols * cell + (cols - 1) * gap;
		float num2 = rows * cell + (rows - 1) * gap;
		rectTransform.sizeDelta = new Vector2(num, num2);
		rectTransform.anchoredPosition = offset;
		Image image = gameObject.AddComponent<Image>();
		image.sprite = GetRoundedSprite();
		image.type = Image.Type.Sliced;
		image.color = new Color(0.05f, 0.05f, 0.06f, 0.5f);
		image.raycastTarget = true;
		built.Add(gameObject);
		return rectTransform;
	}

	private void MakeButton(RectTransform parent, KeySpec spec, int col, int row, float size = BTN)
	{
		GameObject gameObject = new GameObject("Key_" + spec.bindId);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = new Vector2(0f, 0f);
		rectTransform.anchorMax = new Vector2(0f, 0f);
		rectTransform.pivot = new Vector2(0f, 0f);
		rectTransform.sizeDelta = new Vector2(size, size);
		float num = (float)col * (size + GAP);
		float num2 = (float)row * (size + GAP);
		rectTransform.anchoredPosition = new Vector2(num, num2);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = GetRoundedSprite();
		image.type = Image.Type.Sliced;
		image.color = new Color(0.13f, 0.13f, 0.16f, 0.9f);
		image.raycastTarget = true;
		MakeLabel(rectTransform, spec.label, spec.big ? 34f : 26f);
		MKeyButton mKeyButton = gameObject.AddComponent<MKeyButton>();
		mKeyButton.Init(this, KeyCode.None, spec.tapOnly, spec.bindId);
		built.Add(gameObject);
	}

	private void MakeLabel(RectTransform parent, string text, float size)
	{
		GameObject gameObject = new GameObject("Label");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = new Vector2(4f, 2f);
		rectTransform.offsetMax = new Vector2(-4f, -2f);
		TMP_FontAsset tMP_FontAsset = TMP_Settings.defaultFontAsset;
		if (tMP_FontAsset != null)
		{
			TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.font = tMP_FontAsset;
			textMeshProUGUI.text = text;
			textMeshProUGUI.fontSize = size;
			textMeshProUGUI.color = new Color(0.94f, 0.94f, 0.96f, 1f);
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			textMeshProUGUI.enableWordWrapping = false;
			textMeshProUGUI.raycastTarget = false;
		}
		else
		{
			Text text2 = gameObject.AddComponent<Text>();
			text2.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			text2.text = text;
			text2.fontSize = Mathf.RoundToInt(size);
			text2.color = new Color(0.94f, 0.94f, 0.96f, 1f);
			text2.alignment = TextAnchor.MiddleCenter;
			text2.raycastTarget = false;
		}
	}

	internal void OnPressStart()
	{
		activePresses++;
		MInput.SetMouseSuppressed(value: true);
	}

	internal void OnPressEnd()
	{
		activePresses = Mathf.Max(0, activePresses - 1);
		if (activePresses == 0)
		{
			MInput.SetMouseSuppressed(value: false);
		}
	}

	internal void TogglePanel()
	{
		visible = !visible;
		if (panelGroup != null)
		{
			panelGroup.alpha = (visible ? 0.92f : 0f);
			panelGroup.blocksRaycasts = visible;
		}
		for (int i = 0; i < built.Count; i++)
		{
			if (built[i] != null)
			{
				built[i].SetActive(visible);
			}
		}
		if (toggleButton != null)
		{
			toggleButton.SetActive(value: true);
			MKeyButton component = toggleButton.GetComponent<MKeyButton>();
			if (component != null)
			{
				component.SetToggleState(visible);
			}
		}
		MInput.ReleaseAllVirtual();
	}

	private void Update()
	{
		ApplySafeArea();
		if (panelGroup == null)
		{
			return;
		}
		bool flag = ShouldHide();
		bool flag2 = visible && !flag;
		if (panelGroup.blocksRaycasts != flag2)
		{
			panelGroup.alpha = (flag2 ? 0.92f : 0f);
			panelGroup.blocksRaycasts = flag2;
		}
	}

	private bool ShouldHide()
	{
		if (KeyBindHelper.IsCapturing)
		{
			return true;
		}
		if (StoreUIManager.IsTextFieldFocused())
		{
			return true;
		}
		return false;
	}

	private void OnApplicationPause(bool pauseStatus)
	{
		if (pauseStatus)
		{
			activePresses = 0;
			MInput.SetMouseSuppressed(value: false);
			MInput.ReleaseAllVirtual();
		}
	}

	internal static Sprite GetRoundedSprite()
	{
		if (roundedSprite != null)
		{
			return roundedSprite;
		}
		int num = 32;
		int num2 = 12;
		Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: false);
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		Color[] array = new Color[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num3 = DistanceToRoundedEdge(i + 0.5f, j + 0.5f, num, num2);
				float a = Mathf.Clamp01(0.5f - num3);
				array[j * num + i] = new Color(1f, 1f, 1f, a);
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		roundedSprite = Sprite.Create(texture2D, new Rect(0f, 0f, num, num), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(num2, num2, num2, num2));
		roundedSprite.name = "MRounded";
		return roundedSprite;
	}

	private static float DistanceToRoundedEdge(float x, float y, float size, float radius)
	{
		float num = radius;
		float num2 = size - radius;
		float num3 = Mathf.Clamp(x, num, num2);
		float num4 = Mathf.Clamp(y, num, num2);
		float num5 = x - num3;
		float num6 = y - num4;
		float num7 = Mathf.Sqrt(num5 * num5 + num6 * num6);
		return num7 - radius;
	}
}
