using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SmartInventoryArrange;

internal static class ItemNameResolver
{
	private sealed class Expression
	{
		public string Kind = "";

		public string Table = "";

		public string Key = "";

		public object? Value;

		public string? Fallback;

		public Expression[] Parts = Array.Empty<Expression>();
	}

	private sealed class Catalog
	{
		public Dictionary<string, Expression> Sources = new Dictionary<string, Expression>(StringComparer.Ordinal);

		public string[] RegisteredIds = Array.Empty<string>();

		public Dictionary<string, HashSet<string>> NativeSpellings = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
	}

	private sealed class Observation
	{
		internal readonly WeakReference<GameItem> Item;

		internal string? Locale;

		internal string Value;

		internal Observation(GameItem item, string? locale, string value)
		{
			Item = new WeakReference<GameItem>(item);
			Locale = locale;
			Value = value;
		}
	}

	private static readonly Catalog Sources = ReadSources();

	private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, HashSet<string>> Aliases = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, Observation> Live = new Dictionary<string, Observation>(StringComparer.Ordinal);

	private static readonly Dictionary<string, Func<bool>> Tables = new Dictionary<string, Func<bool>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, int> MissFrame = new Dictionary<string, int>(StringComparer.Ordinal);

	private static readonly Dictionary<string, (int Frame, string Name)> Dynamic = new Dictionary<string, (int, string)>(StringComparer.Ordinal);

	private static readonly HashSet<string> Errors = new HashSet<string>(StringComparer.Ordinal);

	private static string? _locale;

	internal static int RegistryReads { get; private set; }

	private static Catalog ReadSources()
	{
		using Stream stream = typeof(ItemNameResolver).Assembly.GetManifestResourceStream("SmartInventoryArrange.ItemNameSources.json");
		if (stream == null)
		{
			throw new InvalidOperationException("Missing verified item name sources.");
		}
		using StreamReader streamReader = new StreamReader(stream);
		return JsonConvert.DeserializeObject<Catalog>(streamReader.ReadToEnd()) ?? throw new InvalidOperationException("Invalid item name sources.");
	}

	internal static void Reset()
	{
		_locale = null;
		Names.Clear();
		Aliases.Clear();
		Tables.Clear();
		Live.Clear();
		MissFrame.Clear();
		Dynamic.Clear();
		Errors.Clear();
	}

	private static bool LanguageReady()
	{
		string localeCode = GameLanguage.LocaleCode;
		if (localeCode == null)
		{
			return false;
		}
		if (!string.Equals(_locale, localeCode, StringComparison.Ordinal))
		{
			_locale = localeCode;
			Names.Clear();
			Aliases.Clear();
			Tables.Clear();
			MissFrame.Clear();
			Dynamic.Clear();
			Errors.Clear();
		}
		return true;
	}

	internal static void Invalidate(string id)
	{
		Names.Remove(id);
		MissFrame.Remove(id);
		Dynamic.Remove(id);
		Errors.Remove(id);
	}

	internal static void Observe(GameItem item, string actualName)
	{
		if (!Live.TryGetValue(item.identifier, out Observation value) || !value.Item.TryGetTarget(out GameItem target) || item != target || value.Value != actualName)
		{
			Live[item.identifier] = new Observation(item, GameLanguage.LocaleCode, actualName);
		}
		Dynamic.Remove(item.identifier);
		if (LanguageReady() && Live[item.identifier].Locale == _locale)
		{
			AddAlias(item.identifier, actualName);
		}
	}

	private static void AddAlias(string id, string actualName)
	{
		if (!string.IsNullOrWhiteSpace(actualName) && actualName != id && actualName != "UNKNOWN_ITEM" && (!Sources.NativeSpellings.TryGetValue(id, out HashSet<string> value) || !value.Contains(actualName)))
		{
			if (!Aliases.TryGetValue(id, out HashSet<string> value2))
			{
				value2 = (Aliases[id] = new HashSet<string>(StringComparer.Ordinal));
			}
			value2.Add(actualName);
		}
	}

	private static (string? Value, bool Current) ReadLive(string id)
	{
		if (!Live.TryGetValue(id, out Observation value) || !value.Item.TryGetTarget(out GameItem item))
		{
			return (Value: null, Current: false);
		}
		string text = DynamicName(id, () => item.GetDisplayName(false));
		if (string.IsNullOrWhiteSpace(text) || text == id || text == "UNKNOWN_ITEM")
		{
			return (Value: null, Current: false);
		}
		if (text != value.Value)
		{
			value.Value = text;
			value.Locale = _locale;
			AddAlias(id, text);
		}
		return (Value: text, Current: value.Locale == _locale);
	}

	internal static void RefreshCatalog()
	{
		NativeIdentity.AssertMainThread();
		string[] registeredIds = Sources.RegisteredIds;
		for (int i = 0; i < registeredIds.Length; i++)
		{
			Add(registeredIds[i]);
		}
		try
		{
			RegistryReads++;
			foreach (string identifier in DirectoryMaster.GetIdentifierList<GameItem>((string)null))
			{
				Add(identifier);
			}
		}
		catch (Exception ex)
		{
			LogOnce("registry", ex);
		}
	}

