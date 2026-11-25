using System;

namespace SmartInventoryArrange;

internal static class MonoDiagnostics
{
	internal const string ModId = "smart_inventory_arrange";

	private static ConfigEntry<bool>? _detailed;

	private static int _nextSlot;

	private static bool _warned;

	internal static bool DetailedEnabled => _detailed?.Value ?? false;

	internal static void Initialize(ModConfig config)
	{
		_detailed = config.Define("DetailedDiagnostics", false, "Diagnostics", (Func<string>)(() => GameLanguage.Text("详细整理诊断导出", "Detailed arrangement exports")), (Func<string>)(() => GameLanguage.Text("仅供排障，保存八组有容量限制的输入和日志；默认关闭，不控制屏幕通知。", "Troubleshooting only. Eight bounded input/log slots; default off; does not control screen notifications.")), false);
		_nextSlot = 0;
		_warned = false;
	}

	internal static DetailedExport? CreateExport()
	{
		NativeIdentity.AssertMainThread();
		if (!DetailedEnabled)
		{
			return null;
		}
		int nextSlot = _nextSlot;
		_nextSlot = (_nextSlot + 1) % 8;
		return new DetailedExport(nextSlot);
	}

	internal static void Write(string path, string text)
	{
		NativeIdentity.AssertMainThread();
		ModHelper.WriteModDataFileText("smart_inventory_arrange", path, text);
	}

	internal static void TryExport(Action action)
	{
		try
		{
			NativeIdentity.AssertMainThread();
			action();
		}
		catch (Exception ex)
		{
			Warn("Detailed export skipped; arrangement is unaffected: " + ex.Message);
			SortErrorRecord.External("diagnostic-export", ex, warning: true);
		}
	}

	internal static void Warn(string text)
	{
		if (_warned)
		{
			return;
		}
		_warned = true;
		try
		{
			MonoLog.Warning(text);
		}
		catch
		{
		}
	}
}
