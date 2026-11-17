# Probably Stolen — iPad (iOS) 移植

把 Steam 版《Probably Stolen》(Unity 2021.3.45f2 / Mono，本地升级到 2022.3.35f1c1) 移植到 iOS，针对 iPad 横屏 + 触屏重做输入与显示层。mod 系统在 iOS 上禁用。

## 目录

```
repo/
  unity/                        Unity 工程（从游戏包 AssetRipper 导出后改造）
    Assets/
      Scripts/Mobile/           iPad 适配层（新增）
        MInput.cs               输入门面：触摸 → 鼠标/键盘语义
        MGestureDriver.cs       双指滚动 / 双指轻点右键 / 三指轻点 Esc
        MVirtualKeys.cs         屏幕虚拟按键面板
        MKeyButton.cs           单个虚拟按键
        MDisplay.cs             画质档、帧率、SafeArea
        MPortSettings.cs        平台能力开关、宽高比模式、UI 缩放
        MCanvasTuner.cs         运行时改写场景里的 CanvasScaler
        MLocalization.cs        Resources 版本地化后端（绕过 Addressables）
      Editor/iOSBuilder.cs      CI 构建入口（PlayerSettings + BuildPipeline）
      link.xml                  IL2CPP 保留清单
    Packages/manifest.json      保持零 registry 包（第三方全走 Assets/Plugins）
    ProjectSettings/            iOS target / IL2CPP / 横屏锁定
  .github/workflows/ios-build.yml   macOS runner：Unity → Xcode → 未签名 IPA
```

## 相对 PC 版做了什么

### 输入
PC 版 43 个文件里有 213 处 `Input.*`（`mousePosition` 82、`GetKeyDown` 67、`GetKey` 29、`GetMouseButtonDown` 25 …），零 `UNITY_IOS` 条件编译。改成 `MInput` 门面：

- iOS 上 Unity 已把单指触摸映射成鼠标光标 + 左键，所以 `mousePosition` / `GetMouseButton(0)` 直接转发 `UnityEngine.Input`。
- 触摸表达不了的三样由手势层补：**双指拖动 = 滚轮**、**双指轻点 = 右键**、**三指轻点 = Esc**。
- 键盘绑定（`KeyBindHelper` 18 个 + `toolbox_slot_1..9`）由 `MVirtualKeys` 映射成屏幕按钮，走 `MInput.PressVirtual` / `ReleaseVirtual`。按钮按当前绑定实时解析，改键后立刻跟随。
- 虚拟键面板可收起（左上角 ⌧），左上角按钮挂在 SafeArea 上、不随面板隐藏，否则收起来就点不回来。

### 显示
- PC 版 `LetterboxManager.ComputeGameArea` 硬编码 16:9，iPad 的 4:3 / 1.43:1 会被塞进中带。改为 `MPortSettings.ComputeGameArea`：**Fill**（铺满，默认）或 **Letterbox 16:9**（保留原观感），设置菜单可切。
- `EmporiumEntry.UpdateScaleFactor` 原来按高度算（1080/540=2），4:3 填充模式下横向会撑爆。触屏平台改成按宽度算。
- 场景里 7 处 `CanvasScaler` 全是 1920x1080 + `matchWidthOrHeight=0`（按宽度），由 `MCanvasTuner` 运行时改成 0.5 折中，不动场景文件。
- `EmporiumOption` 里 `Screen.SetResolution` / `Screen.resolutions` / `fullscreenMode` 全部在 iOS 短路（`MPortSettings.CanChangeResolution == false`）；设置菜单把「分辨率/全屏」两项换成「画面填充方式 / 画质档」。
- 默认画质 `Medium`（QualitySettings 6 档里的索引 2），可在设置里调；帧率上限 60（ProMotion 设备 120）。

### Steam / 平台
- `SteamManager` 恒 `Initialized == false`，不再 `RestartAppIfNecessary` / `Init` / `RunCallbacks`。
- `AchievementTracker` 改成写本地 ES3 文件（`achievements.es3`），22 个 `CheckXxx` 业务判定原样保留。
- `LocHelper.DetectPlayerLocale` 直接走 `Application.systemLanguage`。
- `ModWorkshop` / `ModSteamAuth` / `ModSteamGuard` 降级为 no-op stub，签名不变（42 处调用点不动）。
- 删除 `com.rlabrecque.steamworks.net.dll`、`SingularityGroup.HotReload*.dll`。

### 本地化
`Unity.Localization` 的表加载完全依赖 Addressables（`AddressablesInterface` 的 `internal virtual` 无法跨程序集 override），而 iOS 包里没有 iOS 的 catalog。但 AssetRipper 已把 bundle 内容解成了 `Assets/Resources/emporium/localization/**.asset`，所以新增 `MResourceStringTableDatabase : LocalizedStringDatabase`：

