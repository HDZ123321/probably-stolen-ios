using System;
using UnityEngine;

namespace SmartInventoryArrange;

[DefaultExecutionOrder(-32000)]
public sealed class SmartSettingsDriver : MonoBehaviour
{
	internal Action? OnFirstUpdate;

	private void Update()
	{
		if (!SmartArrangeMod.Lifecycle.Enabled)
		{
			return;
		}
		Action? onFirstUpdate = OnFirstUpdate;
		OnFirstUpdate = null;
		onFirstUpdate?.Invoke();
		GameWork.ReapStopped();
		try
		{
			CaptureFrameClock.SampleIdle();
			GameLanguage.Tick();
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("input-frame-sample", error);
		}
		try
		{
			SettingsRuntime.Gui?.Update();
		}
		catch (Exception error2)
		{
			InputRecovery.PatchFault("settings-update", error2);
		}
		try
		{
			SmartInsertController.Tick();
			OpenInventoryBatch.Tick();
			PostInsertArrange.Tick(SmartInsertFeedback.Now);
		}
		catch (Exception error3)
		{
			OpenInventoryBatch.Clear();
			InputRecovery.PatchFault("settings-batch-update", error3);
		}
		try
		{
			double now = SmartInsertFeedback.Now;
			OrientationIntro.Update(now);
			SettingsIntro.Update(now);
			ReleaseNotice.Update(now);
		}
		catch (Exception error4)
		{
			InputRecovery.PatchFault("notice-update", error4);
		}
	}

	private void OnGUI()
	{
		SettingsRuntime.Gui?.Draw();
		SmartInsertStatusGui.Draw();
	}

	private void OnApplicationFocus(bool focused)
	{
		InputRecovery.FocusChanged();
		if (!focused)
		{
			DropGestureLifetime.Clear();
			try
			{
				SettingsRuntime.Gui?.FocusLost();
			}
			catch (Exception error)
			{
				InputRecovery.PatchFault("settings-focus", error);
			}
		}
		OrientationIntro.FocusChanged(focused);
		SettingsIntro.FocusChanged();
		ReleaseNotice.FocusChanged();
	}
}
