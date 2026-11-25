using System;

namespace AppraisalAssistant;

internal sealed class AuthenticityCheck
{
	internal readonly string Tag;

	internal readonly string LocaleKey;

	internal readonly string ChineseFallback;

	internal readonly string EnglishFallback;

	internal AuthenticityCheck(string tag, string localeKey, string chineseFallback, string englishFallback)
	{
		Tag = tag;
		LocaleKey = localeKey;
		ChineseFallback = chineseFallback;
		EnglishFallback = englishFallback;
	}

	internal static AuthenticityCheck Parse(string definition)
	{
		string[] array = definition.Split('|');
		if (array.Length < 4)
		{
			throw new FormatException("鉴定检查项缺少定义字段");
		}
		return new AuthenticityCheck(array[0], array[1], array[2], array[3]);
	}

	internal static AuthenticityCheck[][] ParseSets(string[][] definitions)
	{
		AuthenticityCheck[][] array = new AuthenticityCheck[definitions.Length][];
		for (int i = 0; i < definitions.Length; i++)
		{
			array[i] = new AuthenticityCheck[definitions[i].Length];
			for (int j = 0; j < definitions[i].Length; j++)
			{
				array[i][j] = Parse(definitions[i][j]);
			}
		}
		return array;
	}
}