- override `GetTableAsync` / `GetTable` / `IsTableLoaded` / `GetAllTables` → `Resources.Load<StringTable>("emporium/localization/<dir>/<Table>_<locale>")`。
- `PreloadOperation` 在基类是 **sealed**，用**接口重实现**（`class X : LocalizedStringDatabase, IPreloadRequired`）接管 `InitializationOperation.PreloadTables()` 里的 `callvirt IPreloadRequired::get_PreloadOperation`。
- 支持 GUID 表引用（场景里 1209 个 `LocalizeStringEvent` 用的是 `GUID:24240f2be6c8b6d47bff53b69918bf4b` = MainMenu）。
- `MLocalesProvider : ILocalesProvider` 手动塞 11 个 Locale 资产，**故意不实现 `IPreloadRequired`**（否则基类会去 Addressables 找 `"Locale"` 标签）。
- 覆盖 `LocHelper.Get` 的 5714 处调用点与 1209 个场景组件，无需改业务代码。

### Shader
AssetRipper 导出的 66 个 shader 全是 `//DummyShaderTextExporter` 占位（frag 直接 return 白），原包 `m_Script` 长度为 0 也没源码。按实际引用重写 9 个，guid 全部保留：

| shader | 用途 |
| --- | --- |
| `TextMeshPro_Distance Field` | SDF 字体（`fwidth` 抗锯齿 + outline + underlay） |
| `TextMeshPro_Bitmap` | bitmap 字体 |
| `TextMeshPro_Sprite` | 图标图集 |
| `TextMeshPro_Mobile_Distance Field` | CJK fallback（去掉 bevel/specular/glow） |
| `Sprites_SolidBlend` | 顾客剪影单色化（`_SolidBlend` / `_SolidColor`） |
| `UI_Grayscale` | 灰度 |
| `UI_ScratchReveal` | 刮刮卡遮罩（`_MaskTex` 由 `ScratchInput` 注入 56×56 RT） |
| `Emporium_ScratchBrushPixel` | 刮擦笔刷（`GL.Begin(4)` 叠加到 ARGB32 蒙版） |
| `QFSW_Blur` | 9-tap 盒式模糊 |

其余 25 个 `Hidden_PostProcessing_*` 与 EPOOutline 的 13 个 shader 零引用，保留占位不动。

### mod
`ModLoader.Awake()` 在非桌面平台直接早退（IL2CPP 无 JIT，`Assembly.LoadFrom` + `Harmony.PatchAll` 不可用）。代码路径保留，避免 22 个引用 Mod 系统的文件编译断裂。

## 构建

工程已被 Unity 2022.3.35f1c1 打开并升级过（`ProjectSettings/ProjectVersion.txt` 记的就是它）。2021.3.45f2 的原始状态在 git 历史 `a6f1bf3`。

### 本地（Unity 2022.3.35f1c1 + iOS 模块）

```bash
# 只应用 PlayerSettings，不构建
Unity -quit -batchmode -nographics -projectPath repo/unity \
      -executeMethod iOSBuilder.ApplySettingsOnly -logFile -

# 完整构建 Xcode 工程
Unity -quit -batchmode -nographics -projectPath repo/unity \
      -executeMethod iOSBuilder.Build -logFile - \
      -PS_OUTPUT "$(pwd)/build/ios"
```

`iOSBuilder` 认环境变量，也认 `-KEY=value` / `-KEY value` 命令行参数：`PS_OUTPUT`、`PS_BUNDLE_ID`、`PS_VERSION`、`PS_BUILD_NUMBER`、`PS_TEAM_ID`、`PS_DEVELOPMENT`、`PS_SYMBOLS`。

### GitHub Actions

Windows 上没有 `xcodebuild`，所以流水线拆成两段：Unity 侧在本地跑（本机 `Unity_lic.ulf` 绑了网卡 MAC，runner 上激活不了），Xcode 侧交给 macOS runner。

**`ipa-from-xcode.yml`（实际出包用的）**

1. 本地 `iOSBuilder.Build` 出 `build/ios`，打成 `ios-xcode.tar.gz`（约 458MB）挂到 Release `xcode-2022.3.35f1`。
2. `workflow_dispatch` 触发：runner 从该 Release 拉 tar.gz → 解压 → `xcodebuild archive`（`CODE_SIGNING_ALLOWED=NO`）→ 打包 `Payload/` 成未签名 `.ipa` → 建 Release `ipa-<run_number>` 挂上去。

