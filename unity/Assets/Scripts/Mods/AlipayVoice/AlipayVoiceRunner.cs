using UnityEngine;

public sealed class AlipayVoiceRunner : MonoBehaviour
{
	private void Update()
	{
		AlipayVoiceMod.TickAudio();
	}
}
