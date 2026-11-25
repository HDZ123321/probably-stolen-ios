using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal sealed class HydroponicAppearance
{
	private const string Atlas = "Items/items_hydroponic_plant";

	private Image real;

	private Image drag;

	private Sprite crop;

	private PixelWindow inputWindow;

	private GameSlotInventory inputSlot;

	private float realAlpha;

	private float dragAlpha;

	private bool suppressed;

	internal Sprite NativeCrop
	{
		get
		{
			if (!((Object)(object)real != (Object)null) || !((Component)real).gameObject.activeSelf)
			{
				return null;
			}
			return real.overrideSprite;
		}
	}

	internal string GetSheet(GameItem machine)
	{
		if (inputWindow != machine.contentWindow)
		{
			inputWindow = machine.contentWindow;
			inputSlot = MachineHydroponic.GetInputSlot(machine);
		}
		GameSlotInventory obj = inputSlot;
		GameItem val = ((obj != null) ? obj.childItem : null);
		if (val == null)
		{
			return SheetForCrop(null);
		}
		string plantId = HydroponicHelper.GetPlantId(val);
		if (string.IsNullOrEmpty(plantId))
		{
			return null;
		}
		TagState tagReadonly = val.GetTagReadonly("GROWING_PROGRESS");
		if (((tagReadonly != null && tagReadonly.GetInt() != 0) ? 1 : 0) <= (false ? 1 : 0) && !HydroponicHelper.IsPerennialEstablished(val))
		{
			return SheetForSeedling(plantId);
		}
		Sprite nativeCrop = NativeCrop;
		if (!((Object)(object)crop != (Object)null) || !((Object)(object)nativeCrop == (Object)(object)crop))
		{
			return null;
		}
		return SheetForCrop(((Object)crop).name);
	}

	private static string SheetForSeedling(string plantId)
	{
		return plantId switch
		{
			"nutrifruit_seed" => "vanilla__hydroponic_nutrifruit_seedling", 
			"kotton_seed" => "vanilla__hydroponic_kotton_seedling", 
			"dream_cap_seed" => "vanilla__hydroponic_dream_cap_seedling", 
			"coffee_bean" => "vanilla__hydroponic_coffee_seedling", 
			"fillerweed_seed" => "vanilla__hydroponic_fillerweed_seedling", 
			"hydroreed_seed" => "vanilla__hydroponic_hydroreed_seedling", 
			"bloomberry_seed" => "vanilla__hydroponic_bloomberry_seedling", 
			_ => null, 
		};
	}

	internal static string SheetForCrop(string cropName)
	{
		return cropName switch
		{
			null => "vanilla__hydroponic_idle_running", 
			"nutrifruit_p" => "vanilla__hydroponic_nutrifruit_running", 
			"kotton_fiber_p" => "vanilla__hydroponic_kotton_running", 
			"dream_cap_p" => "vanilla__hydroponic_dream_cap_running", 
			"coffee_bean_p" => "vanilla__hydroponic_coffee_running", 
			"fillerweed_p" => "vanilla__hydroponic_fillerweed_running", 
			"hydroreed_p" => "vanilla__hydroponic_hydroreed_running", 
			"bloomberry_p" => "vanilla__hydroponic_bloomberry_growth_running", 
			"bloomberry_p2" => "vanilla__hydroponic_bloomberry_fruiting_running", 
			_ => null, 
		};
	}

	internal void Sync(GameItem machine, List<TreeNodeRender> realLayers, List<TreeNodeRender> dragLayers)
	{
		Image val = FindStockCrop(realLayers);
		Sprite val2 = (((Object)(object)val != (Object)null) ? val.overrideSprite : null);
		if ((Object)(object)val2 == (Object)null && MachineProgressHelper.GetMachineState(machine) == "STATE_WORKING")
		{
			GameSlotInventory obj = MachineHydroponic.GetInputSlot(machine);
			GameItem val3 = ((obj != null) ? obj.childItem : null);
			if (val3 != null)
			{
				string harvestItemId = HydroponicHelper.GetHarvestItemId(val3);
				if (!string.IsNullOrEmpty(harvestItemId))
				{
					Sprite sprite = RenderHandler.TryLoadFromAtlas("Items/items_hydroponic_plant", harvestItemId + "_p2");
					Sprite sprite2 = RenderHandler.TryLoadFromAtlas("Items/items_hydroponic_plant", harvestItemId + "_p");
					val = FindLayer(realLayers, sprite) ?? FindLayer(realLayers, sprite2);
					val2 = (((Object)(object)val != (Object)null) ? val.overrideSprite : null);
				}
			}
		}
		Image val4 = FindLayer(dragLayers, val2);
		bool num = suppressed && (Object)(object)crop == (Object)(object)val2;
		if ((Object)(object)real != (Object)(object)val || (Object)(object)drag != (Object)(object)val4 || (Object)(object)crop != (Object)(object)val2)
		{
			Restore();
		}
		real = val;
		drag = val4;
		crop = val2;
		if (num)
		{
			Suppress();
		}
	}

	private static Image FindStockCrop(List<TreeNodeRender> layers)
	{
		foreach (TreeNodeRender layer in layers)
		{
			Image val = ActiveImage(layer);
			Sprite val2 = (((Object)(object)val != (Object)null) ? val.overrideSprite : null);
			if ((Object)(object)val2 != (Object)null && SheetForCrop(((Object)val2).name) != null && (Object)(object)RenderHandler.TryLoadFromAtlas("Items/items_hydroponic_plant", ((Object)val2).name) == (Object)(object)val2)
			{
				return val;
			}
		}
		return null;
	}

	private static Image FindLayer(List<TreeNodeRender> layers, Sprite sprite)
	{
		if ((Object)(object)sprite == (Object)null)
		{
			return null;
		}
		foreach (TreeNodeRender layer in layers)
		{
			Image val = ActiveImage(layer);
			if ((Object)(object)val != (Object)null && (Object)(object)val.overrideSprite == (Object)(object)sprite)
			{
				return val;
			}
		}
		return null;
	}

	private static Image ActiveImage(TreeNodeRender node)
	{
		if (!((Object)(object)node != (Object)null) || !((Component)node).gameObject.activeSelf)
		{
			return null;
		}
		return node.image;
	}

	internal void Suppress()
	{
		if (!((Object)(object)crop == (Object)null) && !((Object)(object)real == (Object)null))
		{
			if (!suppressed)
			{
				realAlpha = ((Graphic)real).canvasRenderer.GetAlpha();
				dragAlpha = (((Object)(object)drag != (Object)null) ? ((Graphic)drag).canvasRenderer.GetAlpha() : 0f);
				suppressed = true;
			}
			((Graphic)real).canvasRenderer.SetAlpha(0f);
			if ((Object)(object)drag != (Object)null)
			{
				((Graphic)drag).canvasRenderer.SetAlpha(0f);
			}
		}
	}

	internal void Restore()
	{
		if (suppressed)
		{
			RestoreAlpha(real, realAlpha);
			RestoreAlpha(drag, dragAlpha);
			suppressed = false;
		}
	}

	private static void RestoreAlpha(Image layer, float alpha)
	{
		if ((Object)(object)layer != (Object)null && ((Graphic)layer).canvasRenderer.GetAlpha() == 0f)
		{
			((Graphic)layer).canvasRenderer.SetAlpha(alpha);
		}
	}
}