	private static void Add(string id)
	{
		if (!(id == "expanded_storage_save_bag") && !id.StartsWith("expanded_storage_save_bag_", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(id) && !FixedRules.Items.ContainsKey(id))
		{
			FixedRules.Items[id] = new FixedRules.Item
			{
				Id = id,
				MetadataKnown = false
			};
		}
	}

	internal static string SearchName(FixedRules.Item item)
	{
		string text = Name(item);
		if (!Aliases.TryGetValue(item.Id, out HashSet<string> value))
		{
			return text;
		}
		return text + " " + string.Join(" ", value);
	}

	private static string Pending(string id)
	{
		return FixedRules.L("名称待获取", "Name pending", "Название ещё не получено") + " [" + id + "]";
	}

	internal static string Name(FixedRules.Item item)
	{
		if (!LanguageReady())
		{
			return Pending(item.Id);
		}
		if (ItemNameCompatibility.Providers.TryGetValue(item.Id, out Func<string> value))
		{
			string text = DynamicName(item.Id, value);
			if (text != null)
			{
				return text;
			}
		}
		(string, bool) tuple = ReadLive(item.Id);
		if (tuple.Item1 != null && Sources.Sources.ContainsKey(item.Id) && (!Sources.NativeSpellings.TryGetValue(item.Id, out HashSet<string> value2) || !value2.Contains(tuple.Item1)))
		{
			if (!tuple.Item2)
			{
				return Pending(item.Id);
			}
			return tuple.Item1;
		}
		if (Names.TryGetValue(item.Id, out string value3))
		{
			return value3;
		}
		if (Sources.Sources.TryGetValue(item.Id, out Expression value4))
		{
			if (!MissFrame.TryGetValue(item.Id, out var value5) || value5 != Time.frameCount)
			{
				MissFrame[item.Id] = Time.frameCount;
				try
				{
					if (Evaluate(value4, 0) is string text2 && !string.IsNullOrWhiteSpace(text2))
					{
						return Names[item.Id] = text2;
					}
				}
				catch (Exception ex)
				{
					LogOnce(item.Id, ex);
				}
			}
			return Pending(item.Id);
		}
		if (!tuple.Item2 || tuple.Item1 == null)
		{
			return Pending(item.Id);
		}
		return tuple.Item1;
	}

	private static string? DynamicName(string id, Func<string> read)
	{
		if (Dynamic.TryGetValue(id, out (int, string) value) && value.Item1 == Time.frameCount)
		{
			if (value.Item2.Length != 0)
			{
				return value.Item2;
			}
			return null;
		}
		string text = null;
		try
		{
			text = read();
		}
		catch (Exception ex)
		{
			LogOnce(id, ex);
		}
		Dynamic[id] = (Time.frameCount, text ?? "");
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text;
		}
		return null;
	}

	private static bool TableReady(string table)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (!LocalizationSettings.HasSettings)
		{
			return false;
		}
		if (!Tables.TryGetValue(table, out Func<bool> value))
		{
			AsyncOperationHandle<StringTable> operation = ((LocalizedDatabase<StringTable, StringTableEntry>)(object)LocalizationSettings.StringDatabase).GetTableAsync((TableReference)(table), (Locale)null);
			value = () => operation.IsValid() && operation.IsDone && (int)operation.Status == 1;
			Tables[table] = value;
		}
		return value();
	}

	private static object? Evaluate(Expression source, int depth)
	{
		if (depth > 12)
		{
			throw new InvalidOperationException("Name expression too deep.");
		}
		if (source.Kind == "literal")
		{
			return source.Value;
		}
		object[] array = new object[source.Parts.Length];
		for (int i = 0; i < array.Length; i++)
		{
			object obj = Evaluate(source.Parts[i], depth + 1);
			if (obj == null)
			{
				return null;
			}
			array[i] = obj;
		}
		if (source.Kind == "localized")
		{
			if (!TableReady(source.Table))
			{
				return null;
			}
			string text = ((source.Fallback == null) ? (source.Table switch
			{
				"Item" => LocHelper.GetLocalizedItem(source.Key, array), 
				"Mechanic" => LocHelper.GetLocalizedMechanic(source.Key, array), 
				"UI" => LocHelper.GetLocalizedUI(source.Key, array), 
				"MainMenu" => LocHelper.GetLocalizedMainMenu(source.Key, array), 
				"PerkTable" => LocHelper.GetLocalizedPerkTable(source.Key, array), 
				_ => "", 
			}) : LocHelper.GetLocalizedOrDefault(source.Table, source.Key, source.Fallback, array));
			string text2 = text;
			if (!string.IsNullOrWhiteSpace(text2))
			{
				return text2;
			}
			return null;
		}
		if (source.Kind == "concat")
		{
			return string.Concat(array.Select((object p) => Convert.ToString(p, CultureInfo.CurrentCulture)));
		}
		if (source.Kind == "format" && array.Length != 0 && array[0] is string format)
		{
			return string.Format(CultureInfo.CurrentCulture, format, array.Skip(1).ToArray());
		}
		return null;
	}

	private static void LogOnce(string id, Exception ex)
	{
		if (Errors.Add(id))
		{
			MonoLog.Warning("SIA_ITEM_NAME: " + id + " " + ex.GetType().Name + "; name unresolved, arrangement unaffected.");
		}
	}
}
