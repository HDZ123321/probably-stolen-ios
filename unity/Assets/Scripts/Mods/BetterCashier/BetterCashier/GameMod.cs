using UnityEngine;

namespace BetterCashier;

public class GameMod : IMod
{
	public void Init(ModManifest manifest)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		ModLogger.Init(new ModLog(manifest));
		ModLogger.Msg("========================================");
		ModLogger.Msg("BetterCashier 已加载");
		ModLogger.Msg("mod 版本: " + manifest.ModVersion);
		ModLogger.Msg("游戏版本: " + Application.version);
		ModLogger.Msg("========================================");
		ModSettings.Load();
	}

	public void OnEnable()
	{
		ModLogger.Msg("已启用");
	}

	public void OnDisable()
	{
		ModLogger.Msg("已禁用");
	}
}
