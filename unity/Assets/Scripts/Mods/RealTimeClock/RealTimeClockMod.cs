using UnityEngine;

public class RealTimeClockMod : IMod
{
	private GameObject _go;

	private string _modId;

	public void Init(ModManifest manifest)
	{
		_modId = manifest.ID;
	}

	public void OnEnable()
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected O, but got Unknown
		ClockSettings.Load(_modId);
		ClockAlarm.Load(_modId);
		ClockSettings.RegisterOptions(_modId);
		if (!((Object)(object)_go != (Object)null))
		{
			_go = new GameObject("RealTimeClock");
			Object.DontDestroyOnLoad((Object)(object)_go);
			_go.AddComponent<ClockAlarm.Runner>();
			for (int i = 0; i < ClockSpot.All.Length; i++)
			{
				_go.AddComponent<RealTimeClockView>().Index = i;
			}
		}
	}

	public void OnDisable()
	{
		ClockSettings.RemoveOptions(_modId);
		if ((Object)(object)_go != (Object)null)
		{
			Object.Destroy((Object)(object)_go);
		}
		_go = null;
	}
}
