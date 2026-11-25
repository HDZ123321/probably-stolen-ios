using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class CrimeBar
{
	private const string NodeName = "BetterCashierCrimeBar";

	private const float Height = 26f;

	private static RectTransform barRect;

	private static RectTransform iconRect;

	private static TextMeshProUGUI label;

	private static float barPixelWidth;

	private static string lastBody;

	private static bool hasOriginalPadding;

	private static int originalPaddingBottom;

	private static int originalPaddingContentId;

	private static BargainPreviewKind seenKind;

	private static int seenPercent;

	private static bool seenActive;

	private static float nextFullCheck;

	internal static void Apply(TabletFrame frame, float width)
	{
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		barRect = null;
		iconRect = null;
		label = null;
		lastBody = null;
		seenActive = BargainPreview.Active;
		seenKind = BargainPreview.Kind;
		seenPercent = BargainPreview.Percent;
		nextFullCheck = Time.unscaledTime + 1f;
		try
		{
			if ((Object)(object)frame == (Object)null || (Object)(object)frame.body == (Object)null)
			{
				return;
			}
			FitContentPadding(frame, withBar: false);
			Transform parent = ((Transform)frame.body).parent;
			if ((Object)(object)parent == (Object)null)
			{
				return;
			}
			RectTransform val = (RectTransform)(object)((parent is RectTransform) ? parent : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			float num = width;
			if (!TryBounds(val, frame.body, out var top, out var bottom))
			{
				return;
			}
			if (frame.body.sizeDelta.x > 1f)
			{
				num = frame.body.sizeDelta.x;
			}
			for (int num2 = parent.childCount - 1; num2 >= 0; num2--)
			{
				Transform child = parent.GetChild(num2);
				if (!((Object)(object)child == (Object)null) && !(((Object)child).name != "BetterCashierCrimeBar"))
				{
					((Component)child).gameObject.SetActive(false);
					Object.Destroy((Object)(object)((Component)child).gameObject);
				}
			}
			if (!ModSettings.Get(SettingKey.ShowCrimeValue) || !CrimePreview.HasCrimeItem())
			{
				return;
			}
			long num3 = CrimePreview.EstimateSaleCrime();
			if (num3 <= 0 || bottom - top <= 32f)
			{
				return;
			}
			float num4 = bottom;
			bool flag = false;
			Transform obj = parent.Find("SeparatorBottom");
			RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val2 != (Object)null && TryTopDown(val, val2, out var top2) && top2 > top + 10f && top2 < bottom + 40f)
			{
				num4 = top2;
				flag = true;
			}
			float num5 = FirstFooterRowTop(val, frame, num4);
			if (num5 + 0.5f < num4)
			{
				return;
			}
			float num6 = num4;
			float num7 = num6 - 26f;
			if (num7 <= top + 2f)
			{
				return;
			}
			RectTransform val3 = TabletUI.NewRect(parent, "BetterCashierCrimeBar", 0f, num7, num, 26f);
			if ((Object)(object)val3 == (Object)null)
			{
				return;
			}
			TabletUI.NewStretched((Transform)(object)val3, "Plate", ((TabletSkin)frame).tagRounded, TabletStyle.BARGAIN_RED);
			string text = LocText.CrimeLabelPrefix + num3;
			TextMeshProUGUI val4 = TabletUI.NewText((TabletSkin)(object)frame, (Transform)(object)val3, "Text", 0f, 0f, num, 26f, (FontRole)0, 18f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, false);
			if ((Object)(object)val4 == (Object)null)
			{
				return;
			}
			((TMP_Text)val4).text = text;
			((TMP_Text)val4).enableAutoSizing = false;
			bool activeInHierarchy = ((Component)val4).gameObject.activeInHierarchy;
			float num8 = 0f;
			if (activeInHierarchy)
			{
				try
				{
					num8 = TabletUI.MeasureWidth(val4, text);
				}
				catch (Exception)
				{
					num8 = 0f;
				}
			}
			if (num8 <= 1f)
			{
				num8 = Mathf.Max(40f, (float)text.Length * 16f * 0.62f);
			}
			num8 = Mathf.Min(num8, Mathf.Max(40f, num - 40f));
			float num9 = 21f + num8;
			float num10 = Mathf.Max(2f, (num - num9) * 0.5f);
			Sprite val5 = WarningSprite(frame);
			if ((Object)(object)val5 != (Object)null)
			{
				Image val6 = TabletUI.NewImage((Transform)(object)val3, "Icon", num10, 5f, 16f, 16f, val5, Color.white, false);
				iconRect = (((Object)(object)val6 != (Object)null) ? ((Graphic)val6).rectTransform : null);
			}
			WildNetworkUI.SetRect(((TMP_Text)val4).rectTransform, num10 + (((Object)(object)val5 != (Object)null) ? 21f : 0f), 0f, num8 + 6f, 26f);
			((TMP_Text)val4).alignment = (TextAlignmentOptions)4097;
			barRect = val3;
			label = val4;
			barPixelWidth = num;
			lastBody = (activeInHierarchy ? text : null);
			if ((Object)(object)((Component)val3).GetComponent<CrimeBarTicker>() == (Object)null)
			{
				((Component)val3).gameObject.AddComponent<CrimeBarTicker>();
			}
			if (ModLogger.Verbose)
			{
				ModLogger.Msg("涉案长条: 条=" + num7.ToString("F0") + ".." + num6.ToString("F0") + " 装饰条=" + (flag ? num4.ToString("F0") : "无") + " 首行=" + num5.ToString("F0") + " body=" + top.ToString("F0") + ".." + bottom.ToString("F0"));
			}
			FitContentPadding(frame, withBar: true);
			((Transform)val3).SetAsLastSibling();
		}
		catch (Exception ex2)
		{
			ModLogger.Error("涉案金额长条失败: " + ex2);
		}
	}

	internal static void Refresh()
	{
		try
		{
			if ((Object)(object)label == (Object)null || (Object)(object)barRect == (Object)null)
			{
				return;
			}
			bool active = BargainPreview.Active;
			if (active == seenActive && (!active || (seenKind == BargainPreview.Kind && seenPercent == BargainPreview.Percent)) && Time.unscaledTime < nextFullCheck)
			{
				return;
			}
			nextFullCheck = Time.unscaledTime + 1f;
			seenActive = active;
			seenKind = BargainPreview.Kind;
			seenPercent = BargainPreview.Percent;
			long num = CrimePreview.EstimateSaleCrime();
			if (num <= 0)
			{
				if (!BargainPreview.Active)
				{
					Hide();
				}
				return;
			}
			string text = LocText.CrimeLabelPrefix + num;
			if (!string.Equals(text, lastBody, StringComparison.Ordinal))
			{
				lastBody = text;
				((TMP_Text)label).text = text;
				LayoutContent();
			}
		}
		catch (Exception)
		{
		}
	}

	internal static void Hide()
	{
		if ((Object)(object)barRect != (Object)null && ((Component)barRect).gameObject.activeInHierarchy)
		{
			((Component)barRect).gameObject.SetActive(false);
		}
		FitContentPadding(null, withBar: false);
		barRect = null;
		iconRect = null;
		label = null;
		lastBody = null;
	}

	private static void LayoutContent()
	{
		if (!((Object)(object)label == (Object)null) && !((Object)(object)barRect == (Object)null))
		{
			float num = 0f;
			try
			{
				num = TabletUI.MeasureWidth(label, ((TMP_Text)label).text);
			}
			catch (Exception)
			{
				num = 0f;
			}
			if (num <= 1f)
			{
				num = barPixelWidth * 0.5f;
			}
			num = Mathf.Min(num, Mathf.Max(40f, barPixelWidth - 40f));
			bool flag = (Object)(object)iconRect != (Object)null;
			float num2 = (flag ? 21f : 0f) + num;
			float num3 = Mathf.Max(2f, (barPixelWidth - num2) * 0.5f);
			if (flag)
			{
				WildNetworkUI.SetRect(iconRect, num3, 5f, 16f, 16f);
			}
			WildNetworkUI.SetRect(((TMP_Text)label).rectTransform, num3 + (flag ? 21f : 0f), 0f, num + 6f, 26f);
			((TMP_Text)label).alignment = (TextAlignmentOptions)4097;
		}
	}

	private static Sprite WarningSprite(TabletFrame frame)
	{
		try
		{
			CustomUIManager instance = CustomUIManager.Instance;
			if ((Object)(object)instance != (Object)null && (Object)(object)instance.spriteWarning != (Object)null)
			{
				return instance.spriteWarning;
			}
		}
		catch (Exception)
		{
		}
		if (!((Object)(object)frame != (Object)null))
		{
			return null;
		}
		return ((TabletSkin)frame).infoRed;
	}

	private static bool TryBounds(RectTransform host, RectTransform child, out float top, out float bottom)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		top = 0f;
		bottom = 0f;
		if ((Object)(object)host == (Object)null || (Object)(object)child == (Object)null)
		{
			return false;
		}
		try
		{
			Bounds val = RectTransformUtility.CalculateRelativeRectTransformBounds((Transform)(object)host, (Transform)(object)child);
			Rect rect = host.rect;
			float yMax = rect.yMax;
			top = yMax - val.max.y;
			bottom = yMax - val.min.y;
			return bottom > top;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool TryTopDown(RectTransform host, RectTransform child, out float top)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		top = 0f;
		if ((Object)(object)host == (Object)null || (Object)(object)child == (Object)null)
		{
			return false;
		}
		try
		{
			Bounds val = RectTransformUtility.CalculateRelativeRectTransformBounds((Transform)(object)host, (Transform)(object)child);
			Rect rect = host.rect;
			top = rect.yMax - val.max.y;
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void FitContentPadding(TabletFrame frame, bool withBar)
	{
		try
		{
			if ((Object)(object)frame == (Object)null)
			{
				NegociationUIManager instance = NegociationUIManager.Instance;
				if ((Object)(object)instance == (Object)null || (Object)(object)instance.uiObject == (Object)null)
				{
					return;
				}
				frame = instance.uiObject.GetComponent<TabletFrame>();
			}
			if ((Object)(object)frame == (Object)null || (Object)(object)frame.content == (Object)null)
			{
				return;
			}
			RectTransform val = (((Object)(object)frame.scroll != (Object)null && (Object)(object)frame.scroll.content != (Object)null) ? frame.scroll.content : frame.content);
			HorizontalOrVerticalLayoutGroup component = ((Component)val).GetComponent<HorizontalOrVerticalLayoutGroup>();
			if ((Object)(object)component == (Object)null)
			{
				if (ModLogger.Verbose)
				{
					ModLogger.Msg("涉案长条: content 上没有 LayoutGroup，无法给列表留白（长条会叠住最后一张卡）");
				}
				return;
			}
			int instanceID = ((Object)val).GetInstanceID();
			if (!hasOriginalPadding || originalPaddingContentId != instanceID)
			{
				originalPaddingBottom = ((LayoutGroup)component).padding.bottom;
				originalPaddingContentId = instanceID;
				hasOriginalPadding = true;
			}
			int num = originalPaddingBottom + (withBar ? Mathf.RoundToInt(26f) : 0);
			if (((LayoutGroup)component).padding.bottom != num)
			{
				RectOffset padding = ((LayoutGroup)component).padding;
				padding.bottom = num;
				((LayoutGroup)component).padding = padding;
				LayoutRebuilder.MarkLayoutForRebuild(val);
				if (ModLogger.Verbose)
				{
					ModLogger.Msg("涉案长条: 内容底部留白 " + originalPaddingBottom + "→" + num + "（视口未改动）");
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("涉案长条: 调整内容留白失败 " + ex);
		}
	}

	private static float FirstFooterRowTop(RectTransform host, TabletFrame frame, float fallback)
	{
		if ((Object)(object)host == (Object)null || (Object)(object)frame == (Object)null || (Object)(object)frame.footer == (Object)null)
		{
			return fallback;
		}
		float num = float.MaxValue;
		for (int i = 0; i < ((Transform)frame.footer).childCount; i++)
		{
			Transform child = ((Transform)frame.footer).GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((Object)(object)val == (Object)null) && ((Component)val).gameObject.activeInHierarchy && !(((Object)val).name == "BetterCashierCrimeBar") && TryTopDown(host, val, out var top) && top < num)
			{
				num = top;
			}
		}
		if (num != float.MaxValue)
		{
			return num;
		}
		return fallback;
	}
}
