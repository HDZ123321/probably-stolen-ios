using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AppraisalAssistant;

internal static class AugDialogueLocalization
{
	internal sealed class Rule
	{
		internal string Key;

		internal string Kind;

		internal string DisabledLocales;

		internal int Priority;

		internal bool Budget;
	}

	private static readonly Rule[] Rules = MakeRules();

	private static readonly Dictionary<string, Regex> Patterns = new Dictionary<string, Regex>();

	internal static bool IsAvailable(string locale)
	{
		return Localization.Native(locale, "Dialogue", "aug_dialog_med_t4_1_c") != null;
	}

	internal static IEnumerable<AugReason> Explain(string locale, string displayedText)
	{
		locale = Localization.Normalize(locale);
		string text = AugExplainer.Plain(displayedText);
		if (text.Length == 0)
		{
			yield break;
		}
		Rule[] rules = Rules;
		foreach (Rule rule in rules)
		{
			if (Array.IndexOf(rule.DisabledLocales.Split(','), locale) >= 0)
			{
				continue;
			}
			string key = locale + "/" + rule.Key;
			if (!Patterns.TryGetValue(key, out var value))
			{
				string text2 = Localization.Native(locale, "Dialogue", rule.Key);
				if (string.IsNullOrWhiteSpace(text2))
				{
					continue;
				}
				text2 = AugExplainer.Plain(text2);
				string text3 = Regex.Escape(text2);
				Match match = (rule.Budget ? Regex.Match(text2, "\\{0:plural:((?:\\{\\}|[^{}])+)\\}") : Match.Empty);
				if (match.Success)
				{
					List<string> list = new List<string>();
					string[] array = match.Groups[1].Value.Split('|');
					foreach (string text4 in array)
					{
						if (text4.Contains("{}"))
						{
							list.Add(Regex.Escape(text4).Replace(Regex.Escape("{}"), "[0-9]+"));
						}
					}
					if (list.Count == 0)
					{
						continue;
					}
					text3 = Regex.Escape(text2.Substring(0, match.Index)) + "(?:" + string.Join("|", list) + ")" + Regex.Escape(text2.Substring(match.Index + match.Length));
				}
				else if (text2.Contains("{0}"))
				{
					string newValue;
					if (rule.Budget)
					{
						newValue = "[0-9]+";
					}
					else
					{
						string text5 = Localization.Native(locale, "Dialogue", "aug_dialog_item_medical");
						string text6 = Localization.Native(locale, "Dialogue", "aug_dialog_item_materials");
						if (text5 == null || text6 == null)
						{
							continue;
						}
						newValue = "(?:" + Regex.Escape(AugExplainer.Plain(text5)) + "|" + Regex.Escape(AugExplainer.Plain(text6)) + ")";
					}
					text3 = text3.Replace(Regex.Escape("{0}"), newValue);
				}
				value = new Regex("\\A" + text3 + "\\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
				Patterns[key] = value;
			}
			if (value.IsMatch(text))
			{
				yield return AugExplainer.QuotedReason(rule.Kind, text, rule.Priority);
			}
		}
	}

	internal static void Reset()
	{
		Patterns.Clear();
	}

	private static Rule[] MakeRules()
	{
		return new Rule[74]
		{
			new Rule
			{
				Key = "aug_dialog_budget_clean_1",
				Kind = "specific",
				Priority = 1,
				Budget = true,
				DisabledLocales = "de,es,it,ja,ko,pl,ptBR,ru"
			},
			new Rule
			{
				Key = "aug_dialog_budget_clean_2",
				Kind = "specific",
				Priority = 1,
				Budget = true,
				DisabledLocales = "es,it,ja,ko,pl,ptBR,ru,zh"
			},
			new Rule
			{
				Key = "aug_dialog_budget_sus_0",
				Kind = "robotic",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_budget_sus_1",
				Kind = "robotic",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_budget_sus_2",
				Kind = "robotic",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier1_0_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier1_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier1_1_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier1_1_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_clean_0_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_clean_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_clean_1_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_hint_req_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_hint_req_b",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_hint_unit_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier2_hint_unit_b",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_tier3_req_a",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t2_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t2_1_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t2_2_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_0_a",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_0_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_1_a",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_1_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_2_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_2_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3_3_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3o_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t3o_2_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_0_a",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_0_b",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_0_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_0_c",
				Kind = "formal",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_1_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_1_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_1_c",
				Kind = "robotic",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_med_t4_1_c",
				Kind = "formal",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t2_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t2_1_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t2_2_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_1_a",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_1_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_2_a",
				Kind = "specific",
				Priority = 0,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_2_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_3_a",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3_3_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3o_0_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t3o_2_b",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_0_a",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_0_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_0_c",
				Kind = "robotic",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_0_c",
				Kind = "formal",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_1_a",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_1_b",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_1_b",
				Kind = "purpose",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_mat_t4_1_c",
				Kind = "formal",
				Priority = 1,
				Budget = true,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob_0",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob_1",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob_2",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob2_0",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob2_1",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "aug_dialog_unholster_ob2_2",
				Kind = "formal",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_accept_reluctant_aug_1",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_accept_reluctant_aug_2",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_accept_reluctant_aug_3",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t1_1",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t1_2",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t2_1",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t2_2",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t3_1",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t3_2",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t4_1",
				Kind = "robotic",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			},
			new Rule
			{
				Key = "dialog_bargain_aug_accept_t4_2",
				Kind = "specific",
				Priority = 1,
				Budget = false,
				DisabledLocales = "it,ko,ptBR"
			}
		};
	}
}
