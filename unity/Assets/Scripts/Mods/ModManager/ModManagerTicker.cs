using System;
using UnityEngine;

/// <summary>
/// Drives the mod manager hotkey from a MonoBehaviour instead of a mod-owned coroutine.
///
/// <para>The desktop build started this from <c>ModHelper.StartCoroutine</c> inside
/// <c>OnEnable</c>, which cannot work: <c>ModLoader</c> adds a mod to its <c>mods</c> list
/// only after <c>OnEnable</c> returns, and <c>ModHelper.StartCoroutineInternal</c> refuses
/// to start anything while <c>IsModRunning</c> is false. The coroutine therefore never ran
/// and the hotkey was dead for the whole session.</para>
///
/// <para>Baking the mods into Assembly-CSharp does not change that ordering, so the loop
/// moves here: the same trick SmartInventoryArrange already uses for its settings driver,
/// with <c>OnFirstUpdate</c> deferred to the first frame so nothing touches the loader
/// while it is still inside <c>OnEnable</c>.</para>
/// </summary>
[DefaultExecutionOrder(-31000)]
internal sealed class ModManagerTicker : MonoBehaviour
{
	/// <summary>Invoked once, on the first Update after the mod was enabled.</summary>
	internal Action OnFirstUpdate;

	/// <summary>Mirrors <c>ModManagerMod.running</c>; the loop stops as soon as it goes false.</summary>
	internal bool Running;

	private bool firstUpdateDone;

	private void Update()
	{
		if (!firstUpdateDone)
		{
			firstUpdateDone = true;
			Action onFirstUpdate = OnFirstUpdate;
			OnFirstUpdate = null;
			if (onFirstUpdate != null)
			{
				onFirstUpdate();
			}
		}
		if (!Running)
		{
			return;
		}
		KeyCode hotkey = ModManagerSettings.Hotkey;
		if ((int)hotkey == 0 || KeyBindHelper.IsCapturing || StoreUIManager.IsTextFieldFocused())
		{
			return;
		}
		if (MInput.GetKeyDown(hotkey))
		{
			ModManagerPanel.Toggle();
		}
	}
}
