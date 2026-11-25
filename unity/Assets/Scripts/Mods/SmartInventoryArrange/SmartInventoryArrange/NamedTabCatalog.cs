using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SmartInventoryArrange;

internal sealed class NamedTabCatalog
{
	internal sealed record Name(string[] Items, string[] Tags, bool Fallback)
	{
		internal bool Useful
		{
			get
			{
				if (!Fallback && Items.Length == 0)
				{
					return Tags.Length != 0;
				}
				return true;
			}
		}

		internal static readonly Name Empty = new Name(Array.Empty<string>(), Array.Empty<string>(), Fallback: false);

		internal int Match(string id, IReadOnlyList<string> tags)
		{
			if (Array.IndexOf(Items, id) < 0)
			{
				return Tags.Any((string tag) => tags.Contains<string>(tag, StringComparer.Ordinal)) ? 1 : 0;
			}
			return 2;
		}
	}

	private sealed class Word
	{
		internal readonly HashSet<string> Items = new HashSet<string>(StringComparer.Ordinal);

		internal readonly HashSet<string> Tags = new HashSet<string>(StringComparer.Ordinal);

		internal bool Fallback;
	}

	private static readonly string[] CategorySuffixes = new string[17]
	{
		"物", "品", "类", "類", "支", "械", "材", "具", "料", "用品",
		"库", "庫", "柜", "櫃", "箱", "区", "區"
	};

	private static readonly string[] CategoryModifiers = new string[11]
	{
		"备用", "備用", "备份", "備份", "储备", "儲備", "存放", "库存", "庫存", "专用",
		"專用"
	};

	private readonly Dictionary<char, (string Text, Word Entry)[]> _words;

	private static readonly Lazy<NamedTabCatalog> Embedded = new Lazy<NamedTabCatalog>(delegate
	{
		using Stream stream = typeof(NamedTabCatalog).Assembly.GetManifestResourceStream("SmartInventoryArrange.NamedTabVocabulary.tsv") ?? throw new InvalidOperationException("Named tab vocabulary was not embedded.");
		using StreamReader table = new StreamReader(stream);
		return new NamedTabCatalog(table);
	});

	internal static NamedTabCatalog Default => Embedded.Value;

