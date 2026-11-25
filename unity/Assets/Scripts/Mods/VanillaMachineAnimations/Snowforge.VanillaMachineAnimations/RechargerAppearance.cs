using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal sealed class RechargerAppearance
{
	private const string Atlas = "Items/items_tool";

	private readonly List<(Image Image, MachineAnimationDisplay Display)> plates = new List<(Image, MachineAnimationDisplay)>(2);

	private readonly List<(Image Image, float Alpha)> lights = new List<(Image, float)>(8);

	private Sprite stockPlate;

	private Sprite lastFrame;

	internal void Sync(List<TreeNodeRender> real, List<TreeNodeRender> drag)
	{
		Restore();
		foreach (var plate in plates)
		{
			plate.Display.Release();
		}
		plates.Clear();
		lights.Clear();
		stockPlate = RenderHandler.TryLoadFromAtlas("Items/items_tool", "recharger_top");
		Sprite green = RenderHandler.TryLoadFromAtlas("Items/items_tool", "recharger_g");
		Sprite orange = RenderHandler.TryLoadFromAtlas("Items/items_tool", "recharger_o");
		Collect(real, green, orange);
		Collect(drag, green, orange);
	}

	private void Collect(List<TreeNodeRender> layers, Sprite green, Sprite orange)
	{
		foreach (TreeNodeRender layer in layers)
		{
			Image val = (((Object)(object)layer != (Object)null && ((Component)layer).gameObject.activeSelf) ? layer.image : null);
			if (!((Object)(object)val == (Object)null) && !((Object)(object)val.overrideSprite == (Object)null))
			{
				if ((Object)(object)val.overrideSprite == (Object)(object)stockPlate)
				{
					plates.Add((val, new MachineAnimationDisplay()));
				}
				else if ((Object)(object)val.overrideSprite == (Object)(object)green || (Object)(object)val.overrideSprite == (Object)(object)orange)
				{
					lights.Add((val, ((Graphic)val).canvasRenderer.GetAlpha()));
				}
			}
		}
	}

	internal void Show(Sprite frame)
	{
		if ((Object)(object)frame == (Object)null || plates.Count == 0)
		{
			Restore();
			return;
		}
		bool flag = false;
		foreach (var plate in plates)
		{
			if ((Object)(object)plate.Image != (Object)null && ((Object)(object)plate.Image.overrideSprite == (Object)(object)stockPlate || plate.Display.OwnsCurrentSprite))
			{
				plate.Display.Show(plate.Image, frame);
				flag = true;
			}
		}
		if (!flag)
		{
			Restore();
			return;
		}
		lastFrame = frame;
		foreach (var light in lights)
		{
			if ((Object)(object)light.Image != (Object)null)
			{
				((Graphic)light.Image).canvasRenderer.SetAlpha(0f);
			}
		}
	}

	internal void Restore()
	{
		if ((Object)(object)lastFrame == (Object)null)
		{
			return;
		}
		foreach (var plate in plates)
		{
			plate.Display.Restore(stockPlate);
		}
		foreach (var light in lights)
		{
			if ((Object)(object)light.Image != (Object)null && ((Graphic)light.Image).canvasRenderer.GetAlpha() == 0f)
			{
				((Graphic)light.Image).canvasRenderer.SetAlpha(light.Alpha);
			}
		}
		lastFrame = null;
	}

	internal void Release()
	{
		Restore();
		foreach (var plate in plates)
		{
			plate.Display.Release();
		}
		plates.Clear();
		lights.Clear();
	}
}
