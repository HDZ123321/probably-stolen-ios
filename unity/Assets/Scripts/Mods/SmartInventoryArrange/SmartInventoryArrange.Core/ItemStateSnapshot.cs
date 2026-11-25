using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using SmartInventoryArrange.Migration.Compatibility;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange.Core;

public sealed record ItemStateSnapshot
{
	private sealed class Derived
	{
		private readonly ItemStateSnapshot _source;

		private string? _integrity;

		private string? _fingerprint;

		private string? _sessionToken;

		internal string Integrity
		{
			get
			{
				lock (this)
				{
					return _integrity ?? (_integrity = Hash(_source.Tags));
				}
			}
		}

		internal string Fingerprint
		{
			get
			{
				lock (this)
				{
					return _fingerprint ?? (_fingerprint = _source.Prefix + "|instance-order={\"order\":" + _source.OrderJson + ",\"stateIntegrity\":\"" + Integrity + "\"}");
				}
			}
		}

		internal string SessionToken
		{
			get
			{
				lock (this)
				{
					return _sessionToken ?? (_sessionToken = _source.Prefix + "|order=" + _source.OrderJson + "|state=" + Hash(_source.Tags.Select((StateTag t) => (!TemperatureDriftGuard.Thermal(t)) ? t : t with
					{
						DoubleBits = 0L
					})));
				}
			}
		}

		internal Derived(ItemStateSnapshot source)
		{
			_source = source;
		}
	}

	public string Prefix { get; init; }

	public string OrderJson { get; init; }

	public IReadOnlyList<StateTag> Tags
	{
		get
		{
			return _tags;
		}
		init
		{
			_tags = Array.AsReadOnly(value.ToArray());
		}
	}

	public string Integrity => Values().Integrity;

	public string Fingerprint => Values().Fingerprint;

	public string SessionToken => Values().SessionToken;

	private readonly IReadOnlyList<StateTag> _tags = Array.Empty<StateTag>();

	private static readonly ConditionalWeakTable<ItemStateSnapshot, Derived> Cache = new ConditionalWeakTable<ItemStateSnapshot, Derived>();

	private static readonly ConditionalWeakTable<ItemStateSnapshot, Derived>.CreateValueCallback Factory = CreateDerived;

	public ItemStateSnapshot(string Prefix, string OrderJson, IReadOnlyList<StateTag> Tags)
	{
		this.Prefix = Prefix;
		this.OrderJson = OrderJson;
		this.Tags = Tags;
	}

	public void Deconstruct(out string Prefix, out string OrderJson, out IReadOnlyList<StateTag> Tags)
	{
		Prefix = this.Prefix;
		OrderJson = this.OrderJson;
		Tags = this.Tags;
	}

	private Derived Values()
	{
		return Cache.GetValue(this, Factory);
	}

	private static Derived CreateDerived(ItemStateSnapshot source)
	{
		return new Derived(source);
	}

	private static string Hash(IEnumerable<StateTag> tags)
	{
		return FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(GameJson.SerializeToUtf8Bytes(tags.Select((StateTag t) => t.Row()).OrderBy<string, string>((string x) => x, StringComparer.Ordinal))));
	}
}
