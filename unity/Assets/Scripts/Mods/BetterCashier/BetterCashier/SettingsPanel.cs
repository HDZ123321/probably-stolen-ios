using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace BetterCashier;

internal static class SettingsPanel
{
	private sealed class Row
	{
		public int category;

		public RectTransform rect;

		public bool numeric;

		public bool cycle;

		public SettingKey key;

		public ScaleKey scale;

		public TabletButton button;

		public TabletButton minus;

		public TabletButton plus;

		public TextMeshProUGUI name;

		public TextMeshProUGUI state;
	}

	private const string WindowId = "better_cashier_settings";

	private const float RowWidth = 290f;

	private const float RowHeight = 62f;

	private const float RowGap = 10f;

	private const float TabHeight = 34f;

	private const float TabGap = 6f;

	private const float RowLeft = 12f;

	private const float LineGap = 8f;

	private static GameObject ui;

	private static BargainPanelFrame frame;

	private static readonly List<Row> rows = new List<Row>();

	private static int category;

	private static float rowsTopPad;

	private static float dividerBottom;

	private static readonly TabletButton[] tabs = (TabletButton[])(object)new TabletButton[5];

	private static readonly TextMeshProUGUI[] tabLabels = (TextMeshProUGUI[])(object)new TextMeshProUGUI[5];

	private static readonly float[] tabWidths = new float[5];

	private static TabletButton resetButton;

	private static TextMeshProUGUI resetLabel;

	private static float resetWidth;

	private static TextMeshProUGUI emptyHint;

	private static bool visible;

	private static float scrollViewHeight = 399f;

	private static float bottomLineTop = -1f;

	internal static bool IsOpen
	{
		get
		{
			if (visible && (Object)(object)ui != (Object)null)
			{
				return ui.activeInHierarchy;
			}
			return false;
		}
	}

	internal static bool WantsVisible => visible;

