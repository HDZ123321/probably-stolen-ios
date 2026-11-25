using UnityEngine;

namespace BetterCashier;

internal sealed class CrimeBarTicker : MonoBehaviour
{
	private float next;

	private void Update()
	{
		if (!(Time.unscaledTime < next))
		{
			next = Time.unscaledTime + 0.1f;
			CrimeBar.Refresh();
		}
	}
}
