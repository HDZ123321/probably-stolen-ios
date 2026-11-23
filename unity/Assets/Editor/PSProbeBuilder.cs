using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows 探针构建入口：把移植层里所有 #if UNITY_EDITOR || PS_PROBE 的排查代码一起编进去，
// 用 -mprobeui / -mdumpui / -mtestdragbar 之类的命令行 flag 在 PC 上把 iOS 才有的行为跑一遍。
//
// 为什么要有这个入口：MDebugUIProbe 那一套反射 dump 现在整份被 PS_PROBE 包住，
// 正式 iOS 包由 iOSBuilder 摘掉符号后连类都不存在。但排查时又必须能编出带探针的包，
// 手改 PlayerSettings 里的符号很容易忘（上次就是这样把探针漏进正式包的），所以给它一个
// 独立入口：进来加符号、构建、出去之前把符号还原成进来时的样子。
//
// 命令行：
//   Unity -quit -batchmode -nographics -projectPath <repo>/unity \
//         -executeMethod PSProbeBuilder.BuildWindows -logFile -
//
// 环境变量（都可省略）：
//   PS_PROBE_OUTPUT   输出 exe 路径（默认 <repo>/../probe_win/ProbablyStolen.exe）
//   PS_PROBE_SCENES   逗号分隔的场景列表（默认沿用 iOSBuilder 的两场）
public static class PSProbeBuilder
{
    private const string DEFAULT_OUTPUT = "probe_win/ProbablyStolen.exe";

    private static readonly string[] DefaultScenes =
    {
        "Assets/Scenes/EmporiumMenu.unity",
        "Assets/Scenes/InventoryScene.unity"
    };

    [MenuItem("Probably Stolen/Probe/Build Windows Probe")]
    public static void BuildWindows()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string output = Env("PS_PROBE_OUTPUT", Path.Combine(repoRoot, "..", DEFAULT_OUTPUT));

        BuildTargetGroup group = BuildTargetGroup.Standalone;
        bool hadSymbol = PSScriptingDefines.HasProbe(group);

        Debug.Log("[PSProbeBuilder] repo=" + repoRoot);
        Debug.Log("[PSProbeBuilder] output=" + output);
        Debug.Log("[PSProbeBuilder] probe symbol already present=" + hadSymbol);

        PSScriptingDefines.SetProbe(group, true);
        try
        {
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ResolveScenes(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = group,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("[PSProbeBuilder] result=" + summary.result +
                      " size=" + summary.totalSize +
                      " errors=" + summary.totalErrors +
                      " warnings=" + summary.totalWarnings +
                      " duration=" + summary.totalTime);

            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[PSProbeBuilder] probe player ready at " + output);
        }
        finally
        {
            // 探针符号不能留在工程里：下一个人从编辑器里点「Build Xcode Project」时
            // iOS 组的符号由 iOSBuilder 自己清，但 Standalone 组没人管，留着会让
            // 之后任何 PC 构建都带上探针。
            if (!hadSymbol)
            {
                PSScriptingDefines.SetProbe(group, false);
            }
        }

        EditorApplication.Exit(0);
    }

    private static string[] ResolveScenes()
    {
        string overrideList = Environment.GetEnvironmentVariable("PS_PROBE_SCENES");
        List<string> scenes;
        if (!string.IsNullOrEmpty(overrideList))
        {
            scenes = overrideList
                .Split(',')
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();
        }
        else
        {
            scenes = DefaultScenes.ToList();
        }

        scenes = scenes.Where(File.Exists).ToList();
        if (scenes.Count == 0)
        {
            throw new InvalidOperationException("[PSProbeBuilder] No scenes found to build.");
        }

        Debug.Log("[PSProbeBuilder] scenes: " + string.Join(", ", scenes));
        return scenes.ToArray();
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

            if (arg.Length > key.Length + 1 &&
                arg[0] == '-' &&
                arg.Substring(1, key.Length) == key &&
                arg[key.Length + 1] == '=')
            {
                return arg.Substring(key.Length + 2).Trim('"');
            }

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
