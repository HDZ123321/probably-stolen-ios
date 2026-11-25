using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace BetterCashier;

internal static class LocText
{
	internal static UiLang Current
	{
		get
		{
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				if ((Object)(object)LocalizationSettings.SelectedLocale == (Object)null)
				{
					return UiLang.Chinese;
				}
				LocaleIdentifier identifier = LocalizationSettings.SelectedLocale.Identifier;
				string code = identifier.Code;
				if (string.IsNullOrEmpty(code))
				{
					return UiLang.Chinese;
				}
				if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
				{
					return UiLang.Chinese;
				}
				if (code.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
				{
					return UiLang.French;
				}
				return UiLang.English;
			}
			catch (Exception)
			{
				return UiLang.Chinese;
			}
		}
	}

	public static bool Latin => Current != UiLang.Chinese;

	public static bool IsEnglish => Current == UiLang.English;

	public static string UnitPrice => T("单价 ", "Unit price ", "Prix unitaire ");

	public static string Wholesale => T("批发", "Wholesale", "Vente en gros");

	public static string SettingsButton => T("设置", "Options", "Options");

	public static string SettingsTitle => T("更好的收银台 — 设置", "Better Cashier — Settings", "Better Cashier — Paramètres");

	public static string On => T("开", "On", "Oui");

	public static string Off => T("关", "Off", "Non");

	public static string Shown => T("显示", "Show", "Afficher");

	public static string Hidden => T("隐藏", "Hide", "Masquer");

	public static string LeftSide => T("左侧", "Left", "Gauche");

	public static string RightSide => T("右侧", "Right", "Droite");

	public static string ResetDefaults => T("恢复默认", "Reset defaults", "Réinitialiser");

	public static string TabPanel => T("面板窗口", "Panel", "Panneau");

	public static string TabFeatures => T("模组功能", "Features", "Fonctions");

	public static string TabBargain => T("快捷议价", "Bargain", "Négoce");

	public static string TabPersonal => T("个人需求", "Personal", "Personnel");

	public static string TabCosmetics => T("美化相关", "Cosmetics", "Esthétique");

	public static string EmptyCategory => T("此分类暂无选项", "No options yet", "Aucune option");

	public static string ConfirmYes => T("确认", "Confirm", "Confirmer");

	public static string ConfirmNo => T("取消", "Cancel", "Annuler");

	public static string CrimeLabelPrefix => T("涉案金额：", "Crime: ", "Crime : ");

	public static string ButtonPosHint => T("调整出售／购买按钮在面板上的位置。", "Moves the sell/buy button on the panel.", "Déplace le bouton vente/achat sur le panneau.");

	public static string RepMultiplierLabel => T("声望倍率", "Rep mult.", "Mult. rép.");

	public static string EstimatedRep => T("预计声望", "Est. rep", "Rép. est.");

	public static string DealPnl => T("交易盈亏", "Deal P/L", "P/L");

	public static string ButtonPosName => T("出售购买按钮", "Sell/buy button", "Bouton vente/achat");

	private static string T(string zh, string en, string fr)
	{
		return Current switch
		{
			UiLang.English => en, 
			UiLang.French => fr, 
			_ => zh, 
		};
	}

	public static string EventPrice(string reason, string typeName, string percent)
	{
		reason = reason ?? "";
		typeName = typeName ?? "";
		percent = percent ?? "";
		return Current switch
		{
			UiLang.English => "-" + ((reason.Length > 0) ? (reason + ": ") : "") + typeName + " (" + percent + ")", 
			UiLang.French => "-" + ((reason.Length > 0) ? (reason + " : ") : "") + typeName + " (" + percent + ")", 
			_ => "-" + ((reason.Length > 0) ? ("受" + reason + "影响，") : "") + typeName + "（" + percent + "）", 
		};
	}

	public static string BargainConfirmBody(int percent, bool markup)
	{
		string text = (markup ? "+" : "-");
		return T("确定要对这一单议价 " + text + percent + "% 吗？", "Apply a " + text + percent + "% bargain to this deal?", "Appliquer un négoce de " + text + percent + " % ?");
	}

	public static string BargainMode(bool markup)
	{
		switch (Current)
		{
		case UiLang.English:
			if (!markup)
			{
				return "Discount";
			}
			return "Mark up";
		case UiLang.French:
			if (!markup)
			{
				return "Remise";
			}
			return "Hausse";
		default:
			if (!markup)
			{
				return "折扣";
			}
			return "加价";
		}
	}

	public static string ButtonPosText(ButtonPos pos)
	{
		return pos switch
		{
			ButtonPos.Left => T("居左", "Left", "Gauche"), 
			ButtonPos.Center => T("居中", "Center", "Centre"), 
			_ => T("居右", "Right", "Droite"), 
		};
	}

	public static string ScaleName(ScaleKey key)
	{
		return key switch
		{
			ScaleKey.Big => T("大档缩放", "Large zoom", "Zoom grand"), 
			ScaleKey.Medium => T("中档缩放", "Medium zoom", "Zoom moyen"), 
			ScaleKey.Small => T("小档缩放", "Small zoom", "Zoom petit"), 
			_ => key.ToString(), 
		};
	}

