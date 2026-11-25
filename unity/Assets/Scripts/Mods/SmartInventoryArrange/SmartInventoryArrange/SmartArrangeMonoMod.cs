using System;
using System.Threading;
using SmartInventoryArrange.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SmartInventoryArrange;

public sealed class SmartArrangeMonoMod : IMod
{
	private GameObject? _driver;

	private CancellationTokenSource? _prewarm;

	public void Init(ModManifest manifest)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected O, but got Unknown
		NativeIdentity.Initialize();
		MonoLog.Logger = new ModLog(manifest);
		StartupCompatibility.Start();
		ModConfig config = ModHelper.GetConfig(manifest.ID);
		MonoDiagnostics.Initialize(config);
		bool firstProfile = SettingsRuntime.FirstProfile(config);
		SmartArrangeMod.KeepContainers = config.Define("KeepContainers", true, "Arrangement", (Func<string>)(() => GameLanguage.Text("保留原位排列时保留原位", "Keep selected items in place in Keep-in-Place Arrange")), (Func<string>)(() => GameLanguage.Text("有储物窗口的容器、机器、充能器、电池和能量阵列保持原位。", "Containers with storage windows, machines, chargers, batteries and energy arrays stay in place.")), false);
		SettingsRuntime.Initialize(config, firstProfile);
		MonoLog.Msg("SmartInventoryArrange 3.17.72 initialized.");
	}

	public void OnEnable()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		NativeIdentity.AssertMainThread();
		if (!SmartArrangeMod.Lifecycle.Enabled)
		{
			StartupCompatibility.Start();
			SmartArrangeMod.Lifecycle.Enable();
			SettingsRuntime.Enable();
			_driver = new GameObject("SmartInventoryArrange.SettingsDriver");
			Object.DontDestroyOnLoad((Object)(object)_driver);
			_driver.AddComponent<SmartSettingsDriver>().OnFirstUpdate = StartPrewarm;
			ModHook.OnGameLoadedInit += OnGameLoaded;
			SceneManager.activeSceneChanged += OnSceneChanged;
			if ((Object)(object)ItemContextHandler.current != (Object)null)
			{
				NativeSmartMenu.TryOpen(ItemContextHandler.current);
			}
		}
	}

	public void OnDisable()
	{
		NativeIdentity.AssertMainThread();
		if (!SmartArrangeMod.Lifecycle.Enabled)
		{
			return;
		}
		_prewarm?.Cancel();
		_prewarm?.Dispose();
		_prewarm = null;
		SmartArrangeMod.Lifecycle.Disable();
		SmartArrangeMod.ClearLayeredFinalResults();
		SmartArrangeMod.Invalidate();
		GameWork.DisposeCoroutines();
		SettingsRuntime.Disable();
		if ((Object)(object)_driver != (Object)null)
		{
			_driver.SetActive(false);
			Object.Destroy((Object)(object)_driver);
			_driver = null;
		}
		ModHook.OnGameLoadedInit -= OnGameLoaded;
		SceneManager.activeSceneChanged -= OnSceneChanged;
		try
		{
			NativeSmartMenu.Restore();
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Native menu restoration failed during disable: " + ex.Message);
			NativeSmartMenu.Forget();
		}
	}

	private void StartPrewarm()
	{
		if (!StartupCompatibility.Available(CompatFeature.Scheduling))
		{
			return;
		}
		_prewarm = new CancellationTokenSource();
		try
		{
			SolverPrewarmJob solverPrewarmJob = new SolverPrewarmJob(_prewarm.Token, StartupCompatibility.Available(CompatFeature.MakeRoom));
			if (ModHelper.RunInBackground("smart_inventory_arrange", (Action<CancellationToken>)solverPrewarmJob.Run, (Action)null))
			{
				return;
			}
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Startup prewarm skipped: " + ex.Message);
		}
		_prewarm.Dispose();
		_prewarm = null;
	}

	private static void OnGameLoaded()
	{
		SettingsRuntime.SceneChanged();
		SmartArrangeMod.ClearLayeredFinalResults();
		SmartArrangeMod.Invalidate();
		GameWork.DisposeCoroutines();
		ReleaseNotice.GameLoaded();
	}

	private static void OnSceneChanged(Scene oldScene, Scene nextScene)
	{
		SettingsRuntime.SceneChanged();
		SmartArrangeMod.Invalidate();
		GameWork.DisposeCoroutines();
		try
		{
			NativeSmartMenu.Restore();
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Scene menu reset: " + ex.Message);
			NativeSmartMenu.Forget();
		}
	}
}
