using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 把「操作提示」开关做成常驻按钮。
///
/// 原来这块面板只有两个入口：<c>control_hints</c> 热键（O）和单指双击。触屏上没有键盘，
/// 双击又是游戏自己的「打开垃圾桶 / 展示柜」交互，两个语义撞在一起 —— 双击任何物件都会
/// 顺手把提示面板切一次。所以双击手势在 <see cref="MGestureDriver"/> 里已经去掉，改由这个
/// 常驻按钮负责开关。
///
/// 按钮本身不是新建的：场景里 <c>CanvasScreenLayer2/_ControlOverLay/CloseOverlayButton</c>
/// 早就存在，已经绑好 <c>StoreUIManager.ToggleControlHintOverlay</c>，也已经挂好
/// <c>ButtonTextColor</c> 与 <c>Image</c> 三态图。它之所以「只在提示面板打开时可见」，
/// 纯粹是因为父节点 <c>_ControlOverLay</c> 的 active 被整个开关。所以这里做的事是：
/// 把它克隆一份挂到 <c>CanvasScreenLayer2</c> 下面（脱离那个开关），把原件藏起来避免重复，
/// 再把克隆件贴到右下角、纳入 <see cref="MSafeArea"/> 的安全区修正。
/// </summary>
[DefaultExecutionOrder(31650)]
public class MHintButton : MonoBehaviour
{
	private const string OverlayPath = "CanvasScreenLayer2/_ControlOverLay";

	private const string SourceName = "CloseOverlayButton";

	private const string CloneName = "MHintToggleButton";

	/// <summary>距右下角的安全距离（画布单位，1920x1080 参考分辨率）。</summary>
	private const float EdgeMargin = 24f;

	private static MHintButton instance;

	private Button button;

	private TextMeshProUGUI label;

	private GameObject overlay;

	private bool lastOpen;

	/// <summary>
	/// Build() walks every loaded GameObject looking for the overlay, which is far too expensive
	/// to retry every frame while the current scene has no overlay at all (the main menu, for
	/// example). Retries are therefore spaced out and capped per scene; a scene load resets both.
	/// </summary>
	private int retryFrames;

	private int retriesLeft;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled || instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("MHintButton");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<MHintButton>();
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
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		button = null;
		label = null;
		overlay = null;
		lastOpen = false;
		retryFrames = 0;
		retriesLeft = 300;
		Build();
	}

	private void LateUpdate()
	{
		if (button == null)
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
		if (overlay == null)
		{
			return;
		}
		bool flag = overlay.activeSelf;
		if (flag != lastOpen)
		{
			lastOpen = flag;
			ApplyLabel(flag);
		}
	}

	private void Build()
	{
		if (button != null)
		{
			return;
		}
		Transform transform = FindByPath(OverlayPath);
		if (transform == null)
		{
			return;
		}
		overlay = transform.gameObject;
		Transform transform2 = transform.Find(SourceName);
		if (transform2 == null)
		{
			return;
		}
		Transform transform3 = transform.parent;
		if (transform3 == null)
		{
			return;
		}
		Transform transform4 = transform3.Find(CloneName);
		if (transform4 == null)
		{
			GameObject gameObject = Object.Instantiate(transform2.gameObject, transform3);
			gameObject.name = CloneName;
			transform4 = gameObject.transform;
		}
		transform4.gameObject.SetActive(value: true);
		// 原件留在面板里只会和常驻件叠在同一个位置，直接藏掉。
		transform2.gameObject.SetActive(value: false);
		RectTransform rectTransform = transform4 as RectTransform;
		if (rectTransform != null)
		{
			rectTransform.anchorMin = new Vector2(1f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 0f);
			rectTransform.pivot = new Vector2(1f, 0f);
			rectTransform.anchoredPosition = new Vector2(-EdgeMargin, EdgeMargin);
			rectTransform.SetAsLastSibling();
			MSafeArea.Track(rectTransform);
		}
		button = transform4.GetComponent<Button>();
		label = transform4.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
		ApplyFont();
		lastOpen = overlay.activeSelf;
		ApplyLabel(lastOpen);
	}

	/// <summary>
	/// True when the given screen point lands on the permanent hint toggle.
	///
	/// The gesture driver asks this at touch-down: holding this button is the player
	/// pressing it, and a long press on top of that would also open a context menu
	/// behind the button.
	/// </summary>
	public static bool HitTest(Vector2 screenPoint)
	{
		if (instance == null || instance.button == null)
		{
			return false;
		}
		RectTransform rect = instance.button.transform as RectTransform;
		if (rect == null || !rect.gameObject.activeInHierarchy)
		{
			return false;
		}
		Canvas canvas = rect.GetComponentInParent<Canvas>();
		Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
			? canvas.worldCamera
			: null;
		return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, camera);
	}

	private void ApplyLabel(bool open)
	{
		if (label == null)
		{
			return;
		}
		label.text = open
			? (IsChinese() ? "关闭提示" : "Hide controls")
			: (IsChinese() ? "操作提示" : "Controls");
	}

	/// <summary>
	/// 克隆件沿用原件的字体（TMPLocalizer 会把中文落到 WDXLLubrifontSC 那个像素字体，
	/// 图集里没几个汉字）。这里走 FontLoader 的 Noto_Sans 角色，和提示面板正文一致。
	/// </summary>
	private void ApplyFont()
	{
		if (label == null)
		{
			return;
		}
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
		FontLoader loader = FontLoader.Instance;
		if (loader == null)
		{
			return;
		}
		Locale locale = LocalizationSettings.SelectedLocale;
		if (locale == null)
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
