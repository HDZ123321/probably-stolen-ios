using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using static RenderHandler;

namespace AppraisalAssistant;

public sealed class HostDriver : MonoBehaviour
{
	private ModEntry owner;

	private readonly ResultWindow authenticity = new ResultWindow("authenticity", new Vector2(-280f, 60f), 390f, 300f);

	private readonly ResultWindow value = new ResultWindow("value", new Vector2(-280f, -140f), 410f, 150f);

	private readonly ResultWindow augmented = new ResultWindow("augmented", new Vector2(280f, 160f), 410f, 145f);

	private readonly ResultWindow wanted = new ResultWindow("wanted", new Vector2(280f, -20f), 370f, 190f);

	private WindowChrome chrome;

	private SettingsWindow settings;

	private DemoWindowPlans demoPlans;

	private readonly AugObserver observer = new AugObserver();

	private readonly PriceInput priceInput = new PriceInput();

	private float nextPositionSave;

	private bool subscribed;

	private bool sessionReady;

	private int readyAfterFrame;

	private float nextAttempt;

	private float nextWarning;

	private BasicSnapshot previous;

	private ConditionalWeakTable<RichTextBuilder, object> berryTooltips = new ConditionalWeakTable<RichTextBuilder, object>();

	internal void Initialize(ModEntry entry)
	{
		owner = entry;
		demoPlans = new DemoWindowPlans(owner);
		chrome = new WindowChrome(owner);
		authenticity.Initialize(owner, chrome);
		value.Initialize(owner, chrome);
		augmented.Initialize(owner, chrome);
		wanted.Initialize(owner, chrome);
		settings = new SettingsWindow(owner, chrome);
		subscribed = true;
		ModHook.OnGameLoadedLate += OnGameLoaded;
		ModHook.OnNewGameStarted += OnNewGameStarted;
		ModHook.OnCreateTooltipLate += OnTooltip;
		SceneManager.sceneUnloaded += OnSceneUnloaded;
		NativeLocalization.Enable();
		settings.Enable();
	}

	private void OnGameLoaded()
	{
		ResetSession();
		sessionReady = true;
		NativeLocalization.ObserveLoadedSession();
		readyAfterFrame = Time.frameCount + 1;
		Debug.Log((object)"[Appraisal Assistant] Save load observed; waiting for UI readiness.");
	}

	private void OnSceneUnloaded(Scene scene)
	{
		ResetSession();
	}

	private void OnNewGameStarted(string scenarioId)
	{
		OnGameLoaded();
	}

	private void ResetSession()
	{
		sessionReady = false;
		nextAttempt = 0f;
		previous = null;
		berryTooltips = new ConditionalWeakTable<RichTextBuilder, object>();
		observer.Reset();
		priceInput.Reset();
		Localization.ResetNative();
		if (settings != null)
		{
			settings.Reset();
		}
		CloseWindow();
	}

	internal void Refresh()
	{
		nextAttempt = 0f;
		if (owner == null || !owner.ShowWindow.Value || !owner.Augmented.Value || !owner.AugDetails.Value)
		{
			observer.Reset();
		}
		CloseWindow(resetExpansion: false);
	}

	internal void Resize()
	{
		if (chrome != null)
		{
			chrome.ResizeAll();
		}
	}

	internal void RefreshLanguage()
	{
		Refresh();
		if (settings != null)
		{
			settings.RefreshLanguage();
		}
	}

