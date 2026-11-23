using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// GitHub Actions（以及本地 Unity）用的 iOS 构建入口。
//
// 命令行：
//   Unity -quit -batchmode -nographics -projectPath <repo>/unity \
//         -executeMethod iOSBuilder.Build -logFile -
//
// 环境变量（都可省略，省略时用下面的默认值）：
//   PS_BUNDLE_ID       覆盖 bundle identifier
//   PS_BUILD_NUMBER     覆盖 buildNumber
//   PS_VERSION          覆盖 bundleVersion
//   PS_OUTPUT           Xcode 工程输出目录（默认 <repo>/build/ios）
//   PS_DEVELOPMENT      1 = Development Build（默认 0）
//   PS_SYMBOLS          1 = 生成符号表（默认 1）
public static class iOSBuilder
{
    private const string DEFAULT_BUNDLE_ID = "com.questinggoose.probablystolen";
    private const string DEFAULT_VERSION = "0.46.0";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/EmporiumMenu.unity",
        "Assets/Scenes/InventoryScene.unity"
    };

    [MenuItem("Probably Stolen/iOS/Build Xcode Project")]
    public static void Build()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string output = Env("PS_OUTPUT", Path.Combine(repoRoot, "..", "build", "ios"));
        string bundleId = Env("PS_BUNDLE_ID", DEFAULT_BUNDLE_ID);
        string version = SanitizeShortVersion(Env("PS_VERSION", DEFAULT_VERSION));
        string buildNumber = Env("PS_BUILD_NUMBER", "1");
        bool development = Env("PS_DEVELOPMENT", "0") == "1";
        bool symbols = Env("PS_SYMBOLS", "1") == "1";

        Debug.Log("[iOSBuilder] repo=" + repoRoot);
        Debug.Log("[iOSBuilder] output=" + output);
        Debug.Log("[iOSBuilder] bundleId=" + bundleId + " version=" + version + " build=" + buildNumber);

        ApplyPlayerSettings(bundleId, version, buildNumber);

        // 正式包一律不带探针：MDebugUIProbe / MDebugAutoStart 整份在 #if UNITY_EDITOR || PS_PROBE
        // 里，摘掉符号后它们连类都不存在，包里不会留下那一整套反射 dump 代码。
        // 要出带探针的包走 PSProbeBuilder，那条路径会自己把符号加回去。
        PSScriptingDefines.SetProbe(BuildTargetGroup.iOS, false);

        System.IO.Directory.CreateDirectory(output);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = ResolveScenes(),
            locationPathName = output,
            target = BuildTarget.iOS,
            targetGroup = BuildTargetGroup.iOS,
            options = development ? BuildOptions.Development : BuildOptions.None
        };

        // symbols 在 PlayerSettings 里控制（iOS 符号表随 Xcode 工程生成），BuildOptions 没有对应项
        if (symbols)
        {
            Debug.Log("[iOSBuilder] Symbol generation requested (dSYM produced by Xcode archive step).");
        }

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log("[iOSBuilder] result=" + summary.result +
                  " size=" + summary.totalSize +
                  " errors=" + summary.totalErrors +
                  " warnings=" + summary.totalWarnings +
                  " duration=" + summary.totalTime);

        if (summary.result != BuildResult.Succeeded)
        {
            // batchmode 下必须显式给非零退出码，否则 CI 会当成功
            EditorApplication.Exit(1);
            return;
        }

        string xcodeProject = Path.Combine(output, "Unity-iPhone.xcodeproj");
        if (!System.IO.Directory.Exists(xcodeProject))
        {
            Debug.LogError("[iOSBuilder] Build succeeded but " + xcodeProject + " is missing.");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[iOSBuilder] Xcode project ready at " + xcodeProject);
        EditorApplication.Exit(0);
    }

    /// <summary>只跑设置，不构建。用于在 CI 里单独校验 PlayerSettings 是否正确落盘。</summary>
    [MenuItem("Probably Stolen/iOS/Apply Player Settings Only")]
    public static void ApplySettingsOnly()
    {
        ApplyPlayerSettings(
            Env("PS_BUNDLE_ID", DEFAULT_BUNDLE_ID),
            Env("PS_VERSION", DEFAULT_VERSION),
            Env("PS_BUILD_NUMBER", "1"));
        AssetDatabase.SaveAssets();
        Debug.Log("[iOSBuilder] PlayerSettings applied.");
    }

    private static void ApplyPlayerSettings(string bundleId, string version, string buildNumber)
    {
        PlayerSettings.companyName = "Questing Goose Studio";
        PlayerSettings.productName = "Probably Stolen";
        PlayerSettings.bundleVersion = version;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundleId);
        PlayerSettings.iOS.buildNumber = buildNumber;

        // IL2CPP + .NET Standard 2.0（与 PC 版 apiCompatibilityLevel 3 一致）
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard_2_0);
        PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.Low);

        // iPad 优先：只允许横屏，靠 MPortSettings 做填充/黑边两档
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.iOS.requiresFullScreen = true;

        // 全屏横屏游戏不能留状态栏：requiresFullScreen 只约束「不许分屏」，
        // 状态栏仍然会画在屏幕顶端，把 16:9 的黑边区挤歪、也在刘海/圆角机型的
        // safe area 之外多出一条不可控的占位。ipa-15 的 Info.plist 里
        // UIStatusBarHidden 是 false，就是漏了这一行。
        PlayerSettings.statusBarHidden = true;
        PlayerSettings.iOS.statusBarStyle = iOSStatusBarStyle.LightContent;

        PlayerSettings.iOS.targetOSVersionString = "12.0";
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPadOnly;
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;

        // 手柄/键鼠都不需要，触屏由 MInput + MGestureDriver 接管（纯手势，无屏幕按钮）
        PlayerSettings.iOS.hideHomeButton = true;
        PlayerSettings.iOS.exitOnSuspend = false;

        // 120Hz ProMotion（MDisplay 里也按 refreshRate 自适应）
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;
        PlayerSettings.iOS.appleDeveloperTeamID = Env("PS_TEAM_ID", string.Empty);

        // Metal
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { UnityEngine.Rendering.GraphicsDeviceType.Metal });

        PlayerSettings.colorSpace = ColorSpace.Gamma;

        EditorBuildSettings.scenes = ScenePaths
            .Where(File.Exists)
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();

        AssetDatabase.SaveAssets();
    }

    private static string[] ResolveScenes()
    {
        List<string> scenes = ScenePaths.Where(File.Exists).ToList();
        if (scenes.Count == 0)
        {
            // 兜底：从 EditorBuildSettings 里取已启用的场景
            scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToList();
        }
        if (scenes.Count == 0)
        {
            throw new InvalidOperationException("[iOSBuilder] No scenes found to build.");
        }
        Debug.Log("[iOSBuilder] scenes: " + string.Join(", ", scenes));
        return scenes.ToArray();
    }

    /// <summary>
    /// 取参数：优先环境变量，其次命令行 `-KEY value` / `-KEY=value`
    /// （game-ci 的 customParameters 是追加到命令行的，不是环境变量）。
    /// </summary>
    // iOS 的 CFBundleShortVersionString 只接受点分数字（"0.46D" 这种会直接抛 UnityException）。
    private static string SanitizeShortVersion(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return DEFAULT_VERSION;
        }

        StringBuilder sb = new StringBuilder(raw.Length);
        bool lastWasDot = true;
        for (int i = 0; i < raw.Length; i++)
        {
            char ch = raw[i];
            if (ch >= '0' && ch <= '9')
            {
                sb.Append(ch);
                lastWasDot = false;
            }
            else if (!lastWasDot)
            {
                sb.Append('.');
                lastWasDot = true;
            }
        }

        string cleaned = sb.ToString().Trim('.');
        if (cleaned.Length == 0)
        {
            return DEFAULT_VERSION;
        }

        if (cleaned.Length > 18)
        {
            cleaned = cleaned.Substring(0, 18).TrimEnd('.');
        }

        return cleaned;
    }

    private static string Env(string key, string fallback)
    {
        string value = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrEmpty(value))
        {
            return value;
        }

        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (arg.Length == 0)
            {
                continue;
            }

            // -PS_OUTPUT=path
            if (arg.Length > key.Length + 1 &&
                arg[0] == '-' &&
                arg.Substring(1, key.Length) == key &&
                arg[key.Length + 1] == '=')
            {
                return arg.Substring(key.Length + 2).Trim('"');
            }

            // -PS_OUTPUT path
            if (arg.Length == key.Length + 1 &&
                arg[0] == '-' &&
                arg.Substring(1) == key &&
                i + 1 < args.Length)
            {
                return args[i + 1].Trim('"');
            }
        }

        return fallback;
    }
}
