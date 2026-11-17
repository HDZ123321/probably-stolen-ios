using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

// iOS 上没有 Addressables catalog（StreamingAssets/aa 里只有 StandaloneWindows64 的 bundle），
// 而 Unity.Localization 的表加载完全走 AddressablesInterface -> Addressables.LoadResourceLocationsAsync。
// 但 AssetRipper 已经把 bundle 里的 StringTable / SharedTableData / Locale 全部解成了
// Assets/Resources/emporium/localization/**.asset，所以这里用 Resources.Load 直接供表，
// 把 LocalizationSettings.StringDatabase / AssetDatabase / AvailableLocales 整体替换掉。
//
// 依赖的 virtual 面（已用 Cecil 逐条核对 method attributes）：
//   LocalizedDatabase<TTable,TEntry>: GetTableAsync / GetTable / IsTableLoaded / GetAllTables /
//                                     GetTableEntryAsync / GetTableEntry / OnLocaleChanged  -> OVERRIDABLE
//                                     PreloadOperation / ResetState                          -> SEALED
//   LocalizedStringDatabase:          GetLocalizedString(TableReference,...)                 -> OVERRIDABLE
//   PreloadOperation 是 sealed，但 LocalizedDatabase 实现了 IPreloadRequired，
//   派生类重新列出该接口并 new 一个同名属性，接口调用就会落到派生类（接口重实现）。

/// <summary>
/// 不依赖 Addressables 的 Locale 提供者。
/// 故意不实现 IPreloadRequired —— 基类 LocalesProvider 的 PreloadOperation 会调
/// AddressablesInterface.LoadAssetsWithLabel("Locale", ...)，在无 catalog 的 iOS 包上会失败。
/// </summary>
public sealed class MLocalesProvider : ILocalesProvider
{
    private readonly List<Locale> locales = new List<Locale>(16);

    public List<Locale> Locales
    {
        get { return locales; }
    }

    public void AddLocale(Locale locale)
    {
        if (locale == null || locales.Contains(locale))
        {
            return;
        }
        locales.Add(locale);
    }

    public bool RemoveLocale(Locale locale)
    {
        return locale != null && locales.Remove(locale);
    }

