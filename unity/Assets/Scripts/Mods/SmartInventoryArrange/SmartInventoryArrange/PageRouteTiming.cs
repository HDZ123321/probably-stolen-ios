using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class PageRouteTiming
{
	private readonly long _start;

	private readonly string _category;

	private readonly int _pages;

	private readonly Dictionary<string, double> _phases = new Dictionary<string, double>(StringComparer.Ordinal);

	private bool _done;

	internal readonly List<string> Selected = new List<string>();

	internal readonly List<string> Native = new List<string>();

	internal int LocalPasses;

	internal int GlobalPasses;

	internal int GroupCount;

	internal string Prompt = "none";

	internal string CancelReason = "";

	internal string RetryReason = "";

	internal int Retries;

	internal double MaxMainSlice;

	internal void Retrying(string reason)
	{
		Retries++;
		RetryReason = reason;
		Selected.Clear();
		Native.Clear();
	}

	internal PageRouteTiming(long start, string category, int pages)
	{
		_start = start;
		_category = category;
		_pages = pages;
	}

	internal static long Start()
	{
		return Stopwatch.GetTimestamp();
	}

	private static double Elapsed(long start)
	{
		return (double)(Stopwatch.GetTimestamp() - start) * 1000.0 / (double)Stopwatch.Frequency;
	}

	internal void Phase(string name, long start)
	{
		_phases[name] = _phases.GetValueOrDefault(name) + Elapsed(start);
	}

	internal void Slice(long start)
	{
		MaxMainSlice = Math.Max(MaxMainSlice, Elapsed(start));
	}

	internal void Done(string result, InsertWork work)
	{
		if (_done)
		{
			return;
		}
		_done = true;
		string row = string.Join(",", _category, _pages, GroupCount, string.Join(";", Selected), string.Join(";", Native), LocalPasses, GlobalPasses, Selected.Any((string s) => s.EndsWith(":local", StringComparison.Ordinal) || s.EndsWith(":full", StringComparison.Ordinal)) ? "1" : "0", D((double)work.Used / 1000000.0), D(MaxMainSlice), string.Join(";", _phases.Select<KeyValuePair<string, double>, string>((KeyValuePair<string, double> p) => p.Key + ":" + D(p.Value))), D(Elapsed(_start)), result, Prompt, Csv(CancelReason), Retries, Csv(RetryReason), string.Join("|", "STCFN".Where((char layer) => Selected.Any((string s) => s[0] == layer))));
		MonoDiagnostics.TryExport(delegate
		{
			MonoDiagnostics.Write($"Timing/route-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.csv", "operationCategory,pages,groups,selectedLayerAndPage,nativePages,localAttempts,fullReflows,madeRoom,workUsedEqMs,maxMainSliceMs,stageWallMs,totalWallMs,result,finalPrompt,cancelReason,retries,retryReason,reason\n" + row + "\n");
		});
		static string Csv(string value)
		{
			if (value.Length != 0)
			{
				return "\"" + value.Replace("\r", " ").Replace("\n", " ").Replace("\"", "\"\"") + "\"";
			}
			return "";
		}
		static string D(double value)
		{
			return value.ToString("F3", CultureInfo.InvariantCulture);
		}
	}
}
