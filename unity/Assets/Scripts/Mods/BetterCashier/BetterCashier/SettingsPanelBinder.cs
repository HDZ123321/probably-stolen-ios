using System;
using UnityEngine;

namespace BetterCashier;

internal sealed class SettingsPanelBinder : MonoBehaviour
{
	private float lastTabletWidth = -1f;

	private bool hideScheduled;

	private void OnEnable()
	{
		hideScheduled = !SettingsPanel.WantsVisible;
	}

	private void Update()
	{
		if (!hideScheduled)
		{
			return;
		}
		hideScheduled = false;
		try
		{
			if (!SettingsPanel.WantsVisible && ((Component)this).gameObject.activeSelf)
			{
				((Component)this).gameObject.SetActive(false);
			}
		}
		catch (Exception)
		{
		}
	}

	private void OnDisable()
	{
		SettingsPanel.InvalidateVisibility();
		SettingsPanel.ApplyTabletArt(open: false);
	}

	private void LateUpdate()
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!SettingsPanel.IsOpen)
			{
				return;
			}
			GameObject val = (((Object)(object)NegociationUIManager.Instance != (Object)null) ? NegociationUIManager.Instance.uiObject : null);
			if ((Object)(object)val == (Object)null || !val.activeInHierarchy)
			{
				SettingsPanel.Close();
				return;
			}
			Transform transform = val.transform;
			RectTransform val2 = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val2 != (Object)null && Mathf.Abs(val2.sizeDelta.x - lastTabletWidth) > 0.5f)
			{
				lastTabletWidth = val2.sizeDelta.x;
				SettingsPanel.Redock();
			}
		}
		catch (Exception)
		{
		}
	}
}
