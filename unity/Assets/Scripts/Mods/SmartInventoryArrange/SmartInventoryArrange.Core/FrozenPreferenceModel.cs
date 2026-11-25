using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange.Core;

internal sealed class FrozenPreferenceModel
{
	private readonly string[] _names;

	private readonly double[] _scale;

	private readonly double[] _weights;

	private static readonly Lazy<FrozenPreferenceModel> Embedded = new Lazy<FrozenPreferenceModel>(LoadCore);

	private FrozenPreferenceModel(string[] names, double[] scale, double[] weights)
	{
		_names = names;
		_scale = scale;
		_weights = weights;
	}

	public static FrozenPreferenceModel LoadEmbedded()
	{
		return Embedded.Value;
	}

	private static FrozenPreferenceModel LoadCore()
	{
		using Stream stream = typeof(FrozenPreferenceModel).Assembly.GetManifestResourceStream("SmartInventoryArrange.directional21.json") ?? throw new InvalidOperationException("Frozen preference resource missing.");
		using ModelJsonDocument modelJsonDocument = ModelJsonDocument.Parse(stream);
		ModelJsonElement rootElement = modelJsonDocument.RootElement;
		if (rootElement.GetProperty("kind").GetString() != "nonnegative-regularized-pair-logistic" || rootElement.GetProperty("profile").GetString() != "semantic")
		{
			throw new InvalidOperationException("Frozen model schema mismatch.");
		}
		string[] array = (from q in rootElement.GetProperty("featureNames").EnumerateArray()
			select q.GetString()).ToArray();
		double[] array2 = (from q in rootElement.GetProperty("scale").EnumerateArray()
			select q.GetDouble()).ToArray();
		double[] array3 = (from q in rootElement.GetProperty("weights").EnumerateArray()
			select q.GetDouble()).ToArray();
		if (array.Length != array2.Length || array.Length != array3.Length || array.Distinct().Count() != array.Length || array2.Any((double v) => !double.IsFinite(v) || v <= 0.0) || array3.Any((double v) => !double.IsFinite(v) || v < 0.0))
		{
			throw new InvalidOperationException("Frozen model numeric domain invalid.");
		}
		return new FrozenPreferenceModel(array, array2, array3);
	}

	public double Value(IReadOnlyDictionary<string, double> features)
	{
		double num = 0.0;
		for (int i = 0; i < _names.Length; i++)
		{
			if (!features.TryGetValue(_names[i], out var value) || !double.IsFinite(value))
			{
				throw new InvalidOperationException("Preference feature missing or not finite: " + _names[i]);
			}
			num += value / _scale[i] * _weights[i];
		}
		return num;
	}
}
