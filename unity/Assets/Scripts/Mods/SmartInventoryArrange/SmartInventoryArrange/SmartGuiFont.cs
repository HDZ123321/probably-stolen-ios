using TMPro;
using UnityEngine;

namespace SmartInventoryArrange;

/// <summary>
/// Gives the mod's IMGUI styles a font that actually has CJK glyphs.
/// </summary>
/// <remarks>
/// Every style this mod builds starts from <c>GUI.skin.label</c>, whose font is Unity's
/// built-in Arial clone. That font carries no CJK glyphs at all, so the thousand-odd
/// Chinese strings in the settings window, the intro notices and the status bar render as
/// empty boxes. The TMP side of the game already handles this through
/// <c>ScriptFontSwap</c> plus the fallback chain on the Noto assets, but IMGUI never goes
/// through TMP: it draws with <c>GUIStyle.font</c> and nothing else.
///
/// <c>TMP_FontAsset.sourceFontFile</c> hands back the legacy <c>Font</c> the atlas was
/// generated from, and the game ships Noto Sans SC/JP/KR as dynamic atlases with their
/// TTF still attached, so the font we want is already in the build. That path is exact:
/// no OS font-name guessing, no extra megabytes. <see cref="Font.CreateDynamicFontFromOSFont(string[], int)"/>
/// stays as a fallback for the case where the source font was stripped.
/// </remarks>
internal static class SmartGuiFont
{
	private static Font? _font;

	private static bool _resolved;

	private static readonly string[] Candidates = new string[10]
	{
		"PingFang SC",
		"Hiragino Sans GB",
		"Heiti SC",
		"STHeiti",
		"Noto Sans CJK SC",
		"Noto Sans SC",
		"Source Han Sans SC",
		"Microsoft YaHei",
		"SimHei",
		"Arial Unicode MS"
	};

	internal static Font? Get()
	{
		if (_resolved)
		{
			return _font;
		}
		_resolved = true;
		_font = FromGameFonts();
		if ((Object)(object)_font == (Object)null)
		{
			_font = FromOs();
		}
		if ((Object)(object)_font == (Object)null)
		{
			MonoLog.Warning("No font with CJK glyphs for the settings window; IMGUI text will show empty boxes.");
		}
		return _font;
	}

	private static Font? FromGameFonts()
	{
		try
		{
			FontLoader? loader = FontLoader.Instance;
			if ((Object)(object)loader == (Object)null)
			{
				return null;
			}
			Font? font = SourceFont(loader.simplifiedChineseFont) ?? SourceFont(loader.japaneseFont) ?? SourceFont(loader.koreanFont);
			if ((Object)(object)font == (Object)null)
			{
				return null;
			}
			return font;
		}
		catch (System.Exception error)
		{
			MonoLog.Warning("Could not borrow the game's CJK font: " + error.Message);
			return null;
		}
	}

	private static Font? SourceFont(TMP_FontAsset? asset)
	{
		if ((Object)(object)asset == (Object)null)
		{
			return null;
		}
		Font? source = asset.sourceFontFile;
		return ((Object)(object)source == (Object)null) ? null : source;
	}

	private static Font? FromOs()
	{
		try
		{
			return Font.CreateDynamicFontFromOSFont(Candidates, 16);
		}
		catch (System.Exception error)
		{
			MonoLog.Warning("No OS font with CJK glyphs for the settings window: " + error.Message);
			return null;
		}
	}

	internal static void Apply(GUIStyle? style)
	{
		if (style == null)
		{
			return;
		}
		Font? font = Get();
		if ((Object)(object)font != (Object)null)
		{
			style.font = font;
		}
	}
}
