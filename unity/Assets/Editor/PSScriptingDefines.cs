using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 管理 <c>PS_PROBE</c> 这个自定义编译符号。
///
/// 移植层里有两个只在本地排查时才会用到的类（<see cref="MDebugUIProbe"/>、
/// <see cref="MDebugAutoStart"/>），它们靠 <c>RuntimeInitializeOnLoadMethod</c> 无条件注册，
/// 之前是直接编进正式包的 —— 命令行 flag 不触发时它们确实不产生行为，但类、字符串常量、
/// 那一整套 <c>GetPersistentEventCount</c> / UI dump 逻辑全都留在包里，既吃体积也让
/// 正式包带上了一堆不该有的反射代码。
///
/// 现在这两个类整份被 <c>#if UNITY_EDITOR || PS_PROBE</c> 包住：编辑器里始终可编译可调试，
/// 正式构建（<see cref="iOSBuilder"/> 会在构建前把符号摘掉）里整段消失。
/// 要跑探针构建时由 <see cref="PSProbeBuilder"/> 临时加上符号，构建完再摘掉。
/// </summary>
public static class PSScriptingDefines
{
	public const string ProbeSymbol = "PS_PROBE";

	public static bool HasProbe(BuildTargetGroup group)
	{
		return Read(group).Contains(ProbeSymbol);
	}

	public static void SetProbe(BuildTargetGroup group, bool enabled)
	{
		List<string> symbols = Read(group);
		bool present = symbols.Contains(ProbeSymbol);
		if (enabled == present)
		{
			return;
		}

		if (enabled)
		{
			symbols.Add(ProbeSymbol);
		}
		else
		{
			symbols.RemoveAll(s => s == ProbeSymbol);
		}

		PlayerSettings.SetScriptingDefineSymbolsForGroup(group, string.Join(";", symbols.ToArray()));
		Debug.Log("[PSScriptingDefines] " + group + " probe=" + enabled + " symbols=[" + string.Join(";", symbols.ToArray()) + "]");
	}

	private static List<string> Read(BuildTargetGroup group)
	{
		string raw = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
		if (string.IsNullOrEmpty(raw))
		{
			return new List<string>();
		}
		return raw.Split(';')
			.Select(s => s.Trim())
			.Where(s => s.Length > 0)
			.ToList();
	}
}
