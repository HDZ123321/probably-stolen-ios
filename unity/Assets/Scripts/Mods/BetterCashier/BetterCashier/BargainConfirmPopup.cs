using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class BargainConfirmPopup
{
	private const string NodeName = "BetterCashierBargainConfirm";

	private static GameObject root;

	private static Action pending;

	private static Action cancelled;

	internal static bool IsOpen => (Object)(object)root != (Object)null;

	internal static void Show(TabletFrame frame, string body, Action onConfirm)
	{
		Show(frame, body, onConfirm, null);
	}

	internal static void Show(TabletFrame frame, string body, Action onConfirm, Action onCancel)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)frame == (Object)null)
			{
				onConfirm?.Invoke();
				return;
			}
			DestroyNode();
			Transform transform = ((Component)frame).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val == (Object)null)
			{
				onConfirm?.Invoke();
				return;
			}
			float num = ((val.sizeDelta.x > 1f) ? val.sizeDelta.x : 644f);
			float num2 = ((val.sizeDelta.y > 1f) ? val.sizeDelta.y : 818f);
			RectTransform val2 = TabletUI.NewRect((Transform)(object)val, "BetterCashierBargainConfirm", 0f, 0f, num, num2);
			if ((Object)(object)val2 == (Object)null)
			{
				onConfirm?.Invoke();
				return;
			}
			root = ((Component)val2).gameObject;
			Image val3 = TabletUI.NewFlat((Transform)(object)val2, "Dim", 0f, 0f, num, num2, new Color(0f, 0f, 0f, 0f), false);
			if ((Object)(object)val3 != (Object)null)
			{
				((Graphic)val3).raycastTarget = true;
			}
			float num3 = (num - 340f) * 0.5f;
			float num4 = (num2 - 132f) * 0.5f;
			RectTransform val4 = TabletUI.NewRect((Transform)(object)val2, "Card", num3, num4, 340f, 132f);
			if ((Object)(object)val4 == (Object)null)
			{
				Fallback(onConfirm);
				return;
			}
			TabletUI.NewFlat((Transform)(object)val4, "Bg", 0f, 0f, 340f, 132f, TabletStyle.SCREEN, false);
			TabletUI.NewStretched((Transform)(object)val4, "Frame", ((TabletSkin)frame).frame2, TabletStyle.INK);
			TextMeshProUGUI val5 = TabletUI.NewText((TabletSkin)(object)frame, (Transform)(object)val4, "Body", 14f, 14f, 312f, 62f, (FontRole)0, 18f, TabletStyle.INK, (TextAlignmentOptions)514, true);
			if ((Object)(object)val5 != (Object)null)
			{
				((TMP_Text)val5).text = body;
			}
			pending = onConfirm;
			cancelled = onCancel;
			TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val4, 40f, 86f, 110f, 34f, LocText.ConfirmYes, (Action)OnConfirm);
			TabletUI.SmallButton((TabletSkin)(object)frame, (Transform)(object)val4, 190f, 86f, 110f, 34f, LocText.ConfirmNo, (Action)Close);
			((Transform)val2).SetAsLastSibling();
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价二次确认弹层失败: " + ex);
			Fallback(onConfirm);
		}
	}

	private static void Fallback(Action onConfirm)
	{
		Dismiss();
		if (onConfirm == null)
		{
			return;
		}
		try
		{
			onConfirm();
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价二次确认降级执行失败: " + ex);
		}
	}

	private static void OnConfirm()
	{
		Action action = pending;
		pending = null;
		cancelled = null;
		DestroyNode();
		if (action != null)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				ModLogger.Error("议价二次确认回调失败: " + ex);
			}
		}
	}

	internal static void Close()
	{
		Action action = cancelled;
		pending = null;
		cancelled = null;
		DestroyNode();
		if (action != null)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				ModLogger.Error("议价二次确认取消回调失败: " + ex);
			}
		}
	}

	internal static void Dismiss()
	{
		pending = null;
		cancelled = null;
		DestroyNode();
	}

	private static void DestroyNode()
	{
		if ((Object)(object)root != (Object)null)
		{
			if (root.activeInHierarchy)
			{
				root.SetActive(false);
			}
			Object.Destroy((Object)(object)root);
		}
		root = null;
	}
}
