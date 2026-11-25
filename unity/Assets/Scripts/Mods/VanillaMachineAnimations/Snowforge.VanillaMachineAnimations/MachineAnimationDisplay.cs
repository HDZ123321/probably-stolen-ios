using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.VanillaMachineAnimations;

internal sealed class MachineAnimationDisplay
{
	private Image original;

	private Sprite originalSprite;

	private Sprite lastFrame;

	private float originalHitThreshold;

	private bool showing;

	internal bool OwnsCurrentSprite
	{
		get
		{
			if (showing && (Object)(object)original != (Object)null)
			{
				return (Object)(object)original.sprite == (Object)(object)lastFrame;
			}
			return false;
		}
	}

	internal void Show(Image background, Sprite frame)
	{
		if ((Object)(object)background == (Object)null || (Object)(object)frame == (Object)null)
		{
			Restore();
			return;
		}
		if ((Object)(object)original != (Object)(object)background)
		{
			Release();
			original = background;
		}
		if (!showing || (Object)(object)original.sprite != (Object)(object)lastFrame)
		{
			originalSprite = original.sprite;
		}
		if (!showing)
		{
			originalHitThreshold = original.alphaHitTestMinimumThreshold;
			showing = true;
		}
		original.alphaHitTestMinimumThreshold = 0f;
		MachinePlayback.ShowFrame(original, frame);
		lastFrame = frame;
	}

	internal void Restore(Sprite currentNative = null)
	{
		if (!showing)
		{
			return;
		}
		if ((Object)(object)original != (Object)null)
		{
			if ((Object)(object)original.sprite == (Object)(object)lastFrame)
			{
				MachinePlayback.ShowFrame(original, ((Object)(object)currentNative != (Object)null) ? currentNative : originalSprite);
			}
			if (original.alphaHitTestMinimumThreshold == 0f)
			{
				original.alphaHitTestMinimumThreshold = originalHitThreshold;
			}
		}
		showing = false;
		lastFrame = null;
	}

	internal void Release()
	{
		Restore();
		original = null;
		originalSprite = null;
		lastFrame = null;
	}
}
