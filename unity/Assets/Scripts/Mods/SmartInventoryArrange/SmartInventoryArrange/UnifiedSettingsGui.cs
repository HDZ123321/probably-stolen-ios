using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmartInventoryArrange;

internal sealed class UnifiedSettingsGui
{
	private bool _diagnosticsCopied;

	private bool _fixedPage;

	private bool _chooseType;

	private bool _resetConfirm;

	private string _search = "";

	private string _typeSearch = "";

	private string _rulePressed = "";

	private float _ruleScroll;

	private float _typeScroll;

	private float _chipScroll;

	private float _chipMax;

	private Rect _chipViewport;

	private Rect _rulePanel;

	private int _ruleScreenWidth;

	private int _ruleScreenHeight;

	private readonly HashSet<string> _removedRows = new HashSet<string>(StringComparer.Ordinal);

	private readonly HashSet<string> _shownTypes = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<(string Key, Rect Rect, Action Click)> _ruleHits = new List<(string, Rect, Action)>();

	private static float _mainScroll;

	private static bool _drawingClip;

	private float _typesBottom;

	private float _listHeight;

	private const string ItemSearchControl = "SIA.ItemSearch";

	private const string CategorySearchControl = "SIA.CategorySearch";

	private Rect _searchField;

	private bool _searchFieldReady;

	private bool _requestSearchFocus;

	private bool _searchWasComposing;

	private bool _imeEscapeConsumed;

	private int _searchControl;

	private IMECompositionMode? _previousIme;

	private string _searchPlaceholder = "";

	private GUIStyle? _searchStyle;

	private static readonly Dictionary<SettingsAction, Rect> _mainBounds = new Dictionary<SettingsAction, Rect>();

	private static readonly Dictionary<string, Rect> _view = new Dictionary<string, Rect>();

	private static float? _panelTop;

	private static int _panelWidth = -1;

	private static int _panelHeight = -1;

	private static float _height = 600f;

	private static string? _displayVersion;

	private static readonly Dictionary<string, Rect> _afterScopeBounds = new Dictionary<string, Rect>(StringComparer.Ordinal);

	private string _afterScopePressed = "";

	private int _afterScopePressWidth;

	private int _afterScopePressHeight;

	private GUIStyle? _child;

	private GUIStyle? _auxCenter;

	private GUIStyle? _experiment;

	internal readonly SettingsHotkeys Model = new SettingsHotkeys();

	private readonly ModConfig _config;

	private readonly ConfigEntry<string> _open;

	private readonly ConfigEntry<string> _arrange;

	private readonly ConfigEntry<string> _undo;

	private GUIStyle? _label;

	private GUIStyle? _button;

	private GUIStyle? _heading;

	private GUIStyle? _title;

	private GUIStyle? _hint;

	private Texture2D? _circle;

	private SettingsAction _pressed;

	private int _consumedShortcutFrame = -1;

	private int _paintedFrame = -1;

	private bool _ownsLeftPress;

	private int _pressWidth;

	private int _pressHeight;

	private int _blockedPointerFrame = -1;

	private int _blockedCancelFrame = -1;

	private string _status = "";

	private string _arrangeStatus = "";

	private bool _lastChinese = Chinese;

	private bool _lastRussian = GameLanguage.Russian;

	private static readonly KeyCode[] Keys = (from k in ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Distinct()
		where SettingsHotkey.Valid(k) || (int)k == 27
		orderby (int)k
		select k).ToArray();

	internal bool FixedPage => _fixedPage;

	internal string Search
	{
		get
		{
			return _search;
		}
		set
		{
			if (_search != value)
			{
				_removedRows.Clear();
			}
			_search = value;
			_ruleScroll = 0f;
		}
	}

	internal float RuleScroll => _ruleScroll;

	internal static float MainScroll => _mainScroll;

