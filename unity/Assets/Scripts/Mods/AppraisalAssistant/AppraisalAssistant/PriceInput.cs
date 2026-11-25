using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AppraisalAssistant;

internal sealed class PriceInput
{
	private readonly AppraisalSubmissionGuard guard = new AppraisalSubmissionGuard();

	internal void Reset()
	{
		guard.Reset();
	}

	internal bool CanFill(GameItem expected, StoreClientInstance expectedClient, PlayerStore expectedStore)
	{
		try
		{
			return (Object)(object)ReadInput(expected, expectedClient, expectedStore) != (Object)null;
		}
		catch
		{
			return false;
		}
	}

	internal bool CanSubmit(GameItem expected, StoreClientInstance expectedClient, PlayerStore expectedStore)
	{
		try
		{
			TMP_InputField input;
			return (Object)(object)ReadSubmitButton(expected, expectedClient, expectedStore, out input) != (Object)null;
		}
		catch
		{
			return false;
		}
	}

	private Button ReadSubmitButton(GameItem expected, StoreClientInstance expectedClient, PlayerStore expectedStore, out TMP_InputField input)
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		input = ReadInput(expected, expectedClient, expectedStore);
		if ((Object)(object)input == (Object)null || guard.IsBlocked(expected) || NegociationUIManager.IsTradeLocked())
		{
			return null;
		}
		DialogUIManager instance = DialogUIManager.Instance;
		if ((Object)(object)instance == (Object)null || instance.isConversationActiveFlag != 0 || instance.HasPausedConversation)
		{
			return null;
		}
		InspectionUIManager instance2 = InspectionUIManager.Instance;
		Button val = null;
		Button[] componentsInChildren = instance2.appraisalPanel.GetComponentsInChildren<Button>(false);
		foreach (Button val2 in componentsInChildren)
		{
			if (!((Behaviour)val2).isActiveAndEnabled || !((Selectable)val2).IsInteractable())
			{
				continue;
			}
			for (int j = 0; j < ((UnityEventBase)val2.onClick).GetPersistentEventCount(); j++)
			{
				if (((UnityEventBase)val2.onClick).GetPersistentTarget(j) == (Object)(object)instance2 && ((UnityEventBase)val2.onClick).GetPersistentMethodName(j) == "OnAppraisalServiceEstimated" && (int)((UnityEventBase)val2.onClick).GetPersistentListenerState(j) != 0)
				{
					if ((Object)(object)val != (Object)null)
					{
						return null;
					}
					val = val2;
				}
			}
		}
		return val;
	}

	private static TMP_InputField ReadInput(GameItem expected, StoreClientInstance expectedClient, PlayerStore expectedStore)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Invalid comparison between Unknown and I4
		if (expected == null || expectedClient == null || expectedStore == null || !PlayerStore.HasInstance)
		{
			return null;
		}
		PlayerStore instance = PlayerStore.Instance;
		if (instance != expectedStore || !instance.isClientArrived || instance.currentClientInstance != expectedClient)
		{
			return null;
		}
		StoreClient clientBlueprint = expectedClient.GetClientBlueprint();
		if (clientBlueprint == null || (int)clientBlueprint.clientIntent != 14)
		{
			return null;
		}
		InspectionUIManager instance2 = InspectionUIManager.Instance;
		if ((Object)(object)instance2 == (Object)null || instance2.currentInspectingItem != expected || (Object)(object)instance2.panel == (Object)null || !instance2.panel.activeInHierarchy || (Object)(object)instance2.appraisalPanel == (Object)null || !instance2.appraisalPanel.activeInHierarchy || !SafeReadings.IsTag(expected, "APPRAISAL_ITEM"))
		{
			return null;
		}
		TMP_InputField apprisalServiceInputField = instance2.apprisalServiceInputField;
		if ((Object)(object)apprisalServiceInputField == (Object)null || !((Behaviour)apprisalServiceInputField).isActiveAndEnabled || !((Component)apprisalServiceInputField).gameObject.activeInHierarchy || apprisalServiceInputField.readOnly || !((Selectable)apprisalServiceInputField).IsInteractable())
		{
			return null;
		}
		if (!expected.modifiedState.dict.TryGetValue("APPRAISAL_DEFAULT_VALUE", out var value) || value == null)
		{
			return null;
		}
		return apprisalServiceInputField;
	}

	internal void TryFill(ModEntry owner, GameItem expected, StoreClientInstance expectedClient, PlayerStore expectedStore, Action<Exception> report, bool submit = false)
	{
		try
		{
			if (guard.Busy || !owner.ShowWindow.Value || !owner.Value.Value || !(submit ? owner.SubmitEstimate.Value : owner.FillEstimate.Value))
			{
				return;
			}
			Button val = null;
			TMP_InputField input;
			if (submit)
			{
				val = ReadSubmitButton(expected, expectedClient, expectedStore, out input);
				if ((Object)(object)val == (Object)null)
				{
					return;
				}
			}
			else
			{
				input = ReadInput(expected, expectedClient, expectedStore);
			}
			if ((Object)(object)input == (Object)null || !ValueReader.TryRead(expected, out var value, out var _) || input != ReadInput(expected, expectedClient, expectedStore))
			{
				return;
			}
			string text = value.ToString(CultureInfo.InvariantCulture);
			input.SetTextWithoutNotify(text);
			InspectionUIManager.Instance.OnValueChanged(text);
			if (input.text != text || !expected.modifiedState.dict.TryGetValue("APPRAISAL_DEFAULT_VALUE", out var value2) || value2 == null || value2.GetInt() != value)
			{
				throw new InvalidOperationException("Estimate input did not synchronize");
			}
			if (submit)
			{
				if (ValueReader.TryRead(expected, out var value3, out var _) && value3 == value && !((Object)(object)val != (Object)(object)ReadSubmitButton(expected, expectedClient, expectedStore, out var input2)) && input == input2 && guard.TryBegin(expected))
				{
					try
					{
						InspectionUIManager.Instance.OnAppraisalServiceEstimated();
					}
					finally
					{
						guard.Complete();
					}
					Debug.Log((object)"[Appraisal Assistant] Player requested native appraisal submission.");
				}
			}
			else
			{
				Debug.Log((object)"[Appraisal Assistant] Estimate filled; submission remains with the player.");
				owner.PlayEstimateClick();
			}
		}
		catch (Exception obj)
		{
			report(obj);
		}
	}
}