    public Locale GetLocale(LocaleIdentifier id)
    {
        string code = id.Code;
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }
        for (int i = 0; i < locales.Count; i++)
        {
            Locale locale = locales[i];
            if (locale == null)
            {
                continue;
            }
            if (string.Equals(locale.Identifier.Code, code, StringComparison.OrdinalIgnoreCase))
            {
                return locale;
            }
        }
        // 系统语言可能是 zh-Hans / pt-BR 之类带地区的写法，退到主语言再试一次。
        int dash = code.IndexOf('-');
        if (dash > 0)
        {
            string head = code.Substring(0, dash);
            for (int i = 0; i < locales.Count; i++)
            {
                Locale locale = locales[i];
                if (locale == null)
                {
                    continue;
                }
                string candidate = locale.Identifier.Code;
                if (string.IsNullOrEmpty(candidate))
                {
                    continue;
                }
                if (string.Equals(candidate, head, StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
                int candidateDash = candidate.IndexOf('-');
                if (candidateDash > 0 &&
                    string.Equals(candidate.Substring(0, candidateDash), head, StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
            }
        }
        return null;
    }
}

/// <summary>
/// 用 Resources.Load 供表的 LocalizedStringDatabase 替代品。
/// </summary>
public sealed class MResourceStringTableDatabase : LocalizedStringDatabase, IPreloadRequired
{
    public const string RESOURCE_ROOT = "emporium/localization/";

    private static readonly Dictionary<string, string> TableFolders =
        new Dictionary<string, string>(14, StringComparer.OrdinalIgnoreCase)
    {
        { "ClientName", "dialoguetables/clientname" },
        { "Dialogue", "dialoguetables/dialogue" },
        { "PhoneDialogue", "dialoguetables/phonedialogue" },
        { "Interactable", "interactable" },
        { "Hint", "tablehint" },
        { "Item", "tableitem" },
        { "MainMenu", "tablemainmenu" },
        { "Mechanic", "tablemechanic" },
        { "NetworkUpgrade", "tablenetwork" },
        { "NewGame", "tablenewgame" },
        { "PerkTable", "tableperk" },
        { "RepPerkTable", "tablerepperk" },
        { "Tutorial", "tabletutorial" },
        { "UI", "tableui" }
    };

    private static readonly Dictionary<string, string> GuidToName =
        new Dictionary<string, string>(14, StringComparer.OrdinalIgnoreCase)
    {
        { "d4e8a77185edad245b52ef9f623c4fb6", "ClientName" },
        { "07725c4f101d3ad4fb95b402af695f02", "Dialogue" },
        { "66a9bddb98cef014eb6a833108c418a3", "PhoneDialogue" },
        { "93fc43ec783557b4086801c3fab1fafc", "Interactable" },
        { "214c9de5fc65f374b9b1554f71b1db55", "Hint" },
        { "216477c064e2e5749b32947f7b40a919", "Item" },
        { "24240f2be6c8b6d47bff53b69918bf4b", "MainMenu" },
        { "332905d6768305f478dc6952f9f0ac7c", "Mechanic" },
        { "91c54b3ad804e624eaf631a413f9be0b", "NetworkUpgrade" },
        { "b0b38759848d236458ed2d4dd4d829bc", "NewGame" },
        { "90931c9e8308ea948981fef95a5fa7eb", "PerkTable" },
        { "1f325f4dfd14e6145bd45206cda287d0", "RepPerkTable" },
        { "86c36667b2e65ec4bbff38821dbacde4", "Tutorial" },
        { "c3f8e2fa01044e94e82ca0e98dc40850", "UI" }
    };

    private const string FALLBACK_LOCALE_CODE = "en";

    private static AsyncOperationHandle<T> Completed<T>(T result, string error)
    {
        return UnityEngine.AddressableAssets.Addressables.ResourceManager.CreateCompletedOperation(result, error);
    }

    /// <summary>
    /// 接口重实现：基类 PreloadOperation 是 sealed，但它会去 Addressables 里找 "Preload" 标签的表。
    /// 重新列出 IPreloadRequired 后，InitializationOperation.PreloadTables() 里的
    /// callvirt IPreloadRequired::get_PreloadOperation 会落到这里。
    /// </summary>
    AsyncOperationHandle IPreloadRequired.PreloadOperation
    {
        get { return Completed<MResourceStringTableDatabase>(this, null); }
    }

    public override AsyncOperationHandle<StringTable> GetTableAsync(TableReference tableReference, Locale locale)
    {
        StringTable table = LoadTable(tableReference, locale);
        string error = null;
        if (table == null)
        {
            error = "MResourceStringTableDatabase: no table for '" + DescribeReference(tableReference) +
                    "' (locale " + ResolveLocaleCode(locale) + ")";
        }
        return Completed(table, error);
    }

    public override StringTable GetTable(TableReference tableReference, Locale locale)
    {
        return LoadTable(tableReference, locale);
    }

    public override bool IsTableLoaded(TableReference tableReference, Locale locale)
    {
        return LoadTable(tableReference, locale) != null;
    }

    public override AsyncOperationHandle<IList<StringTable>> GetAllTables(Locale locale)
    {
        List<StringTable> result = new List<StringTable>(TableFolders.Count);
        foreach (KeyValuePair<string, string> pair in TableFolders)
        {
            StringTable table = LoadTableByName(pair.Key, locale);
            if (table != null)
            {
                result.Add(table);
            }
        }
        return Completed<IList<StringTable>>(result, null);
    }

    /// <summary>
    /// 基类实现会遍历 TableOperations 逐个 AddressablesInterface.Release，
    /// 这里没有缓存，直接清掉基类状态而不走释放。
    /// </summary>
    public override void OnLocaleChanged(Locale locale)
    {
    }

    private static StringTable LoadTable(TableReference tableReference, Locale locale)
    {
        string tableName = ResolveTableName(tableReference);
        if (string.IsNullOrEmpty(tableName))
        {
            return null;
        }
        return LoadTableByName(tableName, locale);
    }

    private static StringTable LoadTableByName(string tableName, Locale locale)
    {
        string folder;
        if (string.IsNullOrEmpty(tableName) || !TableFolders.TryGetValue(tableName, out folder))
        {
            return null;
        }
        string code = ResolveLocaleCode(locale);
        string path = RESOURCE_ROOT + folder + "/" + tableName + "_" + code;
        StringTable table = Resources.Load<StringTable>(path);
        if (table != null)
        {
            return table;
        }
        if (!string.Equals(code, FALLBACK_LOCALE_CODE, StringComparison.OrdinalIgnoreCase))
        {
            table = Resources.Load<StringTable>(RESOURCE_ROOT + folder + "/" + tableName + "_" + FALLBACK_LOCALE_CODE);
        }
        return table;
    }

    private static string ResolveTableName(TableReference tableReference)
    {
        switch (tableReference.ReferenceType)
        {
            case TableReference.Type.Name:
                return tableReference.TableCollectionName;
            case TableReference.Type.Guid:
                string guid = tableReference.TableCollectionNameGuid.ToString("N");
                string name;
                return GuidToName.TryGetValue(guid, out name) ? name : null;
            default:
                return null;
        }
    }

    private static string ResolveLocaleCode(Locale locale)
    {
        if (locale == null)
        {
            locale = LocalizationSettings.SelectedLocale;
        }
        if (locale == null)
        {
            locale = LocalizationSettings.ProjectLocale;
        }
        if (locale == null)
        {
            return FALLBACK_LOCALE_CODE;
        }
        string code = locale.Identifier.Code;
        return string.IsNullOrEmpty(code) ? FALLBACK_LOCALE_CODE : code;
    }

    private static string DescribeReference(TableReference tableReference)
    {
        switch (tableReference.ReferenceType)
        {
            case TableReference.Type.Name:
                return tableReference.TableCollectionName;
            case TableReference.Type.Guid:
                return "GUID:" + tableReference.TableCollectionNameGuid.ToString("N");
            default:
                return "<empty>";
        }
    }
}

/// <summary>
/// 游戏没有使用本地化 Asset（只有 PaperUI 读 PreloadOperation），这里给个空实现，
/// 避免 LocalizationSettings 初始化时去 Addressables 找 "Preload" 标签。
/// </summary>
public sealed class MEmptyAssetDatabase : LocalizedAssetDatabase, IPreloadRequired
{
    AsyncOperationHandle IPreloadRequired.PreloadOperation
    {
        get { return UnityEngine.AddressableAssets.Addressables.ResourceManager.CreateCompletedOperation<MEmptyAssetDatabase>(this, null); }
    }

    public override void OnLocaleChanged(Locale locale)
    {
    }
}

/// <summary>
/// 启动时把 LocalizationSettings 的三个数据库换成 Resources 版本。
/// </summary>
public static class MLocalizationBootstrap
{
    private static readonly string[] LocaleAssets =
    {
        "Chinese (Simplified) (zh)",
        "English (en)",
        "French (fr)",
        "German (de)",
        "Italian (it)",
        "Japanese (ja)",
        "Korean (ko)",
        "Polish (pl)",
        "Portuguese (Brazil) (pt-BR)",
        "Russian (ru)",
        "Spanish (es)"
    };

    private static bool installed;

    public static bool Installed
    {
        get { return installed; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (installed || !MPortSettings.IsTouchPlatform)
        {
            return;
        }
        installed = true;
        try
        {
            MLocalesProvider provider = new MLocalesProvider();
            int loaded = 0;
            for (int i = 0; i < LocaleAssets.Length; i++)
            {
                Locale locale = Resources.Load<Locale>(MResourceStringTableDatabase.RESOURCE_ROOT + LocaleAssets[i]);
                if (locale == null)
                {
                    Debug.LogWarning("[MLocalization] Missing locale asset: " + LocaleAssets[i]);
                    continue;
                }
                provider.AddLocale(locale);
                loaded++;
            }
            LocalizationSettings.AvailableLocales = provider;
            LocalizationSettings.StringDatabase = new MResourceStringTableDatabase();
            LocalizationSettings.AssetDatabase = new MEmptyAssetDatabase();
            Debug.Log("[MLocalization] Installed Resources-backed localization (" + loaded + " locales, " +
                      MResourceStringTableDatabase.RESOURCE_ROOT + ").");
        }
        catch (Exception ex)
        {
            Debug.LogError("[MLocalization] Failed to install Resources-backed localization: " + ex);
        }
    }
}