	public static string SettingName(SettingKey key)
	{
		return key switch
		{
			SettingKey.NarrowPanel => T("面板宽度缩减", "Compact panel width", "Panneau compact"), 
			SettingKey.BargainLeft => T("左侧议价面板", "Bargain panel left", "Négoce à gauche"), 
			SettingKey.QuickBargain => T("快捷议价按钮", "Quick bargain buttons", "Boutons négoce"), 
			SettingKey.SellUseMarkup => T("出售时的议价", "When selling", "À la vente"), 
			SettingKey.BuyUseMarkup => T("购买时的议价", "When buying", "À l'achat"), 
			SettingKey.StackCards => T("同名商品堆叠", "Stack identical items", "Empiler les objets"), 
			SettingKey.ExpandDetail => T("卡片展开明细", "Expand card details", "Détails des cartes"), 
			SettingKey.MergeBuyWholesale => T("购买批发整合", "Merge buy & wholesale", "Fusion achat/gros"), 
			SettingKey.ShowDealPnl => T("交易盈亏显示", "Show deal P/L", "Afficher P/L"), 
			SettingKey.ShowRepMultiplier => T("声望倍率显示", "Show rep multiplier", "Afficher mult. rép."), 
			SettingKey.ShowAllBargain => T("显示所有议价", "Show all bargains", "Toutes les options"), 
			SettingKey.AllowDoctorBargain => T("允许博士议价", "Let Dr Jackson bargain", "Négoce Dr Jackson"), 
			SettingKey.ShowClientFaction => T("显示顾客阵营", "Show client faction", "Afficher la faction"), 
			SettingKey.VanillaButtonWidth => T("恢复原版按钮", "Vanilla buttons", "Boutons d'origine"), 
			SettingKey.BlockAutoOpen => T("禁止面板弹出", "No auto-open", "Pas d'ouverture auto"), 
			SettingKey.AutoPanelOpen => T("面板自动开关", "Auto open / close", "Ouverture auto"), 
			SettingKey.BargainConfirm => T("议价二级确认", "Confirm bargaining", "Confirmer le négoce"), 
			SettingKey.ShowCrimeValue => T("显示涉案金额", "Show crime value", "Afficher la valeur du crime"), 
			SettingKey.ShowBottomBar => T("底部栏装饰条", "Bottom trim bar", "Barre inférieure"), 
			_ => key.ToString(), 
		};
	}

	public static string SettingHint(SettingKey key)
	{
		return key switch
		{
			SettingKey.QuickBargain => T("主面板左下角的 -10%～-75%", "-10% ~ -75% at bottom left", "-10 % à -75 % en bas à gauche"), 
			SettingKey.StackCards => T("同名同价合并成一张卡", "Same name & price into one card", "Même nom et prix : une carte"), 
			SettingKey.ExpandDetail => T("点卡片看品相 / 市场与商人", "Click a card for condition / market", "Cliquez une carte : état / marché"), 
			SettingKey.ShowAllBargain => T("折扣和加价各占一行，两种都显示", "Discount and markup on two rows", "Remise et hausse sur deux lignes"), 
			SettingKey.SellUseMarkup => T("出售时四个快捷议价按钮是压价（折扣）还是抬价（加价）。", "Whether the quick-bargain buttons discount or mark up when you sell.", "Remise ou hausse pour les boutons de négoce à la vente."), 
			SettingKey.BuyUseMarkup => T("从客人手里买东西时，四个快捷议价按钮是抬价（加价）还是压价（折扣）。", "Whether the quick-bargain buttons mark up or discount when you buy.", "Hausse ou remise pour les boutons de négoce à l'achat."), 
			SettingKey.AllowDoctorBargain => T("打开以后，博士到店、或者你去博士商店时，收银台面板也会出现快捷议价按钮。原版没有这个按钮，纯属娱乐。", "Doctor visits (and the counter at the doctor's shop) also get the quick-bargain buttons. Vanilla has none — just for fun.", "Les visites du docteur (et son comptoir) ont aussi les boutons de négoce rapide. Absent d'origine, purement pour le fun."), 
			SettingKey.ShowClientFaction => T("名字右上角显示阵营词条", "Coloured tag next to the client name", "Étiquette colorée près du nom"), 
			SettingKey.VanillaButtonWidth => T("打开以后，出售／购买按钮恢复成原版的模样。", "Restores the sell/buy buttons to their vanilla look.", "Restaure l'apparence d'origine des boutons vente/achat."), 
			SettingKey.AutoPanelOpen => T("开启以后，当有客人来的时候面板自动出现，客人走了以后面板自动消失。", "When a client arrives the panel opens by itself, and closes when they leave.", "Le panneau s'ouvre à l'arrivée du client et se ferme à son départ."), 
			SettingKey.BargainConfirm => T("开启以后，点击快捷议价按钮会跳出二次确认面板，点击确认以后才会选中议价。", "Clicking a quick-bargain button asks for confirmation before the bargain is applied.", "Un clic sur un bouton de négoce demande confirmation avant de l'appliquer."), 
			SettingKey.BlockAutoOpen => T("打开以后，将商品移动到柜台上的操作不再会让收银台面板自动出现了。", "Moving an item onto the counter no longer opens the cashier panel automatically.", "Poser un article sur le comptoir n'ouvre plus le panneau de caisse automatiquement."), 
			SettingKey.ShowBottomBar => T("隐藏收银台底部的灰色装饰条，腾出下方视野并允许点击穿透到其他面板。", "Hides the grey bottom trim bar on the cashier tablet and lets clicks pass through underneath.", "Masque la barre grise en bas du panneau et laisse passer les clics dessous."), 
			_ => "", 
		};
	}

	public static string Capitalize(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (char.IsUpper(text[0]))
		{
			return text;
		}
		return char.ToUpperInvariant(text[0]) + text.Substring(1);
	}
}
