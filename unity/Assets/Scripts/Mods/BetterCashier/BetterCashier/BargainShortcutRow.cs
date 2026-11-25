using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal sealed class BargainShortcutRow : MonoBehaviour
{
	private static readonly int[] Percents = new int[4] { 10, 25, 50, 75 };

	private const float ButtonWidth = 58f;

	private const float ButtonGap = 8f;

	private const float Left = 16f;

	private const float RowStep = 46f;

	private readonly List<TabletButton> buttons = new List<TabletButton>();

	private readonly List<bool> buttonMarkup = new List<bool>();

	private readonly List<int> buttonPercent = new List<int>();

	private NegotiationTabletFrame frame;

	private BargainShortcutMode mode;

	private bool builtMarkup;

	private bool builtShowAll;

	private bool hasState;

	private bool lastCanA;

	private bool lastCanB;

	private bool lastOfferedA;

	private bool lastOfferedB;

	private int lastPercentA = -1;

	private int lastPercentB = -1;

	private ButtonPos lastPos = (ButtonPos)(-1);

	private float lastHostX = float.NaN;

	private const string DoctorLocationId = "dr_jackson";

	internal static bool BlockedByPerk
	{
		get
		{
			try
			{
				return StartingPerk.IsAwfulNegotiator();
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	internal static bool Suppressed
	{
		get
		{
			if (ModSettings.QuickBargain)
			{
				return BlockedByPerk;
			}
			return true;
		}
	}

	private bool UseMarkup
	{
		get
		{
			if (mode != BargainShortcutMode.SellSide)
			{
				return ModSettings.BuyUseMarkup;
			}
			return ModSettings.SellUseMarkup;
		}
	}

	internal static bool IsDoctorContext()
	{
		try
		{
			MapUIManager instance = MapUIManager.Instance;
			if ((Object)(object)instance != (Object)null && instance.isOutside)
			{
				AfterhourLocation current = instance.Current;
				return current != null && string.Equals(current.Id, "dr_jackson", StringComparison.OrdinalIgnoreCase);
			}
			PlayerStore instance2 = PlayerStore.Instance;
			if (instance2 == null || instance2.currentClientInstance == null)
			{
				return false;
			}
			StoreClient clientBlueprint = instance2.currentClientInstance.GetClientBlueprint();
			if (clientBlueprint == null || string.IsNullOrEmpty(clientBlueprint.identifier))
			{
				return false;
			}
			return clientBlueprint.identifier.StartsWith("inventor", StringComparison.OrdinalIgnoreCase);
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool VanillaBargainVisible(NegotiationTabletFrame tablet)
	{
		try
		{
			if ((Object)(object)tablet == (Object)null || (Object)(object)tablet.bargainButton == (Object)null)
			{
				return false;
			}
			return ((Component)tablet.bargainButton).gameObject.activeSelf;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool RowWouldShow()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.uiObject == (Object)null)
			{
				return false;
			}
			return RowWouldShowOn(instance.uiObject.GetComponent<NegotiationTabletFrame>());
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool RowWouldShowOn(NegotiationTabletFrame tablet)
	{
		if (Suppressed)
		{
			return false;
		}
		if (ModSettings.AllowDoctorBargain && IsDoctorContext())
		{
			return true;
		}
		return VanillaBargainVisible(tablet);
	}

	internal void SynchronizeVisibility()
	{
		bool flag = RowWouldShowOn(frame);
		if (((Component)this).gameObject.activeSelf != flag)
		{
			((Component)this).gameObject.SetActive(flag);
		}
		if (!flag)
		{
			BargainPreview.Clear();
		}
	}

	public void Rebuild(NegotiationTabletFrame tablet, BargainShortcutMode shortcutMode)
	{
		if ((Object)(object)tablet == (Object)null)
		{
			return;
		}
		frame = tablet;
		bool useMarkup = UseMarkup;
		bool showAllBargain = ModSettings.ShowAllBargain;
		bool num = mode == shortcutMode && builtMarkup == useMarkup && builtShowAll == showAllBargain;
		mode = shortcutMode;
		builtMarkup = useMarkup;
		builtShowAll = showAllBargain;
		hasState = false;
		if (!num)
		{
			BargainPreview.Clear();
		}
		int num2 = (showAllBargain ? (Percents.Length * 2) : Percents.Length);
		bool flag = num && buttons.Count == num2;
		if (flag)
		{
			for (int i = 0; i < buttons.Count; i++)
			{
				if ((Object)(object)buttons[i] == (Object)null)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			for (int j = 0; j < buttons.Count; j++)
			{
				TabletButton val = buttons[j];
				if ((Object)(object)((Component)val).transform.parent != (Object)(object)((Component)this).transform)
				{
					((Component)val).transform.SetParent(((Component)this).transform, false);
				}
				((Component)val).gameObject.SetActive(true);
			}
			LayoutButtons();
			return;
		}
		for (int k = 0; k < buttons.Count; k++)
		{
			if ((Object)(object)buttons[k] != (Object)null)
			{
				Object.Destroy((Object)(object)((Component)buttons[k]).gameObject);
			}
		}
		buttons.Clear();
		buttonMarkup.Clear();
		buttonPercent.Clear();
		BuildMode(useMarkup);
		if (showAllBargain)
		{
			BuildMode(!useMarkup);
		}
		LayoutButtons();
		ModLogger.Msg("快捷议价按钮: " + ((mode == BargainShortcutMode.SellSide) ? "出售" : "购买") + " 方式=" + (useMarkup ? "加价" : "折扣") + (showAllBargain ? "（含另一种，共两行）" : ""));
	}

	private void BuildMode(bool markup)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		string text = (markup ? "+" : "-");
		BargainType val = ShortcutType(markup);
		for (int i = 0; i < Percents.Length; i++)
		{
			int num = Percents[i];
			bool mk = markup;
			int pc = num;
			TabletButton val2 = TabletUI.SmallButton((TabletSkin)(object)frame, ((Component)this).transform, 16f, 0f, 58f, 42f, text + num + "%", (Action)delegate
			{
				OnClick(pc, mk);
			});
			if ((Object)(object)val2 != (Object)null)
			{
				((Component)val2).gameObject.AddComponent<BargainPreviewHover>().Setup(PreviewKind(mk), pc, fromShortcut: true);
				((Component)val2).gameObject.AddComponent<BargainButton>().Setup(val, pc);
			}
			buttons.Add(val2);
			buttonMarkup.Add(mk);
			buttonPercent.Add(pc);
		}
	}

	private BargainType ShortcutType(bool markup)
	{
		if (mode == BargainShortcutMode.SellSide)
		{
			if (markup)
			{
				return (BargainType)1;
			}
			return (BargainType)0;
		}
		if (markup)
		{
			return (BargainType)2;
		}
		return (BargainType)3;
	}

	private BargainPreviewKind PreviewKind(bool markup)
	{
		if (mode == BargainShortcutMode.SellSide)
		{
			if (!markup)
			{
				return BargainPreviewKind.SellDiscount;
			}
			return BargainPreviewKind.SellMarkup;
		}
		if (!markup)
		{
			return BargainPreviewKind.BuyDiscount;
		}
		return BargainPreviewKind.BuyMarkup;
	}

	private void LayoutButtons()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Expected O, but got Unknown
		Transform transform = ((Component)this).transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		float x = val.anchoredPosition.x;
		float num = NarrowLayout.InnerX + NarrowLayout.InnerWidth - 16f;
		float num2 = num - x - 256f;
		float num3 = num - x - 124f;
		ButtonPos sellBuyButton = ModSettings.SellBuyButton;
		bool flag = builtShowAll;
		int num4 = 0;
		int num5 = 0;
		for (int i = 0; i < buttons.Count; i++)
		{
			TabletButton val2 = buttons[i];
			if (!((Object)(object)val2 == (Object)null))
			{
				bool flag2 = buttonMarkup[i];
				bool flag3 = flag2 == builtMarkup;
				int num6 = (flag3 ? num4++ : num5++);
				float num9;
				float num10;
				if (flag && sellBuyButton == ButtonPos.Center)
				{
					int num7 = num6 % 2;
					int num8 = num6 / 2;
					num9 = (flag2 ? (num3 + (float)num7 * 66f) : (16f + (float)num7 * 66f));
					num10 = (float)num8 * 46f;
				}
				else if (sellBuyButton == ButtonPos.Center)
				{
					num9 = ((num6 < 2) ? (16f + (float)num6 * 66f) : (num3 + (float)(num6 - 2) * 66f));
					num10 = 0f;
				}
				else
				{
					num9 = ((sellBuyButton == ButtonPos.Left) ? num2 : 16f) + (float)num6 * 66f;
					num10 = ((flag && !flag3) ? 46f : 0f);
				}
				WildNetworkUI.SetRect((RectTransform)((Component)val2).transform, num9, num10, 58f, 42f);
			}
		}
		lastPos = sellBuyButton;
		lastHostX = x;
	}

	private void RefreshGeometry()
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = ((Component)this).transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if ((((Object)(object)val != (Object)null) ? val.anchoredPosition.x : 0f) != lastHostX || ModSettings.SellBuyButton != lastPos)
		{
			LayoutButtons();
		}
	}

	private void Update()
	{
		if (BlockedByPerk)
		{
			if (((Component)this).gameObject.activeSelf)
			{
				((Component)this).gameObject.SetActive(false);
			}
			return;
		}
		if ((Object)(object)frame != (Object)null && (builtMarkup != UseMarkup || builtShowAll != ModSettings.ShowAllBargain))
		{
			Rebuild(frame, mode);
			return;
		}
		RefreshGeometry();
		BargainUIManager instance = BargainUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return;
		}
		ReadState(instance, builtMarkup, out var can, out var offered, out var percent);
		ReadState(instance, !builtMarkup, out var can2, out var offered2, out var percent2);
		if (hasState && can == lastCanA && offered == lastOfferedA && percent == lastPercentA && can2 == lastCanB && offered2 == lastOfferedB && percent2 == lastPercentB)
		{
			return;
		}
		for (int i = 0; i < buttons.Count; i++)
		{
			TabletButton val = buttons[i];
			if (!((Object)(object)val == (Object)null))
			{
				bool num = buttonMarkup[i] == builtMarkup;
				bool interactable = (num ? can : can2);
				bool flag = (num ? offered : offered2);
				int num2 = (num ? percent : percent2);
				val.SetInteractable(interactable);
				val.SetSelected(flag && num2 == buttonPercent[i]);
			}
		}
		hasState = true;
		lastCanA = can;
		lastOfferedA = offered;
		lastPercentA = percent;
		lastCanB = can2;
		lastOfferedB = offered2;
		lastPercentB = percent2;
	}

	private void ReadState(BargainUIManager bargain, bool markup, out bool can, out bool offered, out int percent)
	{
		bool flag = IsBlocked();
		if (mode == BargainShortcutMode.SellSide)
		{
			if (markup)
			{
				can = !flag && bargain.CanOfferMarkup();
				offered = bargain.MarkupOffered;
				percent = bargain.MarkupPercent;
			}
			else
			{
				can = !flag && bargain.CanOfferDiscount();
				offered = bargain.DiscountOffered;
				percent = bargain.DiscountPercent;
			}
		}
		else if (markup)
		{
			can = !flag && bargain.CanOfferBuyingMarkup();
			offered = bargain.BuyingMarkupOffered;
			percent = bargain.BuyingMarkupPercent;
		}
		else
		{
			can = !flag && bargain.CanDemandBuyingDiscount();
			offered = bargain.BuyingDiscountOffered;
			percent = bargain.BuyingDiscountPercent;
		}
	}

	private void OnClick(int percent, bool markup)
	{
		if (ModSettings.Get(SettingKey.BargainConfirm) && !IsBlocked())
		{
			try
			{
				int pc = percent;
				bool mk = markup;
				BargainPreview.Pin(PreviewKind(mk), pc);
				BargainConfirmPopup.Show((TabletFrame)(object)frame, LocText.BargainConfirmBody(pc, mk), delegate
				{
					try
					{
						ApplyOffer(pc, mk);
					}
					finally
					{
						BargainPreview.Unpin();
					}
				}, delegate
				{
					BargainPreview.Unpin();
				});
				return;
			}
			catch (Exception ex)
			{
				ModLogger.Error("议价二次确认失败: " + ex);
			}
		}
		ApplyOffer(percent, markup);
	}

	private void ApplyOffer(int percent, bool markup)
	{
		try
		{
			BargainUIManager instance = BargainUIManager.Instance;
			if (IsBlocked() || (Object)(object)instance == (Object)null)
			{
				return;
			}
			long num = CounterTotal();
			if (mode == BargainShortcutMode.SellSide)
			{
				if (markup)
				{
					instance.OfferMarkup(percent);
				}
				else
				{
					instance.OfferDiscount(percent);
				}
			}
			else if (markup)
			{
				instance.OfferBuyingMarkup(percent);
			}
			else
			{
				instance.DemandBuyingDiscount(percent);
			}
			long num2 = CounterTotal();
			if ((Object)(object)NegociationUIManager.Instance != (Object)null)
			{
				CashierItemList.Refresh(NegociationUIManager.Instance);
				NegociationUIManager.Instance.RefreshUI();
			}
			ModLogger.Msg("快捷议价: " + (markup ? "加价" : "折扣") + " " + percent + "% 柜台总价 " + num + "→" + num2);
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价快捷按钮失败: " + ex);
		}
	}

	private static long CounterTotal()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return 0L;
			}
			List<GameItem> backInvItems = instance.GetBackInvItems();
			if (backInvItems == null)
			{
				return 0L;
			}
			long num = 0L;
			for (int i = 0; i < backInvItems.Count; i++)
			{
				num += CashierItemList.DisplayValue(backInvItems[i]);
			}
			return num;
		}
		catch (Exception)
		{
			return 0L;
		}
	}

	private static bool IsBlocked()
	{
		if (NegociationUIManager.IsTradeLocked())
		{
			return true;
		}
		if ((Object)(object)DialogUIManager.Instance != (Object)null && DialogUIManager.Instance.GetCurrentDialog() != null)
		{
			return true;
		}
		if ((Object)(object)StoreClientMono.Instance != (Object)null && StoreClientMono.Instance.IsMoving())
		{
			return true;
		}
		if ((Object)(object)StoreUIManager.Instance != (Object)null && StoreUIManager.Instance.isAboutToStartMainDialog)
		{
			return true;
		}
		return false;
	}
}
