using System;
using UnityEngine;

namespace PurchaseStayCounter;

public class Core : IMod
{
	public const string ModId = "purchase_stay_counter";

	public const string Version = "1.0.2";

	internal static Core Instance;

	internal ConfigEntry<bool> Enabled;

	public void Init(ModManifest manifest)
	{
		Instance = this;
		try
		{
			ModConfig val = ModConfig.For("purchase_stay_counter");
			Enabled = val.Define("Enabled", true, "General", (Func<string>)(() => "购买留柜"), (Func<string>)(() => "购买/批发后货物留在柜台，不自动收进仓库（外出商店购买不受影响）"), false);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[购买留柜] ModConfig 初始化失败（功能按默认开启继续）：" + ex.Message));
			Enabled = null;
		}
		Debug.Log((object)"[购买留柜] v1.0.2 已初始化（loader 会自动 PatchAll；开关见游戏内 mod 设置）。");
	}

	public void OnEnable()
	{
	}

	public void OnDisable()
	{
	}

	internal static bool IsOn()
	{
		return (Instance?.Enabled)?.Value ?? true;
	}
}