	private static float MainScale
	{
		get
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			Rect val = Panel();
			return Math.Max(0.1f, val.width / 570f);
		}
	}

	private float RulesBodyTop => _typesBottom + 18f + 20f + 8f + 28f + 6f;

	private bool OwnsSearchKeyboard
	{
		get
		{
			if (_searchControl != 0)
			{
				return GUIUtility.keyboardControl == _searchControl;
			}
			return false;
		}
	}

	internal static float LayoutHeight => _height;

	private static float ExpandedLayoutHeight => LayoutHeight;

	private static string ModeName => R("保留原位排列", "Keep-in-Place Arrange", "Сортировка с сохранением мест");

	private static string SelectItems => R("选择保留原位的物品 ›", "Choose items to keep in place ›", "Выбрать оставляемые предметы ›");

	private static string OldModeName => R("原\"保留容器和机器排列\"", "Formerly “Keep Containers & Machines”", "Ранее «Сохранять контейнеры и машины»");

	private static string PreserveDescription => R("你指定的物品留在原位", "Your chosen items stay in place", "Выбранные предметы остаются на месте") + (FixedRules.Customized ? R("（已自定义）", " (customized)", " (настроено)") : R("（默认是储藏、机器、电池）", " (storage, machines and batteries by default)", " (по умолчанию: хранилища, машины и батареи)")) + R("，其他物品绕开它们整理。", "; other items are arranged around them.", "; остальные вещи сортируются вокруг них.");

	private static string OrientationHint => R("关闭时会把物品竖放来省空间。枪械除外。", "When off, items are placed upright to save space. Firearms are excluded.", "Если выключено, предметы ставятся вертикально для экономии места. Огнестрельное оружие — исключение.");

	private static string InsertHint => R("把东西拖到已打开容器的任意位置，放不下会自动重排腾出位置。可以撤销。", "Drop items anywhere in an open container. If they do not fit, it rearranges to make room. Can be undone.", "Отпустите предметы в любом месте открытого контейнера. Если места не хватит, вещи перестроятся. Действие можно отменить.");

	private static string AfterInsertHint => R("放入物品后，自动整理放入的地方，不会跨页移动。容器关着也有效。", "After placing items, arranges the receiving area without moving items between pages. Also works with closed containers.", "После помещения предметов сортируется место, куда они попали, без переноса между вкладками. Работает и с закрытыми контейнерами.");

	private static string FixedPlacementHint => R("按住 Alt 松手，物品放在你指定的位置，挡路的东西自动让开。", "Hold Alt when releasing an item to place it at your chosen position; blocking items move aside.", "Удерживайте Alt при отпускании: предмет займёт выбранное место, а мешающие вещи сдвинутся.");

	private static string OrientationCaption => R("物品不旋转，保持原版方向", "Do not rotate items; keep vanilla orientation", "Не вращать предметы: исходная ориентация");

	private static string InsertCaption => T("拖入放不下时自动腾位", "Make room if dropped items don't fit");

	private static string AfterInsertCaption => T("放入后自动整理", "Arrange after putting items in");

	private static string AltCaption => T("按住 Alt 强制放置", "Hold Alt to force placement");

	private static string KeepMenuCaption => R("显示\"保留原位排列\"", "Show “Keep-in-Place Arrange”", "Показывать «Сортировка с сохранением мест»");

	private static string MenuTopCaption => R("模组功能置顶", "Mod options at top", "Пункты мода в начале меню");

	private static bool Chinese => GameLanguage.Chinese;

	private bool PointerOverPanel
	{
		get
		{
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			if (Model.IsOpen && _paintedFrame >= 0 && Time.frameCount - _paintedFrame <= 1)
			{
				Rect val = (_fixedPage ? _rulePanel : Panel());
				return val.Contains(Mouse());
			}
			return false;
		}
	}

	internal bool BlocksPointer
	{
		get
		{
			if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				if (_blockedPointerFrame != Time.frameCount)
				{
					return PointerOverPanel;
				}
				return true;
			}
			return false;
		}
	}

	internal bool BlocksPointerTail
	{
		get
		{
			if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				return _blockedPointerFrame == Time.frameCount;
			}
			return false;
		}
	}

	internal bool BlocksCancel
	{
		get
		{
			if (SmartArrangeMod.Lifecycle.Enabled)
			{
				if (!Model.IsOpen)
				{
					return _blockedCancelFrame == Time.frameCount;
				}
				return true;
			}
			return false;
		}
	}

	private string FooterStatus
	{
		get
		{
			string text = InputRecovery.Hint(SmartInsertFeedback.Now);
			if (text.Length <= 0)
			{
				return _status;
			}
			return text;
		}
	}

	private static IEnumerable<string> CompatibilityLines(CompatDiagnostic d)
	{
		yield return CompatibilityMessages.Summary(d).Current;
		yield return CompatibilityMessages.MemberLine(d);
		yield return CompatibilityMessages.AffectedLine(d.Feature);
		yield return CompatibilityMessages.OwnersLine(d);
	}

	private static float LayoutCompatibility(float y, Func<string, float, float> height, Func<string, float> width)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		foreach (CompatDiagnostic item in StartupCompatibility.Diagnostics.OrderBy((CompatDiagnostic d) => d.Feature))
		{
			_view[$"compat-{item.Feature}"] = new Rect(20f, y, 530f, 24f);
			y += 26f;
			int num = 0;
			foreach (string item2 in CompatibilityLines(item))
			{
				if (item2.Length != 0)
				{
					float num2 = height(item2, 507f);
					_view[$"compat-{item.Feature}-{num++}"] = new Rect(43f, y, 507f, num2);
					y += num2;
				}
			}
			y += 6f;
		}
		float val = Math.Max(width(CompatibilityMessages.CopyLabel.Current), width(CompatibilityMessages.Copied.Current)) + 20f;
		_mainBounds[SettingsAction.CopyDiagnostics] = new Rect(20f, y, Math.Min(530f, val), 24f);
		return y + 24f;
	}

	private void DrawCompatibility()
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		if (!_view.TryGetValue("compatibility-group", out var value))
		{
			return;
		}
		GroupAt(Local(value.x, value.y, value.width, value.height), CompatibilityMessages.Heading.Current, MainScale);
		foreach (CompatDiagnostic item in StartupCompatibility.Diagnostics.OrderBy((CompatDiagnostic d) => d.Feature))
		{
			if (!_view.ContainsKey($"compat-{item.Feature}"))
			{
				continue;
			}
			ViewLabel($"compat-{item.Feature}", CompatibilityMessages.Feature(item.Feature).Current, SettingsVisualStyle.TextColor);
			int num = 0;
			foreach (string item2 in CompatibilityLines(item))
			{
				if (item2.Length > 0)
				{
					Hint($"compat-{item.Feature}-{num++}", item2);
				}
			}
		}
		Control(SettingsAction.CopyDiagnostics, _diagnosticsCopied ? CompatibilityMessages.Copied.Current : CompatibilityMessages.CopyLabel.Current);
	}

	private void CopyDiagnostics()
	{
		GUIUtility.systemCopyBuffer = CompatibilityMessages.CopyText(StartupCompatibility.Diagnostics.OrderBy((CompatDiagnostic d) => d.Feature));
		_diagnosticsCopied = true;
	}

	private static string R(string cn, string en, string ru)
	{
		return FixedRules.L(cn, en, ru);
	}

	internal void OpenFixedPage()
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		Model.Capture = SettingsBinding.None;
		EndSearchInput();
		GUIUtility.keyboardControl = 0;
		_fixedPage = true;
		_search = "";
		_typeSearch = "";
		_ruleScroll = (_typeScroll = (_chipScroll = 0f));
		_chooseType = (_resetConfirm = false);
		_rulePanel = Panel();
		_ruleScreenWidth = Screen.width;
		_ruleScreenHeight = Screen.height;
		_rulePressed = "";
		_removedRows.Clear();
		_shownTypes.Clear();
		GameLanguage.Refresh();
		FixedRules.RefreshCatalog();
		_shownTypes.UnionWith(FixedRules.DefaultTypes);
		_shownTypes.UnionWith(FixedRules.Categories);
	}

	internal void LeaveFixedPage()
	{
		EndSearchInput();
		_fixedPage = false;
		_chooseType = (_resetConfirm = false);
		_rulePressed = "";
		_removedRows.Clear();
		_shownTypes.Clear();
		GUIUtility.keyboardControl = 0;
	}

	internal IReadOnlyList<FixedRules.Item> RuleRows()
	{
		return (from i in FixedRules.Items.Values
			where !i.SystemProtected && !_removedRows.Contains(i.Id)
			where (_search.Length <= 0) ? FixedRules.Overrides.ContainsKey(i.Id) : ((ItemNameResolver.SearchName(i) + " " + i.Id + " " + string.Join(" ", i.Types.Select(FixedRules.TypeName))).IndexOf(_search, StringComparison.CurrentCultureIgnoreCase) >= 0)
			select i).OrderBy<FixedRules.Item, string>(FixedRules.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy<FixedRules.Item, string>((FixedRules.Item i) => i.Id, StringComparer.Ordinal).ToArray();
	}

	private Rect RuleRect(float x, float y, float w, float h)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		float num = _rulePanel.width / 570f;
		return new Rect(_rulePanel.x + x * num, _rulePanel.y + y * num, w * num, h * num);
	}

	private void RuleHit(string key, Rect rect, Action click)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		_ruleHits.Add((key, rect, click));
	}

	private void RuleText(float x, float y, float w, float h, string text, Color color, GUIStyle? style = null)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		FitLabel(RuleRect(x, y, w, h), text, color, style ?? _label);
	}

	private void RuleLink(string key, float x, float y, float w, string text, Action click, bool jump = true)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		Rect val = RuleRect(x, y, w, 24f);
		DrawLink(val, text, active: true, jump, _rulePanel.width / 570f);
		RuleHit(key, val, click);
	}

	private void RuleButton(string key, Rect rect, string text, bool selected, Action click, bool active = true, bool movableChoice = false)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		bool flag = active && rect.Contains(Mouse());
		Frame(rect, (!active) ? SettingsVisualStyle.Disabled : ((flag || (selected && !movableChoice)) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge), (!selected) ? SettingsVisualStyle.Background : (movableChoice ? SettingsVisualStyle.MovableSelected : SettingsVisualStyle.Accent));
		FitLabel(Inset(rect, 10f * (_rulePanel.width / 570f), 0f), text, (!active) ? SettingsVisualStyle.Disabled : ((selected && !movableChoice) ? SettingsVisualStyle.SelectedText : SettingsVisualStyle.TextColor), _auxCenter);
		if (active)
		{
			RuleHit(key, rect, click);
		}
	}

	private void RuleHint(float x, float y, float w, string text)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		foreach (string item in UiLines(text, w))
		{
			Label(RuleRect(x, y + (float)num++ * 18f, w, 18f), item, SettingsVisualStyle.Muted, _heading);
		}
	}

	private void DrawFixedPage()
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0323: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0543: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_040e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0411: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_060a: Unknown result type (might be due to invalid IL or missing references)
		//IL_062b: Unknown result type (might be due to invalid IL or missing references)
		//IL_07af: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0840: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ca4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b80: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bcf: Unknown result type (might be due to invalid IL or missing references)
		//IL_07cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0903: Unknown result type (might be due to invalid IL or missing references)
		//IL_0943: Unknown result type (might be due to invalid IL or missing references)
		//IL_0948: Unknown result type (might be due to invalid IL or missing references)
		//IL_094c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d6b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a26: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_096a: Unknown result type (might be due to invalid IL or missing references)
		//IL_095c: Unknown result type (might be due to invalid IL or missing references)
		//IL_095e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0acb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad0: Unknown result type (might be due to invalid IL or missing references)
		//IL_097c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0975: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a3: Unknown result type (might be due to invalid IL or missing references)
		_ruleHits.Clear();
		_searchFieldReady = false;
		if (_ruleScreenWidth != Screen.width || _ruleScreenHeight != Screen.height)
		{
			_rulePanel = Panel();
			_ruleScreenWidth = Screen.width;
			_ruleScreenHeight = Screen.height;
			_rulePressed = "";
		}
		float scale = _rulePanel.width / 570f;
		float val = Math.Min(600f * scale, (float)Screen.height - _rulePanel.y - 10f);
		_rulePanel = new Rect(_rulePanel.x, _rulePanel.y, _rulePanel.width, Math.Max(120f, val));
		SetVisualFonts(scale, items: true);
		Frame(_rulePanel, SettingsVisualStyle.Edge, SettingsVisualStyle.Background);
		string text = R("‹ 返回设置", "‹ Back to settings", "‹ К настройкам");
		RuleLink("back", 20f, 14f, TextWidth(text, SettingsTextRole.Auxiliary), text, LeaveFixedPage);
		float num = 42f;
		_title.alignment = (TextAnchor)3;
		RuleText(20f, num, 530f, 30f, R("保留原位的物品", "Items kept in place", "Предметы, оставляемые на месте"), SettingsVisualStyle.TextColor, _title);
		_title.alignment = (TextAnchor)4;
		string text2 = R("用\"保留原位排列\"整理时，下面这些东西会留在原位，其他物品绕开它们。", "When using Keep-in-Place Arrange, these items stay in place while other items are arranged around them.", "При сортировке с сохранением мест эти предметы остаются на месте, а остальные размещаются вокруг них.");
		float num2 = num + 30f + 6f;
		RuleHint(20f, num2, 530f, text2);
		float num3 = num2 + (float)UiLines(text2, 530f).Count * 18f + 12f;
		GroupAt(RuleRect(20f, num3, 530f, 20f), R("整类保留", "Categories kept in place", "Оставлять категории"), scale);
		float num4 = 20f;
		float num5 = num3 + 20f + 8f;
		float num6 = num5;
		foreach (string type in _shownTypes.OrderBy((string t) => (Array.IndexOf(FixedRules.DefaultTypes, t) >= 0) ? Array.IndexOf(FixedRules.DefaultTypes, t) : 99).ThenBy(FixedRules.TypeName))
		{
			string text3 = FixedRules.TypeName(type);
			float num7 = Math.Min(530f, TagWidth(text3));
			if (num4 + num7 > 550f)
			{
				num4 = 20f;
				num5 += 28f;
			}
			float num8 = num5 - _chipScroll;
			if (num8 >= num6 && num8 + 24f <= num6 + 80f)
			{
				Rect val2 = RuleRect(num4, num8, num7, 24f);
				DrawTag(val2, text3, FixedRules.Categories.Contains(type), active: true, scale);
				RuleHit("cat:" + type, val2, delegate
				{
					FixedRules.ToggleCategory(type);
				});
			}
			num4 += num7 + 4f;
		}
		string text4 = R("＋ 类别", "+ Category", "+ Категория");
		float num9 = TagWidth(text4, add: true);
		if (num4 + num9 > 550f)
		{
			num4 = 20f;
			num5 += 28f;
		}
		if (num5 - _chipScroll >= num6 && num5 - _chipScroll + 24f <= num6 + 80f)
		{
			Rect val3 = RuleRect(num4, num5 - _chipScroll, num9, 24f);
			DrawTag(val3, text4, selected: false, active: true, scale, dashed: true);
			RuleHit("add", val3, delegate
			{
				EndSearchInput();
				_chooseType = !_chooseType;
				_requestSearchFocus = _chooseType;
				_typeSearch = "";
				_typeScroll = 0f;
			});
		}
		float num10 = num5 + 24f - num6;
		float num11 = Math.Min(80f, num10);
		_chipMax = Math.Max(0f, num10 - num11);
		_chipScroll = Math.Max(0f, Math.Min(_chipScroll, _chipMax));
		_typesBottom = num6 + num11;
		_chipViewport = RuleRect(20f, num6, 530f, num11);
		if (_chipMax > 0f)
		{
			ScrollVisual(new Rect(_rulePanel.x + _rulePanel.width - 4f - 4f, _chipViewport.y, 4f, _chipViewport.height), num10 * scale, _chipScroll * scale);
		}
		IReadOnlyList<FixedRules.Item> readOnlyList = RuleRows();
		GroupAt(RuleRect(20f, _typesBottom + 18f, 530f, 20f), ((_search.Length == 0) ? R("单独设置", "Individual settings", "Отдельные настройки") : R("搜索结果", "Search results", "Результаты поиска")) + " · " + readOnlyList.Count, scale);
		Rect val4 = RuleRect(20f, _typesBottom + 18f + 20f + 8f, 530f, 28f);
		Frame(val4, (val4.Contains(Mouse()) || OwnsSearchKeyboard) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge, SettingsVisualStyle.SearchBackground);
		if (!_chooseType)
		{
			RegisterSearch(val4, R("搜索物品，单独保留或放开…", "Search items to keep in place or allow movement…", "Поиск предметов: оставить на месте или разрешить перемещение…"));
			RuleHit("search", val4, delegate
			{
			});
		}
		float bodyY = RulesBodyTop;
		float num12 = _rulePanel.height / scale - 20f - 24f;
		_listHeight = Math.Max(0f, num12 - bodyY - 22f);
		_ruleScroll = Math.Max(0f, Math.Min(_ruleScroll, (float)readOnlyList.Count * 32f - _listHeight));
		int num13 = (int)Math.Ceiling(_ruleScroll / 32f);
		string text5 = R("保留原位", "In place", "На месте");
		string text6 = R("可移动", "Movable", "Двигать");
		float num14 = TextWidth(text5, SettingsTextRole.Auxiliary) + 20f;
		float num15 = TextWidth(text6, SettingsTextRole.Auxiliary) + 20f;
		float num16 = 530f;
		float num17 = num16 - 8f - num15;
		float num18 = num17 - num14;
		for (int num19 = num13; num19 < readOnlyList.Count; num19++)
		{
			float num20 = bodyY + (float)num19 * 32f - _ruleScroll;
			if (num20 + 32f > bodyY + _listHeight)
			{
				break;
			}
			Rect rect = RuleRect(20f, num20, 530f, 32f);
			if (!_chooseType && rect.Contains(Mouse()))
			{
				Fill(rect, SettingsVisualStyle.RowHover);
			}
			FixedRules.Item item = readOnlyList[num19];
			bool flag = FixedRules.Effective(item);
			float num21 = Math.Min((num18 - 6f - 20f) * 0.62f, TextWidth(FixedRules.Name(item), SettingsTextRole.Child));
			RuleText(20f, num20, num21, 32f, FixedRules.Name(item), SettingsVisualStyle.TextColor, _child);
			float num22 = 20f + num21 + 6f;
			RuleText(num22, num20, Math.Max(0f, num18 - 6f - num22), 32f, (!item.MetadataKnown) ? R("类别待获取", "Category pending", "Категория ещё неизвестна") : ((item.Types.Length == 0) ? R("未分类", "Unclassified", "Без категории") : string.Join(" / ", item.Types.Select(FixedRules.TypeName).Distinct())), SettingsVisualStyle.Muted, _heading);
			if (FixedRules.Overrides.ContainsKey(item.Id))
			{
				Rect rect2 = RuleRect(num16, num20 + 6f, 20f, 20f);
				bool flag2 = rect2.Contains(Mouse());
				if (flag2)
				{
					Fill(rect2, SettingsVisualStyle.RemoveHover);
				}
				Label(rect2, "×", flag2 ? SettingsVisualStyle.TextColor : SettingsVisualStyle.ChildColor, _auxCenter);
				RuleHit("remove:" + item.Id, rect2, delegate
				{
					FixedRules.RemoveItem(item);
					_removedRows.Add(item.Id);
				});
			}
			if (!item.MetadataKnown)
			{
				RuleText(num18, num20, num14 + num15, 32f, R("请先查看实物", "View item first", "Сначала осмотрите"), SettingsVisualStyle.Disabled, _heading);
			}
			else
			{
				RuleButton("fix:" + item.Id, RuleRect(num18, num20 + 4f, num14, 24f), text5, flag, delegate
				{
					Set(v: true);
				});
				RuleButton("move:" + item.Id, RuleRect(num17, num20 + 4f, num15, 24f), text6, !flag, delegate
				{
					Set(v: false);
				}, active: true, movableChoice: true);
			}
			Rect val5 = RuleRect(20f, num20 + 32f, 530f, 0f);
			Fill(new Rect(val5.x, val5.y - 1f, val5.width, 1f), SettingsVisualStyle.TrackColor);
			void Set(bool v)
			{
				FixedRules.SetItem(item, v);
			}
		}
		float max = (float)readOnlyList.Count * 32f - _listHeight;
		if (max > 0f && _listHeight > 0f)
		{
			Rect track = default(Rect);
			track = new Rect(_rulePanel.x + _rulePanel.width - 4f - 4f, _rulePanel.y + bodyY * scale, 4f, _listHeight * scale);
			ScrollVisual(track, (float)readOnlyList.Count * 32f * scale, _ruleScroll * scale);
			RuleHit("scrollbar", new Rect(track.x - 3f, track.y, 10f, track.height), delegate
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				_ruleScroll = Math.Max(0f, Math.Min(max, ((Mouse().y - _rulePanel.y) / scale - bodyY) / _listHeight * max));
			});
		}
		float num24;
		if (!_resetConfirm)
		{
			string text7 = R("恢复默认", "Restore defaults", "По умолчанию");
			float num23 = TextWidth(text7, SettingsTextRole.Auxiliary);
			RuleLink("reset", 20f, num12, num23, text7, delegate
			{
				_resetConfirm = true;
			}, jump: false);
			num24 = 20f + num23 + 10f;
		}
		else
		{
			string text8 = R("确定恢复？", "Restore defaults?", "Сбросить?");
			string text9 = R("是", "Yes", "Да");
			string text10 = R("否", "No", "Нет");
			float num25 = TextWidth(text8, SettingsTextRole.Auxiliary);
			RuleText(20f, num12, num25, 24f, text8, SettingsVisualStyle.TextColor, _heading);
			float num26 = 20f + num25 + 10f;
			float num27 = TextWidth(text9, SettingsTextRole.Auxiliary);
			float num28 = num26 + num27 + 10f;
			float num29 = TextWidth(text10, SettingsTextRole.Auxiliary);
			RuleLink("yes", num26, num12, num27, text9, delegate
			{
				FixedRules.Reset();
				_removedRows.Clear();
				_shownTypes.Clear();
				_shownTypes.UnionWith(FixedRules.DefaultTypes);
				_resetConfirm = false;
			});
			RuleLink("no", num28, num12, num29, text10, delegate
			{
				_resetConfirm = false;
			}, jump: false);
			num24 = num28 + num29 + 10f;
		}
		RuleText(num24, num12, 550f - num24, 24f, (FooterStatus.Length > 0) ? FooterStatus : T("修改后自动保存", "Changes are saved automatically"), SettingsVisualStyle.Muted, _heading);
		if (_chooseType)
		{
			DrawTypePicker(num3 + 20f + 8f);
		}
		float TagWidth(string t, bool add = false)
		{
			return TextWidth(t, SettingsTextRole.Auxiliary) + 4f + 6f + (add ? 0f : 12f);
		}
	}

	private string[] TypeChoices()
	{
		return FixedRules.AvailableTypes.Where((string t) => FixedRules.TypeName(t).IndexOf(_typeSearch, StringComparison.CurrentCultureIgnoreCase) >= 0).OrderBy<string, string>(FixedRules.TypeName, StringComparer.CurrentCultureIgnoreCase).ToArray();
	}

	private void DrawTypePicker(float y)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		float num = _rulePanel.width / 570f;
		float val = Math.Max(80f, _rulePanel.height / num - y - 20f - 24f);
		float num2 = Math.Min(280f, val);
		float num3 = 110f;
		Rect r = RuleRect(num3, y, 440f, num2);
		_ruleHits.Clear();
		Frame(r, SettingsVisualStyle.Edge, SettingsVisualStyle.Background);
		string text = R("关闭", "Close", "Закрыть");
		float num4 = TextWidth(text, SettingsTextRole.Auxiliary);
		Rect val2 = RuleRect(num3 + 10f, y + 10f, 410f - num4, 28f);
		Frame(val2, (val2.Contains(Mouse()) || OwnsSearchKeyboard) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge, SettingsVisualStyle.SearchBackground);
		RegisterSearch(val2, R("搜索类别…", "Search categories…", "Поиск категорий…"));
		RuleHit("type-search", val2, delegate
		{
		});
		RuleLink("type-close", 540f - num4, y + 10f, num4, text, delegate
		{
			EndSearchInput();
			_chooseType = false;
		});
		string[] array = TypeChoices();
		float num5 = 44f;
		int num6 = Math.Max(1, (int)((num2 - num5 - 10f) / 30f));
		_typeScroll = Math.Max(0f, Math.Min(_typeScroll, Math.Max(0, array.Length - num6)));
		for (int num7 = (int)_typeScroll; num7 < Math.Min(array.Length, (int)_typeScroll + num6); num7++)
		{
			string type = array[num7];
			float y2 = y + num5 + (float)(num7 - (int)_typeScroll) * 30f;
			RuleButton("type:" + type, RuleRect(num3 + 10f, y2, 420f, 24f), FixedRules.TypeName(type), FixedRules.Categories.Contains(type), delegate
			{
				_shownTypes.Add(type);
				if (!FixedRules.Categories.Contains(type))
				{
					FixedRules.ToggleCategory(type);
				}
				EndSearchInput();
				_chooseType = false;
			});
		}
	}

	private void UpdateFixedPage(InputModifiers mods)
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		if (Model.Capture != SettingsBinding.None)
		{
			CaptureKey(mods);
			return;
		}
		if (Pressed(Model.Open) && mods.Matches(Model.Open))
		{
			InputRecovery.ClearHint();
			Close();
			return;
		}
		ReportIgnored("modifiers-mismatch", mods);
		if (!MInput.GetKey((KeyCode)27))
		{
			_imeEscapeConsumed = false;
		}
		if (MInput.GetKeyDown((KeyCode)27) && !OwnsSearchKeyboard)
		{
			_blockedCancelFrame = Time.frameCount;
			LeaveFixedPage();
			return;
		}
		if (MInput.GetMouseButtonDown(0) && (!_searchFieldReady || !_searchField.Contains(Mouse())))
		{
			EndSearchInput(keepField: true);
		}
		if (!_rulePanel.Contains(Mouse()))
		{
			return;
		}
		float y = MInput.mouseScrollDelta.y;
		if (y != 0f)
		{
			if (_chooseType)
			{
				_typeScroll -= y * 3f;
			}
			else if (_chipViewport.Contains(Mouse()) && _chipMax > 0f)
			{
				_chipScroll = Math.Max(0f, Math.Min(_chipMax, _chipScroll - y * 28f));
			}
			else
			{
				_ruleScroll -= y * 32f;
			}
			_rulePressed = "";
		}
		(string, Rect, Action) tuple = _ruleHits.LastOrDefault<(string, Rect, Action)>(((string Key, Rect Rect, Action Click) h) => h.Rect.Contains(Mouse()));
		if (MInput.GetMouseButtonDown(0))
		{
			_rulePressed = tuple.Item1 ?? "";
			_pressWidth = Screen.width;
			_pressHeight = Screen.height;
		}
		if (!MInput.GetMouseButtonUp(0))
		{
			return;
		}
		string rulePressed = _rulePressed;
		_rulePressed = "";
		if (rulePressed.Length == 0 || rulePressed != tuple.Item1 || Screen.width != _pressWidth || Screen.height != _pressHeight)
		{
			return;
		}
		_blockedPointerFrame = Time.frameCount;
		try
		{
			tuple.Item3();
		}
		catch (Exception ex)
		{
			_status = T("保存失败；本次会话仍生效。", "Save failed; session settings remain active.");
			MonoLog.Warning("Fixed settings: " + ex.Message);
		}
	}

	private void RegisterSearch(Rect field, string placeholder)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		_searchField = field;
		_searchFieldReady = true;
		_searchPlaceholder = placeholder;
	}

	private void DrawSearchInput(Event evt)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Invalid comparison between Unknown and I4
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Expected O, but got Unknown
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Invalid comparison between Unknown and I4
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected O, but got Unknown
		//IL_0111: Expected O, but got Unknown
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		if (!_searchFieldReady || _ruleScreenWidth != Screen.width || _ruleScreenHeight != Screen.height || Model.Capture != SettingsBinding.None)
		{
			return;
		}
		if (OwnsSearchKeyboard && (int)evt.type == 4 && (int)evt.keyCode == 27)
		{
			bool flag = !string.IsNullOrEmpty(Input.compositionString);
			evt.Use();
			_blockedCancelFrame = Time.frameCount;
			if (!flag && !_searchWasComposing && !_imeEscapeConsumed)
			{
				LeaveFixedPage();
				return;
			}
			_imeEscapeConsumed = true;
			_searchWasComposing = flag;
		}
		string text = (_chooseType ? "SIA.CategorySearch" : "SIA.ItemSearch");
		string text2 = (_chooseType ? _typeSearch : _search);
		if (_searchStyle == null)
		{
			_searchStyle = new GUIStyle(GUI.skin.label)
			{
				wordWrap = false,
				alignment = (TextAnchor)3,
				padding = new RectOffset((int)(7f * MainScale), (int)(7f * MainScale), 0, 0)
			};
			SmartGuiFont.Apply(_searchStyle);
		}
		_searchStyle.padding = new RectOffset((int)(7f * MainScale), (int)(7f * MainScale), 0, 0);
		_searchStyle.fontSize = _child.fontSize;
		_searchStyle.normal.textColor = SettingsVisualStyle.TextColor;
		_searchStyle.focused.textColor = SettingsVisualStyle.TextColor;
		bool flag2 = (int)evt.type == 7;
		GUI.SetNextControlName(text);
		string text3 = GUI.TextField(_searchField, text2, 120, _searchStyle);
		if (_requestSearchFocus && flag2)
		{
			_requestSearchFocus = false;
			GUI.FocusControl(text);
		}
		if (GUI.GetNameOfFocusedControl() == text && GUIUtility.keyboardControl != 0)
		{
			_searchControl = GUIUtility.keyboardControl;
			if (!_previousIme.HasValue)
			{
				_previousIme = Input.imeCompositionMode;
				Input.imeCompositionMode = (IMECompositionMode)1;
			}
			_searchWasComposing = !string.IsNullOrEmpty(Input.compositionString);
		}
		else if (_searchControl != 0)
		{
			EndSearchInput(keepField: true);
		}
		if (text3 != text2)
		{
			if (_chooseType)
			{
				_typeSearch = text3;
				_typeScroll = 0f;
			}
			else
			{
				Search = text3;
			}
		}
		if (flag2 && text3.Length == 0 && !OwnsSearchKeyboard)
		{
			RuleText((_searchField.x - _rulePanel.x) / MainScale + 7f, (_searchField.y - _rulePanel.y) / MainScale, _searchField.width / MainScale - 14f, _searchField.height / MainScale, _searchPlaceholder, SettingsVisualStyle.Muted);
		}
	}

	internal void SearchFocusLost()
	{
		EndSearchInput();
	}

	private void EndSearchInput(bool keepField = false)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		if (OwnsSearchKeyboard)
		{
			GUIUtility.keyboardControl = 0;
		}
		if (_searchControl != 0 && GUIUtility.hotControl == _searchControl)
		{
			GUIUtility.hotControl = 0;
		}
		if (_previousIme.HasValue)
		{
			Input.imeCompositionMode = _previousIme.Value;
			_previousIme = null;
		}
		_searchControl = 0;
		_requestSearchFocus = (_searchWasComposing = (_imeEscapeConsumed = false));
		if (!keepField)
		{
			_searchFieldReady = false;
		}
	}

	private static void BuildMainLayout(Func<string, float, float>? measure, Func<string, SettingsTextRole, float>? width = null, SettingsHotkeys? keys = null)
	{
		_mainBounds.Clear();
		_view.Clear();
		float y = 44f;
		bool hasDiagnostics = StartupCompatibility.HasDiagnostics;
		if (hasDiagnostics)
		{
			G("compatibility-group", first: true);
			y = LayoutCompatibility(y, H, (string s) => W(s, SettingsTextRole.Child));
		}
		G("mode-group", !hasDiagnostics);
		float num = 32f + 23f;
		float num2 = 538f - num;
		float num3 = y;
		string text = T("智能排列", "Smart Arrange");
		string text2 = R("所有物品重新排列。", "All items are rearranged.", "Все предметы перестраиваются.");
		V("smart-name", num, y + 8f, W(text, SettingsTextRole.Parent));
		float num4 = num + W(text, SettingsTextRole.Parent) + 8f;
		bool flag = num4 + W(text2) <= 538f;
		V("smart-inline", flag ? num4 : num, y + 8f + (flag ? 0f : 24f), flag ? (538f - num4) : num2);
		y += 16f + 24f * (float)(flag ? 1 : 2);
		A(SettingsAction.ModeSmart, 20f, num3, 530f, y - num3);
		y += 8f;
		num3 = y;
		float num5 = y + 8f;
		float num6 = W(SelectItems) + 20f;
		bool flag2 = W(ModeName, SettingsTextRole.Parent) + 10f + num6 <= num2;
		V("mode-name", num, num5, flag2 ? (num2 - num6 - 10f) : num2);
		float num7 = num + W(ModeName, SettingsTextRole.Parent) + 8f;
		bool flag3 = flag2 && num7 + W(OldModeName) + 10f <= 538f - num6;
		V("mode-old", flag3 ? num7 : num, num5 + (flag3 ? 0f : 24f), flag3 ? (538f - num6 - 10f - num7) : num2);
		float num8 = (flag2 ? num5 : (num5 + 24f * (float)(flag3 ? 1 : 2)));
		A(SettingsAction.FixedRulesLink, 538f - num6, num8, num6);
		float num9 = Math.Max(num5 + 24f * (float)(flag3 ? 1 : 2), num8 + 24f) + 2f;
		V("mode-description", num, num9, num2, H(PreserveDescription, num2));
		y = num9 + H(PreserveDescription, num2) + 8f;
		A(SettingsAction.ModePreserve, 20f, num3, 530f, y - num3);
		y += 12f;
		Feature(SettingsAction.DefaultOrientation, OrientationHint, "orientation-hint");
		G("auto-group");
		Feature(SettingsAction.AutoInsert, InsertHint, "insert-hint");
		y += 6f;
		A(SettingsAction.AutoInsertHidden, 43f, y, 507f);
		y += 26f;
		float num10 = 66f;
		float w = 550f - num10;
		float num11 = H(SettingsRuntime.HiddenInsertHint, w);
		V("insert-hidden-hint", num10, y, w, num11);
		y += num11 + 12f;
		Feature(SettingsAction.ContentRouting, SettingsRuntime.ContentRoutingHint, "page-route-hint");
		y += 6f;
		A(SettingsAction.ReferenceTabNames, 43f, y, 507f);
		y += 26f;
		float num12 = H(SettingsRuntime.ReferenceTabNamesHint, w);
		V("page-name-hint", num10, y, w, num12);
		y += num12 + 12f;
		Feature(SettingsAction.AfterInsert, AfterInsertHint, "after-hint");
		y += 6f;
		y = LayoutAfterScopes(y, (string s) => W(s));
		y += 12f;
		Feature(SettingsAction.FixedPlacement, FixedPlacementHint, "alt-hint");
		G("keys-group");
		float ChangeWidth = W(T("修改", "Change"));
		float clearWidth = W(T("清除", "Clear"));
		float w2 = W(T("重置", "Reset"));
		float num13 = 20f;
		string text3 = R("打开本窗口", "Open this window", "Открыть окно");
		float num14 = W(text3, SettingsTextRole.Parent);
		V("open-label", num13, y, num14);
		num13 += num14 + 10f;
		float num15 = KeyWidth(keys?.Open ?? SettingsHotkey.DefaultOpen, SettingsBinding.Open);
		V("open-key", num13, y, num15);
		num13 += num15 + 10f;
		A(SettingsAction.OpenModify, num13, y, ChangeWidth);
		num13 += ChangeWidth + 10f;
		A(SettingsAction.OpenDefault, num13, y, w2);
		y += 30f;
		A(SettingsAction.BatchEnabled, 20f, y, 530f);
		y += 30f;
		string caption = R("整理", "Arrange", "Сортировка");
		string caption2 = R("撤销", "Undo", "Отмена");
		SettingsHotkey key = keys?.Arrange ?? SettingsHotkey.None;
		SettingsHotkey key2 = keys?.Undo ?? SettingsHotkey.None;
		float num16 = ShortcutWidth(caption, key, SettingsBinding.Arrange);
		float num17 = ShortcutWidth(caption2, key2, SettingsBinding.Undo);
		bool flag4 = Chinese && num16 + 28f + num17 <= 507f;
		Shortcut("arrange", caption, key, SettingsBinding.Arrange, SettingsAction.ArrangeModify, SettingsAction.ArrangeClear, 43f, y);
		Shortcut("undo", caption2, key2, SettingsBinding.Undo, SettingsAction.UndoModify, SettingsAction.UndoClear, flag4 ? (43f + num16 + 28f) : 43f, flag4 ? y : (y + 24f + 6f));
		y += 30f * (float)(flag4 ? 1 : 2);
		string text4 = R("范围", "Scope", "Область");
		V("scope-label", 43f, y, W(text4, SettingsTextRole.Child));
		num13 = 43f + W(text4, SettingsTextRole.Child) + 10f;
		float num18 = 23f + W(T("鼠标所在容器", "Container under cursor"), SettingsTextRole.Child);
		float num19 = 23f + W(T("所有打开的容器", "All open containers"), SettingsTextRole.Child);
		bool flag5 = num13 + num18 + 10f + num19 <= 550f;
		A(SettingsAction.ScopeMouse, num13, y, num18);
		A(SettingsAction.ScopeAll, flag5 ? (num13 + num18 + 10f) : num13, flag5 ? y : (y + 24f + 6f), num19);
		y += 24f + (flag5 ? 0f : 30f);
		G("menu-group");
		float num20 = 23f + W(KeepMenuCaption, SettingsTextRole.Parent);
		float num21 = 23f + W(MenuTopCaption, SettingsTextRole.Parent);
		bool flag6 = num20 + 8f + num21 <= 530f;
		A(SettingsAction.PreserveEnabled, 20f, y, flag6 ? num20 : 530f);
		A(SettingsAction.MenuTop, flag6 ? (20f + num20 + 8f) : 20f, flag6 ? y : (y + 24f + 6f), flag6 ? num21 : 530f);
		y += 24f + (flag6 ? 0f : 30f);
		G("prompts-group");
		A(SettingsAction.Notifications, 20f, y, 530f);
		y += 30f;
		A(SettingsAction.AutoInsertStatus, 20f, y, 530f);
		y += 30f;
		string text5 = R("有新功能时显示提示", "Show new-feature notices", "Подсказки о новых возможностях");
		string text6 = R("每条只显示一次", "Each appears only once", "Каждая — только один раз");
		float num22 = 23f + W(text5, SettingsTextRole.Parent);
		float num23 = 20f + num22 + 8f;
		bool flag7 = num23 + W(text6) <= 550f;
		A(SettingsAction.ReleaseNotices, 20f, y, flag7 ? num22 : 530f);
		V("once", flag7 ? num23 : 43f, flag7 ? y : (y + 24f + 2f), flag7 ? (550f - num23) : 507f, flag7 ? 24f : H(text6, 507f));
		y += 24f + (flag7 ? 0f : (2f + H(text6, 507f)));
		y += 22f;
		float num24 = W(T("恢复默认", "Reset All"));
		A(SettingsAction.Defaults, 20f, y, num24);
		V("saved", 20f + num24 + 10f, y, 530f - num24 - 10f - 96f - 10f);
		A(SettingsAction.Close, 454f, y, 96f, 28f);
		_height = y + 28f + 20f;
		static void A(SettingsAction a, float x, float num25, float num26, float h = 24f)
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			_mainBounds[a] = new Rect(x, num25, num26, h);
		}
		void Feature(SettingsAction a, string hint, string name)
		{
			A(a, 20f, y, 530f);
			y += 26f;
			V(name, 43f, y, 507f, H(hint, 507f));
			y += H(hint, 507f);
		}
		void G(string name, bool first = false)
		{
			y += (first ? 12f : 18f);
			V(name, 20f, y, 530f, 20f);
			y += 28f;
		}
		float H(string text7, float num25)
		{
			return measure?.Invoke(text7, num25) ?? Math.Max(18f, (float)Math.Ceiling(W(text7) / Math.Max(1f, num25)) * 18f);
		}
		float KeyWidth(SettingsHotkey key3, SettingsBinding binding)
		{
			SettingsHotkeys? settingsHotkeys = keys;
			return Math.Max(48f, W((settingsHotkeys != null && settingsHotkeys.Capture == binding) ? T("按键…", "Press key…") : Display(key3), SettingsTextRole.Child) + 20f);
		}
		void Shortcut(string name, string text7, SettingsHotkey key3, SettingsBinding binding, SettingsAction change, SettingsAction clear, float left, float rowY)
		{
			float num25 = W(text7, SettingsTextRole.Child);
			V(name + "-label", left, rowY, num25);
			left += num25 + 10f;
			num25 = KeyWidth(key3, binding);
			V(name + "-key", left, rowY, num25);
			left += num25 + 10f;
			A(change, left, rowY, ChangeWidth);
			left += ChangeWidth + 10f;
			A(clear, left, rowY, clearWidth);
		}
		float ShortcutWidth(string text7, SettingsHotkey key3, SettingsBinding binding)
		{
			return W(text7, SettingsTextRole.Child) + 10f + KeyWidth(key3, binding) + 10f + ChangeWidth + 10f + clearWidth;
		}
		static void V(string name, float x, float num25, float num26, float h = 24f)
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			_view[name] = new Rect(x, num25, num26, h);
		}
		float W(string text7, SettingsTextRole role = SettingsTextRole.Auxiliary)
		{
			return width?.Invoke(text7, role) ?? text7.Sum((char c) => (c < '⺀') ? ((float)SettingsVisualStyle.FontSize(role, 1f, Chinese) * 0.55f) : ((float)SettingsVisualStyle.FontSize(role, 1f, Chinese)));
		}
	}

	private void MeasureLayout()
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		BuildMainLayout((string text, float width) => (float)UiLines(text, width).Count * 18f, TextWidth, Model);
		float mainScroll = _mainScroll;
		float layoutHeight = LayoutHeight;
		Rect val = Panel();
		_mainScroll = Math.Max(0f, Math.Min(mainScroll, Math.Max(0f, layoutHeight - val.height / MainScale)));
		if (!_panelTop.HasValue || _panelWidth != Screen.width || _panelHeight != Screen.height)
		{
			val = Panel();
			_panelTop = val.y;
			_panelWidth = Screen.width;
			_panelHeight = Screen.height;
		}
	}

	private List<string> UiLines(string text, float width)
	{
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected O, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		List<string> list = (Chinese ? text.Select((char c) => c.ToString()).ToList() : (from Match m in Regex.Matches(text, "\\S+\\s*")
			select m.Value).ToList());
		for (int num = list.Count - 1; num > 0; num--)
		{
			if (list[num].Length > 0 && "，。；：！？、）】》”’.,;:!?)]}»".Contains(list[num][0]))
			{
				list[num - 1] += list[num];
				list.RemoveAt(num);
			}
		}
		List<string> list2 = new List<string>();
		string text2 = "";
		foreach (string item in list)
		{
			if (text2.Length > 0 && _hint.CalcSize(new GUIContent(text2 + item)).x > width * MainScale)
			{
				list2.Add(text2.TrimEnd());
				text2 = item.TrimStart();
			}
			else
			{
				text2 += item;
			}
		}
		if (text2.Length > 0)
		{
			list2.Add(text2.TrimEnd());
		}
		return list2;
	}

	private void Hint(string name, string text)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		Rect val = _view[name];
		int num = 0;
		foreach (string item in UiLines(text, val.width))
		{
			Label(Local(val.x, val.y + (float)num++ * 18f, val.width, 18f), item, SettingsVisualStyle.Muted, _heading);
		}
	}

	private void FitLabel(Rect r, string text, Color color, GUIStyle style)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		int fontSize = style.fontSize;
		while (style.fontSize > 10 && style.CalcSize(new GUIContent(text)).x > r.width)
		{
			int fontSize2 = style.fontSize;
			style.fontSize = fontSize2 - 1;
		}
		Label(r, text, color, style);
		style.fontSize = fontSize;
	}

	private void ViewLabel(string name, string text, Color color, GUIStyle? style = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		Rect val = _view[name];
		FitLabel(Local(val.x, val.y, val.width, val.height), text, color, style ?? _label);
	}

	private void TextLink(SettingsAction action, string text)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		DrawLink(Bounds(action), text, ActionEnabled(action), jump: false, MainScale);
	}

	private void SmallKey(string name, SettingsHotkey key, SettingsBinding binding, Color foreground)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		Rect val = _view[name];
		Rect r = Local(val.x, val.y, val.width, val.height);
		bool flag = binding == SettingsBinding.Open || SettingsRuntime.ArrangeHotkeyEnabled;
		Frame(r, (!flag) ? SettingsVisualStyle.Disabled : ((Model.Capture == binding) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge), SettingsVisualStyle.KeyBackground);
		FitLabel(new Rect(r.x + 10f * MainScale, r.y, r.width - 20f * MainScale, r.height), (Model.Capture != binding) ? Display(key) : (Chinese ? "按键…" : T("按键…", "Press key…")), (!flag) ? SettingsVisualStyle.Disabled : ((Model.Capture == binding) ? SettingsVisualStyle.Accent : foreground), _button);
	}

	private void Experiment(SettingsAction action, string caption, bool value)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		Control(action, "", value);
		Rect val = _mainBounds[action];
		float num = TextWidth(T("实验", "Experimental"), SettingsTextRole.Experiment) + 10f;
		float num2 = Math.Min(507f - num - 8f, TextWidth(caption, SettingsTextRole.Parent));
		FitLabel(Local(43f, val.y, num2, 24f), caption, SettingsVisualStyle.TextColor, _label);
		Rect r = Local(43f + num2 + 8f, val.y + 4f, num, 16f);
		Frame(r, SettingsVisualStyle.Gold, SettingsVisualStyle.Background);
		FitLabel(Inset(r, 5f * MainScale, 0f), T("实验", "Experimental"), SettingsVisualStyle.Gold, _experiment);
	}

	private void ModeCard(SettingsAction action, bool selected)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		Rect r = Bounds(action);
		bool flag = Hovered(r);
		Frame(r, (selected || flag) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge, selected ? SettingsVisualStyle.CardSelected : SettingsVisualStyle.Background);
		Rect val = _mainBounds[action];
		DrawMark(Local(32f, val.y + 8f + 5f, 14f, 14f), selected, active: true, radio: true, flag);
		if (action == SettingsAction.ModeSmart)
		{
			ViewLabel("smart-name", T("智能排列", "Smart Arrange"), SettingsVisualStyle.TextColor);
			ViewLabel("smart-inline", R("所有物品重新排列。", "All items are rearranged.", "Все предметы перестраиваются."), SettingsVisualStyle.Muted, _heading);
			return;
		}
		ViewLabel("mode-name", ModeName, SettingsVisualStyle.TextColor);
		ViewLabel("mode-old", OldModeName, SettingsVisualStyle.Muted, _heading);
		Rect r2 = Bounds(SettingsAction.FixedRulesLink);
		Frame(r2, SettingsVisualStyle.Accent, SettingsVisualStyle.Background);
		DrawLink(Inset(r2, 10f * MainScale, 0f), SelectItems, active: true, jump: true, MainScale, Hovered(r2));
		Hint("mode-description", PreserveDescription);
	}

	private float VersionWidth()
	{
		if (_displayVersion == null)
		{
			AssemblyInformationalVersionAttribute obj = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(UnifiedSettingsGui).Assembly, typeof(AssemblyInformationalVersionAttribute));
			_displayVersion = ((obj != null) ? obj.InformationalVersion.Split('+')[0] : null) ?? typeof(UnifiedSettingsGui).Assembly.GetName().Version?.ToString() ?? "";
		}
		return TextWidth("v" + _displayVersion, SettingsTextRole.Auxiliary);
	}

	private void DrawMainPage()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0504: Unknown result type (might be due to invalid IL or missing references)
		//IL_0596: Unknown result type (might be due to invalid IL or missing references)
		//IL_059b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_062b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_0695: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e6: Unknown result type (might be due to invalid IL or missing references)
		_title.alignment = (TextAnchor)3;
		FitLabel(Local(20f, 14f, 530f - VersionWidth() - 10f, 30f), T("智能仓库排列设置", "Smart Inventory Arrange Settings"), SettingsVisualStyle.TextColor, _title);
		_title.alignment = (TextAnchor)4;
		if (_displayVersion == null)
		{
			AssemblyInformationalVersionAttribute obj = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(UnifiedSettingsGui).Assembly, typeof(AssemblyInformationalVersionAttribute));
			_displayVersion = ((obj != null) ? obj.InformationalVersion.Split('+')[0] : null) ?? typeof(UnifiedSettingsGui).Assembly.GetName().Version?.ToString() ?? "";
		}
		FitLabel(Local(550f - VersionWidth(), 14f, VersionWidth(), 30f), "v" + _displayVersion, SettingsVisualStyle.Muted, _heading);
		DrawCompatibility();
		Rect val = _view["mode-group"];
		Group(val.y, "整理方式", "Arrange mode");
		ModeCard(SettingsAction.ModeSmart, !SettingsRuntime.ShortcutPreserve);
		ModeCard(SettingsAction.ModePreserve, SettingsRuntime.ShortcutPreserve);
		Experiment(SettingsAction.DefaultOrientation, OrientationCaption, SettingsRuntime.DefaultOrientation);
		Hint("orientation-hint", OrientationHint);
		val = _view["auto-group"];
		Group(val.y, "自动功能", "Automatic features");
		Experiment(SettingsAction.AutoInsert, InsertCaption, SettingsRuntime.AutoInsert);
		Hint("insert-hint", InsertHint);
		Control(SettingsAction.AutoInsertHidden, SettingsRuntime.HiddenInsertCaption, SettingsRuntime.IncludeHiddenPages);
		Control(SettingsAction.ContentRouting, SettingsRuntime.ContentRoutingCaption, SettingsRuntime.RouteByContents);
		Hint("page-route-hint", SettingsRuntime.ContentRoutingHint);
		Control(SettingsAction.ReferenceTabNames, SettingsRuntime.ReferenceTabNamesCaption, SettingsRuntime.ReferenceTabNames);
		Hint("page-name-hint", SettingsRuntime.ReferenceTabNamesHint);
		Hint("insert-hidden-hint", SettingsRuntime.HiddenInsertHint);
		Experiment(SettingsAction.AfterInsert, AfterInsertCaption, SettingsRuntime.ArrangeAfterInsert);
		Hint("after-hint", AfterInsertHint);
		DrawAfterScopes();
		Experiment(SettingsAction.FixedPlacement, AltCaption, SettingsRuntime.FixedPlacement);
		Hint("alt-hint", FixedPlacementHint);
		val = _view["keys-group"];
		Group(val.y, "快捷键", "Hotkey");
		ViewLabel("open-label", R("打开本窗口", "Open this window", "Открыть окно"), SettingsVisualStyle.TextColor);
		SmallKey("open-key", Model.Open, SettingsBinding.Open, SettingsVisualStyle.TextColor);
		TextLink(SettingsAction.OpenModify, T("修改", "Change"));
		TextLink(SettingsAction.OpenDefault, T("重置", "Reset"));
		Control(SettingsAction.BatchEnabled, T("启用整理快捷键", "Enable arrange hotkey"), SettingsRuntime.ArrangeHotkeyEnabled);
		Color val2 = (SettingsRuntime.ArrangeHotkeyEnabled ? SettingsVisualStyle.ChildColor : SettingsVisualStyle.Disabled);
		ViewLabel("arrange-label", R("整理", "Arrange", "Сортировка"), val2, _child);
		SmallKey("arrange-key", Model.Arrange, SettingsBinding.Arrange, val2);
		TextLink(SettingsAction.ArrangeModify, T("修改", "Change"));
		TextLink(SettingsAction.ArrangeClear, T("清除", "Clear"));
		ViewLabel("undo-label", R("撤销", "Undo", "Отмена"), val2, _child);
		SmallKey("undo-key", Model.Undo, SettingsBinding.Undo, val2);
		TextLink(SettingsAction.UndoModify, T("修改", "Change"));
		TextLink(SettingsAction.UndoClear, T("清除", "Clear"));
		ViewLabel("scope-label", R("范围", "Scope", "Область"), val2, _child);
		bool flag = SettingsRuntime.ShortcutScope == ArrangeShortcutScope.UnderMouse;
		Control(SettingsAction.ScopeMouse, T("鼠标所在容器", "Container under cursor"), flag, radio: true);
		Control(SettingsAction.ScopeAll, T("所有打开的容器", "All open containers"), !flag, radio: true);
		val = _view["menu-group"];
		Group(val.y, "右键菜单", "Right-click Menu");
		Control(SettingsAction.PreserveEnabled, KeepMenuCaption, SettingsRuntime.PreserveMenuEnabled);
		Control(SettingsAction.MenuTop, MenuTopCaption, SettingsRuntime.MenuOnTop);
		val = _view["prompts-group"];
		Group(val.y, "提示", "Prompts");
		Control(SettingsAction.Notifications, T("整理时显示提示", "Show arrange prompts"), SettingsRuntime.ShowArrangeNotifications);
		Control(SettingsAction.AutoInsertStatus, R("自动腾位时显示提示", "Show make-room prompts", "Подсказки при освобождении места"), SettingsRuntime.ShowSmartInsertStatus);
		Control(SettingsAction.ReleaseNotices, R("有新功能时显示提示", "Show new-feature notices", "Подсказки о новых возможностях"), SettingsRuntime.ShowReleaseNotices);
		Rect val3 = _view["once"];
		FitLabel(Local(val3.x, val3.y, val3.width, val3.height), R("每条只显示一次", "Each appears only once", "Каждая — только один раз"), SettingsVisualStyle.Muted, _heading);
		TextLink(SettingsAction.Defaults, T("恢复默认", "Reset All"));
		ViewLabel("saved", (Model.Capture != SettingsBinding.None) ? T("请按键… Esc 取消", "Press key… Esc cancels") : T("修改后自动保存", "Changes are saved automatically"), SettingsVisualStyle.Muted, _heading);
		Control(SettingsAction.Close, T("关闭", "Close"));
		string footerStatus = FooterStatus;
		if (footerStatus.Length > 0 && footerStatus != T("修改后自动保存", "Changes are saved automatically"))
		{
			Rect val4 = _view["saved"];
			Fill(Local(val4.x, val4.y, val4.width, val4.height), SettingsVisualStyle.Background);
			FitLabel(Local(val4.x, val4.y, val4.width, val4.height), footerStatus, SettingsVisualStyle.Muted, _heading);
		}
	}

	internal static Rect AfterScopeBounds(string key)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		Rect val = _afterScopeBounds[key];
		return Local(val.x, val.y, val.width, val.height);
	}

	private static float LayoutAfterScopes(float y, Func<string, float>? width)
	{
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		_afterScopeBounds.Clear();
		string text = R("地点", "Places", "Места");
		float num = Math.Max(val2: W(R("容器", "Containers", "Контейнеры")), val1: W(text)) + 4f;
		float num2 = 43f + num;
		bool[] array = new bool[2] { false, true };
		foreach (bool group in array)
		{
			_view[group ? "after-containers" : "after-places"] = new Rect(43f, y, num - 4f, 24f);
			float num3 = num2;
			foreach (PostInsertScopes.Definition item in PostInsertScopes.Definitions.Where((PostInsertScopes.Definition d) => d.Container == group))
			{
				float num4 = Math.Min(550f - num2, W(item.Name()) + 4f + 8f + 4f + 6f);
				if (num3 > num2 && num3 + num4 > 550f)
				{
					num3 = num2;
					y += 28f;
				}
				_afterScopeBounds[item.Key] = new Rect(num3, y, num4, 24f);
				num3 += num4 + 4f;
			}
			y += 24f + (group ? 6f : 4f);
		}
		_mainBounds[SettingsAction.AfterInsertWait] = new Rect(43f, y, 507f, 24f);
		return y + 24f;
		float W(string text2)
		{
			return width?.Invoke(text2) ?? ((float)(text2.Length * 12));
		}
	}

	private void DrawAfterScopes()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		ViewLabel("after-places", R("地点", "Places", "Места"), SettingsRuntime.ArrangeAfterInsert ? SettingsVisualStyle.Muted : SettingsVisualStyle.Disabled, _heading);
		ViewLabel("after-containers", R("容器", "Containers", "Контейнеры"), SettingsRuntime.ArrangeAfterInsert ? SettingsVisualStyle.Muted : SettingsVisualStyle.Disabled, _heading);
		PostInsertScopes.Definition[] definitions = PostInsertScopes.Definitions;
		foreach (PostInsertScopes.Definition definition in definitions)
		{
			Rect val = _afterScopeBounds[definition.Key];
			Rect r = Local(val.x, val.y, val.width, val.height);
			DrawTag(r, definition.Name(), PostInsertScopes.Enabled(definition.Key), SettingsRuntime.ArrangeAfterInsert, MainScale);
		}
		Control(SettingsAction.AfterInsertWait, PostInsertScopes.WaitCaption, PostInsertScopes.WaitForClose);
	}

	private bool ProcessAfterScopePointer()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if (!Model.IsOpen || !SettingsRuntime.ArrangeAfterInsert)
		{
			_afterScopePressed = "";
			return false;
		}
		Rect val = Panel();
		string text = ((!val.Contains(Mouse())) ? null : PostInsertScopes.Definitions.FirstOrDefault(delegate(PostInsertScopes.Definition d)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			Rect val2 = AfterScopeBounds(d.Key);
			return val2.Contains(Mouse());
		})?.Key);
		if (MInput.GetMouseButtonDown(0))
		{
			_afterScopePressed = text ?? "";
			_afterScopePressWidth = Screen.width;
			_afterScopePressHeight = Screen.height;
		}
		if (!MInput.GetMouseButtonUp(0))
		{
			return false;
		}
		string afterScopePressed = _afterScopePressed;
		_afterScopePressed = "";
		if (afterScopePressed.Length == 0 || afterScopePressed != text || Screen.width != _afterScopePressWidth || Screen.height != _afterScopePressHeight)
		{
			return false;
		}
		_blockedPointerFrame = Time.frameCount;
		try
		{
			PostInsertScopes.Set(afterScopePressed, !PostInsertScopes.Enabled(afterScopePressed));
			Save();
		}
		catch (Exception ex)
		{
			_status = T("保存失败；本次会话仍生效。", "Save failed; session settings remain active.");
			MonoLog.Warning("Post-insert scope: " + ex.Message);
		}
		return true;
	}

	private static bool Hovered(Rect r)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		if (_drawingClip)
		{
			Rect val = Panel();
			r = new Rect(r.x + val.x, r.y + val.y, r.width, r.height);
		}
		return r.Contains(Mouse());
	}

	private void SetVisualFonts(float scale, bool items = false)
	{
		_label.fontSize = SettingsVisualStyle.FontSize((!items) ? SettingsTextRole.Parent : SettingsTextRole.Child, scale, Chinese);
		_child.fontSize = SettingsVisualStyle.FontSize(SettingsTextRole.Child, scale, Chinese);
		_button.fontSize = _child.fontSize;
		_heading.fontSize = SettingsVisualStyle.FontSize(SettingsTextRole.Auxiliary, scale, Chinese);
		_hint.fontSize = _heading.fontSize;
		_auxCenter.fontSize = _heading.fontSize;
		_experiment.fontSize = SettingsVisualStyle.FontSize(SettingsTextRole.Experiment, scale, Chinese);
		_title.fontSize = SettingsVisualStyle.FontSize(SettingsTextRole.Title, scale, Chinese);
	}

	private GUIStyle RoleStyle(SettingsTextRole role)
	{
		return (GUIStyle)(role switch
		{
			SettingsTextRole.Title => _title, 
			SettingsTextRole.Parent => _label, 
			SettingsTextRole.Child => _child, 
			SettingsTextRole.Experiment => _experiment, 
			_ => _heading, 
		});
	}

	private float TextWidth(string text, SettingsTextRole role)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		return RoleStyle(role).CalcSize(new GUIContent(text)).x / MainScale;
	}

	private static Rect Inset(Rect r, float x, float y)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		return new Rect(r.x + x, r.y + y, Math.Max(0f, r.width - 2f * x), Math.Max(0f, r.height - 2f * y));
	}

	private static void Frame(Rect r, Color border, Color fill)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, border);
		Fill(Inset(r, 1f, 1f), fill);
	}

	private void DrawMark(Rect r, bool selected, bool active, bool radio, bool hover)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		Color color = ((!active) ? SettingsVisualStyle.Disabled : ((selected || hover) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Muted));
		Fill(r, color, radio ? _circle : null);
		Fill(Inset(r, 1f, 1f), SettingsVisualStyle.MarkBackground, radio ? _circle : null);
		if (selected)
		{
			float num = r.width * 6f / 14f;
			Fill(new Rect(r.x + (r.width - num) / 2f, r.y + (r.height - num) / 2f, num, num), active ? SettingsVisualStyle.Accent : SettingsVisualStyle.Disabled, radio ? _circle : null);
		}
	}

	private void DrawLink(Rect r, string text, bool active, bool jump, float scale, bool? hovered = null)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		bool flag = active && (hovered ?? Hovered(r));
		Color color = ((!active) ? SettingsVisualStyle.Disabled : (flag ? SettingsVisualStyle.TextColor : (jump ? SettingsVisualStyle.Accent : SettingsVisualStyle.Muted)));
		if (jump && active)
		{
			color = SettingsVisualStyle.Accent;
		}
		FitLabel(r, text, color, _heading);
		if (!jump || flag)
		{
			float num = Math.Min(r.width, _heading.CalcSize(new GUIContent(text)).x);
			Fill(new Rect(r.x, r.y + r.height - 4f * scale, num, 1f), (!active) ? SettingsVisualStyle.Disabled : (jump ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge));
		}
	}

	private void DrawCheck(Rect slot, Color color)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		float num = slot.width / 8f;
		for (int i = 0; i < 3; i++)
		{
			Fill(new Rect(slot.x + (float)i * num, slot.y + (float)(4 + i) * num, num * 2f, num), color);
		}
		for (int j = 0; j < 6; j++)
		{
			Fill(new Rect(slot.x + (float)(2 + j) * num, slot.y + (float)(6 - j) * num, num, num * 2f), color);
		}
	}

	private void DrawTag(Rect r, string text, bool selected, bool active, float scale, bool dashed = false)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		bool flag = active && Hovered(r);
		Color val = ((!active) ? SettingsVisualStyle.Disabled : ((flag || selected) ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge));
		Frame(r, val, selected ? SettingsVisualStyle.TagSelected : SettingsVisualStyle.Background);
		if (dashed)
		{
			Fill(r, SettingsVisualStyle.Background);
			float val2 = 4f * scale;
			float num = 7f * scale;
			for (float num2 = r.x; num2 < r.x + r.width; num2 += num)
			{
				float num3 = Math.Min(val2, r.x + r.width - num2);
				Fill(new Rect(num2, r.y, num3, 1f), val);
				Fill(new Rect(num2, r.y + r.height - 1f, num3, 1f), val);
			}
			for (float num4 = r.y; num4 < r.y + r.height; num4 += num)
			{
				float num5 = Math.Min(val2, r.y + r.height - num4);
				Fill(new Rect(r.x, num4, 1f, num5), val);
				Fill(new Rect(r.x + r.width - 1f, num4, 1f, num5), val);
			}
		}
		float num6 = 4f;
		if (!dashed)
		{
			if (selected)
			{
				DrawCheck(new Rect(r.x + num6 * scale, r.y + (r.height - 8f * scale) / 2f, 8f * scale, 8f * scale), active ? SettingsVisualStyle.Accent : SettingsVisualStyle.Disabled);
			}
			num6 += 12f;
		}
		FitLabel(new Rect(r.x + num6 * scale, r.y, Math.Max(0f, r.width - (num6 + 6f) * scale), r.height), text, (!active) ? SettingsVisualStyle.Disabled : ((selected || dashed) ? SettingsVisualStyle.TextColor : SettingsVisualStyle.ChildColor), _heading);
	}

	private void ScrollVisual(Rect track, float content, float offset)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		Fill(track, SettingsVisualStyle.TrackColor);
		float num = Math.Min(track.height, Math.Max(20f, track.height * track.height / Math.Max(track.height, content)));
		float num2 = Math.Max(0f, content - track.height);
		Fill(new Rect(track.x, track.y + ((num2 == 0f) ? 0f : ((track.height - num) * Math.Min(num2, offset) / num2)), 4f, num), SettingsVisualStyle.Muted);
	}

	private static string T(string cn, string en)
	{
		return GameLanguage.Text(cn, en);
	}

	internal UnifiedSettingsGui(ModConfig config)
	{
		_config = config;
		_open = config.Define("OpenSettingsHotkey", "F6", "Shortcuts", (Func<string>)(() => GameLanguage.Text("打开设置快捷键", "Settings shortcut")), (string[])null, (Func<string>)null, false);
		_arrange = config.Define("ArrangeOpenContainersHotkey", "None", "Shortcuts", (Func<string>)(() => GameLanguage.Text("智能整理快捷键", "Arrangement shortcut")), (string[])null, (Func<string>)null, false);
		if (!SettingsHotkey.TryParse(_open.Value, out var result) || !Model.TrySet(SettingsBinding.Open, result, out string error))
		{
			MonoLog.Warning("Invalid settings shortcut; using F6.");
		}
		if (!SettingsHotkey.TryParse(_arrange.Value, out var result2) || !Model.TrySet(SettingsBinding.Arrange, result2, out error))
		{
			MonoLog.Warning("Invalid/conflicting batch shortcut; leaving unbound.");
		}
		_undo = config.Define("UndoArrangeHotkey", "None", "Shortcuts", (Func<string>)(() => T("撤销整理快捷键", "Undo arrange hotkey")), (string[])null, (Func<string>)null, false);
		if (!SettingsHotkey.TryParse(_undo.Value, out var result3) || !Model.TrySet(SettingsBinding.Undo, result3, out error))
		{
			MonoLog.Warning("Invalid/conflicting undo shortcut; leaving unbound.");
		}
		_status = T("修改后自动保存", "Changes are saved automatically");
	}

	internal void SetStatus(string text)
	{
		_arrangeStatus = (SettingsRuntime.ShowArrangeNotifications ? text : "");
	}

	internal void ClearArrangeStatus()
	{
		_arrangeStatus = "";
	}

	private bool Save()
	{
		try
		{
			_open.Set(Model.Open.ToString());
			_arrange.Set(Model.Arrange.ToString());
			_undo.Set(Model.Undo.ToString());
			_config.Save();
			return true;
		}
		catch (Exception ex)
		{
			_status = T("保存失败；本次会话仍生效。", "Save failed; session settings remain active.");
			MonoLog.Warning("Settings save: " + ex.Message);
			return false;
		}
	}

	private static Vector2 Mouse()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		Vector3 mousePosition = MInput.mousePosition;
		return new Vector2(mousePosition.x, (float)Screen.height - mousePosition.y);
	}

	private static bool Typing()
	{
		if (GUIUtility.keyboardControl != 0)
		{
			return true;
		}
		EventSystem current = EventSystem.current;
		GameObject val = ((current != null) ? current.currentSelectedGameObject : null);
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		InputField component = val.GetComponent<InputField>();
		if ((Object)(object)component != (Object)null && component.isFocused)
		{
			return true;
		}
		TMP_InputField component2 = val.GetComponent<TMP_InputField>();
		if ((Object)(object)component2 != (Object)null)
		{
			return component2.isFocused;
		}
		return false;
	}

	internal static Rect Panel()
	{
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		float num = Math.Max(1f, Math.Min(570f, (float)Screen.width - 20f));
		float num2 = Math.Max(1f, Math.Min(ExpandedLayoutHeight * (num / 570f), (float)Screen.height - 20f));
		float num3 = num2 * LayoutHeight / ExpandedLayoutHeight;
		float num4 = Math.Max(10f, Math.Min(((float)Screen.height - num3) / 2f, (float)Screen.height - 10f - num2));
		if (_panelTop.HasValue && _panelWidth == Screen.width && _panelHeight == Screen.height)
		{
			num4 = _panelTop.Value;
		}
		return new Rect(((float)Screen.width - num) / 2f, num4, num, num3);
	}

	private static Rect Local(float x, float y, float w, float h)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		Rect val = Panel();
		float num = val.width / 570f;
		return new Rect((_drawingClip ? 0f : val.x) + x * num, (_drawingClip ? 0f : val.y) + (y - _mainScroll) * num, w * num, h * num);
	}

	internal static Rect Bounds(SettingsAction action)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		if (_mainBounds.Count == 0)
		{
			BuildMainLayout(null);
		}
		if (!_mainBounds.TryGetValue(action, out var value))
		{
			return default(Rect);
		}
		return Local(value.x, value.y, value.width, value.height);
	}

	internal static bool ActionEnabled(SettingsAction action)
	{
		if (action == SettingsAction.AutoInsertStatus || action == SettingsAction.AutoInsertHidden)
		{
			return SettingsRuntime.AutoInsert;
		}
		bool result;
		if (action == SettingsAction.ContentRouting)
		{
			result = SettingsRuntime.ContentRoutingAvailable;
		}
		else
		{
			bool flag;
			if (action == SettingsAction.ReferenceTabNames)
			{
				flag = SettingsRuntime.RouteByContents;
			}
			else
			{
				bool flag2;
				if (action == SettingsAction.CopyDiagnostics)
				{
					flag2 = StartupCompatibility.HasDiagnostics;
				}
				else
				{
					bool flag3;
					if (action == SettingsAction.AfterInsertWait)
					{
						flag3 = SettingsRuntime.ArrangeAfterInsert && PostInsertScopes.AnyContainers;
					}
					else
					{
						bool flag4;
						if ((uint)(action - 24) <= 1u)
						{
							flag4 = SettingsRuntime.ArrangeAfterInsert;
						}
						else
						{
							bool flag5 = SettingsRuntime.ArrangeHotkeyEnabled;
							if (!flag5)
							{
								bool flag6 = (((uint)(action - 5) <= 1u || (uint)(action - 10) <= 1u || (uint)(action - 16) <= 1u) ? true : false);
								flag5 = !flag6;
							}
							flag4 = flag5;
						}
						flag3 = flag4;
					}
					flag2 = flag3;
				}
				flag = flag2;
			}
			result = flag;
		}
		return result;
	}

	private void CancelPointerPress()
	{
		_ownsLeftPress = false;
		_pressed = SettingsAction.None;
		_rulePressed = (_afterScopePressed = "");
	}

	internal void FocusLost()
	{
		CancelPointerPress();
		_paintedFrame = (_blockedPointerFrame = (_blockedCancelFrame = -1));
		EndSearchInput();
	}

	private void UpdatePointerLifetime()
	{
		if (MInput.GetMouseButtonDown(0))
		{
			CancelPointerPress();
			_ownsLeftPress = PointerOverPanel;
			if (_ownsLeftPress)
			{
				_blockedPointerFrame = Time.frameCount;
			}
		}
		else if (MInput.GetMouseButtonUp(0))
		{
			if (_ownsLeftPress && PointerOverPanel)
			{
				_blockedPointerFrame = Time.frameCount;
			}
			_ownsLeftPress = false;
		}
		else if (!MInput.GetMouseButton(0))
		{
			CancelPointerPress();
		}
	}

	private SettingsAction Hit(Vector2 point)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (Model.IsOpen)
		{
			Rect val = Panel();
			if (val.Contains(point))
			{
				for (int num = 30; num >= 1; num--)
				{
					SettingsAction settingsAction = (SettingsAction)num;
					if (ActionEnabled(settingsAction))
					{
						val = Bounds(settingsAction);
						if (val.Contains(point))
						{
							return settingsAction;
						}
					}
				}
				return SettingsAction.None;
			}
		}
		return SettingsAction.None;
	}

	private bool ProcessPointer()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		if (!Model.IsOpen)
		{
			_pressed = SettingsAction.None;
			return false;
		}
		SettingsAction settingsAction = Hit(Mouse());
		if (MInput.GetMouseButtonDown(0))
		{
			_pressed = settingsAction;
			_pressWidth = Screen.width;
			_pressHeight = Screen.height;
		}
		if (!MInput.GetMouseButtonUp(0))
		{
			return false;
		}
		SettingsAction pressed = _pressed;
		_pressed = SettingsAction.None;
		if (pressed == SettingsAction.None || pressed != settingsAction || Screen.width != _pressWidth || Screen.height != _pressHeight)
		{
			return false;
		}
		_blockedPointerFrame = Time.frameCount;
		GUIUtility.keyboardControl = 0;
		Activate(pressed);
		return true;
	}

	internal void Update()
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		bool flag = StartupCompatibility.Available(CompatFeature.SettingsInput);
		if (!flag && (Model.IsOpen || Model.Capture != SettingsBinding.None))
		{
			Close();
		}
		if (!Application.isFocused)
		{
			InputRecovery.FocusChanged();
			FocusLost();
			ReportIgnored("unfocused", default(InputModifiers), show: false);
			return;
		}
		InputModifiers inputModifiers = InputRecovery.Read();
		UpdatePointerLifetime();
		if (_fixedPage)
		{
			UpdateFixedPage(inputModifiers);
			return;
		}
		if (Model.IsOpen)
		{
			Rect val = Panel();
			if (val.Contains(Mouse()) && MInput.mouseScrollDelta.y != 0f)
			{
				float layoutHeight = LayoutHeight;
				val = Panel();
				_mainScroll = Math.Max(0f, Math.Min(Math.Max(0f, layoutHeight - val.height / MainScale), _mainScroll - MInput.mouseScrollDelta.y * 40f));
				_pressed = SettingsAction.None;
				_afterScopePressed = "";
			}
		}
		if (ProcessAfterScopePointer() || ProcessPointer())
		{
			ReportIgnored("settings-window", inputModifiers);
			return;
		}
		if (_consumedShortcutFrame == Time.frameCount)
		{
			ReportIgnored("waiting-release", inputModifiers);
			return;
		}
		if (Model.Capture != SettingsBinding.None)
		{
			CaptureKey(inputModifiers);
			return;
		}
		if (Typing())
		{
			ReportIgnored("typing", inputModifiers);
			return;
		}
		if (Model.IsOpen && MInput.GetKeyDown((KeyCode)27))
		{
			_blockedCancelFrame = Time.frameCount;
			Close();
			return;
		}
		if (Pressed(Model.Open) && inputModifiers.Matches(Model.Open))
		{
			if (!flag)
			{
				CompatibilityMessages.Show(CompatFeature.SettingsInput);
				return;
			}
			InputRecovery.ClearHint();
			if (Model.IsOpen)
			{
				Close();
			}
			else
			{
				SmartInsertController.Cancel("settings-window-open");
				Model.IsOpen = true;
				_pressed = SettingsAction.None;
				SettingsIntro.SettingsOpened();
			}
			MonoLog.Msg("Settings window " + (Model.IsOpen ? "opened" : "closed") + ".");
			return;
		}
		if (!Model.IsOpen && SettingsRuntime.ArrangeHotkeyEnabled)
		{
			if (Pressed(Model.Undo) && inputModifiers.Matches(Model.Undo))
			{
				InputRecovery.ClearHint();
				if (!ArrangeUndo.StartLatest() && StartupCompatibility.Available(CompatFeature.Undo))
				{
					InputRecovery.Ignored("undo", Model.Undo, (OpenInventoryBatch.AlreadyRunning || SmartInsertController.PendingCount > 0) ? "busy" : "no-undo", inputModifiers);
				}
				return;
			}
			if (Pressed(Model.Arrange) && inputModifiers.Matches(Model.Arrange))
			{
				if (OpenInventoryBatch.AlreadyRunning && StartupCompatibility.Available(CompatFeature.Scheduling))
				{
					InputRecovery.Ignored("arrange", Model.Arrange, "busy", inputModifiers);
					return;
				}
				InputRecovery.ClearHint();
				OpenInventoryBatch.Start();
				return;
			}
		}
		ReportIgnored("modifiers-mismatch", inputModifiers);
	}

	private static bool Pressed(SettingsHotkey key)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		if (key.Bound)
		{
			return MInput.GetKeyDown(key.Key);
		}
		return false;
	}

	private void ReportIgnored(string reason, InputModifiers mods, bool show = true)
	{
		if (!show && (Pressed(Model.Open) || (SettingsRuntime.ArrangeHotkeyEnabled && (Pressed(Model.Undo) || Pressed(Model.Arrange)))))
		{
			mods = InputRecovery.RawForDiagnostics();
		}
		if (Pressed(Model.Open))
		{
			InputRecovery.Ignored("settings", Model.Open, reason, mods, show);
		}
		else if (SettingsRuntime.ArrangeHotkeyEnabled)
		{
			if (Model.IsOpen && reason == "modifiers-mismatch")
			{
				reason = "settings-window";
			}
			if (Pressed(Model.Undo))
			{
				InputRecovery.Ignored("undo", Model.Undo, reason, mods, show);
			}
			else if (Pressed(Model.Arrange))
			{
				InputRecovery.Ignored("arrange", Model.Arrange, reason, mods, show);
			}
		}
	}

	private void CaptureKey(InputModifiers mods)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Invalid comparison between Unknown and I4
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		KeyCode[] keys = Keys;
		foreach (KeyCode val in keys)
		{
			if (MInput.GetKeyDown(val))
			{
				if ((int)val == 27)
				{
					Model.Capture = SettingsBinding.None;
					_consumedShortcutFrame = Time.frameCount;
					_blockedCancelFrame = Time.frameCount;
					_status = "";
				}
				else
				{
					Bind(Model.Capture, new SettingsHotkey(val, mods.Ctrl, mods.Alt, mods.Shift));
				}
				break;
			}
		}
	}

	private void BeginCapture(SettingsBinding target)
	{
		Model.Capture = target;
		_consumedShortcutFrame = Time.frameCount;
		_status = "";
	}

	private void Bind(SettingsBinding target, SettingsHotkey key)
	{
		if (!Model.TrySet(target, key, out string error))
		{
			_status = T(error, "Invalid or duplicate shortcut. Choose another key combination.");
			return;
		}
		_consumedShortcutFrame = Time.frameCount;
		GUIUtility.keyboardControl = 0;
		if (Save())
		{
			_status = "";
		}
	}

	internal void Activate(SettingsAction action)
	{
		if (!ActionEnabled(action))
		{
			return;
		}
		ClearArrangeStatus();
		try
		{
			switch (action)
			{
			case SettingsAction.CopyDiagnostics:
				CopyDiagnostics();
				break;
			case SettingsAction.FixedRulesLink:
				OpenFixedPage();
				break;
			case SettingsAction.ModeSmart:
				SettingsRuntime.SetShortcutPreserve(value: false);
				Save();
				break;
			case SettingsAction.ModePreserve:
				SettingsRuntime.SetShortcutPreserve(value: true);
				Save();
				break;
			case SettingsAction.ScopeMouse:
				SettingsRuntime.SetScope(ArrangeShortcutScope.UnderMouse);
				Save();
				break;
			case SettingsAction.ScopeAll:
				SettingsRuntime.SetScope(ArrangeShortcutScope.AllOpen);
				Save();
				break;
			case SettingsAction.MenuTop:
				SettingsRuntime.SetMenuTop(!SettingsRuntime.MenuOnTop);
				Save();
				break;
			case SettingsAction.FixedPlacement:
				SettingsRuntime.SetFixedPlacement(!SettingsRuntime.FixedPlacement);
				Save();
				break;
			case SettingsAction.AutoInsertHidden:
				SettingsRuntime.SetIncludeHiddenPages(!SettingsRuntime.IncludeHiddenPages);
				Save();
				break;
			case SettingsAction.ContentRouting:
				SettingsRuntime.SetRouteByContents(!SettingsRuntime.RouteByContents);
				Save();
				break;
			case SettingsAction.ReferenceTabNames:
				SettingsRuntime.SetReferenceTabNames(!SettingsRuntime.ReferenceTabNames);
				Save();
				break;
			case SettingsAction.AutoInsertStatus:
				SettingsRuntime.SetInsertStatus(!SettingsRuntime.ShowSmartInsertStatus);
				Save();
				break;
			case SettingsAction.ReleaseNotices:
				SettingsRuntime.SetReleaseNotices(!SettingsRuntime.ShowReleaseNotices);
				Save();
				break;
			case SettingsAction.AfterInsertWait:
				PostInsertScopes.SetWait(!PostInsertScopes.WaitForClose);
				Save();
				break;
			case SettingsAction.AfterInsertContainers:
				SettingsRuntime.SetAfterInsertContainers(!SettingsRuntime.AfterInsertContainers);
				Save();
				break;
			case SettingsAction.AfterInsertInventory:
				SettingsRuntime.SetAfterInsertInventory(!SettingsRuntime.AfterInsertInventory);
				Save();
				break;
			case SettingsAction.AfterInsert:
				SettingsRuntime.SetArrangeAfterInsert(!SettingsRuntime.ArrangeAfterInsert);
				Save();
				break;
			case SettingsAction.AutoInsert:
				SettingsRuntime.SetAutoInsert(!SettingsRuntime.AutoInsert);
				Save();
				break;
			case SettingsAction.DefaultOrientation:
				SettingsRuntime.SetDefaultOrientation(!SettingsRuntime.DefaultOrientation);
				Save();
				break;
			case SettingsAction.Notifications:
				SettingsRuntime.SetNotifications(!SettingsRuntime.ShowArrangeNotifications);
				Save();
				break;
			case SettingsAction.BatchEnabled:
			{
				SettingsRuntime.SetBatch(!SettingsRuntime.ArrangeHotkeyEnabled);
				bool flag = !SettingsRuntime.ArrangeHotkeyEnabled;
				if (flag)
				{
					SettingsBinding capture = Model.Capture;
					bool flag2 = (uint)(capture - 2) <= 1u;
					flag = flag2;
				}
				if (flag)
				{
					Model.Capture = SettingsBinding.None;
					_consumedShortcutFrame = -1;
				}
				Save();
				break;
			}
			case SettingsAction.PreserveEnabled:
				SettingsRuntime.SetPreserve(!SettingsRuntime.PreserveMenuEnabled);
				Save();
				break;
			case SettingsAction.OpenModify:
				BeginCapture(SettingsBinding.Open);
				break;
			case SettingsAction.OpenDefault:
				Bind(SettingsBinding.Open, SettingsHotkey.DefaultOpen);
				break;
			case SettingsAction.UndoModify:
				BeginCapture(SettingsBinding.Undo);
				break;
			case SettingsAction.UndoClear:
				Bind(SettingsBinding.Undo, SettingsHotkey.None);
				break;
			case SettingsAction.ArrangeModify:
				BeginCapture(SettingsBinding.Arrange);
				break;
			case SettingsAction.ArrangeClear:
				Bind(SettingsBinding.Arrange, SettingsHotkey.None);
				break;
			case SettingsAction.Defaults:
				SettingsRuntime.SetFixedPlacement(value: false);
				SettingsRuntime.SetReleaseNotices(value: true);
				SettingsRuntime.SetArrangeAfterInsert(value: false);
				PostInsertScopes.Reset();
				SettingsRuntime.SetRouteByContents(value: false);
				SettingsRuntime.SetReferenceTabNames(value: false);
				SettingsRuntime.SetInsertStatus(value: true);
				SettingsRuntime.SetIncludeHiddenPages(value: false);
				SettingsRuntime.SetAutoInsert(value: false);
				SettingsRuntime.SetShortcutPreserve(value: false);
				SettingsRuntime.SetDefaultOrientation(value: false);
				Model.Reset();
				SettingsRuntime.SetBatch(value: false);
				SettingsRuntime.SetScope(ArrangeShortcutScope.AllOpen);
				SettingsRuntime.SetPreserve(value: true);
				SettingsRuntime.SetMenuTop(value: false);
				SettingsRuntime.SetNotifications(value: false);
				_consumedShortcutFrame = Time.frameCount;
				if (Save())
				{
					_status = "";
				}
				break;
			case SettingsAction.Close:
				Close();
				break;
			}
		}
		catch (Exception ex)
		{
			_status = T("保存或菜单刷新失败，请查看模组日志。", "Save or menu refresh failed; see mod log.");
			MonoLog.Warning("Settings action " + action.ToString() + ": " + ex.Message);
		}
	}

	private void Styles()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Expected O, but got Unknown
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected O, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Expected O, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Expected O, but got Unknown
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Expected O, but got Unknown
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Expected O, but got Unknown
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected O, but got Unknown
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Expected O, but got Unknown
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Expected O, but got Unknown
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected O, but got Unknown
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		if (_label != null)
		{
			return;
		}
		_label = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)3
		};
		_button = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)4
		};
		_heading = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)3
		};
		_hint = new GUIStyle(GUI.skin.label)
		{
			wordWrap = true,
			alignment = (TextAnchor)0
		};
		_title = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)4
		};
		_child = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)3
		};
		_auxCenter = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)4
		};
		_experiment = new GUIStyle(GUI.skin.label)
		{
			wordWrap = false,
			alignment = (TextAnchor)4
		};
		GUIStyle[] array = (GUIStyle[])(object)new GUIStyle[8] { _label, _button, _heading, _hint, _title, _child, _auxCenter, _experiment };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].padding = new RectOffset(0, 0, 0, 0);
			SmartGuiFont.Apply(array[i]);
		}
		_circle = new Texture2D(32, 32, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61
		};
		for (int j = 0; j < 32; j++)
		{
			for (int k = 0; k < 32; k++)
			{
				float num = (float)k - 15.5f;
				float num2 = (float)j - 15.5f;
				_circle.SetPixel(k, j, new Color(1f, 1f, 1f, Math.Max(0f, Math.Min(1f, 16f - (float)Math.Sqrt(num * num + num2 * num2)))));
			}
		}
		_circle.Apply();
	}

	private static void Fill(Rect rect, Color color, Texture2D? texture = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Color color2 = GUI.color;
		try
		{
			GUI.color = color;
			GUI.DrawTexture(rect, (Texture)(object)(texture ?? Texture2D.whiteTexture));
		}
		finally
		{
			GUI.color = color2;
		}
	}

	private void Label(Rect rect, string text, Color color, GUIStyle? style = null)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (style == null)
		{
			style = _label;
		}
		style.normal.textColor = color;
		GUI.Label(rect, text, style);
	}

	private void Group(float y, string cn, string en)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		GroupAt(Local(20f, y, 530f, 20f), T(cn, en), MainScale);
	}

	private void GroupAt(Rect r, string text, float scale)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		float num = Math.Min(r.width - 12f * scale, _heading.CalcSize(new GUIContent(text)).x);
		FitLabel(new Rect(r.x, r.y, num, r.height), text, SettingsVisualStyle.Muted, _heading);
		Fill(new Rect(r.x + num + 12f * scale, r.y + r.height / 2f, Math.Max(0f, r.width - num - 12f * scale), 1f), SettingsVisualStyle.Edge);
	}

	private void Control(SettingsAction action, string text, bool? value = null, bool radio = false)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		Rect r = Bounds(action);
		bool flag = ActionEnabled(action);
		bool flag2 = flag && Hovered(r);
		bool flag3 = (((uint)(action - 10) <= 1u || (uint)(action - 26) <= 1u || action == SettingsAction.ReferenceTabNames) ? true : false);
		bool flag4 = flag3;
		Color color = ((!flag) ? SettingsVisualStyle.Disabled : (flag4 ? SettingsVisualStyle.ChildColor : SettingsVisualStyle.TextColor));
		if (value.HasValue)
		{
			float num = 14f * MainScale;
			DrawMark(new Rect(r.x, r.y + (r.height - num) / 2f, num, num), value.Value, flag, radio, flag2);
			FitLabel(new Rect(r.x + 23f * MainScale, r.y, r.width - 23f * MainScale, r.height), text, color, flag4 ? _child : _label);
		}
		else
		{
			Frame(r, (!flag) ? SettingsVisualStyle.Disabled : (flag2 ? SettingsVisualStyle.Accent : SettingsVisualStyle.Edge), (flag2 && _pressed == action) ? SettingsVisualStyle.ButtonPressed : SettingsVisualStyle.ButtonBackground);
			FitLabel(r, text, color, _button);
		}
	}

	private static string Display(SettingsHotkey key)
	{
		if (!key.Bound)
		{
			return T("未绑定", "Unbound");
		}
		return key.ToString();
	}

	internal void Draw()
	{
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Invalid comparison between Unknown and I4
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		if (!SmartArrangeMod.Lifecycle.Enabled || !Application.isFocused || !Model.IsOpen || !StartupCompatibility.Available(CompatFeature.SettingsInput))
		{
			return;
		}
		bool enabled = GUI.enabled;
		bool changed = GUI.changed;
		Matrix4x4 matrix = GUI.matrix;
		int depth = GUI.depth;
		Color color = GUI.color;
		Color contentColor = GUI.contentColor;
		try
		{
			GUI.enabled = true;
			GUI.color = Color.white;
			GUI.contentColor = Color.white;
			GUI.matrix = Matrix4x4.identity;
			GUI.depth = -20000;
			if (Event.current == null)
			{
				return;
			}
			if ((int)Event.current.type != 7)
			{
				if (_fixedPage)
				{
					DrawSearchInput(Event.current);
				}
				return;
			}
			if (_lastChinese != Chinese || _lastRussian != GameLanguage.Russian)
			{
				_lastChinese = Chinese;
				_lastRussian = GameLanguage.Russian;
				_arrangeStatus = "";
				_status = "";
			}
			Styles();
			if (_fixedPage)
			{
				DrawFixedPage();
				_paintedFrame = Time.frameCount;
				DrawSearchInput(Event.current);
				return;
			}
			float mainScale = MainScale;
			SetVisualFonts(mainScale);
			MeasureLayout();
			Rect val = Panel();
			Frame(val, SettingsVisualStyle.Edge, SettingsVisualStyle.Background);
			GUI.BeginGroup(val);
			_drawingClip = true;
			DrawMainPage();
			_paintedFrame = Time.frameCount;
			if (Math.Max(0f, LayoutHeight - val.height / mainScale) > 0f)
			{
				Rect track = default(Rect);
				track = new Rect(val.width - 4f - 4f, 4f, 4f, val.height - 8f);
				ScrollVisual(track, LayoutHeight * mainScale - 8f, _mainScroll * mainScale);
			}
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Settings GUI: " + ex.Message);
		}
		finally
		{
			if (_drawingClip)
			{
				GUI.EndGroup();
				_drawingClip = false;
			}
			GUI.enabled = enabled;
			GUI.changed = changed;
			GUI.color = color;
			GUI.contentColor = contentColor;
			GUI.matrix = matrix;
			GUI.depth = depth;
		}
	}

	internal void Dispose()
	{
		Close();
		if ((Object)(object)_circle != (Object)null)
		{
			Object.Destroy((Object)(object)_circle);
		}
		_circle = null;
		_label = (_button = (_heading = (_title = (_hint = (_child = (_auxCenter = (_experiment = null)))))));
	}

	internal void Close()
	{
		_diagnosticsCopied = false;
		_afterScopePressed = "";
		LeaveFixedPage();
		Model.IsOpen = false;
		Model.Capture = SettingsBinding.None;
		CancelPointerPress();
		_consumedShortcutFrame = (_paintedFrame = -1);
		_panelTop = null;
		_mainScroll = 0f;
		GUIUtility.keyboardControl = 0;
	}

	internal void SceneChanged()
	{
		Close();
		_blockedPointerFrame = (_blockedCancelFrame = -1);
	}
}
