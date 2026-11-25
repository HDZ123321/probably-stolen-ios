using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public static class ModManagerPanel
{
	public const string WindowId = "modmanager_panel";

	public const string ReportFileName = "mod-report.txt";

	private const float WindowWidth = 1180f;

	private const float WindowHeight = 800f;

	private const float ListWidth = 452f;

	private const float RowWidth = 420f;

	private const float ButtonWidth = 240f;

	private static readonly Color ColorOk = (Color32)(new Color32((byte)76, (byte)191, (byte)106, byte.MaxValue));

	private static readonly Color ColorBad = (Color32)(new Color32((byte)217, (byte)72, (byte)63, byte.MaxValue));

	private static readonly Color ColorWarn = (Color32)(new Color32((byte)226, (byte)178, (byte)74, byte.MaxValue));

	private static readonly Color ColorLabel = (Color32)(new Color32((byte)175, (byte)173, (byte)164, byte.MaxValue));

	private static readonly Color ColorValue = (Color32)(new Color32((byte)217, (byte)217, (byte)217, byte.MaxValue));

	private static CustomUIWindow window;

	private static string selectedId;

	private static string status;

	private static readonly Dictionary<string, CustomUIElement> rows = new Dictionary<string, CustomUIElement>(StringComparer.Ordinal);

	public static bool IsOpen
	{
		get
		{
			if (window != null && window.IsAlive)
			{
				return window.IsVisible;
			}
			return false;
		}
	}

	public static string L(string key)
	{
		return ModHelper.GetLocalized("modmanager", key, Array.Empty<object>());
	}

	public static void Toggle()
	{
		if (IsOpen)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	public static void Open()
	{
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		CustomUIManager instance = CustomUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			Debug.LogError((object)"[ModManager] no CustomUIManager in the scene, cannot open the panel");
			return;
		}
		status = null;
		rows.Clear();
		List<LoadedMod> list = Collect();
		if (selectedId == null || list.Find((LoadedMod m) => m.Manifest.ID == selectedId) == null)
		{
			selectedId = ((list.Count > 0) ? list[0].Manifest.ID : null);
		}
		CustomUIBuilder val = instance.CreateWindow("modmanager_panel", L("window_title"), "overlay", (GameObject)null, (Style)0);
		if (val != null)
		{
			window = val.Handle;
			val.SetCloseOnEscape(true);
			val.SetDraggable(true);
			val.SetSize(1180f, 800f);
			val.Center();
			val.BeginRow(20f, (TextAnchor)0);
			BuildList(val, list);
			BuildDetail(val);
			val.End();
			val.AddSeparator((string)null, 4);
			val.BeginRow(12f, (TextAnchor)4);
			val.AddFlexibleSpace();
			val.AddButton(L("button_game_panel"), (Action)OpenGamePanel, "game_panel");
			val.Last.SetFixedWidth(240f);
			val.AddButton(L("button_refresh"), (Action)Refresh, "refresh");
			val.Last.SetFixedWidth(240f);
			val.AddButton(L("button_report"), (Action)ExportReport, "report");
			val.Last.SetFixedWidth(240f);
			val.AddButton(L("button_config"), (Action)OpenSelectedConfig, "config");
			val.Last.SetFixedWidth(240f);
			val.AddButton(L("button_close"), (Action)Close, "close");
			val.Last.SetFixedWidth(240f);
			val.AddFlexibleSpace();
			val.End();
			val.BeginRow(0f, (TextAnchor)4);
			val.AddFlexibleSpace();
			val.AddLabel("", "status");
			val.Last.SetTextColor(ColorLabel);
			val.AddFlexibleSpace();
			val.End();
			val.Show();
			Select(selectedId);
			SetStatus(status);
		}
	}

	public static void Close()
	{
		if (window != null && window.IsAlive)
		{
			window.Close();
		}
		window = null;
		rows.Clear();
	}

	private static void Refresh()
	{
		string id = selectedId;
		Open();
		Select(id);
	}

	private static List<LoadedMod> Collect()
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Invalid comparison between Unknown and I4
		List<LoadedMod> mods = ModLoader.Mods;
		List<LoadedMod> list = new List<LoadedMod>(mods.Count);
		bool showDisabled = ModManagerSettings.ShowDisabled;
		bool showWorkshop = ModManagerSettings.ShowWorkshop;
		for (int i = 0; i < mods.Count; i++)
		{
			LoadedMod val = mods[i];
			if (val != null && val.Manifest != null && (showDisabled || val.IsEnabled) && (showWorkshop || (int)val.Source != 1))
			{
				list.Add(val);
			}
		}
		return list;
	}

	private static LoadedMod Find(string id)
	{
		if (id == null)
		{
			return null;
		}
		List<LoadedMod> mods = ModLoader.Mods;
		for (int i = 0; i < mods.Count; i++)
		{
			if (mods[i] != null && mods[i].Manifest != null && mods[i].Manifest.ID == id)
			{
				return mods[i];
			}
		}
		return null;
	}

	private static void BuildList(CustomUIBuilder b, List<LoadedMod> mods)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		b.BeginColumn(8f, (TextAnchor)0);
		FixedWidth(b.CurrentContainer, 452f, -1f);
		int num = 0;
		for (int i = 0; i < mods.Count; i++)
		{
			if (mods[i].IsEnabled)
			{
				num++;
			}
		}
		b.AddHeader(L("header_list"), "list_header");
		b.AddLabel(string.Format(CultureInfo.InvariantCulture, L("label_list_summary"), mods.Count, num), "list_summary");
		b.Last.SetTextColor(ColorLabel);
		b.BeginPanel(-1f, -1f, (TextAnchor)0, 4f, 2f, (string)null);
		Flexible(b.CurrentContainer, 1f, 1f);
		b.BeginScrollFlexible(200f);
		if (mods.Count == 0)
		{
			b.AddLabel(L("label_no_mods"), "list_empty");
			b.Last.SetTextColor(ColorLabel);
		}
		else
		{
			for (int j = 0; j < mods.Count; j++)
			{
				LoadedMod val = mods[j];
				string id = val.Manifest.ID;
				b.AddButton(RowText(val), (Action)delegate
				{
					Select(id);
				}, "row_" + id);
				CustomUIElement last = b.Last;
				if (last != null)
				{
					last.SetFixedWidth(420f);
					rows[id] = last;
				}
			}
		}
		b.End();
		b.End();
		b.End();
	}

	private static string RowText(LoadedMod mod)
	{
		string obj = (string.IsNullOrEmpty(mod.Manifest.Name) ? mod.Manifest.ID : mod.Manifest.Name);
		string text = (mod.IsEnabled ? L("state_enabled") : L("state_disabled"));
		if (!string.IsNullOrEmpty(mod.LoadError))
		{
			text = L("state_error");
		}
		return obj + "   [" + text + "]";
	}

	private static void BuildDetail(CustomUIBuilder b)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		b.BeginColumn(6f, (TextAnchor)0);
		Flexible(b.CurrentContainer, 1f, 1f);
		b.AddHeader("", "detail_title");
		b.AddLabel("", "detail_id");
		b.Last.SetTextColor(ColorLabel);
		b.AddLabel("", "detail_meta");
		b.Last.SetTextColor(ColorValue);
		b.AddSeparator((string)null, 2);
		b.AddLabel("", "detail_state");
		b.AddLabel("", "detail_trust");
		b.AddLabel("", "detail_verdict");
		b.AddLabel("", "detail_caps");
		b.AddLabel("", "detail_deps");
		b.AddLabel("", "detail_path");
		b.AddSeparator((string)null, 2);
		b.AddLabel(L("label_findings"), "detail_findings_header");
		b.Last.SetTextColor(ColorLabel);
		b.BeginPanel(-1f, 220f, (TextAnchor)0, 6f, 2f, (string)null);
		b.BeginScroll(200f);
		b.AddLabel("", "detail_findings");
		b.End();
		b.End();
		b.AddLabel("", "detail_error");
		b.Last.SetTextColor(ColorBad);
		b.AddSpace(8f);
		b.BeginRow(8f, (TextAnchor)3);
		b.AddButton(L("button_copy_path"), (Action)CopySelectedPath, "copy_path");
		b.Last.SetFixedWidth(240f);
		b.AddButton(L("button_copy_report"), (Action)CopySelectedReport, "copy_report");
		b.Last.SetFixedWidth(240f);
		b.AddFlexibleSpace();
		b.End();
		b.End();
	}

	public static void Select(string id)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Invalid comparison between Unknown and I4
		selectedId = id;
		foreach (KeyValuePair<string, CustomUIElement> row in rows)
		{
			if (row.Value != null && row.Value.IsAlive)
			{
				row.Value.SetTextColor((row.Key == id) ? ColorOk : ColorValue);
			}
		}
		if (window == null || !window.IsAlive)
		{
			return;
		}
		LoadedMod val = Find(id);
		if (val == null)
		{
			Set("detail_title", L("label_no_selection"));
			Set("detail_id", "");
			Set("detail_meta", "");
			Set("detail_state", "");
			Set("detail_trust", "");
			Set("detail_verdict", "");
			Set("detail_caps", "");
			Set("detail_deps", "");
			Set("detail_path", "");
			Set("detail_findings", "");
			Set("detail_error", "");
			return;
		}
		ModManifest manifest = val.Manifest;
		Set("detail_title", string.IsNullOrEmpty(manifest.Name) ? manifest.ID : manifest.Name);
		Set("detail_id", manifest.ID + (string.IsNullOrEmpty(manifest.ModVersion) ? "" : ("   v" + manifest.ModVersion)));
		StringBuilder stringBuilder = new StringBuilder();
		if (!string.IsNullOrEmpty(manifest.Author))
		{
			stringBuilder.Append(L("field_author")).Append(": ").Append(manifest.Author);
		}
		if (manifest.GameVersions.Count > 0)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append("    ");
			}
			stringBuilder.Append(L("field_game_versions")).Append(": ").Append(string.Join(", ", manifest.GameVersions.ToArray()));
		}
		if ((int)val.Source == 1)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append("    ");
			}
			stringBuilder.Append("Workshop: ").Append(val.WorkshopId.ToString(CultureInfo.InvariantCulture));
		}
		if (!string.IsNullOrEmpty(manifest.Description))
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(manifest.Description);
		}
		Set("detail_meta", stringBuilder.ToString());
		Set("detail_state", L("field_state") + ": " + (val.IsEnabled ? L("state_enabled") : L("state_disabled")));
		Set("detail_trust", L("field_trust") + ": " + TrustText(val));
		Set("detail_verdict", L("field_verdict") + ": " + VerdictText(val));
		Set("detail_caps", L("field_capabilities") + ": " + CapsText(val));
		string text = ((manifest.Prerequisites.Count == 0) ? (L("field_prerequisites") + ": " + L("label_none")) : (L("field_prerequisites") + ": " + string.Join(", ", manifest.Prerequisites.ToArray())));
		if (val.UnlistedDlls != null && val.UnlistedDlls.Count > 0)
		{
			text = text + "\n" + L("field_unlisted") + ": " + string.Join(", ", val.UnlistedDlls.ToArray());
		}
		Set("detail_deps", text);
		Set("detail_path", L("field_folder") + ": " + val.FolderPath);
		Set("detail_findings", FindingsText(val));
		if (!string.IsNullOrEmpty(val.LoadError))
		{
			Set("detail_error", L("field_error") + ": " + val.LoadError);
			if (window.Get("detail_error") != null)
			{
				window.Get("detail_error").SetVisible(true);
			}
		}
		else
		{
			Set("detail_error", "");
			if (window.Get("detail_error") != null)
			{
				window.Get("detail_error").SetVisible(false);
			}
		}
	}

	private static void Set(string elementId, string text)
	{
		if (window != null && window.IsAlive)
		{
			CustomUIElement val = window.Get(elementId);
			if (val != null)
			{
				val.SetText(text ?? "");
			}
		}
	}

	private static void SetStatus(string text)
	{
		status = text;
		Set("status", text ?? "");
	}

	private static string TrustText(LoadedMod mod)
	{
		string text = ((object)mod.TrustState).ToString();
		if (!string.IsNullOrEmpty(mod.TrustNote))
		{
			text = text + " (" + mod.TrustNote + ")";
		}
		return text;
	}

	private static string VerdictText(LoadedMod mod)
	{
		string text = ((object)mod.ListVerdict).ToString();
		if (mod.Fingerprint != null && !string.IsNullOrEmpty(mod.Fingerprint.Combined))
		{
			string combined = mod.Fingerprint.Combined;
			text = text + "   " + ((combined.Length > 16) ? combined.Substring(0, 16) : combined);
		}
		return text;
	}

	private static string CapsText(LoadedMod mod)
	{
		List<string> capabilities = mod.Manifest.Capabilities;
		if (capabilities.Count == 0)
		{
			return L("label_none");
		}
		List<string> list = new List<string>(capabilities.Count);
		for (int i = 0; i < capabilities.Count; i++)
		{
			list.Add(CapabilityName(capabilities[i]));
		}
		string text = string.Join(", ", list.ToArray());
		if (mod.LastScan != null && mod.LastScan.Capabilities != null && mod.LastScan.Capabilities.Count > 0)
		{
			List<string> list2 = new List<string>();
			foreach (string capability in mod.LastScan.Capabilities)
			{
				if (!capabilities.Contains(capability))
				{
					list2.Add(CapabilityName(capability));
				}
			}
			if (list2.Count > 0)
			{
				text = text + "\n" + L("field_undeclared") + ": " + string.Join(", ", list2.ToArray());
			}
		}
		return text;
	}

	private static string CapabilityName(string id)
	{
		return id switch
		{
			"files" => L("cap_files"), 
			"network" => L("cap_network"), 
			"process" => L("cap_process"), 
			"dynamic-code" => L("cap_dynamic_code"), 
			"native" => L("cap_native"), 
			"reflection-external" => L("cap_reflection_external"), 
			"steam" => L("cap_steam"), 
			"steam-auth" => L("cap_steam_auth"), 
			"threads" => L("cap_threads"), 
			_ => id, 
		};
	}

	private static string FindingsText(LoadedMod mod)
	{
		ModScanResult lastScan = mod.LastScan;
		if (lastScan == null)
		{
			return L("label_not_scanned");
		}
		if (lastScan.Error != null)
		{
			return L("field_error") + ": " + lastScan.Error;
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (lastScan.HardFlags.Count > 0)
		{
			stringBuilder.Append(L("label_hard_flags")).Append(" (").Append(lastScan.HardFlags.Count.ToString(CultureInfo.InvariantCulture))
				.Append(")\n");
			AppendFindings(stringBuilder, lastScan.HardFlags, ModManagerSettings.MaxFindings);
		}
		if (lastScan.Findings.Count > 0)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(L("label_findings")).Append(" (").Append(lastScan.Findings.Count.ToString(CultureInfo.InvariantCulture))
				.Append(")\n");
			AppendFindings(stringBuilder, lastScan.Findings, ModManagerSettings.MaxFindings);
		}
		if (stringBuilder.Length == 0)
		{
			return L("label_no_findings");
		}
		return stringBuilder.ToString();
	}

	private static void AppendFindings(StringBuilder sb, List<ModScanFinding> findings, int max)
	{
		int num = Mathf.Clamp(max, 1, findings.Count);
		for (int i = 0; i < num; i++)
		{
			ModScanFinding val = findings[i];
			sb.Append("  - ").Append(val.Kind);
			if (!string.IsNullOrEmpty(val.Target))
			{
				sb.Append(": ").Append(val.Target);
			}
			sb.Append("\n");
		}
		if (findings.Count > num)
		{
			sb.Append("  ... ").Append((findings.Count - num).ToString(CultureInfo.InvariantCulture)).Append(" more\n");
		}
	}

	private static void OpenGamePanel()
	{
		ModUIManager instance = ModUIManager.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			SetStatus(L("status_no_game_panel"));
			return;
		}
		Close();
		instance.OpenPanel();
	}

	private static void OpenSelectedConfig()
	{
		LoadedMod val = Find(selectedId);
		if (val == null)
		{
			SetStatus(L("status_no_selection"));
		}
		else if (!ModConfig.HasSettings(val.Manifest.ID))
		{
			SetStatus(string.Format(CultureInfo.InvariantCulture, L("status_no_config"), val.Manifest.ID));
		}
		else if (ModConfigWindow.Open(val) == null)
		{
			SetStatus(string.Format(CultureInfo.InvariantCulture, L("status_config_failed"), val.Manifest.ID));
		}
		else
		{
			SetStatus(L("status_config_opened"));
		}
	}

	private static void CopySelectedPath()
	{
		LoadedMod val = Find(selectedId);
		if (val == null)
		{
			SetStatus(L("status_no_selection"));
			return;
		}
		GUIUtility.systemCopyBuffer = val.FolderPath;
		SetStatus(L("status_copied"));
	}

	private static void CopySelectedReport()
	{
		LoadedMod val = Find(selectedId);
		if (val == null)
		{
			SetStatus(L("status_no_selection"));
			return;
		}
		GUIUtility.systemCopyBuffer = ReportOf(val);
		SetStatus(L("status_copied"));
	}

	private static void ExportReport()
	{
		try
		{
			string modDataFolder = ModHelper.GetModDataFolder("modmanager");
			if (string.IsNullOrEmpty(modDataFolder))
			{
				SetStatus(L("status_report_failed"));
				return;
			}
			System.IO.Directory.CreateDirectory(modDataFolder);
			string text = Path.Combine(modDataFolder, "mod-report.txt");
			File.WriteAllText(text, BuildReport(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			GUIUtility.systemCopyBuffer = text;
			SetStatus(string.Format(CultureInfo.InvariantCulture, L("status_report_written"), text));
			Debug.Log((object)("[ModManager] report written to " + text));
		}
		catch (Exception ex)
		{
			SetStatus(string.Format(CultureInfo.InvariantCulture, L("status_report_failed_reason"), ex.Message));
			Debug.LogError((object)("[ModManager] report export failed: " + ex));
		}
	}

	private static string BuildReport()
	{
		List<LoadedMod> mods = ModLoader.Mods;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Probably Stolen - installed mods");
		stringBuilder.AppendLine("generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("mods folder: " + ModLoader.ModsPath);
		stringBuilder.AppendLine("count: " + mods.Count.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("restart required: " + (ModLoader.RestartRequired ? "yes" : "no"));
		stringBuilder.AppendLine();
		for (int i = 0; i < mods.Count; i++)
		{
			stringBuilder.AppendLine("----------------------------------------");
			stringBuilder.Append(ReportOf(mods[i]));
			stringBuilder.AppendLine();
		}
		return stringBuilder.ToString();
	}

	private static string ReportOf(LoadedMod mod)
	{
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Invalid comparison between Unknown and I4
		StringBuilder stringBuilder = new StringBuilder();
		ModManifest manifest = mod.Manifest;
		stringBuilder.AppendLine("id: " + manifest.ID);
		stringBuilder.AppendLine("name: " + manifest.Name);
		stringBuilder.AppendLine("version: " + manifest.ModVersion);
		stringBuilder.AppendLine("author: " + manifest.Author);
		stringBuilder.AppendLine("source: " + ((object)mod.Source).ToString() + (((int)mod.Source == 1) ? (" (" + mod.WorkshopId.ToString(CultureInfo.InvariantCulture) + ")") : ""));
		stringBuilder.AppendLine("enabled: " + (mod.IsEnabled ? "yes" : "no"));
		stringBuilder.AppendLine("trust: " + ((object)mod.TrustState).ToString() + (string.IsNullOrEmpty(mod.TrustNote) ? "" : (" (" + mod.TrustNote + ")")));
		stringBuilder.AppendLine("verdict: " + ((object)mod.ListVerdict).ToString());
		stringBuilder.AppendLine("fingerprint: " + ((mod.Fingerprint != null) ? mod.Fingerprint.Combined : ""));
		stringBuilder.AppendLine("folder: " + mod.FolderPath);
		stringBuilder.AppendLine("capabilities: " + ((manifest.Capabilities.Count == 0) ? "none" : string.Join(", ", manifest.Capabilities.ToArray())));
		stringBuilder.AppendLine("prerequisites: " + ((manifest.Prerequisites.Count == 0) ? "none" : string.Join(", ", manifest.Prerequisites.ToArray())));
		stringBuilder.AppendLine("game versions: " + ((manifest.GameVersions.Count == 0) ? "any" : string.Join(", ", manifest.GameVersions.ToArray())));
		if (!string.IsNullOrEmpty(manifest.Description))
		{
			stringBuilder.AppendLine("description: " + manifest.Description);
		}
		if (mod.UnlistedDlls != null && mod.UnlistedDlls.Count > 0)
		{
			stringBuilder.AppendLine("unlisted dlls: " + string.Join(", ", mod.UnlistedDlls.ToArray()));
		}
		if (!string.IsNullOrEmpty(mod.LoadError))
		{
			stringBuilder.AppendLine("load error: " + mod.LoadError);
		}
		if (mod.LastScan == null)
		{
			stringBuilder.AppendLine("scan: not scanned");
		}
		else
		{
			if (mod.LastScan.Error != null)
			{
				stringBuilder.AppendLine("scan error: " + mod.LastScan.Error);
			}
			stringBuilder.AppendLine("scan methods: " + mod.LastScan.MethodsScanned.ToString(CultureInfo.InvariantCulture));
			stringBuilder.AppendLine("scan capabilities: " + ((mod.LastScan.Capabilities.Count == 0) ? "none" : string.Join(", ", ToArray(mod.LastScan.Capabilities))));
			if (mod.LastScan.DeprecatedCapabilities.Count > 0)
			{
				stringBuilder.AppendLine("deprecated capabilities: " + string.Join(", ", mod.LastScan.DeprecatedCapabilities.ToArray()));
			}
			AppendReportFindings(stringBuilder, "hard flags", mod.LastScan.HardFlags);
			AppendReportFindings(stringBuilder, "findings", mod.LastScan.Findings);
			AppendReportFindings(stringBuilder, "pending", mod.LastScan.Pending);
		}
		return stringBuilder.ToString();
	}

	private static void AppendReportFindings(StringBuilder sb, string title, List<ModScanFinding> findings)
	{
		if (findings == null || findings.Count == 0)
		{
			return;
		}
		sb.AppendLine(title + ": " + findings.Count.ToString(CultureInfo.InvariantCulture));
		if (!ModManagerSettings.VerboseDetail)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
			for (int i = 0; i < findings.Count; i++)
			{
				string key = findings[i].Kind ?? "?";
				dictionary.TryGetValue(key, out var value);
				dictionary[key] = value + 1;
			}
			{
				foreach (KeyValuePair<string, int> item in dictionary)
				{
					sb.Append("  - ").Append(item.Key).Append(" x")
						.AppendLine(item.Value.ToString(CultureInfo.InvariantCulture));
				}
				return;
			}
		}
		for (int j = 0; j < findings.Count; j++)
		{
			ModScanFinding val = findings[j];
			sb.Append("  - ").Append(val.Kind);
			if (!string.IsNullOrEmpty(val.Location))
			{
				sb.Append(" @ ").Append(val.Location);
			}
			if (!string.IsNullOrEmpty(val.Target))
			{
				sb.Append(" -> ").Append(val.Target);
			}
			sb.AppendLine();
		}
	}

	private static string[] ToArray(IEnumerable<string> values)
	{
		List<string> list = new List<string>();
		foreach (string value in values)
		{
			list.Add(value);
		}
		return list.ToArray();
	}

	private static void FixedWidth(RectTransform rt, float width, float height)
	{
		if (!((Object)(object)rt == (Object)null))
		{
			LayoutElement val = ((Component)rt).GetComponent<LayoutElement>();
			if ((Object)(object)val == (Object)null)
			{
				val = ((Component)rt).gameObject.AddComponent<LayoutElement>();
			}
			if (width > 0f)
			{
				val.minWidth = width;
				val.preferredWidth = width;
				val.flexibleWidth = 0f;
			}
			if (height > 0f)
			{
				val.minHeight = height;
				val.preferredHeight = height;
				val.flexibleHeight = 0f;
			}
		}
	}

	private static void Flexible(RectTransform rt, float width, float height)
	{
		if (!((Object)(object)rt == (Object)null))
		{
			LayoutElement val = ((Component)rt).GetComponent<LayoutElement>();
			if ((Object)(object)val == (Object)null)
			{
				val = ((Component)rt).gameObject.AddComponent<LayoutElement>();
			}
			val.flexibleWidth = width;
			val.flexibleHeight = height;
		}
	}
}
