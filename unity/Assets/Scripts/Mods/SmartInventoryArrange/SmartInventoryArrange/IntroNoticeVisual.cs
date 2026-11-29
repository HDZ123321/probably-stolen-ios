using System;
using System.Linq;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class IntroNoticeVisual
{
	private static GUIStyle? _title;

	private static GUIStyle? _body;

	private static GUIStyle? _footer;

	private static string _text = "";

	private static string _heading = "";

	private static string _lead = "";

	private static string _action = "";

	private static string _foot = "";

	private static bool _settings;

	private static bool _release;

	private static float _width;

	private static float _available;

	private static float _height;

	private static float _headingWidth;

	private static float _headingHeight;

	private static float _leadHeight;

	private static float _actionHeight;

	private static float _footHeight;

	private static float _keyX;

	private static float _keyWidth;

	private static float _keyHeight;

	internal static float Measure(string text, float width, float available, bool settings = false, bool release = false)
	{
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Expected O, but got Unknown
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Expected O, but got Unknown
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Expected O, but got Unknown
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Expected O, but got Unknown
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Expected O, but got Unknown
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Expected O, but got Unknown
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Expected O, but got Unknown
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Expected O, but got Unknown
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		if (_body != null && _text == text && _width == width && _available == available && _settings == settings && _release == release)
		{
			return _height;
		}
		_text = text;
		_width = width;
		_available = available;
		_settings = settings;
		_release = release;
		if (_title == null)
		{
			_title = Style(wrap: false);
		}
		if (_body == null)
		{
			_body = Style(wrap: true);
		}
		if (_footer == null)
		{
			_footer = Style(wrap: true);
		}
		string[] array = text.Split('\n');
		_heading = ((settings || release) ? array[0] : GameLanguage.Text("你知道吗：", "Did you know?"));
		_lead = (release ? array[1] : (settings ? array[2] : array[0].Substring(_heading.Length).TrimStart()));
		_action = (release ? "" : array[1]);
		_foot = string.Join("\n", array.Skip(settings ? 3 : 2));
		float num = Math.Max(1f, width - 24f);
		string text2 = SettingsRuntime.Gui?.Model.Open.ToString() ?? "F6";
		int num2 = _action.IndexOf(text2, StringComparison.Ordinal);
		for (int num3 = 16; num3 >= 10; num3--)
		{
			_body.fontSize = num3;
			_title.fontSize = Math.Max(10, num3 - 1);
			_footer.fontSize = Math.Max(10, num3 - 2);
			_headingWidth = _title.CalcSize(new GUIContent(_heading)).x + 10f;
			_headingHeight = _title.CalcSize(new GUIContent(_heading)).y + 4f;
			_leadHeight = _body.CalcHeight(new GUIContent(_lead), num);
			_actionHeight = _body.CalcHeight(new GUIContent(_action), num);
			_footHeight = _footer.CalcHeight(new GUIContent(_foot), num);
			_keyX = ((num2 < 0) ? 0f : (_body.CalcSize(new GUIContent(_action.Substring(0, num2))).x - 3f));
			_keyWidth = ((num2 < 0) ? 0f : (_body.CalcSize(new GUIContent(text2)).x + 6f));
			_keyHeight = _body.CalcSize(new GUIContent(text2)).y;
			_height = 10f + _headingHeight + 8f + _leadHeight + 8f + _footHeight + 12f + (release ? 0f : (_actionHeight + 10f));
			if (_height <= available && _keyX + _keyWidth <= num)
			{
				break;
			}
		}
		string text3 = GameLanguage.Text("物品不旋转，保持原版方向", "Do not rotate items; keep vanilla orientation");
		if (!settings && !release)
		{
			_action = _action.Replace(text3, "<color=#8AD5EB>" + text3 + "</color>");
		}
		_title.normal.textColor = new Color(0.9490196f, 0.7019608f, 0.38039216f, 1f);
		_body.normal.textColor = new Color(0.9f, 0.94f, 0.96f, 1f);
		_footer.normal.textColor = new Color(0.7607843f, 0.79607844f, 0.8235294f, 1f);
		return _height;
	}

	private static GUIStyle Style(bool wrap)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0034: Expected O, but got Unknown
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			wordWrap = wrap,
			richText = true,
			alignment = (TextAnchor)0,
			padding = new RectOffset(0, 0, 0, 0)
		};
		SmartGuiFont.Apply(gUIStyle);
		return gUIStyle;
	}

	internal static void Draw(Rect rect, float remaining)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		float num = rect.x + 12f;
		float num2 = rect.y + 10f;
		float num3 = Math.Max(1f, rect.width - 24f);
		Fill(new Rect(num - 1f, num2, _headingWidth, _headingHeight), new Color(23f / 85f, 0.2f, 11f / 85f, 1f));
		GUI.Label(new Rect(num + 4f, num2 + 2f, _headingWidth - 10f, _headingHeight - 4f), _heading, _title);
		num2 += _headingHeight + 8f;
		if (!_settings)
		{
			GUI.Label(new Rect(num, num2, num3, _leadHeight), _lead, _body);
			num2 += _leadHeight + 8f;
		}
		if (_keyWidth > 0f)
		{
			Fill(new Rect(num + _keyX, num2 + 1f, _keyWidth, _keyHeight - 2f), new Color(0.3372549f, 33f / 85f, 0.44313726f, 1f));
			Fill(new Rect(num + _keyX + 1f, num2 + 2f, _keyWidth - 2f, _keyHeight - 4f), new Color(0.14509805f, 0.18039216f, 11f / 51f, 1f));
		}
		if (!_release)
		{
			GUI.Label(new Rect(num, num2, num3, _actionHeight), _action, _body);
			num2 += _actionHeight + 10f;
		}
		if (_settings)
		{
			GUI.Label(new Rect(num, num2 - 2f, num3, _leadHeight), _lead, _body);
			num2 += _leadHeight + 8f;
		}
		GUI.Label(new Rect(num, num2, num3, _footHeight), _foot, _footer);
		Rect rect2 = default(Rect);
		rect2 = new Rect(rect.x + 1f, rect.y + rect.height - 3f, rect.width - 2f, 2f);
		Fill(rect2, new Color(0.2f, 0.24f, 0.28f, 1f));
		Fill(new Rect(rect2.x, rect2.y, rect2.width * remaining, rect2.height), new Color(0.38039216f, 0.78039217f, 0.9098039f, 1f));
	}

	private static void Fill(Rect rect, Color color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		GUI.color = color;
		GUI.DrawTexture(rect, (Texture)(object)Texture2D.whiteTexture);
		GUI.color = Color.white;
	}

	internal static void Reset()
	{
		_title = (_body = (_footer = null));
		_text = "";
	}
}
