// 探针只在编辑器与 PS_PROBE 构建里存在；正式包由 iOSBuilder 摘掉 PS_PROBE 符号后整段消失。
#if UNITY_EDITOR || PS_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// 仅用于本地排查：带 -mautostart 启动时，等主菜单稳定后直接切到 InventoryScene，
// 复现「点击开始游戏」这条路径（MainMenuUIController.StartNewGameClick 做的就是
// SceneManager.LoadScene("InventoryScene", LoadSceneMode.Single)）。
// 正常游玩不带这个参数，本类不产生任何行为。
public sealed class MDebugAutoStart : MonoBehaviour
{
	private const string Flag = "-mautostart";
	private const string DelayFlag = "-mautostart-delay";
	private const float DefaultDelay = 4f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		if (!HasFlag(Flag))
		{
			return;
		}
		GameObject host = new GameObject("MDebugAutoStart");
		Object.DontDestroyOnLoad(host);
		host.AddComponent<MDebugAutoStart>();
	}

	private void Start()
	{
		float delay = ReadFloat(DelayFlag, DefaultDelay);
		UnityEngine.Debug.Log("[MDebugAutoStart] loading InventoryScene in " + delay.ToString("0.0") + "s");
		StartCoroutine(LoadAfter(delay));
	}

	private IEnumerator LoadAfter(float delay)
	{
		yield return new WaitForSecondsRealtime(delay);
		UnityEngine.Debug.Log("[MDebugAutoStart] SceneManager.LoadScene(\"InventoryScene\", Single)");
		SceneManager.LoadScene("InventoryScene", LoadSceneMode.Single);
		yield return new WaitForSecondsRealtime(1f);
		UnityEngine.Debug.Log("[MDebugAutoStart] scene=" + SceneManager.GetActiveScene().name + " frame=" + Time.frameCount);
	}

	private static bool HasFlag(string flag)
	{
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			if (string.Equals(args[i], flag, System.StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static float ReadFloat(string key, float fallback)
	{
		string[] args = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
		{
			string arg = args[i];
			if (arg.StartsWith(key + "=", System.StringComparison.OrdinalIgnoreCase))
			{
				float parsed;
				if (float.TryParse(arg.Substring(key.Length + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed))
				{
					return parsed;
				}
				return fallback;
			}
			if (string.Equals(arg, key, System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
			{
				float parsed;
				if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed))
				{
					return parsed;
				}
				return fallback;
			}
		}
		return fallback;
	}
}
#endif
