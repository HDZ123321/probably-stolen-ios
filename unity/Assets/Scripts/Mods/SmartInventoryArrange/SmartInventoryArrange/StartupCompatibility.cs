using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class StartupCompatibility
{
	internal const string TestedGameVersion = "0.46D";

	private const BindingFlags AnyDeclared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly Dictionary<CompatFeature, CompatDiagnostic> Issues = new Dictionary<CompatFeature, CompatDiagnostic>();

	private static readonly HashSet<CompatFeature> Logged = new HashSet<CompatFeature>();

	private static readonly CompatFeature[] Features = (CompatFeature[])Enum.GetValues(typeof(CompatFeature));

	private static bool _started;

	private static int _disabled;

	internal static readonly Type[] PatchTypes = new Type[25]
	{
		typeof(SmartInsertSplitBegin),
		typeof(SmartInsertSplitCreated),
		typeof(SmartInsertSingleDrop),
		typeof(SmartInsertGroupDrop),
		typeof(NativeInsertUndoCapture),
		typeof(SmartInsertDragStart),
		typeof(FixedPlacementDrop),
		typeof(PostInsertNativeAccept),
		typeof(PostInsertSingleGesture),
		typeof(PostInsertGroupGesture),
		typeof(PostInsertQuickGesture),
		typeof(NativeArrangeUndoCapture),
		typeof(UnifiedMayUndoPatch),
		typeof(UnifiedCanUndoPatch),
		typeof(UnifiedUndoPatch),
		typeof(ContextInitPatch),
		typeof(ContextTriggerPatch),
		typeof(ContextSortOpenPatch),
		typeof(DisabledSortRightClickPatch),
		typeof(SettingsPointerGuard),
		typeof(SettingsEscapeGuard),
		typeof(FacilityDropPreview),
		typeof(PageRouteSingleDrop),
		typeof(PageRouteGroupDrop),
		typeof(PageRouteNativeSlot)
	};

	internal static IReadOnlyCollection<CompatDiagnostic> Diagnostics => Issues.Values;

	internal static bool HasDiagnostics => Issues.Count != 0;

	private static string CurrentGameVersion()
	{
		try
		{
			return Clean(Application.version ?? "").Trim();
		}
		catch
		{
			return "";
		}
	}

	private static (Version Number, char Revision)? ParseGameVersion(string value)
	{
		if (value.Length == 0)
		{
			return null;
		}
		char c = value[value.Length - 1];
		char c2 = ((c >= 'A' && c <= 'Z') ? c : ((c >= 'a' && c <= 'z') ? char.ToUpperInvariant(c) : '\0'));
		string text = ((c2 == '\0') ? value : value.Substring(0, value.Length - 1));
		if (text.Any((char c3) => c3 != '.' && (c3 < '0' || c3 > '9')) || !Version.TryParse(text, out Version result))
		{
			return null;
		}
		return (new Version(result.Major, result.Minor, Math.Max(0, result.Build), Math.Max(0, result.Revision)), c2);
	}

	internal static CompatCause Classify(CompatProbeSource source, string version)
	{
		int num;
		switch (source)
		{
		case CompatProbeSource.Harmony:
			return CompatCause.HarmonyLibrary;
		case CompatProbeSource.GameMetadata:
		{
			(Version, char)? tuple = ParseGameVersion(version);
			if (tuple.HasValue)
			{
				(Version, char) valueOrDefault = tuple.GetValueOrDefault();
				tuple = ParseGameVersion("0.46D");
				if (tuple.HasValue)
				{
					(Version, char) valueOrDefault2 = tuple.GetValueOrDefault();
					num = valueOrDefault.Item1.CompareTo(valueOrDefault2.Item1);
					if (num == 0)
					{
						num = valueOrDefault.Item2.CompareTo(valueOrDefault2.Item2);
					}
					break;
				}
			}
			goto default;
		}
		default:
			return CompatCause.Unknown;
		}
		if (num >= 0)
		{
			if (num <= 0)
			{
				return CompatCause.SameVersion;
			}
			return CompatCause.NewerGame;
		}
		return CompatCause.OlderGame;
	}

	internal static MemberInfo VerifyLookup(string member, Func<MemberInfo?> metadata, Func<MemberInfo?> harmony, Type? expectedField = null, bool fieldLookup = false)
	{
		MemberInfo memberInfo;
		try
		{
			memberInfo = metadata();
		}
		catch (AmbiguousMatchException error)
		{
			throw new CompatProbeFailure(member, CompatProbeSource.GameMetadata, error);
		}
		catch (Exception error2)
		{
			throw new CompatProbeFailure(member, CompatProbeSource.Unknown, error2);
		}
		if (memberInfo == null)
		{
			Exception error3 = ((fieldLookup || expectedField != null) ? ((MissingMemberException)new MissingFieldException(member)) : ((MissingMemberException)new MissingMethodException(member)));
			throw new CompatProbeFailure(member, CompatProbeSource.GameMetadata, error3);
		}
		if (expectedField != null && memberInfo is FieldInfo fieldInfo && fieldInfo.FieldType != expectedField)
		{
			throw new CompatProbeFailure(member, CompatProbeSource.GameMetadata, new MissingFieldException($"Field type changed: {member}; expected {expectedField}, found {fieldInfo.FieldType}."));
		}
		try
		{
			MemberInfo memberInfo2 = harmony();
			if (!object.Equals(memberInfo, memberInfo2))
			{
				throw new InvalidOperationException("AccessTools returned a different or missing member while CLR metadata matched.");
			}
			return memberInfo2;
		}
		catch (Exception error4)
		{
			throw new CompatProbeFailure(member, CompatProbeSource.Harmony, error4);
		}
	}

	private static MethodInfo LookupMethod<T>(string name, Type[]? args)
	{
		return (MethodInfo)VerifyLookup(typeof(T).Name + "." + name, () => (args != null) ? typeof(T).GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null) : typeof(T).GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic), () => HarmonyMethod<T>(name, args));
	}

	internal static FieldInfo LookupField<T>(string name, Type? expected = null)
	{
		return (FieldInfo)VerifyLookup(typeof(T).Name + "." + name, () => typeof(T).GetField(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic), () => HarmonyField<T>(name), expected, fieldLookup: true);
	}

	private static void VerifySortMethod(string name, Type[]? args)
	{
		VerifyLookup("InventorySortHelper." + name, () => (args != null) ? typeof(InventorySortHelper).GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null) : typeof(InventorySortHelper).GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic), () => HarmonySortMethod(name, args));
	}

	private static void VerifySortStore()
	{
		VerifyLookup("InventorySortHelper.undoSnapshots", () => typeof(InventorySortHelper).GetField("undoSnapshots", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic), HarmonySortStore, typeof(Dictionary<GameGridInventory, List<(GameItem, GridShape)>>), fieldLookup: true);
	}

	private static void VerifyOptionGetter()
	{
		VerifyLookup("EmporiumOption.SortMenuDisabled", () => typeof(EmporiumOption).GetProperty("SortMenuDisabled", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(nonPublic: true), HarmonyGetter);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static MethodInfo? HarmonyMethod<T>(string name, Type[]? args)
	{
		return AccessTools.DeclaredMethod(typeof(T), name, args, (Type[])null);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static FieldInfo? HarmonyField<T>(string name)
	{
		return AccessTools.Field(typeof(T), name);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static MethodInfo? HarmonySortMethod(string name, Type[]? args)
	{
		return AccessTools.DeclaredMethod(typeof(InventorySortHelper), name, args, (Type[])null);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static FieldInfo? HarmonySortStore()
	{
		return AccessTools.Field(typeof(InventorySortHelper), "undoSnapshots");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static MethodInfo? HarmonyGetter()
	{
		return AccessTools.PropertyGetter(typeof(EmporiumOption), "SortMenuDisabled");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string? HarmonyProvider()
	{
		string id = ModLoader.ModIdOfAssembly(typeof(AccessTools).Assembly);
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		string value = ModLoader.Mods.FirstOrDefault((LoadedMod mod) => mod.Manifest.ID == id)?.Manifest.Name;
		if (!string.IsNullOrWhiteSpace(value))
		{
			return Clean(value);
		}
		return null;
	}

	private static string? KnownHarmonyProvider()
	{
		try
		{
			return HarmonyProvider();
		}
		catch
		{
			return null;
		}
	}

	private static int Bit(CompatFeature feature)
	{
		return 1 << (int)feature;
	}

	private static int Prerequisites(CompatFeature feature)
	{
		switch (feature)
		{
		case CompatFeature.Undo:
			return Bit(CompatFeature.Scheduling);
		case CompatFeature.MakeRoom:
		case CompatFeature.AltPlacement:
			return Bit(CompatFeature.Undo) | Bit(CompatFeature.DragLifetime) | Prerequisites(CompatFeature.Undo);
		case CompatFeature.AfterInsert:
			return Bit(CompatFeature.Undo) | Prerequisites(CompatFeature.Undo);
		case CompatFeature.FacilityDrop:
			return Bit(CompatFeature.MakeRoom) | Prerequisites(CompatFeature.MakeRoom);
		case CompatFeature.ContentRouting:
			return Bit(CompatFeature.FacilityDrop) | Prerequisites(CompatFeature.FacilityDrop);
		case CompatFeature.DisabledMenu:
			return Bit(CompatFeature.Menu);
		default:
			return 0;
		}
	}

	internal static bool Available(CompatFeature feature)
	{
		return (_disabled & (Bit(feature) | Prerequisites(feature))) == 0;
	}

	internal static IEnumerable<CompatFeature> Affected(CompatFeature feature)
	{
		return Features.Where((CompatFeature f) => (Prerequisites(f) & Bit(feature)) != 0);
	}

	internal static CompatDiagnostic? Diagnostic(CompatFeature feature)
	{
		if (!Issues.TryGetValue(feature, out CompatDiagnostic value))
		{
			return (from f in Features
				where (Prerequisites(feature) & Bit(f)) != 0
				select (!Issues.TryGetValue(f, out CompatDiagnostic value2)) ? null : value2).FirstOrDefault((CompatDiagnostic x) => x != null);
		}
		return value;
	}

	private static string Clean(string value)
	{
		return value.Replace("\r", " ").Replace("\n", " ");
	}

	internal static void Disable(CompatFeature feature, string reason, MethodBase? target = null)
	{
		Disable(feature, reason, TargetName(target), null, CompatProbeSource.Unknown, target);
	}

	private static string TargetName(MethodBase? target)
	{
		Type type = target?.DeclaringType;
		object obj;
		if ((object)type == null)
		{
			obj = target?.Name;
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = type.Name + "." + target.Name;
		}
		return (string)obj;
	}

	private static void Disable(CompatFeature feature, string context, string member, Exception? error, CompatProbeSource source, MethodBase? target = null)
	{
		if (Issues.ContainsKey(feature))
		{
			return;
		}
		string owners = "";
		if (target != null)
		{
			try
			{
				Patches patchInfo = Harmony.GetPatchInfo(target);
				IEnumerable<string> enumerable = ((patchInfo != null) ? patchInfo.Owners.Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string x) => x, StringComparer.Ordinal) : null);
				owners = string.Join(", ", enumerable ?? Enumerable.Empty<string>());
			}
			catch
			{
			}
		}
		string text = CurrentGameVersion();
		CompatCause compatCause = Classify(source, text);
		string value = ((error == null) ? context : (context + ": " + error.Message));
		Issues.Add(feature, new CompatDiagnostic(feature, compatCause, text, Clean(member), error?.GetType().Name ?? "", Clean(value), (target == null) ? "unresolved" : (target.DeclaringType?.FullName + "." + target.Name), owners, (compatCause == CompatCause.HarmonyLibrary) ? KnownHarmonyProvider() : null));
		_disabled |= Bit(feature);
		Flush();
	}

	internal static bool Fail(CompatFeature feature, string context, string member, Exception error, MethodBase? target = null)
	{
		for (Exception ex = error; ex != null; ex = ex.InnerException)
		{
			if (ex is CompatProbeFailure compatProbeFailure)
			{
				Disable(feature, context, compatProbeFailure.Member, compatProbeFailure.InnerException, compatProbeFailure.SourceOfFailure, target);
				return false;
			}
		}
		Exception baseException = error.GetBaseException();
		Disable(feature, context, (member.Length == 0 && baseException is MissingMemberException) ? baseException.Message : member, baseException, CompatProbeSource.Unknown, target);
		return false;
	}

	internal static void Flush()
	{
		if (MonoLog.Logger == null)
		{
			return;
		}
		foreach (KeyValuePair<CompatFeature, CompatDiagnostic> issue in Issues)
		{
			if (Logged.Add(issue.Key))
			{
				CompatDiagnostic value = issue.Value;
				MonoLog.Warning(string.Format("SIA_COMPAT_DISABLED feature={0}; category={1}; gameVersion={2}; testedGameVersion={3}; member={4}; exception={5}; reason={6}; target={7}; patchOwners=[{8}] (diagnostic only, not attribution); dependentFeatures={9}; saved settings unchanged; restart after fixing compatibility.", issue.Key, value.Cause, value.GameVersion, "0.46D", value.Member, value.ExceptionType, value.Detail, value.Target, value.Owners, string.Join(",", Affected(issue.Key))));
			}
		}
	}

	internal static bool Use(CompatFeature f)
	{
		if (Available(f))
		{
			return true;
		}
		Flush();
		return false;
	}

	internal static void Start()
	{
		if (_started)
		{
			Flush();
			return;
		}
		_started = true;
		CheckScheduling(0, "ModHelper.StartCoroutine");
		CheckScheduling(1, "ModHelper.RunInBackground");
		CheckScheduling(2, "InventorySortHelper.IsAnchored");
		CheckScheduling(3, "InventorySortHelper.undoSnapshots");
		Type[] patchTypes = PatchTypes;
		foreach (Type patch in patchTypes)
		{
			Prepare(TypeFeature(patch), patch);
		}
		Flush();
	}

	private static void CheckScheduling(int check, string member)
	{
		if (!Available(CompatFeature.Scheduling))
		{
			return;
		}
		try
		{
			CheckSchedulingMember(check);
		}
		catch (Exception error)
		{
			Fail(CompatFeature.Scheduling, "Scheduling preflight", member, error);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void CheckSchedulingMember(int check)
	{
		switch (check)
		{
		case 0:
			LookupMethod<ModHelper>("StartCoroutine", new Type[2]
			{
				typeof(string),
				typeof(IEnumerator)
			});
			break;
		case 1:
			LookupMethod<ModHelper>("RunInBackground", new Type[3]
			{
				typeof(string),
				typeof(Action<CancellationToken>),
				typeof(Action)
			});
			break;
		case 2:
			VerifySortMethod("IsAnchored", new Type[1] { typeof(GameItem) });
			break;
		case 3:
			VerifySortStore();
			break;
		}
	}

	internal static CompatFeature TypeFeature(Type patch)
	{
		switch (patch.Name)
		{
		case "SmartInsertDragStart":
			return CompatFeature.DragLifetime;
		case "FacilityDropPreview":
			return CompatFeature.FacilityDrop;
		case "PageRouteNativeSlot":
		case "PageRouteSingleDrop":
		case "PageRouteGroupDrop":
			return CompatFeature.ContentRouting;
		case "FixedPlacementDrop":
			return CompatFeature.AltPlacement;
		case "DisabledSortRightClickPatch":
			return CompatFeature.DisabledMenu;
		case "ContextSortOpenPatch":
		case "ContextTriggerPatch":
		case "ContextInitPatch":
			return CompatFeature.Menu;
		case "SettingsPointerGuard":
		case "SettingsEscapeGuard":
			return CompatFeature.SettingsInput;
		case "UnifiedMayUndoPatch":
		case "UnifiedCanUndoPatch":
		case "UnifiedUndoPatch":
		case "NativeArrangeUndoCapture":
			return CompatFeature.Undo;
		case "PostInsertGroupGesture":
		case "PostInsertNativeAccept":
		case "PostInsertQuickGesture":
		case "PostInsertSingleGesture":
			return CompatFeature.AfterInsert;
		default:
			return CompatFeature.MakeRoom;
		}
	}

	private static MethodInfo Need<T>(string name, params Type[] args)
	{
		return LookupMethod<T>(name, args);
	}

	private static MethodInfo Unique<T>(string name)
	{
		string text = typeof(T).Name + "." + name;
		MethodInfo[] array = (from m in typeof(T).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == name
			select m).ToArray();
		if (array.Length != 1)
		{
			throw new CompatProbeFailure(text, CompatProbeSource.GameMetadata, new MissingMethodException($"Expected one {text} target, found {array.Length}."));
		}
		return array[0];
	}

	private static void Fields<T>(params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			LookupField<T>(names[i]);
		}
	}

	internal static bool Prepare(CompatFeature feature, Type patch)
	{
		if (!Available(feature))
		{
			return false;
		}
		try
		{
			switch (patch.Name)
			{
			case "SmartInsertSplitBegin":
			case "SmartInsertSplitCreated":
				Need<GameItem>("GetSplitItem", new Type[1] { typeof(int) });
				LookupMethod<DirectoryMaster>("Item", new Type[2]
				{
					typeof(string),
					typeof(bool)
				});
				break;
			case "FixedPlacementDrop":
				Need<ItemMouseDragHandler>("EndDrag", new Type[1] { typeof(bool) });
				Fields<ItemMouseDragHandler>(new string[5] { "currentItem", "currentRemove", "lastInventory", "lastItem", "lastSlot" });
				break;
			case "SmartInsertSingleDrop":
			case "PostInsertSingleGesture":
				Unique<ItemMouseDragHandler>("EndDrag");
				Fields<ItemMouseDragHandler>(new string[5] { "currentItem", "currentRemove", "lastInventory", "lastItem", "lastSlot" });
				break;
			case "SmartInsertGroupDrop":
			case "PostInsertGroupGesture":
				Need<ItemMultiSelectHandler>("EndGroupDrag", Array.Empty<Type>());
				Need<ItemMultiSelectHandler>("IsPreciseModifierHeld", Array.Empty<Type>());
				Fields<ItemMultiSelectHandler>(new string[1] { "selectedItems" });
				break;
			case "SmartInsertDragStart":
				Need<ItemMouseDragHandler>("StartDrag", Array.Empty<Type>());
				Need<ItemMultiSelectHandler>("StartGroupDrag", Array.Empty<Type>());
				break;
			case "NativeInsertUndoCapture":
			case "PostInsertNativeAccept":
				Unique<SlotMarker>("TryAcceptOnce");
				break;
			case "PostInsertQuickGesture":
				Need<ItemQuickTransferHandler>("OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) });
				Fields<ItemQuickTransferHandler>(new string[2] { "currentItem", "isQuickTransfer" });
				Need<ItemQuickTransferAltHandler>("OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) });
				Fields<ItemQuickTransferAltHandler>(new string[2] { "currentItem", "isQuickTransfer" });
				Need<ItemQuickTransferAltHandler1>("OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) });
				Fields<ItemQuickTransferAltHandler1>(new string[2] { "currentItem", "isQuickTransfer" });
				break;
			case "UnifiedMayUndoPatch":
			case "UnifiedCanUndoPatch":
			case "UnifiedUndoPatch":
			case "NativeArrangeUndoCapture":
				VerifySortMethod((patch == typeof(NativeArrangeUndoCapture)) ? "Sort" : ((patch == typeof(UnifiedMayUndoPatch)) ? "MayUndo" : ((patch == typeof(UnifiedCanUndoPatch)) ? "CanUndo" : "Undo")), null);
				VerifySortStore();
				break;
			case "PageRouteSingleDrop":
				Need<ItemMouseDragHandler>("EndDrag", new Type[1] { typeof(bool) });
				Fields<ItemMouseDragHandler>(new string[4] { "currentItem", "lastInventory", "lastItem", "currentRemove" });
				break;
			case "PageRouteGroupDrop":
				Need<ItemMultiSelectHandler>("EndGroupDrag", Array.Empty<Type>());
				Need<ItemMultiSelectHandler>("IsPreciseModifierHeld", Array.Empty<Type>());
				Fields<ItemMultiSelectHandler>(new string[1] { "selectedItems" });
				break;
			case "PageRouteNativeSlot":
				Need<GameItem>("TryFindOneValidInventorySlot", new Type[1] { typeof(GameItem) });
				break;
			case "FacilityDropPreview":
				LookupMethod<RichTextGenerator>("InsertItemInOtherItem", new Type[4]
				{
					typeof(GameItem),
					typeof(GameItem),
					typeof(bool),
					typeof(RichTextBuilder)
				});
				break;
			case "DisabledSortRightClickPatch":
				Unique<ItemContextHandler>("OnEventPress");
				VerifyOptionGetter();
				break;
			case "ContextSortOpenPatch":
			case "ContextTriggerPatch":
			case "ContextInitPatch":
				Unique<ItemContextHandler>((patch == typeof(ContextInitPatch)) ? "OnEventInit" : ((patch == typeof(ContextTriggerPatch)) ? "TriggerButton" : "TryOpenSortMenu"));
				Fields<ItemContextHandler>(new string[5] { "sortWindow", "currentInventory", "textColor", "buttonSortSmallEnd", "buttonSortUndo" });
				Fields<GridPixelElement>(new string[2] { "_xSpacing", "_ySpacing" });
				Fields<RichTextElement>(new string[4] { "leftPadding", "rightPadding", "topPadding", "bottomPadding" });
				MenuAccess.Validate();
				break;
			case "SettingsEscapeGuard":
				Unique<WindowsHandler>("Cancel");
				break;
			case "SettingsPointerGuard":
				if (!typeof(TreeNodeRender).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public).Any((MethodInfo m) => m.Name == "OnPointerDown"))
				{
					throw new CompatProbeFailure("TreeNodeRender.OnPointerDown", CompatProbeSource.GameMetadata, new MissingMethodException("TreeNodeRender.OnPointerDown"));
				}
				break;
			}
			return true;
		}
		catch (Exception error)
		{
			return Fail(feature, "Patch preflight: " + patch.Name, patch.Name, error);
		}
	}

	internal static Exception? Cleanup(CompatFeature feature, Exception? error, MethodBase? original)
	{
		if (error != null)
		{
			Fail(feature, "Patch registration failed", TargetName(original), error, original);
		}
		return null;
	}
}
