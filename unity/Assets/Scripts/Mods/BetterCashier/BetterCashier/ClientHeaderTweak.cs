using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace BetterCashier;

internal static class ClientHeaderTweak
{
	private static bool loggedFont;

	private static bool loggedHeader;

	private static TMP_FontAsset cachedFont;

	private static string cachedLocale;

	private const string ChipName = "BetterCashierFaction";

	private const float ChipY = 70f;

	private const float ChipHeight = 23f;

	private static RectTransform factionChip;

	private static string factionChipId;

	public static void Apply(NegociationUIManager manager)
	{
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if (!((Object)(object)component == (Object)null) && !((Object)(object)component.clientName == (Object)null))
		{
			TextMeshProUGUI clientName = component.clientName;
			((TMP_Text)clientName).enableAutoSizing = false;
			((TMP_Text)clientName).fontSize = 36f;
			((TMP_Text)clientName).alignment = (TextAlignmentOptions)258;
			((TMP_Text)clientName).enableWordWrapping = false;
			((TMP_Text)clientName).overflowMode = (TextOverflowModes)1;
			WildNetworkUI.SetRect(((TMP_Text)clientName).rectTransform, NarrowLayout.InnerX, 68f, NarrowLayout.InnerWidth, 56f);
			if ((Object)(object)component.clientSubtitle != (Object)null)
			{
				((TMP_Text)component.clientSubtitle).alignment = (TextAlignmentOptions)4098;
				WildNetworkUI.SetRect(((TMP_Text)component.clientSubtitle).rectTransform, NarrowLayout.InnerX, 116f, NarrowLayout.InnerWidth, 22f);
			}
			TMP_FontAsset val = ResolveBodyFont(component);
			if ((Object)(object)val != (Object)null)
			{
				((TMP_Text)clientName).font = val;
			}
			ApplyFactionChip(component, clientName);
			if (!loggedFont)
			{
				loggedFont = true;
				ModLogger.Msg("客人名字字体: " + (((Object)(object)val != (Object)null) ? ((Object)val).name : "<null>"));
			}
			if (!loggedHeader)
			{
				loggedHeader = true;
				((TMP_Text)clientName).ForceMeshUpdate(true, true);
				RectTransform rectTransform = ((TMP_Text)clientName).rectTransform;
				ModLogger.Msg(string.Format("客人名字诊断: text={0} active={1}/{2} chars={3} alpha={4} size={5} pos=({6:0.0},{7:0.0}) sizeDelta=({8:0.0},{9:0.0}) sub={10}/{11}", ((TMP_Text)clientName).text, ((Component)clientName).gameObject.activeSelf, ((Component)clientName).gameObject.activeInHierarchy, (((TMP_Text)clientName).textInfo != null) ? ((TMP_Text)clientName).textInfo.characterCount : (-1), ((Graphic)clientName).color.a, ((TMP_Text)clientName).fontSize, rectTransform.anchoredPosition.x, rectTransform.anchoredPosition.y, rectTransform.sizeDelta.x, rectTransform.sizeDelta.y, (Object)(object)component.clientSubtitle != (Object)null && ((Component)component.clientSubtitle).gameObject.activeSelf, ((Object)(object)component.clientSubtitle != (Object)null) ? ((TMP_Text)component.clientSubtitle).text : ""));
			}
		}
	}

