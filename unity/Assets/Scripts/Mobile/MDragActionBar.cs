using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 拖拽物品时出现的操作条：左转 / 右转 / 翻转 / 复位。
///
/// 这四个动作原来只能靠双指手势做（拖拽中双指左右滑 = 旋转，双指轻点 = 翻转，三指轻点 = 复位），
/// 而拖拽本身已经占住了一根手指 —— 等于每次转个物品都要双手配合，落点还不好控。触屏上这个
/// 交互比鼠标右键差得远，所以这里给拖拽状态配一排常显按钮：一根手指按住物品，另一根手指点按钮，
/// 点一下转一格，和 PC 上按 E/Q/F/R 是同一套按键注入（<see cref="MInput.TapVirtual"/>），
/// 走的是 <c>ItemMouseDragHandler.OnEventPress</c> 里原本就有的那条分支。
///
/// 按钮只在拖拽期间显示：不拖东西时它们是死的，留着只会挡住店铺画面。
/// 拖拽期间 <see cref="MGestureDriver"/> 会跳过双指轻点=翻转、双指横滑=旋转这两条映射，
/// 免得手指按在按钮上又被手势层当成一次双指轻点，一次点击触发两次翻转。
/// </summary>
[DefaultExecutionOrder(31660)]
public class MDragActionBar : MonoBehaviour
{
	private const string OverlayPath = "CanvasScreenLayer2/_ControlOverLay";

	private const string SourceName = "CloseOverlayButton";

	private const string BarName = "MDragActionBar";

	private const float ButtonWidth = 120f;

	private const float ButtonGap = 8f;

	private const float EdgeMargin = 24f;

	/// <summary>操作条出现时置位，手势层据此让出双指的翻转与旋转。</summary>
	public static bool Visible { get; private set; }

	/// <summary>
	/// 仅本地排查用：置位后操作条无条件常显，好让截图里能看到它的排版。
	/// 正常游玩永远是 false，由 <see cref="LateUpdate"/> 按拖拽状态驱动。
	/// </summary>
	internal static bool ForceVisible;

	private static MDragActionBar instance;

	private static readonly string[] Captions = { "左转", "右转", "翻转", "复位" };

	private static readonly string[] CaptionsEn = { "Rotate L", "Rotate R", "Flip", "Reset" };

	private readonly Button[] buttons = new Button[4];

	private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[4];

	private GameObject overlay;

	private int retryFrames;