	internal NamedTabCatalog(TextReader table)
	{
		Dictionary<string, Word> words = new Dictionary<string, Word>(StringComparer.Ordinal);
		while (true)
		{
			string text = table.ReadLine();
			if (text == null)
			{
				break;
			}
			if (text.Length == 0 || text[0] == '#')
			{
				continue;
			}
			string[] array = text.Split('\t');
			bool flag = array.Length != 5;
			if (!flag)
			{
				bool flag2;
				switch (array[0])
				{
				case "item":
				case "category":
				case "fallback":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = !flag2;
			}
			if (flag)
			{
				throw new FormatException("Invalid named tab vocabulary row.");
			}
			string text2 = Normalize(array[4]);
			Add(text2, array[0], array[1]);
			if (array[3] == "en")
			{
				string text3 = EnglishPlural(text2);
				if (text3 != null)
				{
					Add(text3, array[0], array[1]);
				}
			}
		}
		_words = (from p in words.OrderByDescending<KeyValuePair<string, Word>, int>((KeyValuePair<string, Word> p) => p.Key.Length).ThenBy<KeyValuePair<string, Word>, string>((KeyValuePair<string, Word> p) => p.Key, StringComparer.Ordinal)
			group p by p.Key[0]).ToDictionary((IGrouping<char, KeyValuePair<string, Word>> g) => g.Key, (IGrouping<char, KeyValuePair<string, Word>> g) => g.Select((KeyValuePair<string, Word> p) => (Key: p.Key, Value: p.Value)).ToArray());
		void Add(string text4, string kind, string id)
		{
			if (text4.Length != 0)
			{
				if (!words.TryGetValue(text4, out Word value))
				{
					words.Add(text4, value = new Word());
				}
				if (kind == "item")
				{
					value.Items.Add(id);
				}
				else if (kind == "category")
				{
					value.Tags.Add(id);
				}
				else
				{
					value.Fallback = true;
				}
			}
		}
	}

	internal static string Normalize(string name)
	{
		StringBuilder stringBuilder = new StringBuilder(name.Length);
		for (int i = 0; i < name.Length; i++)
		{
			char c = name[i];
			if (char.IsHighSurrogate(c) && i + 1 < name.Length && char.IsLowSurrogate(name[i + 1]))
			{
				i++;
			}
			else if (!char.IsSurrogate(c))
			{
				stringBuilder.Append(c);
			}
		}
		string text = stringBuilder.ToString().Normalize(NormalizationForm.FormKC).ToLowerInvariant();
		stringBuilder.Clear();
		bool flag = false;
		string text2 = text;
		foreach (char c2 in text2)
		{
			bool flag2 = char.IsWhiteSpace(c2);
			if (!flag2)
			{
				bool flag3;
				switch (c2)
				{
				case '&':
				case '+':
				case ',':
				case '/':
				case '、':
				case '与':
				case '和':
				case '與':
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = flag3;
			}
			if (flag2)
			{
				flag = true;
				continue;
			}
			UnicodeCategory unicodeCategory = char.GetUnicodeCategory(c2);
			if (!char.IsLetterOrDigit(c2) && unicodeCategory != UnicodeCategory.NonSpacingMark)
			{
				switch (c2)
				{
				case '\'':
				case '-':
				case '–':
				case '—':
				case '’':
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				if (flag2)
				{
					flag = true;
				}
			}
			else if ((c2 < '\ufe00' || c2 > '\ufe0f') && c2 != '\u20e3')
			{
				if (flag && stringBuilder.Length != 0)
				{
					stringBuilder.Append(' ');
				}
				flag = false;
				stringBuilder.Append(c2);
			}
		}
		return stringBuilder.ToString();
	}

	internal static bool IsDefault(string normalized)
	{
		if (normalized.Length == 0)
		{
			return true;
		}
		string[] array = new string[4] { "标签页", "標籤頁", "tab", "вкладка" };
		foreach (string text in array)
		{
			if (normalized.StartsWith(text, StringComparison.Ordinal))
			{
				int num = text.Length;
				if (num < normalized.Length && normalized[num] == ' ')
				{
					num++;
				}
				if (num < normalized.Length && normalized.Skip(num).All(char.IsDigit))
				{
					return true;
				}
			}
		}
		return false;
	}

	internal Name Parse(string? caption)
	{
		string text = Normalize(caption ?? "");
		if (IsDefault(text))
		{
			return Name.Empty;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		bool flag = false;
		bool flag2 = false;
		int num = 0;
		while (num < text.Length)
		{
			if (text[num] == ' ')
			{
				num++;
				continue;
			}
			bool flag3 = false;
			if (_words.TryGetValue(text[num], out (string, Word)[] value))
			{
				(string, Word)[] array = value;
				for (int i = 0; i < array.Length; i++)
				{
					(string, Word) tuple = array[i];
					string item = tuple.Item1;
					Word item2 = tuple.Item2;
					int num2 = num + item.Length;
					if (num2 > text.Length || string.CompareOrdinal(text, num, item, 0, item.Length) != 0)
					{
						continue;
					}
					bool flag4 = num == 0 || text[num - 1] == ' ';
					bool flag5 = num2 == text.Length || text[num2] == ' ';
					if (item.Length == 1)
					{
						if (!flag4)
						{
							continue;
						}
						if (!flag5)
						{
							int num3 = text.IndexOf(' ', num2);
							if (num3 < 0)
							{
								num3 = text.Length;
							}
							int num4 = num3;
							while (num4 > num2 && char.IsDigit(text[num4 - 1]))
							{
								num4--;
							}
							if (num4 > num2 && (item2.Tags.Count == 0 || !IsCategorySuffix(text, num2, num4)))
							{
								continue;
							}
							num2 = num3;
						}
					}
					else if ((!flag4 && IsWestern(item[0]) && IsWestern(text[num - 1])) || (!flag5 && IsWestern(item[item.Length - 1]) && IsWestern(text[num2]) && !OnlyTabNumber(text, num2)))
					{
						continue;
					}
					if (item2.Fallback)
					{
						flag = true;
					}
					else
					{
						hashSet.UnionWith(item2.Items);
						hashSet2.UnionWith(item2.Tags);
					}
					num = num2;
					flag3 = true;
					break;
				}
			}
			if (!flag3)
			{
				if (!char.IsDigit(text[num]))
				{
					flag2 = true;
				}
				num++;
			}
		}
		return new Name(hashSet.OrderBy<string, string>((string s) => s, StringComparer.Ordinal).ToArray(), hashSet2.OrderBy<string, string>((string s) => s, StringComparer.Ordinal).ToArray(), flag && !flag2 && hashSet.Count == 0 && hashSet2.Count == 0);
	}

	private static bool IsCategorySuffix(string text, int start, int end)
	{
		string[] categorySuffixes = CategorySuffixes;
		foreach (string text2 in categorySuffixes)
		{
			int tail = start + text2.Length;
			if (tail <= end && string.CompareOrdinal(text, start, text2, 0, text2.Length) == 0 && (tail == end || CategoryModifiers.Any((string m) => end - tail == m.Length && string.CompareOrdinal(text, tail, m, 0, m.Length) == 0)))
			{
				return true;
			}
		}
		return false;
	}

	private static bool OnlyTabNumber(string text, int at)
	{
		if (!char.IsDigit(text[at]))
		{
			return false;
		}
		while (++at < text.Length && char.IsDigit(text[at]))
		{
		}
		if (at != text.Length)
		{
			return text[at] == ' ';
		}
		return true;
	}

	private static bool IsWestern(char c)
	{
		if (!char.IsDigit(c) && (c < 'A' || c > 'ɏ' || !char.IsLetter(c)))
		{
			if (c >= 'Ѐ' && c <= 'ԯ')
			{
				return char.IsLetter(c);
			}
			return false;
		}
		return true;
	}

	private static string? EnglishPlural(string text)
	{
		int num = text.LastIndexOf(' ') + 1;
		string text2 = text.Substring(num);
		if (text2.Length < 2 || !text2.All((char c2) => c2 >= 'a' && c2 <= 'z') || (text2.EndsWith("s", StringComparison.Ordinal) && !text2.EndsWith("ss", StringComparison.Ordinal)))
		{
			return null;
		}
		string text3 = text2;
		string text4;
		if (text3 != null)
		{
			int length = text3.Length;
			if (length != 4)
			{
				if (length != 5)
				{
					if (length == 9 && text3 == "equipment")
					{
						goto IL_01ed;
					}
				}
				else
				{
					char c = text3[0];
					if ((uint)c <= 109u)
					{
						if (c != 'k')
						{
							if (c != 'm' || !(text3 == "mouse"))
							{
								goto IL_0236;
							}
							text4 = "mice";
						}
						else
						{
							if (!(text3 == "knife"))
							{
								goto IL_0236;
							}
							text4 = "knives";
						}
						goto IL_02da;
					}
					if (c != 's')
					{
						if (c == 't' && text3 == "tooth")
						{
							text4 = "teeth";
							goto IL_02da;
						}
					}
					else if (text3 == "sheep")
					{
						goto IL_01ed;
					}
				}
			}
			else
			{
				switch (text3[3])
				{
				case 'h':
					break;
				case 'r':
					goto IL_0120;
				case 'c':
					goto IL_0136;
				case 'o':
					goto IL_014c;
				case 'e':
					goto IL_0162;
				case 'f':
					goto IL_0178;
				default:
					goto IL_0236;
				}
				if (text3 == "fish")
				{
					goto IL_01ed;
				}
			}
		}
		goto IL_0236;
		IL_0162:
		if (!(text3 == "life"))
		{
			goto IL_0236;
		}
		text4 = "lives";
		goto IL_02da;
		IL_0178:
		if (!(text3 == "leaf"))
		{
			if (!(text3 == "loaf"))
			{
				goto IL_0236;
			}
			text4 = "loaves";
		}
		else
		{
			text4 = "leaves";
		}
		goto IL_02da;
		IL_0136:
		if (text3 == "misc")
		{
			goto IL_01ed;
		}
		goto IL_0236;
		IL_0236:
		text4 = ((text2.EndsWith("ch", StringComparison.Ordinal) || text2.EndsWith("sh", StringComparison.Ordinal) || text2.EndsWith("ss", StringComparison.Ordinal) || text2.EndsWith("x", StringComparison.Ordinal) || text2.EndsWith("z", StringComparison.Ordinal)) ? (text2 + "es") : ((!text2.EndsWith("y", StringComparison.Ordinal) || "aeiou".Contains(text2[text2.Length - 2])) ? (text2 + "s") : (text2.Substring(0, text2.Length - 1) + "ies")));
		goto IL_02da;
		IL_02da:
		string text5 = text4;
		if (text5 != null)
		{
			return text.Substring(0, num) + text5;
		}
		return null;
		IL_01ed:
		text4 = null;
		goto IL_02da;
		IL_014c:
		if (text3 == "ammo")
		{
			goto IL_01ed;
		}
		goto IL_0236;
		IL_0120:
		if (text3 == "deer")
		{
			goto IL_01ed;
		}
		goto IL_0236;
	}
}
