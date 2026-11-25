using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class ExpandedRowLayout
{
	private const string RowName = "SelectedRow";

	private const float PadX = 12f;

	private const float TextsHeight = 28f;

	private const float SectionGap = 36f;

	private const float FeatureGap = 8f;

	private const float MinFeature = 24f;

	private const float TopPad = 6f;

	private const float Seam = 2f;

	private static readonly HashSet<string> KnownNodes = new HashSet<string> { "SelectedBg", "Frame", "Texts", "SubHeaderPlate", "SubHeader", "Feature" };

	private static RectTransform row;

	private static TabletListRow card;

	private static GameItem item;

	private static string lastLog;

	private static string lastCheckLog;

	private static string lastExtraLog;

	private static Dictionary<string, NegociationData> dataById;

	private static GameItem lastExpanded;

	private static bool appliedThisBuild;

	private static bool scrollFix;

	private static float savedContentY;

	private static float savedContentHeight;

	private static float savedViewportHeight;

	private static void LogCheck(string text)
	{
		if (!string.Equals(text, lastCheckLog, StringComparison.Ordinal))
		{
			lastCheckLog = text;
			ModLogger.Msg(text);
		}
	}

	internal static void Reset()
	{
		row = null;
		card = null;
		item = null;
		dataById = null;
		scrollFix = false;
		appliedThisBuild = false;
	}

	internal static void Apply(NegociationUIManager manager, GameItem expanded, string right, bool refused, Func<string> tooltip)
	{
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null || expanded == null)
			{
				return;
			}
			NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).content == (Object)null)
			{
				return;
			}
			RectTransform val = FindNewest((Transform)(object)((TabletFrame)component).content);
			if (!((Object)(object)val == (Object)null))
			{
				row = val;
				card = null;
				item = expanded;
				appliedThisBuild = true;
				bool num = lastExpanded != expanded;
				lastExpanded = expanded;
				if (num)
				{
					CaptureScroll(component);
				}
				else
				{
					scrollFix = false;
				}
				float panelHeight = Layout(val);
				BuildCard(manager, expanded, right, refused, tooltip, val, panelHeight);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("展开行排版失败: " + ex);
		}
	}

	private static void BuildCard(NegociationUIManager manager, GameItem expanded, string right, bool refused, Func<string> tooltip, RectTransform panel, float panelHeight)
	{
		TabletListRow component = ((Component)panel).GetComponent<TabletListRow>();
		Action collapse = (((Object)(object)component != (Object)null) ? component.onClick : null);
		TabletListRow val = CashierItemList.BuildCardFor(manager, expanded, right, refused, tooltip, delegate
		{
			if (collapse != null)
			{
				collapse();
			}
		});
		if (!((Object)(object)val == (Object)null))
		{
			card = val;
			((Transform)panel).SetParent(((Component)val).transform, false);
			ApplyPanelHeight(panel, panelHeight);
		}
	}

	private static void CaptureScroll(NegotiationTabletFrame frame)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		scrollFix = false;
		try
		{
			if ((Object)(object)frame == (Object)null || (Object)(object)((TabletFrame)frame).scroll == (Object)null)
			{
				return;
			}
			RectTransform content = ((TabletFrame)frame).content;
			if (!((Object)(object)content == (Object)null))
			{
				RectTransform val = Viewport(frame);
				if (!((Object)(object)val == (Object)null))
				{
					savedContentY = content.anchoredPosition.y;
					Rect rect = content.rect;
					savedContentHeight = rect.height;
					rect = val.rect;
					savedViewportHeight = rect.height;
					scrollFix = savedViewportHeight > 1f;
				}
			}
		}
		catch (Exception)
		{
			scrollFix = false;
		}
	}

	internal static void AfterRebuild(NegociationUIManager manager)
	{
		if (!appliedThisBuild)
		{
			lastExpanded = null;
			row = null;
		}
		else
		{
			RefitExtras();
		}
		appliedThisBuild = false;
		ApplyScrollFix(manager);
	}

	private static void ApplyScrollFix(NegociationUIManager manager)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		if (!scrollFix)
		{
			return;
		}
		scrollFix = false;
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
			{
				return;
			}
			NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).scroll == (Object)null || (Object)(object)((TabletFrame)component).content == (Object)null)
			{
				return;
			}
			RectTransform content = ((TabletFrame)component).content;
			Rect rect = content.rect;
			if (rect.height <= savedViewportHeight + 0.5f)
			{
				return;
			}
			bool flag = ShouldRevealLast((Transform)(object)content);
			int num = CardCount((Transform)(object)content);
			bool flag2 = flag || IsLastCard((Transform)(object)content);
			string[] obj = new string[12]
			{
				"展开滚动检查: 卡片=",
				num.ToString(),
				" 末位=",
				flag2 ? "是" : "否",
				" 内容=",
				savedContentHeight.ToString("F0"),
				"→",
				null,
				null,
				null,
				null,
				null
			};
			rect = content.rect;
			obj[7] = rect.height.ToString("F0");
			obj[8] = " 视口=";
			obj[9] = savedViewportHeight.ToString("F0");
			obj[10] = " 偏移=";
			obj[11] = content.anchoredPosition.y.ToString("F0");
			LogCheck(string.Concat(obj));
			if (flag)
			{
				RevealExpanded(component, content);
				return;
			}
			Vector2 anchoredPosition = content.anchoredPosition;
			if (!(Mathf.Abs(anchoredPosition.y - savedContentY) < 0.5f))
			{
				((TabletFrame)component).scroll.StopMovement();
				content.anchoredPosition = new Vector2(anchoredPosition.x, savedContentY);
				string[] obj2 = new string[8]
				{
					"展开滚动修正: 高=",
					savedContentHeight.ToString("F0"),
					"→",
					null,
					null,
					null,
					null,
					null
				};
				rect = content.rect;
				obj2[3] = rect.height.ToString("F0");
				obj2[4] = " 偏移=";
				obj2[5] = anchoredPosition.y.ToString("F0");
				obj2[6] = "→";
				obj2[7] = savedContentY.ToString("F0");
				ModLogger.Msg(string.Concat(obj2));
			}
		}
		catch (Exception)
		{
		}
	}

	private static bool ShouldRevealLast(Transform content)
	{
		if ((Object)(object)content == (Object)null || (Object)(object)card == (Object)null)
		{
			return false;
		}
		if (CardCount(content) < 4)
		{
			return false;
		}
		return IsLastCard(content);
	}

	private static int CardCount(Transform content)
	{
		if ((Object)(object)content == (Object)null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < content.childCount; i++)
		{
			Transform child = content.GetChild(i);
			if ((Object)(object)child != (Object)null && ((Component)child).gameObject.activeSelf && (Object)(object)((Component)child).GetComponent<CashierItemCard>() != (Object)null)
			{
				num++;
			}
		}
		return num;
	}

	private static bool IsLastCard(Transform content)
	{
		if ((Object)(object)content == (Object)null || (Object)(object)card == (Object)null)
		{
			return false;
		}
		int num = -1;
		for (int i = 0; i < content.childCount; i++)
		{
			Transform child = content.GetChild(i);
			if ((Object)(object)child != (Object)null && ((Component)child).gameObject.activeSelf && (Object)(object)((Component)child).GetComponent<CashierItemCard>() != (Object)null)
			{
				num = i;
			}
		}
		if (num >= 0)
		{
			return ((Component)card).transform.GetSiblingIndex() == num;
		}
		return false;
	}

	private static RectTransform Viewport(NegotiationTabletFrame frame)
	{
		if ((Object)(object)frame == (Object)null || (Object)(object)((TabletFrame)frame).scroll == (Object)null)
		{
			return null;
		}
		if ((Object)(object)((TabletFrame)frame).scroll.viewport != (Object)null)
		{
			return ((TabletFrame)frame).scroll.viewport;
		}
		Transform transform = ((Component)((TabletFrame)frame).scroll).transform;
		return (RectTransform)(object)((transform is RectTransform) ? transform : null);
	}

	private static void RevealExpanded(NegotiationTabletFrame frame, RectTransform content)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			RectTransform val = Viewport(frame);
			RectTransform val2 = (RectTransform)((Component)card).transform;
			if ((Object)(object)val == (Object)null || (Object)(object)val2 == (Object)null)
			{
				return;
			}
			Vector3[] array = (Vector3[])(object)new Vector3[4];
			Vector3[] array2 = (Vector3[])(object)new Vector3[4];
			val2.GetWorldCorners(array);
			val.GetWorldCorners(array2);
			float num = array2[0].y - array[0].y;
			if (!(num <= 0.5f))
			{
				float num2 = ((Transform)content).lossyScale.y;
				if (Mathf.Abs(num2) < 0.0001f)
				{
					num2 = 1f;
				}
				Vector2 anchoredPosition = content.anchoredPosition;
				((TabletFrame)frame).scroll.StopMovement();
				content.anchoredPosition = new Vector2(anchoredPosition.x, anchoredPosition.y + num / num2);
				ModLogger.Msg("展开滚动: 末位卡片上移 " + (num / num2).ToString("F0"));
			}
		}
		catch (Exception)
		{
		}
	}

	private static RectTransform FindNewest(Transform content)
	{
		for (int num = content.childCount - 1; num >= 0; num--)
		{
			Transform child = content.GetChild(num);
			if ((Object)(object)child != (Object)null && ((Object)child).name == "SelectedRow" && ((Component)child).gameObject.activeSelf)
			{
				return (RectTransform)(object)((child is RectTransform) ? child : null);
			}
		}
		return null;
	}

	private static float Layout(RectTransform root)
	{
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		float cardWidth = NarrowLayout.CardWidth;
		float num = cardWidth - 24f;
		float num2 = cardWidth - 6f - 130f;
		float width = num2 - 12f - 6f;
		bool flag = false;
		for (int i = 0; i < ((Transform)root).childCount; i++)
		{
			Transform child = ((Transform)root).GetChild(i);
			if ((Object)(object)child != (Object)null && (((Object)child).name == "SubHeaderPlate" || ((Object)child).name == "Feature"))
			{
				flag = true;
				break;
			}
		}
		RectTransform val = null;
		float num3 = (flag ? 6f : 40f);
		float num4 = num3;
		for (int j = 0; j < ((Transform)root).childCount; j++)
		{
			Transform child2 = ((Transform)root).GetChild(j);
			RectTransform val2 = (RectTransform)(object)((child2 is RectTransform) ? child2 : null);
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			switch (((Object)val2).name)
			{
			case "SelectedBg":
				if (flag)
				{
					((Component)val2).gameObject.SetActive(false);
				}
				else
				{
					Place(val2, 0f, 0f, cardWidth, 32f);
				}
				break;
			case "Frame":
			{
				val = val2;
				Transform val5 = ((Transform)val2).Find("Bar");
				if ((Object)(object)val5 != (Object)null)
				{
					((Component)val5).gameObject.SetActive(false);
				}
				break;
			}
			case "Texts":
			{
				if (flag)
				{
					((Component)val2).gameObject.SetActive(false);
					break;
				}
				Place(val2, 0f, 2f, cardWidth, 28f);
				Transform obj = ((Transform)val2).Find("Name");
				RectTransform val3 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
				if ((Object)(object)val3 != (Object)null)
				{
					Place(val3, 12f, 0f, width, 28f);
				}
				Transform obj2 = ((Transform)val2).Find("Right");
				RectTransform val4 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
				if ((Object)(object)val4 != (Object)null)
				{
					Place(val4, num2, 0f, 130f, 28f);
				}
				break;
			}
			case "SubHeaderPlate":
				Place(val2, 12f, num3, num, 28f);
				num4 = num3;
				break;
			case "SubHeader":
				Place(val2, 12f, num4, num, 28f);
				num3 = num4 + 36f;
				break;
			case "Feature":
			{
				ShortenEventText(val2);
				float num5 = FeatureHeight(val2, num);
				Place(val2, 12f, num3, num, num5);
				num3 += num5 + 8f;
				break;
			}
			}
		}
		bool any = false;
		num3 = ArrangeExtras(root, num3, num, out any);
		float num6 = ((flag || any) ? (num3 + 2f) : 32f);
		root.sizeDelta = new Vector2(cardWidth, num6);
		LayoutElement component = ((Component)root).GetComponent<LayoutElement>();
		if ((Object)(object)component != (Object)null)
		{
			component.preferredHeight = num6;
			component.minHeight = num6;
		}
		if ((Object)(object)val != (Object)null)
		{
			Place(val, 0f, 0f, cardWidth, num6);
		}
		string text = "展开行: 宽=" + cardWidth.ToString("F0") + " 高=" + num6.ToString("F0") + " 板块=" + (flag ? "有" : "无");
		if (!string.Equals(text, lastLog, StringComparison.Ordinal))
		{
			lastLog = text;
			ModLogger.Msg(text);
		}
		return num6;
	}

	private static float ArrangeExtras(RectTransform root, float cursor, float inner, out bool any)
	{
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		any = false;
		List<RectTransform> list = new List<RectTransform>();
		for (int i = 0; i < ((Transform)root).childCount; i++)
		{
			Transform child = ((Transform)root).GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((Object)(object)val == (Object)null) && ((Component)val).gameObject.activeSelf && !KnownNodes.Contains(((Object)val).name))
			{
				list.Add(val);
			}
		}
		if (list.Count == 0)
		{
			return cursor;
		}
		any = true;
		if (cursor > 6.5f)
		{
			cursor += 8f;
		}
		string text = "";
		for (int j = 0; j < list.Count; j++)
		{
			text = text + ((j == 0) ? "" : "/") + ((Object)list[j]).name;
		}
		if (!string.Equals(text, lastExtraLog, StringComparison.Ordinal))
		{
			lastExtraLog = text;
			ModLogger.Msg("展开行扩展: " + list.Count + " 个节点（" + text + "）排进宽 " + inner.ToString("F0"));
		}
		int num2;
		for (int k = 0; k < list.Count; k += num2)
		{
			RectTransform val2 = list[k];
			bool num = (Object)(object)((Component)val2).GetComponent<TextMeshProUGUI>() == (Object)null && (Object)(object)((Component)val2).GetComponent<Image>() != (Object)null;
			num2 = 1;
			if (num && k + 1 < list.Count && (Object)(object)((Component)list[k + 1]).GetComponent<TextMeshProUGUI>() != (Object)null)
			{
				num2 = 2;
			}
			float num3 = 24f;
			for (int l = 0; l < num2; l++)
			{
				RectTransform val3 = list[k + l];
				float num4 = (((Object)(object)((Component)val3).GetComponent<TextMeshProUGUI>() != (Object)null) ? FeatureHeight(val3, inner) : Mathf.Max(24f, val3.sizeDelta.y));
				if (num4 > num3)
				{
					num3 = num4;
				}
			}
			for (int m = 0; m < num2; m++)
			{
				Place(list[k + m], 12f, cursor, inner, num3);
			}
			cursor += num3 + 8f;
		}
		return cursor;
	}

	private static void ApplyPanelHeight(RectTransform panel, float panelHeight)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)panel == (Object)null)
		{
			return;
		}
		Place(panel, 0f, 78f, NarrowLayout.CardWidth, panelHeight);
		Transform obj = ((Transform)panel).Find("Frame");
		RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
		if ((Object)(object)val != (Object)null)
		{
			Place(val, 0f, -2f, NarrowLayout.CardWidth, panelHeight + 2f);
		}
		if (!((Object)(object)card == (Object)null))
		{
			RectTransform val2 = (RectTransform)((Component)card).transform;
			float num = 78f + panelHeight;
			val2.sizeDelta = new Vector2(NarrowLayout.CardWidth, num);
			LayoutElement component = ((Component)card).GetComponent<LayoutElement>();
			if ((Object)(object)component != (Object)null)
			{
				component.preferredHeight = num;
				component.minHeight = num;
			}
		}
	}

	private static void RefitExtras()
	{
		if ((Object)(object)row == (Object)null)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < ((Transform)row).childCount; i++)
		{
			Transform child = ((Transform)row).GetChild(i);
			if ((Object)(object)child != (Object)null && ((Component)child).gameObject.activeSelf && !KnownNodes.Contains(((Object)child).name))
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			float panelHeight = Layout(row);
			ApplyPanelHeight(row, panelHeight);
		}
	}

	private static void ShortenEventText(RectTransform rect)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Invalid comparison between Unknown and I4
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Invalid comparison between Unknown and I4
		try
		{
			ItemFeatureUI component = ((Component)rect).GetComponent<ItemFeatureUI>();
			if ((Object)(object)component == (Object)null || component.itemFeature == null)
			{
				return;
			}
			ItemFeature itemFeature = component.itemFeature;
			if ((int)itemFeature.featureType != 1 || (int)itemFeature.GetValueStage() != 1)
			{
				return;
			}
			NegociationData val = FindData(itemFeature.identifier);
			if (val != null)
			{
				TextMeshProUGUI component2 = ((Component)rect).GetComponent<TextMeshProUGUI>();
				if (!((Object)(object)component2 == (Object)null))
				{
					string typeName = TypeName(val.itemType);
					string percent = ((val.value > 0) ? "+" : "") + val.value + "%";
					((TMP_Text)component2).text = LocText.EventPrice(val.reason, typeName, percent);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static NegociationData FindData(string identifier)
	{
		if (string.IsNullOrEmpty(identifier))
		{
			return null;
		}
		if (dataById == null)
		{
			dataById = new Dictionary<string, NegociationData>();
			try
			{
				StoreStation instance = StoreStation.Instance;
				if (instance != null && instance.storeEventManager != null)
				{
					List<StoreEvent> activeEvents = instance.storeEventManager.GetActiveEvents();
					for (int i = 0; i < activeEvents.Count; i++)
					{
						StoreEvent val = activeEvents[i];
						if (val == null || val.negociationDatas == null)
						{
							continue;
						}
						for (int j = 0; j < val.negociationDatas.Count; j++)
						{
							NegociationData val2 = val.negociationDatas[j];
							if (val2 != null && !string.IsNullOrEmpty(val2.identifier))
							{
								dataById[val2.identifier] = val2;
							}
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}
		if (!dataById.TryGetValue(identifier, out var value))
		{
			return null;
		}
		return value;
	}

	private static string TypeName(string typeConst)
	{
		string text = null;
		try
		{
			text = TypeHelper.GetTypeDisplayName(typeConst);
		}
		catch (Exception)
		{
			text = null;
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return typeConst;
	}

	private static float FeatureHeight(RectTransform rect, float width)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		TextMeshProUGUI component = ((Component)rect).GetComponent<TextMeshProUGUI>();
		if ((Object)(object)component == (Object)null)
		{
			return 24f;
		}
		((TMP_Text)component).rectTransform.sizeDelta = new Vector2(width, 24f);
		try
		{
			((TMP_Text)component).ForceMeshUpdate(true, true);
		}
		catch (Exception)
		{
		}
		float preferredHeight = ((TMP_Text)component).preferredHeight;
		if (preferredHeight <= 0f)
		{
			return 24f;
		}
		return Mathf.Max(24f, Mathf.Ceil(preferredHeight));
	}

	private static void Place(RectTransform rt, float x, float y, float width, float height)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(x, 0f - y);
		rt.sizeDelta = new Vector2(width, height);
	}
}
