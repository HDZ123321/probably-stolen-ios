using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Opens a data file that a mod originally shipped as an embedded assembly resource.
/// </summary>
/// <remarks>
/// The mods were written as separate DLLs and loaded their data with
/// Assembly.GetManifestResourceStream. Baking the sources into Assembly-CSharp drops
/// every embedded resource, so those calls now return null and the mods throw on
/// startup. gen_mod_embedded.py extracts each resource from the original DLL into
/// Assets/Resources/ModEmbedded/&lt;name&gt;.bytes, and this helper falls back to it.
/// Resources are used rather than StreamingAssets because the data has to be readable
/// without touching the file system, and .bytes is the extension Unity imports as a
/// binary TextAsset without trying to parse it.
/// </remarks>
public static class ModResource
{
	private const string Root = "ModEmbedded/";

	private static Dictionary<string, TextAsset> staged;

	/// <summary>
	/// Returns the resource stream, or null when neither the assembly nor Resources has it.
	/// </summary>
	public static Stream Open(Type owner, string name)
	{
		if (owner != null)
		{
			Stream embedded = owner.Assembly.GetManifestResourceStream(name);
			if (embedded != null)
			{
				return embedded;
			}
		}
		TextAsset asset = Resources.Load<TextAsset>(Root + name);
		if (asset == null)
		{
			asset = Staged(name);
		}
		if (asset != null)
		{
			return new MemoryStream(asset.bytes, false);
		}
		Debug.LogError("[ModResource] Missing '" + name + "': not embedded in the assembly and not staged under Resources/" + Root);
		return null;
	}

	/// <summary>
	/// Same as <see cref="Open(Type,string)"/> but reads the whole file as UTF-8 text.
	/// </summary>
	public static string ReadAllText(Type owner, string name)
	{
		using Stream stream = Open(owner, name);
		if (stream == null)
		{
			return null;
		}
		using StreamReader reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	/// <summary>
	/// Looks the file up by asset name instead of by path.
	/// </summary>
	/// <remarks>
	/// "Foo.Bar.json.bytes" becomes the asset name "Foo.Bar.json", but a change in how
	/// Unity splits the extension would silently break Resources.Load(path). Matching on
	/// the stored name keeps the lookup working either way; the whole folder is only a
	/// few hundred kilobytes and is read once.
	/// </remarks>
	private static TextAsset Staged(string name)
	{
		if (staged == null)
		{
			staged = new Dictionary<string, TextAsset>(StringComparer.OrdinalIgnoreCase);
			TextAsset[] all = Resources.LoadAll<TextAsset>(Root);
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] != null && !staged.ContainsKey(all[i].name))
				{
					staged.Add(all[i].name, all[i]);
				}
			}
		}
		TextAsset found;
		return staged.TryGetValue(name, out found) ? found : null;
	}
}
