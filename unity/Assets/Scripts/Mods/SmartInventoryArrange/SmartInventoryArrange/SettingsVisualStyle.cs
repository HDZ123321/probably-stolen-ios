using System;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SettingsVisualStyle
{
	internal const float Width = 570f;

	internal const float Padding = 20f;

	internal const float TopPadding = 14f;

	internal const float BottomPadding = 20f;

	internal const float ScreenMargin = 10f;

	internal const float ContentWidth = 530f;

	internal const float Right = 550f;

	internal const float MinimumScale = 0.1f;

	internal const int MinimumFontSize = 10;

	internal const int TitleFont = 18;

	internal const int ParentChineseFont = 15;

	internal const int ParentOtherFont = 14;

	internal const int ChildChineseFont = 14;

	internal const int ChildOtherFont = 13;

	internal const int AuxiliaryFont = 12;

	internal const int ExperimentFont = 11;

	internal const float TitleHeight = 30f;

	internal const float GroupHeight = 20f;

	internal const float FirstGroupGap = 12f;

	internal const float GroupGap = 18f;

	internal const float GroupAfter = 8f;

	internal const float GroupLineGap = 12f;

	internal const float RowHeight = 24f;

	internal const float OptionGap = 6f;

	internal const float HintGap = 2f;

	internal const float DescriptionLine = 18f;

	internal const float FunctionGap = 12f;

	internal const float ChildGap = 6f;

	internal const float MarkerSize = 14f;

	internal const float MarkerDot = 6f;

	internal const float MarkerTextGap = 9f;

	internal const float MarkerGutter = 23f;

	internal const float ChildX = 43f;

	internal const float ChildWidth = 507f;

	internal const float CardPaddingX = 12f;

	internal const float CardPaddingY = 8f;

	internal const float CardGap = 8f;

	internal const float InlineGap = 8f;

	internal const float LinkGap = 10f;

	internal const float KeyPadding = 10f;

	internal const float KeyMinWidth = 48f;

	internal const float KeyHeight = 24f;

	internal const float ShortcutGroupGap = 28f;

	internal const float ButtonPadding = 10f;

	internal const float SelectHeight = 24f;

	internal const float CloseWidth = 96f;

	internal const float CloseHeight = 28f;

	internal const float FooterGap = 22f;

	internal const float TagHeight = 24f;

	internal const float TagLeft = 4f;

	internal const float TagRight = 6f;

	internal const float TagCheck = 8f;

	internal const float TagTextGap = 4f;

	internal const float TagGap = 4f;

	internal const float TagStep = 28f;

	internal const float BadgeHeight = 16f;

	internal const float BadgePadding = 5f;

	internal const float Border = 1f;

	internal const float ScrollbarWidth = 4f;

	internal const float ScrollbarMinThumb = 20f;

	internal const float ScrollbarInset = 4f;

	internal const float ScrollbarHitWidth = 10f;

	internal const float LinkUnderlineOffset = 4f;

	internal const float DashLength = 4f;

	internal const float DashGap = 3f;

	internal const float SearchPadding = 7f;

	internal const float SearchHeight = 28f;

	internal const float RuleMaxHeight = 600f;

	internal const float RuleMinHeight = 120f;

	internal const float BackHeight = 24f;

	internal const float BackTitleGap = 4f;

	internal const float TitleHintGap = 6f;

	internal const float ListRowHeight = 32f;

	internal const float ListButtonInset = 4f;

	internal const float RemoveSize = 20f;

	internal const float RemoveGap = 8f;

	internal const float ListColumnGap = 6f;

	internal const float NameFraction = 0.62f;

	internal const float ChipViewportHeight = 80f;

	internal const float PickerWidth = 440f;

	internal const float PickerMaxHeight = 280f;

	internal const float PickerMinHeight = 80f;

	internal const float PickerPadding = 10f;

	internal const float MainWheelStep = 40f;

	internal const int SearchMaxLength = 120;

	internal const int PickerWheelRows = 3;

	internal const int CircleTextureSize = 32;

	internal static readonly Color TextColor = new Color(0.92f, 0.94f, 0.96f, 1f);

	internal static readonly Color Muted = new Color(29f / 51f, 52f / 85f, 56f / 85f, 1f);

	internal static readonly Color ChildColor = new Color(22f / 51f, 0.47058824f, 44f / 85f, 1f);

	internal static readonly Color Disabled = new Color(0.36f, 0.39f, 0.43f, 1f);

	internal static readonly Color Accent = new Color(0.38f, 0.78f, 0.91f, 1f);

	internal static readonly Color Background = new Color(0.07450981f, 0.09019608f, 0.11372549f, 1f);

	internal static readonly Color Edge = new Color(0.2509804f, 0.2901961f, 29f / 85f, 1f);

	internal static readonly Color CardSelected = new Color(0.055f, 0.09f, 0.115f, 1f);

	internal static readonly Color TagSelected = new Color(0.08627451f, 7f / 51f, 0.16862746f, 1f);

	internal static readonly Color RowHover = new Color(0.09019608f, 0.10980392f, 7f / 51f, 1f);

	internal static readonly Color MarkBackground = new Color(0.08f, 0.1f, 0.13f, 1f);

	internal static readonly Color KeyBackground = new Color(0.12f, 0.15f, 0.19f, 1f);

	internal static readonly Color Gold = new Color(0.95f, 0.7f, 0.38f, 1f);

	internal static readonly Color ButtonBackground = new Color(0.13f, 0.16f, 0.2f, 1f);

	internal static readonly Color ButtonPressed = new Color(0.15f, 0.3f, 0.36f, 1f);

	internal static readonly Color SearchBackground = new Color(0.1f, 0.12f, 0.15f, 1f);

	internal static readonly Color TrackColor = new Color(0.16f, 0.19f, 0.23f, 1f);

	internal static readonly Color MovableSelected = new Color(0.22745098f, 22f / 85f, 0.3019608f, 1f);

	internal static readonly Color SelectedText = new Color(0.05f, 0.12f, 0.15f, 1f);

	internal static readonly Color RemoveHover = new Color(8f / 51f, 16f / 85f, 0.22745098f, 1f);

	internal static int FontSize(SettingsTextRole role, float scale, bool chinese)
	{
		return Math.Max(10, (int)(scale * (float)(role switch
		{
			SettingsTextRole.Title => 18, 
			SettingsTextRole.Parent => chinese ? 15 : 14, 
			SettingsTextRole.Child => chinese ? 14 : 13, 
			SettingsTextRole.Experiment => 11, 
			_ => 12, 
		})));
	}
}