	private void Update()
	{
		if (owner == null || Time.unscaledTime < nextAttempt)
		{
			return;
		}
		nextAttempt = Time.unscaledTime + 0.25f;
		try
		{
			if (owner.PollLocale())
			{
				RefreshLanguage();
			}
			if (!sessionReady || Time.frameCount < readyAfterFrame || (Object)(object)CustomUIManager.Instance == (Object)null)
			{
				return;
			}
			settings.Poll();
			if (!owner.ShowWindow.Value)
			{
				CloseWindow();
				observer.Reset();
				return;
			}
			BasicSnapshot current = SafeReadings.Read(owner.Locale, ReportFailure);
			if (previous != null && previous.Store != current.Store)
			{
				CloseWindow();
			}
			if (previous != null && previous.Client != current.Client)
			{
				value.Close();
			}
			previous = current;
			string locale = owner.Locale;
			authenticity.SetWidth(owner.AuthDetails.Value ? 420 : 280);
			value.SetWidth(420f);
			augmented.SetWidth(owner.AugDetails.Value ? 440 : 240);
			wanted.SetWidth(300f);
			string text = ((current.IsAug == true) ? ("<color=#BE514C>" + owner.Text("检测到改造体", "Augmented client detected") + "</color>") : owner.Text("改造体身份：未知", "Augmented identity: unknown"));
			if (owner.AugPressure.Value && current.AugPressure.HasValue)
			{
				text = text + "\n" + owner.Text("改造体压力：", "Augmented pressure: ") + current.AugPressure.Value;
			}
			if (current.IsAug == true)
			{
				text = text + "\n" + CustomerDetails.AugRisk(current.Store, locale, owner.AugPressure.Value);
			}
			if (owner.Augmented.Value && owner.AugDetails.Value && current.IsAug == true)
			{
				text = text + "\n\n" + observer.Read(current.Client, locale, ReportFailure);
			}
			else
			{
				observer.Reset();
			}
			UpdateWindow(authenticity, current.Item, owner.Authenticity.Value && current.AuthApplicable, owner.Text("鉴定助手", "Inspector"), null, (float w, bool expanded, Action toggle) => demoPlans.Authenticity(current.Item, current.ItemName, w));
			UpdateWindow(value, current.Item, owner.Value.Value && current.ValueApplicable, owner.Text("价值鉴定", "Value Appraisal"), null, (float w, bool expanded, Action toggle) => (current.ValueReadReason == null) ? demoPlans.Value(current.Item, current.Value, w, expanded, toggle, delegate
			{
				priceInput.TryFill(owner, current.Item, current.Client, current.Store, ReportFailure);
			}, owner.FillEstimate.Value && priceInput.CanFill(current.Item, current.Client, current.Store), delegate
			{
				priceInput.TryFill(owner, current.Item, current.Client, current.Store, ReportFailure, submit: true);
			}, owner.SubmitEstimate.Value && priceInput.CanSubmit(current.Item, current.Client, current.Store), current.ItemName, current.NativeValueDetailsId) : demoPlans.ValueUnavailable(current.ValueReadReason, w, current.ItemName));
			UpdateWindow(augmented, current.Client, owner.Augmented.Value && current.IsAug != false, owner.Text("警告", "Warning"), text, (current.IsAug == true) ? ((Func<float, bool, Action, WindowBodyPlan>)((float w, bool expanded, Action toggle) => demoPlans.Augmented(w, observer.CurrentReadings, observer.CurrentReasons, CustomerDetails.AugRisk(current.Store, locale, showPressure: false).Trim(), (owner.AugPressure.Value && current.AugPressure.HasValue) ? current.AugPressure.Value.ToString() : null))) : null);
			UpdateWindow(wanted, current.Client, owner.Wanted.Value && current.IsWanted != false, owner.Text("警告", "Warning"), (current.IsWanted == true) ? ("<color=#BE514C>" + owner.Text("通缉犯", "WANTED") + "</color>\n" + current.WantedDetails.Split('\n')[0] + "\n" + CustomerDetails.Wanted(current.Client.GetClientBlueprint(), locale) + "\n" + current.WantedDetails.Split('\n')[1]) : owner.Text("通缉状态：未知", "Wanted status: unknown"));
			if (Time.unscaledTime >= nextPositionSave)
			{
				nextPositionSave = Time.unscaledTime + 5f;
				authenticity.SavePosition();
				value.SavePosition();
				augmented.SavePosition();
				wanted.SavePosition();
			}
		}
		catch (Exception ex)
		{
			observer.Reset();
			CloseWindow();
			nextAttempt = Time.unscaledTime + 2f;
			ReportFailure(ex);
		}
	}

	private void UpdateWindow(ResultWindow target, object identity, bool visible, string title, string text, Func<float, bool, Action, WindowBodyPlan> makeBody = null)
	{
		try
		{
			target.Update(identity, visible, title, text ?? "", makeBody);
		}
		catch (Exception ex)
		{
			target.Backoff();
			ReportFailure(ex);
		}
	}

	private void ReportFailure(Exception ex)
	{
		if (!(Time.unscaledTime < nextWarning))
		{
			nextWarning = Time.unscaledTime + 30f;
			Debug.LogWarning((object)("[Appraisal Assistant] Read/UI unavailable: " + ex.Message));
		}
	}

	private void OnTooltip(RichTextBuilder builder, GameItem item)
	{
		if (owner == null || !sessionReady || !owner.ShowWindow.Value || !owner.Berry.Value || builder == null)
		{
			return;
		}
		try
		{
			if (SafeReadings.IsTag(item, "BERRY_TAG") && !berryTooltips.TryGetValue(builder, out var _))
			{
				string text = SafeReadings.BerryTooltip(item, owner.Locale, owner.BerryValue.Value);
				if (!string.IsNullOrEmpty(text))
				{
					builder.AddLine(text, true, (ColorPalette)(-1), false, false, false, false, (ColorPalette)(-1), (ColorPalette)(-1), (ColorPalette)(-1));
					berryTooltips.Add(builder, new object());
				}
			}
		}
		catch (Exception ex)
		{
			ReportFailure(ex);
		}
	}

	private void CloseWindow(bool resetExpansion = true)
	{
		authenticity.Reset(resetExpansion);
		value.Reset(resetExpansion);
		augmented.Reset(resetExpansion);
		wanted.Reset(resetExpansion);
	}

	internal void Shutdown()
	{
		if (subscribed)
		{
			ModHook.OnGameLoadedLate -= OnGameLoaded;
			ModHook.OnNewGameStarted -= OnNewGameStarted;
			ModHook.OnCreateTooltipLate -= OnTooltip;
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			subscribed = false;
		}
		ResetSession();
		try
		{
			NativeLocalization.Disable();
		}
		finally
		{
			if (settings != null)
			{
				settings.Shutdown();
			}
		}
		if (chrome != null)
		{
			chrome.Clear();
		}
		owner = null;
	}

	private void OnDestroy()
	{
		Shutdown();
	}
}