	private static float MakeResetButton(TextMeshProUGUI source)
	{
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Expected O, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = BottomRowParent();
		if ((Object)(object)val == (Object)null || (Object)(object)source == (Object)null)
		{
			return 0f;
		}
		if ((Object)(object)((Transform)val).Find("ResetDefaults") != (Object)null)
		{
			return 0f;
		}
		TabletButton val2 = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val, 0f, 0f, 72f, 34f, string.Empty, (Action)delegate
		{
			ResetDefaults();
		});
		if ((Object)(object)val2 == (Object)null)
		{
			return 0f;
		}
		RectTransform val3 = (RectTransform)((Component)val2).transform;
		((Object)((Component)val3).gameObject).name = "ResetDefaults";
		HideOwnLabel(val2);
		TextMeshProUGUI val4 = CloneText(source, (Transform)(object)val3, "ResetLabel", 0f, 0f, 600f, 34f, 17f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, LocText.ResetDefaults);
		float num = (((Object)(object)val4 != (Object)null) ? ((TMP_Text)val4).preferredWidth : 0f);
		float result = Mathf.Max(72f, Mathf.Ceil(num) + 22f);
		resetButton = val2;
		resetLabel = val4;
		resetWidth = result;
		((Transform)val3).SetAsLastSibling();
		return result;
	}

	private static RectTransform BottomRowParent()
	{
		if (!((Object)(object)frame != (Object)null) || !((Object)(object)frame.inner != (Object)null))
		{
			if (!((Object)(object)frame != (Object)null) || !((Object)(object)frame.groupsHost != (Object)null))
			{
				return null;
			}
			Transform parent = ((Transform)frame.groupsHost).parent;
			return (RectTransform)(object)((parent is RectTransform) ? parent : null);
		}
		return frame.inner;
	}

	private static void MoveBottomLine()
	{
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			RectTransform val = (((Object)(object)frame != (Object)null && (Object)(object)frame.inner != (Object)null) ? frame.inner : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			Transform obj = ((Transform)val).Find("ResetDefaults");
			RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val2 == (Object)null)
			{
				return;
			}
			RectTransform val3 = val;
			RectTransform val4 = FindBottomLine(val3);
			if ((Object)(object)val4 == (Object)null && (Object)(object)ui != (Object)null)
			{
				Transform transform = ui.transform;
				val3 = (RectTransform)(object)((transform is RectTransform) ? transform : null);
				val4 = FindBottomLine(val3);
			}
			if ((Object)(object)val4 == (Object)null)
			{
				ModLogger.Msg("设置面板: 没找到底部装饰线，跳过");
				return;
			}
			float num = TopInParent(val2, val3);
			Rect rect = val4.rect;
			float height = rect.height;
			float num2 = num - 8f - height;
			float num3 = TopInParent(val4, val3);
			if (Mathf.Abs(num3 - num2) < 0.5f)
			{
				bottomLineTop = TopInParent(val4, ((Object)(object)frame.inner != (Object)null) ? frame.inner : val3);
				return;
			}
			val4.anchoredPosition -= new Vector2(0f, num2 - num3);
			bottomLineTop = TopInParent(val4, ((Object)(object)frame.inner != (Object)null) ? frame.inner : val3);
			ModLogger.Msg("设置面板: 底部装饰线下移 " + num3.ToString("F0") + "→" + num2.ToString("F0") + "（高 " + height.ToString("F0") + "）");
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板底部装饰线调整失败: " + ex);
		}
	}

	private static RectTransform FindBottomLine(RectTransform parent)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		RectTransform result = null;
		float num = float.MinValue;
		for (int i = 0; i < ((Transform)parent).childCount; i++)
		{
			Transform child = ((Transform)parent).GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeSelf)
			{
				continue;
			}
			Rect rect = val.rect;
			float width = rect.width;
			rect = val.rect;
			float height = rect.height;
			if (!(width < 120f) && !(height > 10f) && !(width <= height))
			{
				float num2 = TopInParent(val, parent);
				if (!(num2 <= dividerBottom + 30f) && num2 > num)
				{
					result = val;
					num = num2;
				}
			}
		}
		return result;
	}

	private static void RefitScrollArea()
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected O, but got Unknown
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Expected O, but got Unknown
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)frame == (Object)null || (Object)(object)frame.groupsScroll == (Object)null || (Object)(object)frame.groupsHost == (Object)null || (Object)(object)frame.inner == (Object)null)
			{
				return;
			}
			RectTransform inner = frame.inner;
			RectTransform val = (RectTransform)((Component)frame.groupsScroll).transform;
			object obj;
			if (!((Object)(object)frame.groupsScroll.viewport != (Object)null))
			{
				Transform parent = ((Transform)frame.groupsHost).parent;
				obj = ((parent is RectTransform) ? parent : null);
			}
			else
			{
				obj = frame.groupsScroll.viewport;
			}
			RectTransform val2 = (RectTransform)obj;
			if ((Object)(object)val2 == (Object)null || (Object)(object)((Transform)val2).parent == (Object)null || (Object)(object)val2 == (Object)(object)inner)
			{
				ModLogger.Msg("设置面板: 视口结构不认识（viewport=" + (((Object)(object)val2 != (Object)null) ? ((Object)val2).name : "null") + "），跳过滚动区收窄");
				return;
			}
			if ((Object)(object)val2 == (Object)(object)val && (Object)(object)((Transform)frame.groupsHost).parent != (Object)(object)val)
			{
				ModLogger.Msg("设置面板: 视口就是 ScrollRect 但内容不在它下面，跳过滚动区收窄");
				return;
			}
			if ((Object)(object)((Transform)frame.groupsHost).parent != (Object)(object)val2)
			{
				ModLogger.Msg("设置面板: 滚动内容不在视口下面（" + ((Object)((Transform)frame.groupsHost).parent).name + "），裁剪可能不生效");
			}
			float num = dividerBottom + 4f;
			RectTransform val3 = ((!((Object)(object)resetButton != (Object)null)) ? ((!((Object)(object)tabs[3] != (Object)null)) ? ((RectTransform)null) : ((RectTransform)((Component)tabs[3]).transform)) : ((RectTransform)((Component)resetButton).transform));
			Rect rect;
			float num2;
			if (!(bottomLineTop >= 0f))
			{
				if (!((Object)(object)val3 != (Object)null))
				{
					rect = inner.rect;
					num2 = rect.height - 60f;
				}
				else
				{
					num2 = TopInParent(val3, inner) + 8f;
				}
			}
			else
			{
				num2 = bottomLineTop;
			}
			float num3 = num2;
			if (num3 - num < 120f)
			{
				ModLogger.Msg("设置面板: 滚动区可用高度只有 " + (num3 - num).ToString("F0") + "，保持原样");
				return;
			}
			bool flag = (Object)(object)((Component)val2).GetComponent<RectMask2D>() != (Object)null || (Object)(object)((Component)val2).GetComponent<Mask>() != (Object)null;
			FitRectVertical(val2, inner, num, num3);
			if (!flag)
			{
				((Component)val2).gameObject.AddComponent<RectMask2D>();
			}
			rect = val2.rect;
			scrollViewHeight = Mathf.Max(120f, rect.height);
			object obj2;
			if (!((Object)(object)frame.groupsScrollbar != (Object)null))
			{
				obj2 = null;
			}
			else
			{
				Transform transform = ((Component)frame.groupsScrollbar).transform;
				obj2 = ((transform is RectTransform) ? transform : null);
			}
			RectTransform val4 = (RectTransform)obj2;
			bool flag2 = (Object)(object)val4 != (Object)null && (Object)(object)val4 != (Object)(object)val2 && FitRectVertical(val4, inner, num, num3);
			float num4 = TopInParent(frame.groupsHost, inner);
			rowsTopPad = Mathf.Clamp(6f + (num4 - num), 4f, 120f);
			ModLogger.Msg("设置面板: 滚动区收窄 上=" + num.ToString("F0") + " 下=" + num3.ToString("F0") + " 高=" + scrollViewHeight.ToString("F0") + " 行下移=" + rowsTopPad.ToString("F0") + " 裁剪=" + (flag ? "原有" : "新加") + " 滚动条=" + (((Object)(object)val4 == (Object)null) ? "无" : (flag2 ? "已对齐" : "未动")) + " 内容父=" + ((Object)((Transform)frame.groupsHost).parent).name);
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板滚动区调整失败: " + ex);
		}
	}

	private static bool FitRectVertical(RectTransform rt, RectTransform reference, float topDown, float bottomDown)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)rt == (Object)null || (Object)(object)reference == (Object)null || bottomDown - topDown < 1f)
		{
			return false;
		}
		Transform parent = ((Transform)rt).parent;
		RectTransform val = (RectTransform)(object)((parent is RectTransform) ? parent : null);
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		Rect rect = reference.rect;
		float x = rect.min.x;
		rect = reference.rect;
		Vector3 val2 = ((Transform)reference).TransformPoint(new Vector3(x, rect.max.y - topDown, 0f));
		rect = reference.rect;
		float x2 = rect.min.x;
		rect = reference.rect;
		Vector3 val3 = ((Transform)reference).TransformPoint(new Vector3(x2, rect.max.y - bottomDown, 0f));
		Vector3 val4 = ((Transform)val).InverseTransformPoint(val2);
		Vector3 val5 = ((Transform)val).InverseTransformPoint(val3);
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		rt.GetWorldCorners(array);
		Vector3 val6 = ((Transform)val).InverseTransformPoint(array[0]);
		Vector3 val7 = ((Transform)val).InverseTransformPoint(array[2]);
		float x3 = val6.x;
		float num = val7.x - val6.x;
		if (num <= 0.01f)
		{
			return false;
		}
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rect = val.rect;
		float num2 = x3 - rect.min.x;
		float y = val5.y;
		rect = val.rect;
		rt.offsetMin = new Vector2(num2, y - rect.max.y);
		float num3 = x3 + num;
		rect = val.rect;
		float num4 = num3 - rect.max.x;
		float y2 = val4.y;
		rect = val.rect;
		rt.offsetMax = new Vector2(num4, y2 - rect.max.y);
		return true;
	}

	private static void ResetDefaults()
	{
		ModSettings.ResetToDefaults();
		ModLogger.Msg("设置已恢复默认: 宽度缩减=开 面板=左侧 缩放=1/0.75/0.6 堆叠=开 明细=开 快捷议价=开 出售=折扣 购买=加价");
		Refresh();
		Apply();
		ZoomScalePatch.Reapply();
		RedockAll();
	}

	private static void BuildEmptyHint(TextMeshProUGUI source)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)source == (Object)null) && !((Object)(object)frame == (Object)null) && !((Object)(object)frame.groupsHost == (Object)null))
		{
			Color iNK = TabletStyle.INK;
			iNK.a = 0.55f;
			emptyHint = CloneText(source, (Transform)(object)frame.groupsHost, "EmptyHint", 12f, rowsTopPad + 40f, 290f, 40f, LocText.Latin ? 15f : 18f, iNK, (TextAlignmentOptions)514, LocText.EmptyCategory);
			if ((Object)(object)emptyHint != (Object)null)
			{
				((Component)emptyHint).gameObject.SetActive(false);
			}
		}
	}

	private static void BuildTabs(TextMeshProUGUI source)
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		RectTransform groupsHost = frame.groupsHost;
		object obj;
		if (!((Object)(object)frame.inner != (Object)null))
		{
			Transform parent = ((Transform)groupsHost).parent;
			obj = ((parent is RectTransform) ? parent : null);
		}
		else
		{
			obj = frame.inner;
		}
		RectTransform val = (RectTransform)obj;
		if (!((Object)(object)val == (Object)null))
		{
			float num = 6f;
			RectTransform val2 = (((Object)(object)frame.header != (Object)null) ? ((TMP_Text)frame.header).rectTransform : null);
			Rect rect;
			if ((Object)(object)val2 != (Object)null)
			{
				rect = val2.rect;
				float x = rect.min.x;
				rect = val2.rect;
				Vector3 val3 = ((Transform)val2).TransformPoint(new Vector3(x, rect.min.y, 0f));
				Vector3 val4 = ((Transform)val).InverseTransformPoint(val3);
				num = Mathf.Max(4f, 0f - val4.y + 8f);
			}
			string[] array = new string[3]
			{
				LocText.TabPanel,
				LocText.TabFeatures,
				LocText.TabBargain
			};
			for (int i = 0; i < array.Length; i++)
			{
				tabWidths[i] = MakeTab(source, val, "Tab" + i, array[i], i);
			}
			PlaceRow((TabletButton[])(object)new TabletButton[3]
			{
				tabs[0],
				tabs[1],
				tabs[2]
			}, (TextMeshProUGUI[])(object)new TextMeshProUGUI[3]
			{
				tabLabels[0],
				tabLabels[1],
				tabLabels[2]
			}, new float[3]
			{
				tabWidths[0],
				tabWidths[1],
				tabWidths[2]
			}, num, fromBottom: false);
			BuildBottomRow(source, val);
			rect = groupsHost.rect;
			float x2 = rect.min.x;
			rect = groupsHost.rect;
			Vector3 val5 = ((Transform)groupsHost).TransformPoint(new Vector3(x2, rect.max.y, 0f));
			float num2 = 0f - ((Transform)val).InverseTransformPoint(val5).y;
			dividerBottom = MoveDividerBelow(num + 34f);
			rowsTopPad = Mathf.Max(0f, dividerBottom + 12f - num2);
			ModLogger.Msg("设置标签页: y=" + num.ToString("F0") + " 行起始下移=" + rowsTopPad.ToString("F0"));
		}
	}

	private static void BuildBottomRow(TextMeshProUGUI source, RectTransform parent)
	{
		tabWidths[3] = MakeTab(source, parent, "Tab3", LocText.TabPersonal, 3);
		tabWidths[4] = MakeTab(source, parent, "Tab4", LocText.TabCosmetics, 4);
		resetWidth = MakeResetButton(source);
		if ((Object)(object)resetButton == (Object)null)
		{
			PlaceRow((TabletButton[])(object)new TabletButton[2]
			{
				tabs[3],
				tabs[4]
			}, (TextMeshProUGUI[])(object)new TextMeshProUGUI[2]
			{
				tabLabels[3],
				tabLabels[4]
			}, new float[2]
			{
				tabWidths[3],
				tabWidths[4]
			}, 8f, fromBottom: true);
		}
		else
		{
			PlaceRow((TabletButton[])(object)new TabletButton[3]
			{
				tabs[3],
				tabs[4],
				resetButton
			}, (TextMeshProUGUI[])(object)new TextMeshProUGUI[3]
			{
				tabLabels[3],
				tabLabels[4],
				resetLabel
			}, new float[3]
			{
				tabWidths[3],
				tabWidths[4],
				resetWidth
			}, 8f, fromBottom: true);
		}
	}

	private static float MakeTab(TextMeshProUGUI source, RectTransform parent, string name, string label, int target)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		int captured = target;
		TabletButton val = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)parent, 0f, 0f, 96f, 34f, string.Empty, (Action)delegate
		{
			SwitchCategory(captured);
		});
		if ((Object)(object)val == (Object)null)
		{
			return 96f;
		}
		((Object)((Component)val).gameObject).name = name;
		HideOwnLabel(val);
		TextMeshProUGUI val2 = CloneText(source, ((Component)val).transform, "TabLabel", 0f, 0f, 600f, 34f, 17f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, label);
		float num = (((Object)(object)val2 != (Object)null) ? ((TMP_Text)val2).preferredWidth : 0f);
		float result = Mathf.Max(72f, Mathf.Ceil(num) + 22f);
		tabs[target] = val;
		tabLabels[target] = val2;
		ModLogger.Msg("设置分类按钮: " + label + " 文字宽=" + num.ToString("F0") + " 按钮宽=" + result.ToString("F0"));
		return result;
	}

	private static void PlaceRow(TabletButton[] buttons, TextMeshProUGUI[] labels, float[] widths, float y, bool fromBottom)
	{
		if (widths != null && widths.Length != 0)
		{
			float num = 6f * (float)(widths.Length - 1);
			for (int i = 0; i < widths.Length; i++)
			{
				num += widths[i];
			}
			float num2 = ((num > 290f) ? (290f / num) : 1f);
			float num3 = 12f;
			for (int j = 0; j < widths.Length; j++)
			{
				float num4 = ((num2 < 1f) ? Mathf.Floor(widths[j] * num2) : widths[j]);
				PlaceInRow((buttons != null && j < buttons.Length) ? buttons[j] : null, (labels != null && j < labels.Length) ? labels[j] : null, num3, y, num4, fromBottom);
				num3 += num4 + 6f;
			}
		}
	}

	private static void PlaceInRow(TabletButton button, TextMeshProUGUI label, float x, float y, float width, bool fromBottom)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)button == (Object)null))
		{
			RectTransform val = (RectTransform)((Component)button).transform;
			val.sizeDelta = new Vector2(width, 34f);
			if (fromBottom)
			{
				val.anchorMin = new Vector2(0f, 0f);
				val.anchorMax = new Vector2(0f, 0f);
				val.pivot = new Vector2(0f, 0f);
				val.anchoredPosition = new Vector2(x, y);
			}
			else
			{
				val.anchorMin = new Vector2(0f, 1f);
				val.anchorMax = new Vector2(0f, 1f);
				val.pivot = new Vector2(0f, 1f);
				val.anchoredPosition = new Vector2(x, 0f - y);
			}
			if ((Object)(object)button.face != (Object)null)
			{
				WildNetworkUI.SetRect(((Graphic)button.face).rectTransform, 6f, 6f, width - 12f, 22f);
			}
			if ((Object)(object)button.inner != (Object)null)
			{
				WildNetworkUI.SetRect(((Graphic)button.inner).rectTransform, 4f, 4f, width - 8f, 26f);
			}
			if ((Object)(object)button.label != (Object)null)
			{
				WildNetworkUI.SetRect(((TMP_Text)button.label).rectTransform, 4f, 4f, width - 8f, 26f);
			}
			if ((Object)(object)label != (Object)null)
			{
				WildNetworkUI.SetRect(((TMP_Text)label).rectTransform, 0f, 0f, width, 34f);
			}
		}
	}

	private static void SwitchCategory(int target)
	{
		if (category != target)
		{
			category = target;
			ApplyCategory(category);
		}
	}

	private static void ApplyCategory(int target)
	{
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)ui == (Object)null || (Object)(object)frame == (Object)null || (Object)(object)frame.groupsHost == (Object)null)
		{
			return;
		}
		float num = rowsTopPad;
		bool flag = false;
		for (int i = 0; i < rows.Count; i++)
		{
			Row row = rows[i];
			if (row != null && !((Object)(object)row.rect == (Object)null))
			{
				bool flag2 = row.category == target;
				((Component)row.rect).gameObject.SetActive(flag2);
				if (flag2)
				{
					flag = true;
					row.rect.anchoredPosition = new Vector2(12f, 0f - num);
					num += 72f;
				}
			}
		}
		if ((Object)(object)emptyHint != (Object)null)
		{
			((Component)emptyHint).gameObject.SetActive(!flag);
		}
		frame.groupsHost.sizeDelta = new Vector2(frame.groupsHost.sizeDelta.x, Mathf.Max(scrollViewHeight, num - 10f + 8f));
		if ((Object)(object)frame.groupsScroll != (Object)null)
		{
			frame.groupsScroll.verticalNormalizedPosition = 1f;
		}
		for (int j = 0; j < tabs.Length; j++)
		{
			if ((Object)(object)tabs[j] != (Object)null)
			{
				tabs[j].SetSelected(target == j);
			}
		}
	}

	private static float MoveDividerBelow(float tabBottom)
	{
		dividerBottom = tabBottom;
		try
		{
			if ((Object)(object)ui == (Object)null)
			{
				return dividerBottom;
			}
			object obj;
			if (!((Object)(object)frame != (Object)null) || !((Object)(object)frame.inner != (Object)null))
			{
				Transform parent = ui.transform.parent;
				obj = ((parent is RectTransform) ? parent : null);
			}
			else
			{
				obj = frame.inner;
			}
			RectTransform val = (RectTransform)obj;
			if ((Object)(object)val == (Object)null)
			{
				return dividerBottom;
			}
			float wantTop = tabBottom + 8f;
			bool flag = false;
			string[] array = new string[3] { "Line", "Divider", "Separator" };
			Transform[] array2 = (Transform[])(object)new Transform[2]
			{
				ui.transform,
				(Transform)(((Object)(object)frame != (Object)null && (Object)(object)frame.inner != (Object)null) ? frame.inner : null)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				if (flag)
				{
					break;
				}
				for (int j = 0; j < array.Length; j++)
				{
					if (flag)
					{
						break;
					}
					if (!((Object)(object)array2[i] == (Object)null))
					{
						Transform obj2 = array2[i].Find(array[j]);
						flag = MoveIfLine((RectTransform)(object)((obj2 is RectTransform) ? obj2 : null), val, wantTop, array[j]);
					}
				}
			}
			if (!flag)
			{
				flag = FindAndMoveLine(ui.transform, val, wantTop, 0);
			}
			if (!flag)
			{
				ModLogger.Msg("设置面板: 没找到可移动的横线，下面是层级结构");
				DumpTree(ui.transform, 0, 2);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板分隔线调整失败: " + ex);
		}
		return dividerBottom;
	}

	private static bool MoveIfLine(RectTransform rt, RectTransform parent, float wantTop, string label)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)rt == (Object)null)
		{
			return false;
		}
		Rect rect = rt.rect;
		float width = rect.width;
		rect = rt.rect;
		float height = rect.height;
		if (width < 120f || height > 10f || width <= height)
		{
			return false;
		}
		float num = TopInParent(rt, parent);
		if (num >= wantTop - 1f)
		{
			dividerBottom = num + height;
			return true;
		}
		rt.anchoredPosition -= new Vector2(0f, wantTop - num);
		dividerBottom = wantTop + height;
		ModLogger.Msg("设置面板: 横线 " + label + "(" + width.ToString("F0") + "x" + height.ToString("F0") + ") 下移 " + num.ToString("F0") + "→" + wantTop.ToString("F0"));
		return true;
	}

	private static bool FindAndMoveLine(Transform root, RectTransform parent, float wantTop, int depth)
	{
		if ((Object)(object)root == (Object)null || depth > 2)
		{
			return false;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform child = root.GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((Object)(object)val == (Object)null))
			{
				if (MoveIfLine(val, parent, wantTop, ((Object)val).name))
				{
					return true;
				}
				if (FindAndMoveLine((Transform)(object)val, parent, wantTop, depth + 1))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static float TopInParent(RectTransform rt, RectTransform parent)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = rt.rect;
		float x = rect.min.x;
		rect = rt.rect;
		Vector3 val = ((Transform)rt).TransformPoint(new Vector3(x, rect.max.y, 0f));
		return 0f - ((Transform)parent).InverseTransformPoint(val).y;
	}

	private static void DumpTree(Transform root, int depth, int maxDepth)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)root == (Object)null || depth > maxDepth)
		{
			return;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform child = root.GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((Object)(object)val == (Object)null))
			{
				string[] obj = new string[7]
				{
					"  结构 ",
					new string('.', depth),
					((Object)val).name,
					" ",
					null,
					null,
					null
				};
				Rect rect = val.rect;
				obj[4] = rect.width.ToString("F0");
				obj[5] = "x";
				rect = val.rect;
				obj[6] = rect.height.ToString("F0");
				ModLogger.Msg(string.Concat(obj));
				DumpTree((Transform)(object)val, depth + 1, maxDepth);
			}
		}
	}

	internal static void ApplyTabletArt(bool open)
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (!((Object)(object)instance == (Object)null) && !((Object)(object)instance.uiObject == (Object)null))
			{
				NegotiationTabletFrame component = instance.uiObject.GetComponent<NegotiationTabletFrame>();
				if (!((Object)(object)component == (Object)null) && !((Object)(object)((TabletFrame)component).art == (Object)null))
				{
					BargainUIManager instance2 = BargainUIManager.Instance;
					bool flag = (Object)(object)instance2 != (Object)null && (Object)(object)instance2.uiObject != (Object)null && instance2.uiObject.activeInHierarchy;
					Sprite vanillaSprite = (((open || flag) && (Object)(object)component.artBargainOpen != (Object)null) ? component.artBargainOpen : component.artNormal);
					TabletBottomBar.ApplyArt(component, vanillaSprite);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("收银台装饰条切换失败: " + ex);
		}
	}

	internal static void Redock()
	{
		if (IsOpen)
		{
			DockToTablet();
		}
	}

	private static void RedockAll()
	{
		Redock();
		NarrowBargainDockPatch.RedockBargain();
		ApplyTabletArt(IsOpen);
	}

	internal static void InvalidateVisibility()
	{
		if (visible)
		{
			visible = false;
			ModLogger.Msg("设置面板随收银台一起关闭");
		}
	}

	internal static void Toggle()
	{
		if (IsOpen)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	internal static void Open()
	{
		try
		{
			if (Ensure())
			{
				if ((Object)(object)BargainUIManager.Instance != (Object)null)
				{
					BargainUIManager.Instance.CloseUI();
				}
				DockToTablet();
				visible = true;
				ui.SetActive(true);
				try
				{
					ui.transform.SetAsLastSibling();
				}
				catch (Exception)
				{
				}
				ApplyTabletArt(open: true);
				Refresh();
				ForceRedraw();
				LogDiagnostics();
				ModLogger.Msg("设置面板已打开");
			}
		}
		catch (Exception ex2)
		{
			ModLogger.Error("设置面板打开失败: " + ex2);
		}
	}

	internal static void Close()
	{
		try
		{
			bool num = visible || ((Object)(object)ui != (Object)null && ui.activeSelf);
			visible = false;
			if ((Object)(object)ui != (Object)null && ui.activeSelf)
			{
				ui.SetActive(false);
			}
			if (num)
			{
				ApplyTabletArt(open: false);
				if ((Object)(object)NegociationUIManager.Instance != (Object)null && (Object)(object)NegociationUIManager.Instance.uiObject != (Object)null && NegociationUIManager.Instance.uiObject.activeInHierarchy)
				{
					NegociationUIManager.Instance.RefreshUI();
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static bool Ensure()
	{
		if ((Object)(object)ui != (Object)null)
		{
			return true;
		}
		try
		{
			if ((Object)(object)CustomUIManager.Instance == (Object)null)
			{
				ModLogger.Error("设置面板: 场景里没有 CustomUIManager");
				return false;
			}
			GameObject val = (((Object)(object)BargainUIManager.Instance != (Object)null) ? BargainUIManager.Instance.panelPrefab : null);
			if ((Object)(object)val == (Object)null)
			{
				ModLogger.Error("设置面板: 取不到议价面板预制体");
				return false;
			}
			CustomUIWindow window = CustomUIManager.Instance.CreateWindow("better_cashier_settings", (string)null, "paper", val, (Style)0).GetWindow();
			if (window == null || (Object)(object)window.root == (Object)null)
			{
				ModLogger.Error("设置面板: 窗口创建失败");
				return false;
			}
			ui = window.root;
			((Object)ui).name = "BetterCashierSettings";
			frame = ui.GetComponent<BargainPanelFrame>();
			if ((Object)(object)frame == (Object)null || (Object)(object)frame.groupsHost == (Object)null || (Object)(object)frame.header == (Object)null)
			{
				ModLogger.Error("设置面板: 预制体上没有 BargainPanelFrame");
				Object.Destroy((Object)(object)ui);
				ui = null;
				return false;
			}
			if ((Object)(object)ui.GetComponent<ZoomFollower>() == (Object)null)
			{
				ui.AddComponent<ZoomFollower>();
			}
			if ((Object)(object)ui.GetComponent<BargainPanelDock>() == (Object)null)
			{
				ui.AddComponent<BargainPanelDock>();
			}
			if ((Object)(object)ui.GetComponent<SettingsPanelBinder>() == (Object)null)
			{
				ui.AddComponent<SettingsPanelBinder>();
			}
			((TMP_Text)frame.header).text = LocText.SettingsTitle;
			ReplaceHeader(BodyTextSource());
			if ((Object)(object)frame.footer != (Object)null)
			{
				((Component)frame.footer).gameObject.SetActive(false);
			}
			if ((Object)(object)frame.repHeader != (Object)null)
			{
				((Component)frame.repHeader).gameObject.SetActive(false);
			}
			if ((Object)(object)frame.repLineHost != (Object)null)
			{
				((Component)frame.repLineHost).gameObject.SetActive(false);
			}
			BuildRows();
			visible = false;
			ui.SetActive(false);
			return true;
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板创建失败: " + ex);
			return false;
		}
	}

	private static void BuildRows()
	{
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0349: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0437: Unknown result type (might be due to invalid IL or missing references)
		//IL_0502: Unknown result type (might be due to invalid IL or missing references)
		//IL_054b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0581: Unknown result type (might be due to invalid IL or missing references)
		TabletUI.ClearChildren(frame.groupsHost);
		rows.Clear();
		TextMeshProUGUI val = BodyTextSource();
		if ((Object)(object)val == (Object)null)
		{
			ModLogger.Error("设置面板: 找不到可克隆的文字模板");
			return;
		}
		float num = 0f;
		for (int i = 0; i < ModSettings.All.Length; i++)
		{
			SettingKey settingKey = ModSettings.All[i];
			RectTransform val2 = TabletUI.NewRect((Transform)(object)frame.groupsHost, "Row_" + settingKey, 12f, num, 290f, 62f);
			TabletUI.NewStretched((Transform)(object)val2, "Frame", ((TabletSkin)frame).frame2, TabletStyle.INK);
			TextMeshProUGUI name = CloneText(val, (Transform)(object)val2, "Name", 12f, 0f, 176f, 62f, LocText.Latin ? 15f : 18f, TabletStyle.INK, (TextAlignmentOptions)4097, LocText.SettingName(settingKey));
			if (RowCategory(settingKey) == 3)
			{
				AddHintIcon(val2, name, LocText.SettingHint(settingKey));
			}
			SettingKey captured = settingKey;
			TabletButton val3 = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val2, 196f, 15f, 82f, 32f, string.Empty, (Action)delegate
			{
				ToggleSetting(captured);
			});
			if ((Object)(object)val3 != (Object)null && (Object)(object)val3.label != (Object)null)
			{
				((Component)val3.label).gameObject.SetActive(false);
			}
			TextMeshProUGUI state = null;
			if ((Object)(object)val3 != (Object)null)
			{
				state = CloneText(val, ((Component)val3).transform, "State", 0f, 0f, 82f, 32f, 18f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, LocText.On);
			}
			rows.Add(new Row
			{
				category = RowCategory(settingKey),
				rect = val2,
				key = settingKey,
				button = val3,
				name = name,
				state = state
			});
			num += 72f;
		}
		RectTransform val4 = TabletUI.NewRect((Transform)(object)frame.groupsHost, "Row_ButtonPos", 12f, num, 290f, 62f);
		TabletUI.NewStretched((Transform)(object)val4, "Frame", ((TabletSkin)frame).frame2, TabletStyle.INK);
		TextMeshProUGUI name2 = CloneText(val, (Transform)(object)val4, "Name", 12f, 0f, 176f, 62f, LocText.Latin ? 15f : 18f, TabletStyle.INK, (TextAlignmentOptions)4097, LocText.ButtonPosName);
		AddHintIcon(val4, name2, LocText.ButtonPosHint);
		TabletButton val5 = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val4, 196f, 15f, 82f, 32f, string.Empty, (Action)delegate
		{
			CycleButtonPos();
		});
		if ((Object)(object)val5 != (Object)null && (Object)(object)val5.label != (Object)null)
		{
			((Component)val5.label).gameObject.SetActive(false);
		}
		TextMeshProUGUI state2 = null;
		if ((Object)(object)val5 != (Object)null)
		{
			state2 = CloneText(val, ((Component)val5).transform, "State", 0f, 0f, 82f, 32f, 18f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, LocText.ButtonPosText(ModSettings.SellBuyButton));
		}
		rows.Add(new Row
		{
			category = 3,
			rect = val4,
			cycle = true,
			button = val5,
			name = name2,
			state = state2
		});
		num += 72f;
		for (int num2 = 0; num2 < ModSettings.AllScales.Length; num2++)
		{
			ScaleKey scaleKey = ModSettings.AllScales[num2];
			RectTransform val6 = TabletUI.NewRect((Transform)(object)frame.groupsHost, "Row_" + scaleKey, 12f, num, 290f, 62f);
			TabletUI.NewStretched((Transform)(object)val6, "Frame", ((TabletSkin)frame).frame2, TabletStyle.INK);
			TextMeshProUGUI name3 = CloneText(val, (Transform)(object)val6, "Name", 12f, 0f, 126f, 62f, 18f, TabletStyle.INK, (TextAlignmentOptions)4097, LocText.ScaleName(scaleKey));
			ScaleKey captured2 = scaleKey;
			TabletButton val7 = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val6, 142f, 15f, 30f, 32f, string.Empty, (Action)delegate
			{
				StepScale(captured2, -0.05f);
			});
			TabletButton val8 = TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val6, 238f, 15f, 30f, 32f, string.Empty, (Action)delegate
			{
				StepScale(captured2, 0.05f);
			});
			HideOwnLabel(val7);
			HideOwnLabel(val8);
			CloneText(val, (Transform)(((Object)(object)val7 != (Object)null) ? ((object)((Component)val7).transform) : ((object)val6)), "Sign", 0f, 0f, 30f, 32f, 20f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, "−");
			CloneText(val, (Transform)(((Object)(object)val8 != (Object)null) ? ((object)((Component)val8).transform) : ((object)val6)), "Sign", 0f, 0f, 30f, 32f, 20f, TabletStyle.SUB_HEADER_TEXT, (TextAlignmentOptions)514, "+");
			TextMeshProUGUI state3 = CloneText(val, (Transform)(object)val6, "Value", 172f, 0f, 62f, 62f, 18f, TabletStyle.INK, (TextAlignmentOptions)514, "100%");
			rows.Add(new Row
			{
				category = 0,
				rect = val6,
				numeric = true,
				scale = scaleKey,
				name = name3,
				state = state3,
				minus = val7,
				plus = val8
			});
			num += 72f;
		}
		BuildTabs(val);
		MoveBottomLine();
		RefitScrollArea();
		BuildEmptyHint(val);
		ApplyCategory(category);
		LogDiagnostics();
	}

	private static void AddHintIcon(RectTransform row, TextMeshProUGUI name, string hint)
	{
		if ((Object)(object)row == (Object)null || (Object)(object)name == (Object)null || (Object)(object)frame == (Object)null || string.IsNullOrEmpty(hint))
		{
			return;
		}
		Sprite val = (((Object)(object)((TabletSkin)frame).infoDark != (Object)null) ? ((TabletSkin)frame).infoDark : ((TabletSkin)frame).infoCream);
		if (!((Object)(object)val == (Object)null))
		{
			float num = 0f;
			try
			{
				num = TabletUI.MeasureWidth(name, ((TMP_Text)name).text);
			}
			catch (Exception)
			{
			}
			float num2 = 12f + Mathf.Min(Mathf.Max(num, 0f), 176f) + 5f;
			num2 = Mathf.Min(num2, 178f);
			TabletUI.InfoIcon((Transform)(object)row, num2, 24f, val, (Func<string>)(() => hint));
		}
	}

	private static TextMeshProUGUI BodyTextSource()
	{
		try
		{
			TMP_FontAsset font = CommonChineseFont();
			TextMeshProUGUI val = FindTextWithFont(font, includeInactive: false);
			if ((Object)(object)val == (Object)null)
			{
				val = FindTextWithFont(font, includeInactive: true);
			}
			if ((Object)(object)val != (Object)null)
			{
				ModLogger.Msg("设置面板: 文字模板 = " + ((Object)((Component)val).gameObject).name + "（字体 " + ((Object)((TMP_Text)val).font).name + "）");
				return val;
			}
			ModLogger.Msg("设置面板: 没找到常用中文字体的现成文字，退回面板标题字体");
		}
		catch (Exception ex)
		{
			ModLogger.Error("取正文文字模板失败: " + ex);
		}
		if (!((Object)(object)frame != (Object)null))
		{
			return null;
		}
		return frame.header;
	}

	private static TMP_FontAsset CommonChineseFont()
	{
		try
		{
			FontLoader instance = FontLoader.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return null;
			}
			Locale selectedLocale = LocalizationSettings.SelectedLocale;
			if ((Object)(object)selectedLocale == (Object)null)
			{
				return null;
			}
			return instance.GetFontByRole((FontRole)0, selectedLocale);
		}
		catch (Exception ex)
		{
			ModLogger.Error("取常用中文字体失败: " + ex);
			return null;
		}
	}

	private static TextMeshProUGUI FindTextWithFont(TMP_FontAsset font, bool includeInactive)
	{
		if ((Object)(object)font == (Object)null)
		{
			return null;
		}
		TextMeshProUGUI[] array = (includeInactive ? Resources.FindObjectsOfTypeAll<TextMeshProUGUI>() : Object.FindObjectsOfType<TextMeshProUGUI>());
		foreach (TextMeshProUGUI val in array)
		{
			if (!((Object)(object)val == (Object)null) && !((Object)(object)((TMP_Text)val).font == (Object)null) && !((Object)(object)((TMP_Text)val).fontSharedMaterial == (Object)null) && !((Object)(object)((TMP_Text)val).font != (Object)(object)font) && !string.IsNullOrEmpty(((TMP_Text)val).text) && (includeInactive || ((Component)val).gameObject.activeInHierarchy) && (!((Object)(object)frame != (Object)null) || !((TMP_Text)val).transform.IsChildOf(((Component)frame).transform)))
			{
				Material fontSharedMaterial = ((TMP_Text)val).fontSharedMaterial;
				if (!((Object)(object)fontSharedMaterial.shader != (Object)null) || ((Object)fontSharedMaterial.shader).name == null || ((Object)fontSharedMaterial.shader).name.IndexOf("Stencil", StringComparison.OrdinalIgnoreCase) < 0)
				{
					return val;
				}
			}
		}
		return null;
	}

	private static void ReplaceHeader(TextMeshProUGUI source)
	{
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			TextMeshProUGUI val = (((Object)(object)frame != (Object)null) ? frame.header : null);
			if (!((Object)(object)val == (Object)null) && !((Object)(object)source == (Object)null) && !((Object)(object)source == (Object)(object)val) && !((Object)(object)((TMP_Text)val).transform.parent == (Object)null) && !((Object)(object)((TMP_Text)val).transform.parent.Find("BetterCashierTitle") != (Object)null))
			{
				TextMeshProUGUI val2 = CloneText(source, ((TMP_Text)val).transform.parent, "BetterCashierTitle", 0f, 0f, 100f, ((TMP_Text)val).fontSize + 8f, ((TMP_Text)val).fontSize, ((Graphic)val).color, ((TMP_Text)val).alignment, LocText.SettingsTitle);
				if (!((Object)(object)val2 == (Object)null))
				{
					RectTransform rectTransform = ((TMP_Text)val).rectTransform;
					RectTransform rectTransform2 = ((TMP_Text)val2).rectTransform;
					rectTransform2.anchorMin = rectTransform.anchorMin;
					rectTransform2.anchorMax = rectTransform.anchorMax;
					rectTransform2.pivot = rectTransform.pivot;
					rectTransform2.anchoredPosition = rectTransform.anchoredPosition;
					rectTransform2.sizeDelta = rectTransform.sizeDelta;
					((Transform)rectTransform2).localScale = ((Transform)rectTransform).localScale;
					((Transform)rectTransform2).SetAsLastSibling();
					((Component)val).gameObject.SetActive(false);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置标题字体替换失败: " + ex);
		}
	}

	private static TextMeshProUGUI CloneText(TextMeshProUGUI source, Transform parent, string name, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment, string content)
	{
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)source == (Object)null || (Object)(object)parent == (Object)null)
		{
			return null;
		}
		GameObject obj = Object.Instantiate<GameObject>(((Component)source).gameObject, parent, false);
		((Object)obj).name = name;
		obj.SetActive(true);
		TMPLocalizer component = obj.GetComponent<TMPLocalizer>();
		if ((Object)(object)component != (Object)null)
		{
			((Behaviour)component).enabled = false;
			Object.Destroy((Object)(object)component);
		}
		Component component2 = obj.GetComponent("LocalizeStringEvent");
		if ((Object)(object)component2 != (Object)null)
		{
			Behaviour val = (Behaviour)(object)((component2 is Behaviour) ? component2 : null);
			if ((Object)(object)val != (Object)null)
			{
				val.enabled = false;
			}
		}
		LayoutElement component3 = obj.GetComponent<LayoutElement>();
		if ((Object)(object)component3 != (Object)null)
		{
			Object.Destroy((Object)(object)component3);
		}
		ContentSizeFitter component4 = obj.GetComponent<ContentSizeFitter>();
		if ((Object)(object)component4 != (Object)null)
		{
			Object.Destroy((Object)(object)component4);
		}
		TextMeshProUGUI component5 = obj.GetComponent<TextMeshProUGUI>();
		if ((Object)(object)component5 == (Object)null)
		{
			return null;
		}
		WildNetworkUI.SetRect(((TMP_Text)component5).rectTransform, x, y, width, height);
		((TMP_Text)component5).fontSize = size;
		((Graphic)component5).color = color;
		((TMP_Text)component5).alignment = alignment;
		((TMP_Text)component5).enableAutoSizing = false;
		((TMP_Text)component5).enableWordWrapping = false;
		((TMP_Text)component5).overflowMode = (TextOverflowModes)1;
		((Graphic)component5).raycastTarget = false;
		((TMP_Text)component5).text = content;
		((TMP_Text)component5).ForceMeshUpdate(true, true);
		return component5;
	}

	private static bool IsBargainMode(SettingKey key)
	{
		if (key != SettingKey.SellUseMarkup)
		{
			return key == SettingKey.BuyUseMarkup;
		}
		return true;
	}

	private static bool IsPanelCategory(SettingKey key)
	{
		if (key != SettingKey.NarrowPanel)
		{
			return key == SettingKey.BargainLeft;
		}
		return true;
	}

	private static int RowCategory(SettingKey key)
	{
		if (IsPanelCategory(key))
		{
			return 0;
		}
		switch (key)
		{
		case SettingKey.ShowBottomBar:
			return 4;
		case SettingKey.AllowDoctorBargain:
		case SettingKey.VanillaButtonWidth:
		case SettingKey.BlockAutoOpen:
		case SettingKey.AutoPanelOpen:
		case SettingKey.BargainConfirm:
			return 3;
		case SettingKey.QuickBargain:
		case SettingKey.SellUseMarkup:
		case SettingKey.BuyUseMarkup:
		case SettingKey.ShowRepMultiplier:
		case SettingKey.ShowAllBargain:
			return 2;
		default:
			return 1;
		}
	}

	private static void StepScale(ScaleKey scale, float delta)
	{
		ModSettings.StepScale(scale, delta);
		float num = ModSettings.ScaleOf(scale);
		ModLogger.Msg("设置: " + scale.ToString() + " 缩放 = " + num.ToString("0.##"));
		Refresh();
		ZoomScalePatch.Reapply();
	}

	private static void HideOwnLabel(TabletButton button)
	{
		if ((Object)(object)button != (Object)null && (Object)(object)button.label != (Object)null)
		{
			((Component)button.label).gameObject.SetActive(false);
		}
	}

	private static void CycleButtonPos()
	{
		ModSettings.CycleButtonPos();
		ModLogger.Msg("设置: sell_buy_button = " + LocText.ButtonPosText(ModSettings.SellBuyButton));
		Refresh();
		Apply();
	}

	private static void ToggleSetting(SettingKey key)
	{
		ModSettings.Toggle(key);
		bool flag = ModSettings.Get(key);
		ModLogger.Msg("设置: " + ModSettings.KeyName(key) + " = " + (IsBargainMode(key) ? LocText.BargainMode(flag) : (key switch
		{
			SettingKey.ShowBottomBar => flag ? "显示" : "隐藏", 
			SettingKey.BargainLeft => flag ? "左侧" : "右侧", 
			_ => flag ? "开" : "关", 
		})));
		Refresh();
		Apply();
	}

	internal static void Apply()
	{
		try
		{
			if ((Object)(object)NegociationUIManager.Instance != (Object)null)
			{
				if (!ModSettings.ExpandDetail)
				{
					NegociationUIManager.Instance.ClearUI();
				}
				else
				{
					NegociationUIManager.Instance.RefreshUI();
				}
			}
			BuildBuyingBargainShortcutPatch.ApplyVisibility();
			RepMultiplierLine.Apply(NegociationUIManager.Instance);
			RedockAll();
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置应用失败: " + ex);
		}
	}

	private static void Refresh()
	{
		if ((Object)(object)ui == (Object)null)
		{
			return;
		}
		for (int i = 0; i < rows.Count; i++)
		{
			Row row = rows[i];
			if (row == null)
			{
				continue;
			}
			if (row.cycle)
			{
				if ((Object)(object)row.state != (Object)null)
				{
					((TMP_Text)row.state).text = LocText.ButtonPosText(ModSettings.SellBuyButton);
				}
			}
			else if (row.numeric)
			{
				float num = ModSettings.ScaleOf(row.scale);
				if ((Object)(object)row.state != (Object)null)
				{
					((TMP_Text)row.state).text = Mathf.RoundToInt(num * 100f) + "%";
				}
				if ((Object)(object)row.minus != (Object)null)
				{
					row.minus.SetInteractable(num > 0.501f);
				}
				if ((Object)(object)row.plus != (Object)null)
				{
					row.plus.SetInteractable(num < 0.999f);
				}
			}
			else if (!((Object)(object)row.button == (Object)null))
			{
				bool flag = ModSettings.Get(row.key);
				if ((Object)(object)row.state != (Object)null)
				{
					((TMP_Text)row.state).text = (IsBargainMode(row.key) ? LocText.BargainMode(flag) : ((row.key != SettingKey.BargainLeft) ? ((row.key != SettingKey.ShowBottomBar) ? (flag ? LocText.On : LocText.Off) : (flag ? LocText.Shown : LocText.Hidden)) : (flag ? LocText.LeftSide : LocText.RightSide)));
				}
				row.button.SetSelected(!IsBargainMode(row.key) && flag);
			}
		}
	}

	private static void DockToTablet()
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = (((Object)(object)NegociationUIManager.Instance != (Object)null) ? NegociationUIManager.Instance.uiObject : null);
		if ((Object)(object)val == (Object)null || (Object)(object)ui == (Object)null)
		{
			return;
		}
		Transform transform = val.transform;
		RectTransform val2 = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		Transform transform2 = ui.transform;
		RectTransform val3 = (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
		if (!((Object)(object)val2 == (Object)null) && !((Object)(object)val3 == (Object)null))
		{
			if ((Object)(object)((Transform)val3).parent != (Object)(object)((Transform)val2).parent)
			{
				((Transform)val3).SetParent(((Transform)val2).parent, false);
			}
			float x = ((Transform)val2).localScale.x;
			val3.anchorMin = val2.anchorMin;
			val3.anchorMax = val2.anchorMax;
			val3.pivot = val2.pivot;
			((Transform)val3).localScale = new Vector3(x, x, 1f);
			ZoomFollower component = ui.GetComponent<ZoomFollower>();
			BargainPanelDock component2 = ui.GetComponent<BargainPanelDock>();
			if ((Object)(object)component2 != (Object)null)
			{
				component2.tablet = (Transform)(object)val2;
			}
			NarrowBargainDockPatch.DockPanel(val3, val2, component);
		}
	}

	private static TMP_FontAsset UiFont()
	{
		try
		{
			if ((Object)(object)frame != (Object)null && (Object)(object)frame.header != (Object)null && (Object)(object)((TMP_Text)frame.header).font != (Object)null)
			{
				return ((TMP_Text)frame.header).font;
			}
			if ((Object)(object)ui != (Object)null)
			{
				TextMeshProUGUI componentInChildren = ui.GetComponentInChildren<TextMeshProUGUI>(true);
				if ((Object)(object)componentInChildren != (Object)null && (Object)(object)((TMP_Text)componentInChildren).font != (Object)null)
				{
					return ((TMP_Text)componentInChildren).font;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static void CopyStyle(TextMeshProUGUI text, TextMeshProUGUI source)
	{
		if (!((Object)(object)text == (Object)null) && !((Object)(object)source == (Object)null))
		{
			if ((Object)(object)((TMP_Text)source).font != (Object)null)
			{
				((TMP_Text)text).font = ((TMP_Text)source).font;
			}
			if ((Object)(object)((TMP_Text)source).fontSharedMaterial != (Object)null)
			{
				((TMP_Text)text).fontSharedMaterial = ((TMP_Text)source).fontSharedMaterial;
			}
			((TMP_Text)text).havePropertiesChanged = true;
		}
	}

	private static void ForceRedraw()
	{
		try
		{
			if ((Object)(object)frame == (Object)null)
			{
				return;
			}
			if ((Object)(object)frame.header != (Object)null)
			{
				((TMP_Text)frame.header).ForceMeshUpdate(true, true);
			}
			if ((Object)(object)frame.groupsHost == (Object)null)
			{
				return;
			}
			TextMeshProUGUI[] componentsInChildren = ((Component)frame.groupsHost).GetComponentsInChildren<TextMeshProUGUI>(true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if (!((Object)(object)componentsInChildren[i] == (Object)null))
				{
					((TMP_Text)componentsInChildren[i]).ForceMeshUpdate(true, true);
				}
			}
			if ((Object)(object)frame.header == (Object)null)
			{
				return;
			}
			foreach (TextMeshProUGUI val in componentsInChildren)
			{
				if (!((Object)(object)val == (Object)null) && !string.IsNullOrEmpty(((TMP_Text)val).text) && !(((TMP_Text)val).preferredWidth > 0.1f))
				{
					CopyStyle(val, frame.header);
					((TMP_Text)val).ForceMeshUpdate(true, true);
					ModLogger.Msg("设置文字回退到标题字体: " + ((TMP_Text)val).text);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板重绘失败: " + ex);
		}
	}

	private static void LogDiagnostics()
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			TMP_FontAsset val = UiFont();
			object obj;
			if (!((Object)(object)frame != (Object)null) || !((Object)(object)frame.groupsHost != (Object)null))
			{
				obj = "无";
			}
			else
			{
				string[] obj2 = new string[6]
				{
					"高=",
					frame.groupsHost.sizeDelta.y.ToString("F0"),
					" 宽=",
					null,
					null,
					null
				};
				Rect rect = frame.groupsHost.rect;
				obj2[3] = rect.width.ToString("F0");
				obj2[4] = " 激活=";
				obj2[5] = ((Component)frame.groupsHost).gameObject.activeInHierarchy.ToString();
				obj = string.Concat(obj2);
			}
			string text = (string)obj;
			string text2 = "无";
			if (rows.Count > 0 && (Object)(object)rows[0].name != (Object)null)
			{
				TextMeshProUGUI name = rows[0].name;
				RectTransform rectTransform = ((TMP_Text)name).rectTransform;
				Vector3[] array = (Vector3[])(object)new Vector3[4];
				rectTransform.GetWorldCorners(array);
				text2 = "\"" + ((TMP_Text)name).text + "\" 字体=" + (((Object)(object)((TMP_Text)name).font != (Object)null) ? ((Object)((TMP_Text)name).font).name : "空") + " 材质=" + (((Object)(object)((TMP_Text)name).fontSharedMaterial != (Object)null) ? ((Object)((TMP_Text)name).fontSharedMaterial).name : "空") + " 颜色=" + ColorUtility.ToHtmlStringRGBA(((Graphic)name).color) + " 字号=" + ((TMP_Text)name).fontSize.ToString("F0") + " 位置=(" + rectTransform.anchoredPosition.x.ToString("F0") + "," + rectTransform.anchoredPosition.y.ToString("F0") + ") 尺寸=(" + rectTransform.sizeDelta.x.ToString("F0") + "x" + rectTransform.sizeDelta.y.ToString("F0") + ") 字宽=" + ((TMP_Text)name).preferredWidth.ToString("F1") + " 世界X=" + array[0].x.ToString("F0") + " 激活=" + ((Component)name).gameObject.activeInHierarchy;
			}
			ModLogger.Msg("设置面板诊断: 标题字体=" + (((Object)(object)val != (Object)null) ? ((Object)val).name : "空") + " 分组=" + text + " 首行=" + text2);
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置面板诊断失败: " + ex);
		}
	}
}