```bash
gh workflow run ipa-from-xcode.yml --repo HDZ123321/probably-stolen-ios --ref main \
   -f release_tag=xcode-2022.3.35f1 -f asset_name=ios-xcode.tar.gz -f configuration=Release
```

换工程时：本机重跑 `iOSBuilder.Build`，重打 tar.gz，`gh release upload xcode-2022.3.35f1 ios-xcode.tar.gz --clobber`，再触发一次。

**`ios-build.yml`（保留但需 Unity 授权）**：`game-ci/unity-builder@v4` 直接从源码出 Xcode 工程，需要 `UNITY_LICENSE`（个人版可用 `UNITY_EMAIL` + `UNITY_PASSWORD`）。`sign-ipa` job 需 `BUILD_CERTIFICATE_BASE64` / `P12_PASSWORD` / `PROVISIONING_PROFILE_BASE64` / `TEAM_ID` 才跑。

### 安装到 iPad

未签名 ipa 需要自签（Sideloadly / AltStore / TrollStore / 自己的开发者证书）。已签名 ipa 走 `xcrun devicectl` 或 Apple Configurator。

## 已知限制

- **`0Harmony.dll` 不能进 iOS 包**：它的 `MonoMod.Core.Interop.CoreCLR/V60/RelativeFixupPointer::FIXUP_POINTER_INDIRECTION` 是 `IntPtr` 常量字段，IL2CPP 生成元数据时报 `Cannot create a constant value for types of System.IntPtr`，与代码是否调用无关。已在 `Assets/Plugins/0Harmony.dll.meta` 里关掉 iPhone/tvOS 平台，并加 `Assets/Scripts/Mobile/HarmonyStub.cs`（`#if UNITY_IOS`，`namespace HarmonyLib` 空壳）兜住 `ModLoader` / `LoadedMod` / `ModScanner` 的编译引用。`link.xml` 里也不再保留 0Harmony。
- **`UnityEngine.UI.dll` 已改写**：游戏自带的是 2021.3 版 uGUI，其 `EventSystem.CreateUIToolkitPanelGameObject` 用 `ldtoken` 引用 `PanelEventHandler`/`PanelRaycaster`，而 2022.3 引擎里 `NavigationTabEvent` 不再继承 `EventBase`，IL2CPP 生成的 struct 没有基类，`UnityEngine.UI__3.cpp` 编译失败。游戏零使用 UIToolkit（唯一的 `CombatEndedUIController` 无任何引用），所以从 dll 里摘掉了 `PanelEventHandler`、`PanelRaycaster` 及其嵌套类型，并把那个方法改成裸 `ret`。工具在 `port/stripui/`，原件备份在 `port/backup/`。
- **`Assets/Plugins/Unity.Burst.Cecil{,.Mdb,.Pdb,.Rocks}.dll` 已删除**：与 `DseCecil.dll` 的 `Mono.Collections.Generic.Collection<T>` 冲突（CS0433），且全工程无 `Unity.Burst` 引用。
- **`Assets/Plugins/*.dll.meta`** 已把 Editor 平台打开（`enabled: 1`），否则 Unity Editor 里全库 CS0246。若 Unity 报重复定义（与内置包冲突），跑 `port/revert_plugin_metas.py` 翻回去。
- **TMP Dynamic 图集**（`m_AtlasPopulationMode: 1` + `isReadable: 1` + `m_IsMultiAtlasTexturesEnabled: 1`）在 IL2CPP 下运行时扩字尚未真机验证。
- **`Assets/Plugins/Assembly-CSharp-firstpass/`** 有 212 个文件缺 `.meta`（DOTween / EPOOutline / ES3Internal 源码），Unity 首次导入会自动生成。
- **`ProjectSettings/ProjectSettings.asset` 的 `targetDevice` 被 2022.3 升级改成了 1（iPhoneOnly）**，但每次构建 `iOSBuilder.ApplyPlayerSettings` 都会重设成 `iPadOnly`，产物正确。
- 剩余 25 个 `Hidden_PostProcessing_*` 占位 shader 零引用，不影响运行，但会让 IL2CPP 多编几个空变体。

## 版本

- Unity 2022.3.35f1c1（原包 2021.3.45f2，本地打开时升级）
- bundle id `com.questinggoose.probablystolen`
- 最低 iOS 12.0，仅 iPad（`iOSTargetDevice.iPadOnly`，`UIDeviceFamily = [2]`），横屏锁定
- 原版 `bundleVersion` 0.46D → `CFBundleShortVersionString` 0.46.0
- 首个可用产物：Release `ipa-9`，`ProbablyStolen-unsigned.ipa` 243,575,917 字节，sha256 `e16fcb3584d0c21d6aa0cd5deb2eea84005bb08ec036e1dc7703ba31cf654799`
