using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class MachineAreas
{
	private sealed class Areas
	{
		internal readonly List<GameInventory> Keep = new List<GameInventory>(4);

		internal readonly List<GameInventory> Drop = new List<GameInventory>(8);

		internal bool Broken;
	}

	private sealed class RefComparer : IEqualityComparer<GameItem>
	{
		internal static readonly RefComparer Instance = new RefComparer();

		public bool Equals(GameItem? a, GameItem? b)
		{
			return a == b;
		}

		public int GetHashCode(GameItem obj)
		{
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	private static readonly Dictionary<string, string[]> KeepRoles = new Dictionary<string, string[]>(StringComparer.Ordinal)
	{
		{
			"furnace",
			new string[1] { "output" }
		},
		{
			"fridge",
			new string[2] { "chill", "freeze" }
		},
		{
			"wine_rack",
			new string[1] { "wine" }
		},
		{
			"ras",
			new string[1] { "butcher" }
		},
		{
			"printer",
			new string[1] { "output" }
		},
		{
			"chem_finisher",
			new string[1] { "output" }
		},
		{
			"animal_cage",
			new string[1] { "butcher" }
		},
		{
			"hydroponic",
			new string[1] { "output" }
		},
		{
			"water_purifier",
			new string[1] { "container" }
		},
		{
			"moisture_farm",
			new string[1] { "container" }
		}
	};

	private static readonly Dictionary<GameItem, Areas> Cache = new Dictionary<GameItem, Areas>(RefComparer.Instance);

	private const int CacheLimit = 256;

	private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.Ordinal);

	internal static bool IsPartialIgnored(string? id)
	{
		if (id != null)
		{
			return KeepRoles.ContainsKey(id);
		}
		return false;
	}

	internal static AreaKind KindOf(GameItem? machine, GameInventory? inventory)
	{
		if (machine == null || inventory == null)
		{
			return AreaKind.Unknown;
		}
		return KindOf(IdOf(machine), machine, inventory);
	}

	internal static AreaKind KindOf(string? id, GameItem? machine, GameInventory? inventory)
	{
		if (machine == null || inventory == null)
		{
			return AreaKind.Unknown;
		}
		if (id == null || !KeepRoles.ContainsKey(id))
		{
			return AreaKind.Unknown;
		}
		Areas areas = Get(machine);
		if (areas == null || areas.Broken)
		{
			return AreaKind.Unknown;
		}
		List<GameInventory> keep = areas.Keep;
		for (int i = 0; i < keep.Count; i++)
		{
			if (keep[i] == inventory)
			{
				return AreaKind.Keep;
			}
		}
		keep = areas.Drop;
		for (int j = 0; j < keep.Count; j++)
		{
			if (keep[j] == inventory)
			{
				return AreaKind.Drop;
			}
		}
		return AreaKind.Unknown;
	}

	internal static List<GameInventory>? KeptAreas(GameItem? machine)
	{
		if (machine == null)
		{
			return null;
		}
		string text = IdOf(machine);
		if (text == null || !KeepRoles.ContainsKey(text))
		{
			return null;
		}
		Areas areas = Get(machine);
		if (areas == null || areas.Broken || areas.Keep.Count == 0)
		{
			return null;
		}
		return areas.Keep;
	}

	internal static void Clear()
	{
		Cache.Clear();
		Warned.Clear();
	}

	private static string? IdOf(GameItem machine)
	{
		try
		{
			return machine.identifier;
		}
		catch
		{
			return null;
		}
	}

	private static Areas? Get(GameItem machine)
	{
		if (Cache.TryGetValue(machine, out Areas value))
		{
			return value;
		}
		if (Cache.Count >= 256)
		{
			Cache.Clear();
		}
		Areas areas = Build(machine);
		if (!areas.Broken)
		{
			Cache[machine] = areas;
		}
		return areas;
	}

	private static Areas Build(GameItem machine)
	{
		Areas areas = new Areas();
		try
		{
			PixelWindow contentWindow = machine.contentWindow;
			PixelElement obj = ((contentWindow != null) ? contentWindow.childElement : null);
			MachineryPanelRow val = (MachineryPanelRow)(object)((obj is MachineryPanelRow) ? obj : null);
			if (val == null)
			{
				areas.Broken = true;
				return areas;
			}
			string text = IdOf(machine);
			if (text == null || !KeepRoles.TryGetValue(text, out string[] value) || value == null)
			{
				areas.Broken = true;
				return areas;
			}
			IReadOnlyList<MachineryPanel> panels = val.Panels;
			if (panels == null || panels.Count == 0)
			{
				areas.Broken = true;
				return areas;
			}
			List<GraphNodeStorage> list = new List<GraphNodeStorage>(8);
			for (int i = 0; i < panels.Count; i++)
			{
				MachineryPanel val2 = panels[i];
				if (val2 != null)
				{
					list.Clear();
					try
					{
						val2.CollectStorage(list);
					}
					catch (Exception ex)
					{
						Core.Problem("读机器分区失败：", ex);
						continue;
					}
					bool keep = Contains(value, val2.role);
					for (int j = 0; j < list.Count; j++)
					{
						Register(list[j], keep, areas, 0);
					}
				}
			}
			if (areas.Keep.Count == 0 && areas.Drop.Count == 0)
			{
				areas.Broken = true;
				if (Warned.Add(text))
				{
					Core.Problem("机器分区没认出来，按「不忽略」处理：" + text);
				}
			}
		}
		catch (Exception ex2)
		{
			Core.Problem("解析机器分区失败：", ex2);
			areas.Broken = true;
		}
		return areas;
	}

	private static void Register(GraphNodeStorage? storage, bool keep, Areas areas, int depth)
	{
		if (storage == null || depth > 4 || storage is GameItem)
		{
			return;
		}
		GameInventory val = (GameInventory)(object)((storage is GameInventory) ? storage : null);
		if (val != null)
		{
			(keep ? areas.Keep : areas.Drop).Add(val);
			return;
		}
		List<GraphNodeStorage> children;
		try
		{
			children = storage.children;
		}
		catch
		{
			return;
		}
		if (children != null)
		{
			for (int i = 0; i < children.Count; i++)
			{
				Register(children[i], keep, areas, depth + 1);
			}
		}
	}

	private static bool Contains(string[] roles, string? role)
	{
		if (role == null)
		{
			return false;
		}
		for (int i = 0; i < roles.Length; i++)
		{
			if (string.Equals(roles[i], role, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
