using UnityEngine;

namespace ClientDemandHighlight;

internal sealed class Ticker : MonoBehaviour
{
	private void Awake()
	{
		try
		{
			Object.DontDestroyOnLoad((Object)(object)((Component)this).gameObject);
		}
		catch
		{
		}
	}

	private void Update()
	{
		Core.Tick();
	}
}
