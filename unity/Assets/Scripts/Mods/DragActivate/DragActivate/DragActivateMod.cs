using UnityEngine;

namespace DragActivate;

public sealed class DragActivateMod : IMod
{
	internal const string ModId = "dragactivate";

	private static GameObject host;

	public void Init(ModManifest manifest)
	{
	}

	public void OnEnable()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected O, but got Unknown
		if (!((Object)(object)host != (Object)null))
		{
			host = new GameObject("DragActivateHost");
			Object.DontDestroyOnLoad((Object)(object)host);
			host.AddComponent<RowDragInstaller>();
		}
	}

	public void OnDisable()
	{
		RowDragInstaller.DetachAll();
		if (!((Object)(object)host == (Object)null))
		{
			Object.Destroy((Object)(object)host);
			host = null;
		}
	}
}
