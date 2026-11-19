using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

/// <summary>
/// 把教程提示面板（<c>_ControlOverLay/Shortcut</c>）与 <c>KeyHint</c> 的 PC 键位文案换成触摸手势。
///
/// 场景里这些文本都挂着 LocalizeStringEvent，指向 Hint 表（guid 214c9de5fc65f374b9b1554f71b1db55），
/// 运行时直接改 m_text 会被表驱动覆盖回 PC 键位，所以这里先把 LocalizeStringEvent 关掉再写文案。
///
/// 行结构（InventoryScene.unity 里 Shortcut 的子节点）：
///   Row → Button[Text (TMP) 键位] + Text (TMP) "+" + Button(1)[Text (TMP) 第二键位]
///   VerticalLayout → 8 条说明文本，顺序与 8 行一一对应
/// 触摸版一行只有一个手势，所以关掉「+」和第二个键位格。
///
/// 只在触摸平台安装，桌面构建完全不碰这套 UI。
/// </summary>
public class MTouchHintText : MonoBehaviour
{
	private const string OverlayPath = "CanvasScreenLayer2/_ControlOverLay";
	private const string ShortcutName = "Shortcut";
	private const string KeyHintName = "KeyHint";
	private const string LabelName = "Text (TMP)";
	private const string DescriptionGroup = "VerticalLayout";

	/// <summary>
	/// 手势格宽度（画布单位）。说明列左边缘落在 Shortcut 局部 x≈293，
	/// 行的左边缘最靠右的一条在 x≈57，所以 200 宽的手势格右边缘最多到 257，留得下 36 单位空隙。
	/// </summary>
	private const float GestureChipWidth = 200f;

	/// <summary>手势格左右内边距（格内局部单位），文本区按四边拉伸减掉它。</summary>
	private const float ChipLabelPadding = 8f;

	/// <summary>
	/// 手势格文本的字号。
	///
	/// 实测标定：局部 6.9 号渲染出来约 14 像素（截图量），右侧说明列局部 20 号约 20 像素。
	/// 手势格所在行的祖先带 2 倍缩放，所以局部 10 号 ≈ 20 像素，正好与说明列齐平。
	/// 手势名最长 5 个字（拖拽双指滑），10 号下约 50 局部单位，文本区 76 装得下。
	/// </summary>
	private const float ChipFontSize = 10f;

	/// <summary>标题宽度，够放「触屏操作」四个字。</summary>
	private const float TitleWidth = 260f;

	/// <summary>标题/手势格距行或面板左边缘的留白。</summary>
	private const float LeftPadding = 16f;

	/// <summary>autosize 的下限，再小就看不清了。</summary>
	private const float MinFontSize = 9f;

	/// <summary>
	/// 每个标签首次见到时的字号，作为 autosize 的上限。
	/// autosize 会把 fontSize 压到能放下的最小值，之后再读 fontSize 就拿不回原值了。
	/// </summary>
	private static readonly Dictionary<TextMeshProUGUI, float> AuthoredFontSizes =
		new Dictionary<TextMeshProUGUI, float>();

	/// <summary>用定字号、不参与 autosize 的标签（手势格）。</summary>
	private static readonly HashSet<TextMeshProUGUI> FixedSizeLabels =
		new HashSet<TextMeshProUGUI>();

	private static readonly string[] RowNames =
	{
		"TransferInv",
		"TransferDisplay",
		"TransferCounter",
		"RotateCounter",
		"RotateClock",
		"Flip",
		"CloseUI",
		"SkipDialogue"
	};

	private static readonly string[] ZhGesture =
	{
		"单指拖动",
		"单指双击",
		"单指长按",
		"双指拖动",
		"拖拽点按钮",
		"拖拽双指长按",
		"拖拽三指轻点",
		"三指轻点"
	};

	private static readonly string[] EnGesture =
	{
		"Drag",
		"Double tap",
		"Long press",
		"Two-finger drag",
		"Drag + button",
		"Drag + 2-hold",
		"Drag + 3-tap",
		"Three-finger tap"
	};