	private int retriesLeft;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled || instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MDragActionBar");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MDragActionBar>();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
		retriesLeft = 300;
		Build();
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		Visible = false;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		for (int i = 0; i < buttons.Length; i++)
		{
			buttons[i] = null;
			labels[i] = null;
		}
		overlay = null;
		Visible = false;
		retryFrames = 0;
		retriesLeft = 300;
		Build();
	}

	private void LateUpdate()
	{
		if (buttons[0] == null)
		{
			if (retriesLeft <= 0)
			{
				return;
			}
			if (++retryFrames < 30)
			{
				return;
			}
			retryFrames = 0;
			retriesLeft--;
			Build();
			return;
		}
		bool dragging = ForceVisible || (ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem);
		if (dragging == Visible)
		{
			return;
		}
		Visible = dragging;
		for (int i = 0; i < buttons.Length; i++)
		{
			if (buttons[i] != null)
			{
				buttons[i].gameObject.SetActive(dragging);
			}
		}
	}

	private void Build()
	{
		if (buttons[0] != null)
		{
			return;
		}
		Transform transform = FindByPath(OverlayPath);
		if (transform == null)
		{
			return;
		}
		overlay = transform.gameObject;
		Transform template = transform.Find(SourceName);
		if (template == null)
		{
			return;
		}
		Transform parent = transform.parent;
		if (parent == null)
		{
			return;
		}
		// 模板本身留在面板里（MHintButton 也是从它克隆的），这里只读不藏。
		for (int i = 0; i < buttons.Length; i++)
		{
			string name = BarName + i;
			Transform child = parent.Find(name);
			if (child == null)
			{
				GameObject clone = Object.Instantiate(template.gameObject, parent);
				clone.name = name;
				child = clone.transform;
			}
			child.gameObject.SetActive(value: false);
			RectTransform rect = child as RectTransform;
			if (rect != null)
			{
				rect.anchorMin = new Vector2(1f, 0f);
				rect.anchorMax = new Vector2(1f, 0f);
				rect.pivot = new Vector2(1f, 0f);
				rect.sizeDelta = new Vector2(ButtonWidth, rect.sizeDelta.y);
				// 从右往左排：最右是「复位」，最左是「左转」，顺序和 PC 上的 Q/E/F/R 一致。
				rect.anchoredPosition = new Vector2(
					-(EdgeMargin + (buttons.Length - 1 - i) * (ButtonWidth + ButtonGap)),
					EdgeMargin + rect.sizeDelta.y + 12f);
				rect.SetAsLastSibling();
				MSafeArea.Track(rect);
			}
			buttons[i] = child.GetComponent<Button>();
			labels[i] = child.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
			Bind(i, buttons[i], labels[i]);
		}
	}

	/// <summary>
	/// True when the given screen point lands on one of the drag bar buttons.
	///
	/// The gesture driver asks this at touch-down so that a finger resting on a button is
	/// not also read as a long press: pressing "rotate" and getting a context menu behind
	/// the bar would be worse than no shortcut at all.
	/// </summary>
	public static bool HitTest(Vector2 screenPoint)
	{
		if (instance == null || !Visible)
		{
			return false;
		}
		for (int i = 0; i < instance.buttons.Length; i++)
		{
			Button button = instance.buttons[i];
			if (button == null || !button.gameObject.activeInHierarchy)
			{
				continue;
			}
			RectTransform rect = button.transform as RectTransform;
			if (rect == null)
			{
				continue;
			}
			Canvas canvas = rect.GetComponentInParent<Canvas>();
			Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
				? canvas.worldCamera
				: null;
			if (RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, camera))
			{
				return true;
			}
		}
		return false;
	}

	private void Bind(int index, Button button, TextMeshProUGUI label)
	{
		if (button == null)
		{
			return;
		}
		// 模板原件是「关闭提示」按钮，它的 onClick 里有一条序列化的持久化调用
		// （StoreUIManager.ToggleControlHintOverlay）。UnityEvent.RemoveAllListeners()
		// 只清运行时 AddListener 进来的监听器，m_PersistentCalls 里的那条清不掉 ——
		// 于是点一次「左转」会同时转物品和切提示面板。整个换掉事件对象才能把它摘干净。
		// 模板原件是「关闭提示」按钮，它的 onClick 里有一条序列化的持久化调用
		// （StoreUIManager.ToggleControlHintOverlay）。UnityEvent.RemoveAllListeners()
		// 只清运行时 AddListener 进来的监听器，m_PersistentCalls 里那条清不掉 ——
		// 于是点一次「左转」会同时转物品和切提示面板。整个换掉事件对象才能把它摘干净。
		button.onClick = new Button.ButtonClickedEvent();
		int captured = index;
		button.onClick.AddListener(delegate
		{
			Tap(captured);
		});
		if (label == null)
		{
			return;
		}
		SuppressSwappers(label);
		ApplyFont(label);
		label.text = IsChinese() ? Captions[index] : CaptionsEn[index];
	}

	private static void Tap(int index)
	{
		switch (index)
		{
		case 0:
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.ROTATE_CCW));
			break;
		case 1:
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.ROTATE_CW));
			break;
		case 2:
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.FLIP_ITEM));
			break;
		case 3:
			MInput.TapVirtual(KeyBindHelper.Get(KeyBindHelper.RESET_ORIENTATION));
			break;
		}
	}

	/// <summary>
	/// 模板的 Text 上挂着 LocalizeStringEvent，指向 Hint 表里「Close Overlay」那一条。
	/// 克隆件一旦 SetActive(true) 就会 OnEnable 把文案刷回表里的中文，所以必须连它一起停掉，
	/// 否则四个按钮全显示成「关闭提示」。
	/// </summary>
	private static void SuppressSwappers(TextMeshProUGUI label)
	{
		LocalizeStringEvent localize = label.GetComponent<LocalizeStringEvent>();
		if (localize != null && localize.enabled)
		{
			localize.enabled = false;
		}
		TMPLocalizer localizer = label.GetComponent<TMPLocalizer>();
		if (localizer != null && localizer.enabled)
		{
			localizer.enabled = false;
		}
		ScriptFontSwap swap = label.GetComponent<ScriptFontSwap>();
		if (swap != null && swap.enabled)
		{
			swap.enabled = false;
		}
	}

	private static void ApplyFont(TextMeshProUGUI label)
	{
		FontLoader loader = FontLoader.Instance;
		Locale locale = LocalizationSettings.SelectedLocale;
		if (loader == null || locale == null)
		{
			return;
		}
		TMP_FontAsset font = loader.GetFontByRole(FontLoader.FontRole.Noto_Sans, locale);
		if (font != null && label.font != font)
		{
			label.font = font;
		}
	}

	private static bool IsChinese()
	{
		Locale locale = LocalizationSettings.SelectedLocale;
		if (locale != null)
		{
			string code = locale.Identifier.Code;
			if (!string.IsNullOrEmpty(code))
			{
				return code.StartsWith("zh", System.StringComparison.OrdinalIgnoreCase);
			}
		}
		SystemLanguage language = Application.systemLanguage;
		return language == SystemLanguage.Chinese ||
		       language == SystemLanguage.ChineseSimplified ||
		       language == SystemLanguage.ChineseTraditional;
	}

	private static Transform FindByPath(string path)
	{
		string[] array = path.Split('/');
		GameObject[] array2 = Resources.FindObjectsOfTypeAll<GameObject>();
		foreach (GameObject gameObject in array2)
		{
			if (gameObject.name != array[0] || gameObject.transform.parent != null || !gameObject.scene.IsValid())
			{
				continue;
			}
			Transform transform = gameObject.transform;
			bool flag = true;
			for (int i = 1; i < array.Length; i++)
			{
				transform = transform.Find(array[i]);
				if (transform == null)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return transform;
			}
		}
		return null;
	}
}
