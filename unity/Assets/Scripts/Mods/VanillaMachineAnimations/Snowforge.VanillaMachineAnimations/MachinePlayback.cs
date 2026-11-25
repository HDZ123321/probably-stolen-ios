using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal static class MachinePlayback
{
	private sealed class MachineView
	{
		internal string SpriteName;

		internal string SheetName;

		internal Sprite Vanilla;

		internal Sprite PreviousVanilla;

		internal MachineAnimation Clip;

		internal readonly MachineAnimationDisplay RealDisplay = new MachineAnimationDisplay();

		internal readonly MachineAnimationDisplay DragDisplay = new MachineAnimationDisplay();

		internal MachineRotationClips Rotations;

		internal MachineRotationClips DryTankRotations;

		internal HydroponicAppearance Hydroponic;

		internal RechargerAppearance Recharger;

		internal WineRackAppearance WineRack;

		internal long AnimationStarted = -1L;

		internal long CycleStarted = -1L;

		internal GameSlotInventory HeatingSlot;

		internal long HeatingUntil;

		internal long NextStateCheck;

		internal bool AutomaticActive;

		internal void ResetAutomaticState()
		{
			CycleStarted = -1L;
			HeatingSlot = null;
			HeatingUntil = 0L;
			NextStateCheck = 0L;
		}
	}

	private const string ModeTag = "sfi.vanillamachineanimations.mode";

	private const string RotationDisabledTag = "sfi.vanillamachineanimations.rotation_disabled";

	private const int HeatingTimeoutMs = 1500;

	private const int StateCheckIntervalMs = 150;

	private const double LowFrameIntervalMs = 33.333333333333336;

	private static double nextAnimationUpdate;

	private static readonly Dictionary<GameItemElement, MachineView> Views = new Dictionary<GameItemElement, MachineView>();

	private static readonly List<GameItemElement> RemovedViews = new List<GameItemElement>();

	private static readonly HashSet<string> UnreadableMachines = new HashSet<string>();

	internal static long Now => (long)(Time.unscaledTimeAsDouble * 1000.0);

	internal static bool IsAvailable(GameItemElement item)
	{
		if (VanillaMachineAnimationsMod.Active && item != null && ((GameItem)item).state != null && !item.IsDestroyed() && MachineCatalog.TryGet((GameItem)(object)item, out var _) && !GeneralHelper.IsDisplayOnly((GameItem)(object)item))
		{
			return !SpriteAnimationHelper.IsSpriteAnimated((GameItem)(object)item);
		}
		return false;
	}

	internal static void Track(GameItemElement item)
	{
		if (IsAvailable(item) && !Views.ContainsKey(item))
		{
			Views.Add(item, new MachineView());
		}
	}

	internal static void TrackInnateLayers(GameItemElement item, List<TreeNodeRender> innate, List<TreeNodeRender> fakeInnate)
	{
		bool flag;
		switch (((GameItem)item).identifier)
		{
		case "hydroponic":
		case "recharger":
		case "wine_rack":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag || innate == null || fakeInnate == null)
		{
			return;
		}
		Track(item);
		if (!Views.TryGetValue(item, out var value))
		{
			return;
		}
		if (((GameItem)item).identifier == "hydroponic")
		{
			MachineView machineView = value;
			if (machineView.Hydroponic == null)
			{
				machineView.Hydroponic = new HydroponicAppearance();
			}
			value.Hydroponic.Sync((GameItem)(object)item, innate, fakeInnate);
		}
		else if (((GameItem)item).identifier == "recharger")
		{
			MachineView machineView = value;
			if (machineView.Recharger == null)
			{
				machineView.Recharger = new RechargerAppearance();
			}
			value.Recharger.Sync(innate, fakeInnate);
			value.NextStateCheck = 0L;
		}
		else if (((GameItem)item).identifier == "wine_rack")
		{
			MachineView machineView = value;
			if (machineView.WineRack == null)
			{
				machineView.WineRack = new WineRackAppearance();
			}
			value.WineRack.Sync(innate, fakeInnate);
			value.NextStateCheck = 0L;
		}
	}

	internal static HydroponicAppearance GetHydroponicAppearance(GameItemElement item)
	{
		if (!Views.TryGetValue(item, out var value))
		{
			return null;
		}
		return value.Hydroponic;
	}

	internal static PlaybackMode GetMode(GameItem item)
	{
		TagSystem state = item.state;
		if (state == null || !state.dict.TryGetValue("sfi.vanillamachineanimations.mode", out var value))
		{
			return PlaybackMode.Auto;
		}
		string text = ((value != null) ? value.GetString() : null);
		if (!(text == "always"))
		{
			if (text == "original")
			{
				return PlaybackMode.Original;
			}
			return PlaybackMode.Auto;
		}
		return PlaybackMode.Always;
	}

	internal static void SetMode(GameItemElement item, PlaybackMode mode)
	{
		if (IsAvailable(item))
		{
			if (mode == PlaybackMode.Auto)
			{
				((GameItem)item).state.dict.Remove("sfi.vanillamachineanimations.mode");
			}
			else
			{
				((GameItem)item).state.GetTag("sfi.vanillamachineanimations.mode").SetEnabled(true).SetString((mode == PlaybackMode.Always) ? "always" : "original");
			}
			Track(item);
			MachineView machineView = Views[item];
			machineView.AnimationStarted = -1L;
			machineView.NextStateCheck = 0L;
			UpdateItem(item, machineView, Now);
		}
	}

	internal static bool SupportsRotation(string id)
	{
		if (id == "hydroponic" || id == "ras")
		{
			return true;
		}
		return false;
	}

	internal static bool IsRotationEnabled(GameItem item)
	{
		TagSystem state = item.state;
		if (state != null && state.dict.TryGetValue("sfi.vanillamachineanimations.rotation_disabled", out var value))
		{
			if (value == null)
			{
				return true;
			}
			return !value.GetBool();
		}
		return true;
	}

	private static bool ShouldAdaptRotation(GameItem item, PlaybackMode mode)
	{
		bool flag = (uint)mode <= 1u;
		if (flag && SupportsRotation(item.identifier))
		{
			return IsRotationEnabled(item);
		}
		return false;
	}

	internal static void SetRotationEnabled(GameItemElement item, bool enabled)
	{
		if (IsAvailable(item) && SupportsRotation(((GameItem)item).identifier))
		{
			if (enabled)
			{
				((GameItem)item).state.dict.Remove("sfi.vanillamachineanimations.rotation_disabled");
			}
			else
			{
				((GameItem)item).state.GetTag("sfi.vanillamachineanimations.rotation_disabled").SetEnabled(true).SetBool(true);
			}
			Track(item);
			UpdateItem(item, Views[item], Now);
		}
	}

	internal static void ResetAutomaticState()
	{
		foreach (MachineView value in Views.Values)
		{
			value.ResetAutomaticState();
		}
	}

	internal static void RefreshAutomaticEligibility()
	{
		foreach (MachineView value in Views.Values)
		{
			value.NextStateCheck = 0L;
		}
	}

	internal static void RefreshAnimationRate()
	{
		nextAnimationUpdate = 0.0;
	}

	private static bool NeedsAnimationUpdate(double milliseconds)
	{
		if (!AutomaticPlayback.LowFrameRate)
		{
			return true;
		}
		if (milliseconds + 0.001 < nextAnimationUpdate)
		{
			return false;
		}
		nextAnimationUpdate = Math.Max(milliseconds, nextAnimationUpdate + 33.333333333333336);
		return true;
	}

	internal static void RecordCycle(GameItem item)
	{
		GameItemElement val = (GameItemElement)(object)((item is GameItemElement) ? item : null);
		if (val != null && IsAvailable(val))
		{
			Track(val);
			MachineView machineView = Views[val];
			machineView.CycleStarted = Now;
			machineView.NextStateCheck = 0L;
		}
	}

	internal static void RecordHeating(GameItem item, GameSlotInventory slot)
	{
		GameItemElement val = (GameItemElement)(object)((item is GameItemElement) ? item : null);
		if (val != null && IsAvailable(val))
		{
			Track(val);
			MachineView machineView = Views[val];
			machineView.HeatingSlot = slot;
			machineView.HeatingUntil = Now + 1500;
			machineView.NextStateCheck = 0L;
		}
	}

	internal static void Update()
	{
		if (!VanillaMachineAnimationsMod.Active)
		{
			return;
		}
		double num = Time.unscaledTimeAsDouble * 1000.0;
		if (!NeedsAnimationUpdate(num))
		{
			return;
		}
		long now = (long)num;
		foreach (KeyValuePair<GameItemElement, MachineView> view in Views)
		{
			if (view.Key.IsDestroyed())
			{
				view.Value.RealDisplay.Release();
				view.Value.DragDisplay.Release();
				view.Value.Hydroponic?.Restore();
				view.Value.Recharger?.Release();
				view.Value.WineRack?.Restore();
				RemovedViews.Add(view.Key);
			}
			else
			{
				UpdateItem(view.Key, view.Value, now);
			}
		}
		foreach (GameItemElement removedView in RemovedViews)
		{
			Views.Remove(removedView);
		}
		RemovedViews.Clear();
		AnimationWindow.Update(now);
	}

	private static void UpdateItem(GameItemElement item, MachineView view, long now)
	{
		TreeNodeRender background = item.background;
		Image val = ((background != null) ? background.image : null);
		TreeNodeRender fakeBackground = item.fakeBackground;
		Image val2 = ((fakeBackground != null) ? fakeBackground.image : null);
		if (!MachineCatalog.TryGet((GameItem)(object)item, out var machine) || ((GameItem)item).state == null || GeneralHelper.IsDisplayOnly((GameItem)(object)item) || SpriteAnimationHelper.IsSpriteAnimated((GameItem)(object)item))
		{
			view.RealDisplay.Restore(view.Vanilla);
			view.DragDisplay.Restore(view.Vanilla);
			view.Hydroponic?.Restore();
			view.Recharger?.Restore();
			view.WineRack?.Restore();
			view.AnimationStarted = -1L;
			view.ResetAutomaticState();
			return;
		}
		if (machine.Id == "hydroponic")
		{
			if (view.Hydroponic == null)
			{
				view.Hydroponic = new HydroponicAppearance();
			}
		}
		string sheetName = MachineAnimationAssets.GetSheetName(machine, (GameItem)(object)item, view.Hydroponic);
		if (view.SpriteName != ((GameItem)item).spritePath || (Object)(object)view.Vanilla == (Object)null || view.SheetName != sheetName)
		{
			view.PreviousVanilla = view.Vanilla;
			view.Vanilla = item.ResolveSpriteByName(((GameItem)item).spritePath);
			view.SpriteName = ((GameItem)item).spritePath;
			MachineAnimation machineAnimation = MachineAnimationAssets.Get((machine.Id == "recharger") ? (sheetName + "_top") : sheetName, view.Vanilla);
			if (view.Clip != machineAnimation)
			{
				view.AnimationStarted = -1L;
			}
			view.Clip = machineAnimation;
			view.Rotations = ((machineAnimation != null && SupportsRotation(machine.Id)) ? MachineAnimationAssets.GetRotations(sheetName, view.Vanilla) : default(MachineRotationClips));
			view.DryTankRotations = ((machine.Id == "ras" && ((GameItem)item).spritePath == "ras_empty") ? MachineAnimationAssets.GetRotations("vanilla__ras_empty", view.Vanilla) : default(MachineRotationClips));
			view.SheetName = sheetName;
			view.NextStateCheck = 0L;
		}
		PlaybackMode mode = GetMode((GameItem)(object)item);
		MachineAnimation clip = view.Clip;
		AutomaticRule rule = AutomaticPlayback.Rule;
		bool flag = mode == PlaybackMode.Auto && rule == AutomaticRule.Vanilla && MachineActivity.IsCycleMachine(machine.Id);
		bool flag2 = mode == PlaybackMode.Auto && machine.Id == "ras" && ((GameItem)item).spritePath == "ras_empty";
		bool num = clip != null && (mode == PlaybackMode.Always || (mode == PlaybackMode.Auto && !flag2 && (!flag || (view.CycleStarted >= 0 && now - view.CycleStarted < clip.Duration && !((GameItem)item).IsTag("BROKEN_MACHINE_TAG"))) && ReadAutomaticState(item, machine.Id, view, rule, flag, now)));
		bool flag3 = HasForeignSprite(val, view) || HasForeignSprite(val2, view);
		bool flag4 = !flag3 && ShouldAdaptRotation((GameItem)(object)item, mode);
		if (!num || flag3)
		{
			if (!flag3 && machine.Id == "fridge" && mode != PlaybackMode.Original && FridgeAppearance.Get((GameItem)(object)item) != "original")
			{
				Sprite frame = FridgeAppearance.Still((GameItem)(object)item, view.Vanilla);
				view.RealDisplay.Show(val, frame);
				view.DragDisplay.Show(val2, frame);
			}
			else if (flag2 && flag4 && view.DryTankRotations.Available)
			{
				ShowFrames(item, view, val, val2, null, view.DryTankRotations, 0L);
			}
			else
			{
				view.RealDisplay.Restore(view.Vanilla);
				view.DragDisplay.Restore(view.Vanilla);
			}
			view.Hydroponic?.Restore();
			view.Recharger?.Restore();
			view.WineRack?.Restore();
			view.AnimationStarted = -1L;
		}
		else
		{
			if (view.AnimationStarted < 0)
			{
				view.AnimationStarted = now;
			}
			long elapsed = now - (flag ? view.CycleStarted : view.AnimationStarted);
			if (machine.Id == "recharger")
			{
				view.Recharger?.Show(clip.FrameAt(elapsed));
				return;
			}
			ShowFrames(item, view, val, val2, clip, flag4 ? view.Rotations : default(MachineRotationClips), elapsed);
			view.Hydroponic?.Suppress();
			view.WineRack?.Suppress();
		}
	}

	private static void ShowFrames(GameItemElement item, MachineView view, Image real, Image drag, MachineAnimation clip, MachineRotationClips rotations, long elapsed)
	{
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		MachineAnimation machineAnimation = clip;
		MachineAnimation machineAnimation2 = clip;
		if (rotations.Available)
		{
			GridShape modifiedShape = ((GameItem)item).modifiedShape;
			if (modifiedShape != null)
			{
				machineAnimation = rotations.ForOrientation(modifiedShape.orientation, modifiedShape.flipped) ?? clip;
				machineAnimation2 = machineAnimation;
				TreeNodeRender fakeRotator = item.fakeRotator;
				RectTransform val = ((fakeRotator != null) ? fakeRotator.rectTransform : null);
				if ((Object)(object)val != (Object)null)
				{
					int orientation = Mathf.RoundToInt(((Transform)val).localEulerAngles.z / 90f);
					machineAnimation2 = rotations.ForOrientation(orientation, ((Transform)val).localScale.x < 0f) ?? clip;
				}
			}
		}
		Sprite val2 = machineAnimation?.FrameAt(elapsed);
		view.RealDisplay.Show(real, val2);
		view.DragDisplay.Show(drag, (machineAnimation2 == machineAnimation) ? val2 : machineAnimation2?.FrameAt(elapsed));
	}

	private static bool ReadAutomaticState(GameItemElement item, string id, MachineView view, AutomaticRule rule, bool cycle, long now)
	{
		if (now < view.NextStateCheck)
		{
			return view.AutomaticActive;
		}
		view.NextStateCheck = now + 150;
		try
		{
			if (!(id == "animal_cage"))
			{
				goto IL_0069;
			}
			TagState tagReadonly = ((GameItem)item).GetTagReadonly("CAGE_HEALTH_TAG");
			if (MachineActivity.CageDurabilityAllowsAnimation((tagReadonly != null) ? new int?(tagReadonly.GetInt()) : ((int?)null), AutomaticPlayback.IgnoreCageDurability))
			{
				goto IL_0069;
			}
			view.AutomaticActive = false;
			goto end_IL_0020;
			IL_0069:
			bool active;
			if (AutomaticPlayback.CheckPower && !MachineActivity.HasPower((GameItem)(object)item, id))
			{
				view.AutomaticActive = false;
			}
			else if (rule == AutomaticRule.NativeSprite && MachineNativeSprite.TryGetState((GameItem)(object)item, out active))
			{
				view.AutomaticActive = active;
			}
			else
			{
				switch (id)
				{
				case "powerblock":
					view.AutomaticActive = ((GameItem)item).spritePath == "powerblock_on";
					goto end_IL_0020;
				case "security_alarm":
					view.AutomaticActive = ((GameItem)item).spritePath == "alarm_system_r";
					goto end_IL_0020;
				case "wine_rack":
					view.AutomaticActive = MachineContents.IsWineRackFull((GameItem)(object)item);
					goto end_IL_0020;
				case "recharger":
					view.AutomaticActive = MachineContents.IsRechargerFullAndCharged((GameItem)(object)item);
					goto end_IL_0020;
				case "hydroponic":
				{
					string sheetName = view.SheetName;
					if (sheetName == null || !sheetName.EndsWith("_seedling", StringComparison.Ordinal))
					{
						break;
					}
					view.AutomaticActive = true;
					goto end_IL_0020;
				}
				}
				if (rule != AutomaticRule.Vanilla)
				{
					MachineOccupancy machineOccupancy = MachineContents.Inspect((GameItem)(object)item);
					view.AutomaticActive = machineOccupancy == MachineOccupancy.WorkItems || (!AutomaticPlayback.IgnoreModuleOnly && machineOccupancy == MachineOccupancy.ModulesOnly);
				}
				else
				{
					view.AutomaticActive = (!AutomaticPlayback.IgnoreModuleOnly || MachineContents.Inspect((GameItem)(object)item) != MachineOccupancy.ModulesOnly) && (cycle || MachineActivity.IsRunning((GameItem)(object)item, id, view.HeatingSlot, view.HeatingUntil, now));
				}
			}
			end_IL_0020:;
		}
		catch (Exception arg)
		{
			view.AutomaticActive = false;
			if (UnreadableMachines.Add(id))
			{
				Debug.LogWarning((object)string.Format("[{0}] Could not read the automatic playback state of {1}: {2}", "sfi.vanillamachineanimations", id, arg));
			}
		}
		return view.AutomaticActive;
	}

	private static bool HasForeignSprite(Image image, MachineView view)
	{
		if ((Object)(object)image != (Object)null && (Object)(object)image.sprite != (Object)null && (Object)(object)image.sprite != (Object)(object)view.Vanilla && (Object)(object)image.sprite != (Object)(object)view.PreviousVanilla)
		{
			return !MachineAnimationAssets.OwnedFrames.Contains(image.sprite);
		}
		return false;
	}

	internal static void ShowFrame(Image image, Sprite frame)
	{
		if ((Object)(object)image != (Object)null && (Object)(object)image.sprite != (Object)(object)frame)
		{
			image.sprite = frame;
		}
	}

	internal static void ClearScene()
	{
		foreach (KeyValuePair<GameItemElement, MachineView> view in Views)
		{
			view.Value.RealDisplay.Release();
			view.Value.DragDisplay.Release();
			if (!view.Key.IsDestroyed())
			{
				view.Value.Hydroponic?.Restore();
				view.Value.Recharger?.Release();
				view.Value.WineRack?.Restore();
			}
		}
		Views.Clear();
		RemovedViews.Clear();
		UnreadableMachines.Clear();
		nextAnimationUpdate = 0.0;
	}
}