	private static readonly string[] ZhDescription =
	{
		"移动物品",
		"使用 / 打开",
		"右键菜单",
		"滑动列表",
		"旋转 / 翻转",
		"一键送背包",
		"重置朝向",
		"关闭界面 / 主菜单"
	};

	private static readonly string[] EnDescription =
	{
		"Move item",
		"Use / open",
		"Context menu",
		"Scroll list",
		"Rotate / flip",
		"Quick transfer",
		"Reset rotation",
		"Close UI / Menu"
	};

	private static MTouchHintText instance;

	private string lastLocaleCode;

	private int pollCountdown;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!MDisplay.TouchUIEnabled || instance != null)
		{
			return;
		}
		GameObject host = new GameObject("MTouchHintText");
		Object.DontDestroyOnLoad(host);
		instance = host.AddComponent<MTouchHintText>();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
		Apply();
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Apply();
	}

	/// <summary>
	/// 语言在设置里改完之后，表会把被我们关掉的 LocalizeStringEvent 之外的文本刷成新语言，
	/// 这里每 30 帧比一次 locale code，变了就重写自己的文案（不订阅事件，避开退出播放时的空引用）。
	/// </summary>
	private void LateUpdate()
	{
		if (--pollCountdown > 0)
		{
			return;
		}
		pollCountdown = 30;
		string code = CurrentLocaleCode();
		if (!string.Equals(code, lastLocaleCode, System.StringComparison.OrdinalIgnoreCase))
		{
			Apply();
		}
	}

	private void Apply()
	{
		Transform overlay = FindByPath(OverlayPath);
		if (overlay == null)
		{
			return;
		}

		lastLocaleCode = CurrentLocaleCode();
		bool zh = IsChinese(lastLocaleCode);
		ApplyShortcut(overlay, zh);
		ApplyKeyHint(overlay, zh);
	}

	private void ApplyShortcut(Transform overlay, bool zh)
	{
		Transform shortcut = overlay.Find(ShortcutName);
		if (shortcut == null)
		{
			return;
		}

		Transform title = shortcut.Find(LabelName);
		if (title != null)
		{
			LayoutTitle(title);
			SetText(title, zh ? "触屏操作" : "Touch Controls");
		}

		string[] gestures = zh ? ZhGesture : EnGesture;
		string[] descriptions = zh ? ZhDescription : EnDescription;

		for (int i = 0; i < RowNames.Length && i < gestures.Length; i++)
		{
			Transform row = shortcut.Find(RowNames[i]);
			if (row == null || row.childCount == 0)
			{
				continue;
			}

			Transform chip = row.GetChild(0);
			LayoutRowChip(chip, row);
			SetText(chip, gestures[i]);

			// 触摸手势只有一个动作，把「+」和第二个键位格关掉。
			for (int child = 1; child < row.childCount; child++)
			{
				GameObject extra = row.GetChild(child).gameObject;
				if (extra.activeSelf)
				{
					extra.SetActive(false);
				}
			}
		}

		Transform descriptionsRoot = shortcut.Find(DescriptionGroup);
		if (descriptionsRoot == null)
		{
			return;
		}
		for (int i = 0; i < descriptionsRoot.childCount && i < descriptions.Length; i++)
		{
			SetText(descriptionsRoot.GetChild(i), descriptions[i]);
		}
	}

	private void ApplyKeyHint(Transform overlay, bool zh)
	{
		Transform keyHint = overlay.Find(KeyHintName);
		if (keyHint == null)
		{
			return;
		}
		Transform label = keyHint.Find(LabelName);
		if (label == null)
		{
			label = keyHint.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true)?.transform;
		}
		if (label == null)
		{
			return;
		}
		SetText(label, zh
			? "右下角按钮开关本提示"
			: "Bottom-right button toggles this hint");
	}

	/// <summary>
	/// 手势格重新摆位：先把整行推到面板左边缘，再把格子固定宽度从左往右排。
	///
	/// 原来的键位格是按 CTRL/SHIFT/CTRL+SHIFT 三种长度各自居中排的，八行的行节点本身
	/// 横向位置就不同（屏幕 x 从 48 到 106 不等），只改格子宽度会让左边缘继续参差。
	/// 所以先把行锚到面板左边缘（纵向完全不动），格子再按 LeftPadding 起排。
	///
	/// 格子原宽度 32~96 是按 4 个拉丁字母定的，中文手势名更长，直接放宽会同时向两边长；
	/// 这里把 x 锚点挪到行左边缘、pivot 保持原样，anchoredPosition.x 按 pivot 补回左留白。
	/// </summary>
	private static void LayoutRowChip(Transform chip, Transform row)
	{
		AlignRowToLeft(row);
		SetLeftAnchoredWidth(chip, GestureChipWidth, LeftPadding);
		NormalizeChipLabel(chip, GestureChipWidth);
	}

	/// <summary>
	/// 把手势格的文本区整理成「铺满所在按钮、左右留内边距」。
	///
	/// 原版键位格是给 CTRL/SHIFT 这种 4 字母定的：文本区只有 94 宽，换成中文手势名后
	/// autosize 只能缩到 6.9 号，比右侧说明列的 20 号小一大截。
	///
	/// 这里不用写死宽度 —— 祖先里有 2 倍缩放的层级，写死 sizeDelta 会被放大成两倍宽度溢出屏幕。
	/// 改成四边拉伸锚点（offsetMin/offsetMax 各留 ChipLabelPadding），宽度就自动跟着按钮走。
	/// </summary>
	private static void NormalizeChipLabel(Transform chip, float chipWidth)
	{
		TextMeshProUGUI label = chip.GetComponent<TextMeshProUGUI>();
		if (label == null)
		{
			label = chip.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
		}
		if (label == null)
		{
			return;
		}

		RectTransform rect = label.rectTransform;
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.offsetMin = new Vector2(ChipLabelPadding, 0f);
		rect.offsetMax = new Vector2(-ChipLabelPadding, 0f);

		// 手势名最长 5 个字（拖拽双指滑），格子宽度固定，用定字号而不是 autosize：
		// autosize 会把上次算出的 6.8 一路留着，改 fontSizeMax 也不会重排。
		FixedSizeLabels.Add(label);
		if (label.enableAutoSizing)
		{
			label.enableAutoSizing = false;
		}
		ApplyFixedFontSize(label, rect);
	}

	/// <summary>
	/// 按文本区宽度定字号：先试 ChipFontSize，放不下再按比例降，不低于 MinFontSize。
	///
	/// preferredWidth 是按当前 fontSize 算的，所以先把字号顶到目标值再读，
	/// 否则读到的是上一次残留的小字号宽度，反推出来的值没有意义。
	/// </summary>
	private static void ApplyFixedFontSize(TextMeshProUGUI label, RectTransform rect)
	{
		if (!Mathf.Approximately(label.fontSize, ChipFontSize))
		{
			label.fontSize = ChipFontSize;
		}

		float width = rect.rect.width;
		if (width <= 1f)
		{
			return;
		}

		float preferred = label.preferredWidth;
		if (preferred <= width)
		{
			return;
		}

		float size = Mathf.Max(MinFontSize, ChipFontSize * width / preferred);
		if (!Mathf.Approximately(label.fontSize, size))
		{
			label.fontSize = size;
		}
	}

	/// <summary>
	/// 把行节点的左边缘压到父节点（Shortcut 面板）左边缘，纵向与高度保持不变。
	///
	/// 行原本可能用横向拉伸锚点，直接把 anchorMin.x/anchorMax.x 置 0 会让 sizeDelta.x
	/// 变成「宽度 - 父宽」的负数，所以先取当前 rect.width 再回写。
	/// </summary>
	private static void AlignRowToLeft(Transform row)
	{
		RectTransform rect = row as RectTransform;
		if (rect == null)
		{
			rect = row.GetComponent<RectTransform>();
		}
		if (rect == null)
		{
			return;
		}

		float width = rect.rect.width;
		rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
		rect.anchorMax = new Vector2(0f, rect.anchorMax.y);
		Vector2 size = rect.sizeDelta;
		if (!Mathf.Approximately(size.x, width))
		{
			size.x = width;
			rect.sizeDelta = size;
		}

		Vector2 position = rect.anchoredPosition;
		float targetX = width * rect.pivot.x;
		if (!Mathf.Approximately(position.x, targetX))
		{
			position.x = targetX;
			rect.anchoredPosition = position;
		}
	}

	/// <summary>标题同样锚到面板左边缘，宽度放到够写「触屏操作」。</summary>
	private static void LayoutTitle(Transform title)
	{
		SetLeftAnchoredWidth(title, TitleWidth, LeftPadding);
	}

	private static void SetLeftAnchoredWidth(Transform target, float width, float leftPadding)
	{
		RectTransform rect = target as RectTransform;
		if (rect == null)
		{
			rect = target.GetComponent<RectTransform>();
		}
		if (rect == null)
		{
			return;
		}
		rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
		rect.anchorMax = new Vector2(0f, rect.anchorMax.y);

		// sizeDelta 是未缩放尺寸：标题与部分键位格带着 localScale 2，写进去之前要先除掉，
		// 否则实际渲染宽度会翻倍，格子又从左边溢出面板。
		float scaleX = Mathf.Approximately(rect.localScale.x, 0f) ? 1f : rect.localScale.x;
		Vector2 size = rect.sizeDelta;
		float wantedSize = width / scaleX;
		if (!Mathf.Approximately(size.x, wantedSize))
		{
			size.x = wantedSize;
			rect.sizeDelta = size;
		}

		// 位置按渲染后的宽度算，pivot 居中时就是左留白加半个宽度，与 localScale 无关。
		Vector2 position = rect.anchoredPosition;
		float targetX = leftPadding + width * rect.pivot.x;
		if (!Mathf.Approximately(position.x, targetX))
		{
			position.x = targetX;
			rect.anchoredPosition = position;
		}
	}

	/// <summary>
	/// 写 TMP 文本。节点上如果挂着 LocalizeStringEvent，先关掉，否则切语言时会被表覆盖回 PC 键位。
	/// 传入的可能是按钮本体，文本在子节点上，所以两条路都试。
	///
	/// 字体也要换：这八行的原字体是 NotoSans-Medium SDF，只有拉丁字形，写中文会全被替换成空格
	/// （日志里就是一片 "The character with Unicode value \u5355 was not found"）。
	/// 走 FontLoader 的按语言字体，中文落到 NotoSansSC，它是 Dynamic 图集，缺字会在运行时补。
	///
	/// 另外打开 autosize：原来这些标签是按 4 个拉丁字母（CTRL/SHIFT）定的宽度，
	/// 中文手势名更长，不缩字号就会被格子的 RectMask 裁掉两端。
	/// </summary>
	private static void SetText(Transform target, string text)
	{
		TextMeshProUGUI label = target.GetComponent<TextMeshProUGUI>();
		if (label == null)
		{
			label = target.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
		}
		if (label == null)
		{
			return;
		}

		LocalizeStringEvent localizer = label.GetComponent<LocalizeStringEvent>();
		if (localizer != null && localizer.enabled)
		{
			localizer.enabled = false;
		}

		SuppressFontSwappers(label);
		ApplyLocaleFont(label);
		ApplyAutosize(label);

		if (label.text != text)
		{
			label.text = text;
		}

		// 手势格用定字号：字号要按新文案的实际宽度反推，写文本之前算出来的是旧文案的宽度。
		if (FixedSizeLabels.Contains(label))
		{
			ApplyFixedFontSize(label, label.rectTransform);
		}
	}

	/// <summary>
	/// 关掉会把字体改回去的两个组件。
	///
	/// 标题节点上挂着 TMPLocalizer（fontRole = Lubrifont），它在 OnEnable 与每次切语言时都会
	/// 把字体设成 GetFontByRole(Lubrifont)，中文落到 WDXLLubrifontSC —— 那是像素装饰字体，
	/// SDF 图集里只烘焙了极少量字形，写「触屏操作」只剩一个「作」能画出来。
	/// ScriptFontSwap 同理，会在 locale 变化时重算字体。
	/// 这两个组件对提示面板没有用处，直接停掉，字体由本类自己决定。
	/// </summary>
	private static void SuppressFontSwappers(TextMeshProUGUI label)
	{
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

	/// <summary>
	/// 让标签在固定宽度里自动缩字号。关掉换行，因为这些都是单行标签，
	/// 换行会把行高撑出格子。
	///
	/// 上限取「首次见到该标签时的字号」，不是当前字号：autosize 一旦把 fontSize 压到 6.9，
	/// 再拿它当上限就永远回不去了（第一次 Apply 之后每帧都是小字）。
	/// </summary>
	private static void ApplyAutosize(TextMeshProUGUI label)
	{
		// 手势格走定字号（NormalizeChipLabel 已设好），不要再被 autosize 压回去。
		if (FixedSizeLabels.Contains(label))
		{
			return;
		}
		if (label.enableWordWrapping)
		{
			label.enableWordWrapping = false;
		}
		if (!label.enableAutoSizing)
		{
			label.enableAutoSizing = true;
		}
		if (label.fontSizeMin > MinFontSize)
		{
			label.fontSizeMin = MinFontSize;
		}

		float max;
		if (!AuthoredFontSizes.TryGetValue(label, out max))
		{
			max = label.fontSize;
			if (max <= MinFontSize)
			{
				max = 20f;
			}
			AuthoredFontSizes[label] = max;
		}
		if (!Mathf.Approximately(label.fontSizeMax, max))
		{
			label.fontSizeMax = max;
		}
	}

	/// <summary>
	/// 换成能画当前文案的字体。
	///
	/// 走 FontLoader 的 Noto_Sans 角色：中文落到 NotoSansSC（Dynamic 图集，缺字运行时补），
	/// 拉丁语言落到 NotoSans。FontLoader 还没醒（启动早期）时返回 false，下一次 Apply 会补。
	/// </summary>
	private static bool ApplyLocaleFont(TextMeshProUGUI label)
	{
		FontLoader loader = FontLoader.Instance;
		if (loader == null)
		{
			return false;
		}
		Locale locale = LocalizationSettings.SelectedLocale;
		if (locale == null)
		{
			return false;
		}
		TMP_FontAsset font = loader.GetFontByRole(FontLoader.FontRole.Noto_Sans, locale);
		if (font == null)
		{
			return false;
		}
		if (label.font != font)
		{
			label.font = font;
		}
		return true;
	}

	private static string CurrentLocaleCode()
	{
		Locale locale = LocalizationSettings.SelectedLocale;
		if (locale == null)
		{
			return string.Empty;
		}
		string code = locale.Identifier.Code;
		return code ?? string.Empty;
	}

	private static bool IsChinese(string code)
	{
		if (!string.IsNullOrEmpty(code))
		{
			return code.StartsWith("zh", System.StringComparison.OrdinalIgnoreCase);
		}
		SystemLanguage language = Application.systemLanguage;
		return language == SystemLanguage.Chinese ||
		       language == SystemLanguage.ChineseSimplified ||
		       language == SystemLanguage.ChineseTraditional;
	}

	/// <summary>
	/// 按路径找节点，包含未激活的对象：先按名字从场景根对象逐个试，再 transform.Find 逐段下钻。
	/// </summary>
	private static Transform FindByPath(string path)
	{
		string[] segments = path.Split('/');
		GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
		for (int i = 0; i < all.Length; i++)
		{
			GameObject candidate = all[i];
			if (candidate == null || candidate.name != segments[0])
			{
				continue;
			}
			if (candidate.transform.parent != null || !candidate.scene.IsValid())
			{
				continue;
			}
			Transform found = candidate.transform;
			for (int s = 1; s < segments.Length && found != null; s++)
			{
				found = found.Find(segments[s]);
			}
			if (found != null)
			{
				return found;
			}
		}
		return null;
	}
}