	private static void ApplyFactionChip(NegotiationTabletFrame frame, TextMeshProUGUI name)
	{
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Transform parent = ((Transform)((TMP_Text)name).rectTransform).parent;
			if ((Object)(object)parent == (Object)null)
			{
				return;
			}
			string text = null;
			StoreClient val = CurrentClient();
			if (val != null)
			{
				text = val.clientFaction;
			}
			string text2 = null;
			if (ModSettings.ShowClientFaction && !string.IsNullOrEmpty(text))
			{
				text2 = StoreReputation.GetFactionNameByID(text);
				if (string.Equals(text2, "NONE", StringComparison.OrdinalIgnoreCase))
				{
					text2 = null;
				}
			}
			if (text2 == null)
			{
				if ((Object)(object)factionChip != (Object)null)
				{
					Object.Destroy((Object)(object)((Component)factionChip).gameObject);
				}
				factionChip = null;
				factionChipId = null;
				Transform val2 = parent.Find("BetterCashierFaction");
				if ((Object)(object)val2 != (Object)null)
				{
					Object.Destroy((Object)(object)((Component)val2).gameObject);
				}
				return;
			}
			if ((Object)(object)factionChip == (Object)null || factionChipId != text)
			{
				if ((Object)(object)factionChip != (Object)null)
				{
					Object.Destroy((Object)(object)((Component)factionChip).gameObject);
				}
				Transform val3 = parent.Find("BetterCashierFaction");
				if ((Object)(object)val3 != (Object)null)
				{
					Object.Destroy((Object)(object)((Component)val3).gameObject);
				}
				factionChip = TabletUI.NewRect(parent, "BetterCashierFaction", 0f, 70f, 10f, 23f);
				if ((Object)(object)factionChip == (Object)null)
				{
					return;
				}
				float num = TabletUI.Tag((TabletSkin)(object)frame, (Transform)(object)factionChip, 0f, 0f, new TagSpec(text2, FactionColor(text), Color.white, (Sprite)null, (Func<string>)null));
				factionChip.sizeDelta = new Vector2(num, 23f);
				((Transform)factionChip).SetAsLastSibling();
				factionChipId = text;
				ModLogger.Msg("顾客阵营: " + text + " → " + text2 + "（标签宽 " + num.ToString("F0") + "）");
			}
			float num2 = 0f;
			try
			{
				num2 = TabletUI.MeasureWidth(name, ((TMP_Text)name).text);
			}
			catch (Exception)
			{
				num2 = 0f;
			}
			num2 = Mathf.Min(num2, NarrowLayout.InnerWidth);
			float num3 = NarrowLayout.InnerX + NarrowLayout.InnerWidth * 0.5f + num2 * 0.5f + 6f;
			float x = factionChip.sizeDelta.x;
			float num4 = NarrowLayout.InnerX + NarrowLayout.InnerWidth;
			if (num3 + x > num4)
			{
				num3 = Mathf.Max(NarrowLayout.InnerX, num4 - x);
			}
			factionChip.anchoredPosition = new Vector2(num3, -70f);
		}
		catch (Exception ex2)
		{
			ModLogger.Error("顾客阵营词条失败: " + ex2);
		}
	}

	private static StoreClient CurrentClient()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return null;
			}
			return instance.currentClientInstance.GetClientBlueprint();
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static Color FactionColor(string faction)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		return (Color)(faction switch
		{
			"FACTION_LOWER_LEVEL" => new Color(0.46f, 0.46f, 0.48f), 
			"FACTION_UPPER_LEVEL" => new Color(0.45f, 0.3f, 0.62f), 
			"FACTION_SECURITY" => new Color(0.66f, 0.24f, 0.22f), 
			"FACTION_BLACK_MARKET" => new Color(0.24f, 0.45f, 0.72f), 
			"FACTION_REVOLUTION" => new Color(0.24f, 0.5f, 0.28f), 
			_ => new Color(0.42f, 0.42f, 0.44f), 
		});
	}

	private static TMP_FontAsset ResolveBodyFont(NegotiationTabletFrame frame)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		string text = null;
		try
		{
			if ((Object)(object)LocalizationSettings.SelectedLocale != (Object)null)
			{
				LocaleIdentifier identifier = LocalizationSettings.SelectedLocale.Identifier;
				text = identifier.Code;
			}
		}
		catch (Exception)
		{
		}
		if ((Object)(object)cachedFont != (Object)null && text == cachedLocale)
		{
			return cachedFont;
		}
		TMP_FontAsset val = null;
		try
		{
			if ((Object)(object)FontLoader.Instance != (Object)null)
			{
				val = FontLoader.Instance.GetFontByRole((FontRole)0, LocalizationSettings.SelectedLocale);
				char c = (LocText.Latin ? 'A' : '上');
				if ((Object)(object)val != (Object)null && !val.HasCharacter(c, false, false))
				{
					val = null;
				}
			}
		}
		catch (Exception)
		{
		}
		if ((Object)(object)val == (Object)null && (Object)(object)((TabletFrame)frame).sectionHeader != (Object)null && (Object)(object)((TMP_Text)((TabletFrame)frame).sectionHeader).font != (Object)null)
		{
			val = ((TMP_Text)((TabletFrame)frame).sectionHeader).font;
		}
		if ((Object)(object)val != (Object)null)
		{
			cachedFont = val;
			cachedLocale = text;
		}
		return val;
	}
}
