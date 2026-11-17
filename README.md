# Probably Stolen — iPad (iOS) 移植

把 Steam 版《Probably Stolen》(Unity 2021.3.45f2 / Mono，本地升级到 2022.3.35f1c1) 移植到 iOS，针对 iPad 横屏 + 触屏重做输入与显示层。mod 系统在 iOS 上禁用。

## 目录

```
repo/
  unity/                        Unity 工程（从游戏包 AssetRipper 导出后改造）
    Assets/
      Scripts/Mobile/           iPad 适配层（新增）
        MInput.cs               输入门面：触摸 → 鼠标/键盘语义
        MGestureDriver.cs       手势层：双指滚动/轻点、三指轻点、拖拽中旋转
        MDisplay.cs             画质档、帧率、SafeArea
        MPortSettings.cs        平台能力开关、宽高比模式、UI 缩放
        MCanvasTuner.cs         运行时改写场景里的 CanvasScaler
        MLocalization.cs        Resources 版本地化后端（绕过 Addressables）
        MBlit.cs                无 _MainTex 时的 Blit 兜底（配 Resources/Mobile/MBlit.shader）
        MDebugAutoStart.cs      `-mautostart` 调试开关：自动进 InventoryScene 复现问题
      Resources/Mobile/MBlit.shader   单 pass 拷贝 shader
      Resources/window/windowuiatlas.png   补回被剥离的 WindowUIAtlas 贴图
      Resources/items/characteratlas/arrow.png   补回 Items/characteratlas 的 arrow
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
- 触摸表达不了的由手势层补（**纯触屏，屏幕上没有任何按钮**）：
  - 空手：**双指拖动 = 滚轮**、**双指轻点 = 右键**、**三指轻点 = Esc**
  - 拖拽物品时：**双指左右滑 = 旋转**（每 55px 一格）、**双指轻点 = 翻转**、**三指轻点 = 复位朝向**
- `MInput` 仍保留 `PressVirtual` / `ReleaseVirtual` / `TapVirtual`，手势层用它们注入 `KeyCode`，绑定改动后手势自动跟随。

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

## 闪退根因与修复（ipa-10）

点「开始游戏」后闪退不是 iOS 特有，PC 上同样必崩。用本机 Unity 出 Windows Standalone 播放器 + `-mautostart` 自动进 `InventoryScene` 复现，日志 81850 行 / 14866 条 `NullReferenceException`。四个独立缺陷：

1. **`RenderHandler.Awake()` 中断**（首因）。它用 `Dictionary.Add` 建 sprite 索引，而 `Resources.LoadAll<Sprite>("Window/background")` 里出现了两个同名 `background`（AssetRipper 把 `spriteMode: 2` 图集摊平成独立 `.asset`，同时贴图 `.meta` 被改回 `spriteMode: 1`，Unity 又自动生成一个），`ArgumentException: An item with the same key has already been added. Key: background` 直接抛出，`Awake` 在 `:291` 中断，30 个 sprite 字段全为 null。改为幂等覆盖 `dict[s.name] = s` + 空过滤，并加同目录兜底索引（同名时保留贴图面积更大的那个）。
2. **44 个 window UI 切片贴图被剥离**。这些切片指向 `Assets/Texture2D/sactx-0-256x128-Uncompressed-WindowUIAtlas-41fdf8c5.png`，不在任何 `Resources/` 目录下，打包时被裁掉。复制为 `Assets/Resources/window/windowuiatlas.png` 并保留原 guid `844aef7e6a3f0dc48a1acd019d061f93`。
3. **PostProcessing 的 8808 条 `invalid pass index`**。`InventoryScene` 里确实挂了 `PostProcessLayer` 与 `PostProcessVolume`（Bloom + Vignette），而 `Hidden_PostProcessing_*` shader 全是 AssetRipper 单 pass 占位，Bloom 按 pass 2/4 调用。两个组件的 `m_Enabled` 改成 0（保留资产与 guid）。
4. **`Graphics.Blit` 单参材质 pass 无效**。`PaperSpriteEffects.cs:152` 与 `RunSummaryUI.cs:992` 走 `(Texture, RenderTexture)` 重载时没有 `_MainTex`，pass 数对不上。新增 `Mobile/BlitCopy` shader + `MobilePort.MBlit.Blit` 包一层，`Shader.Find` 失败时回落 `Resources.Load`。

修完日志降到 57 行，`NullReferenceException` / `ArgumentException` / `was not found. Loading dummy sprite` / `Invalid pass number` 全部为 0。

## 已知限制

- **`0Harmony.dll` 不能进 iOS 包**：它的 `MonoMod.Core.Interop.CoreCLR/V60/RelativeFixupPointer::FIXUP_POINTER_INDIRECTION` 是 `IntPtr` 常量字段，IL2CPP 生成元数据时报 `Cannot create a constant value for types of System.IntPtr`，与代码是否调用无关。已在 `Assets/Plugins/0Harmony.dll.meta` 里关掉 iPhone/tvOS 平台，并加 `Assets/Scripts/Mobile/HarmonyStub.cs`（`#if UNITY_IOS`，`namespace HarmonyLib` 空壳）兜住 `ModLoader` / `LoadedMod` / `ModScanner` 的编译引用。`link.xml` 里也不再保留 0Harmony。
- **`UnityEngine.UI.dll` 已改写**：游戏自带的是 2021.3 版 uGUI，其 `EventSystem.CreateUIToolkitPanelGameObject` 用 `ldtoken` 引用 `PanelEventHandler`/`PanelRaycaster`，而 2022.3 引擎里 `NavigationTabEvent` 不再继承 `EventBase`，IL2CPP 生成的 struct 没有基类，`UnityEngine.UI__3.cpp` 编译失败。游戏零使用 UIToolkit（唯一的 `CombatEndedUIController` 无任何引用），所以从 dll 里摘掉了 `PanelEventHandler`、`PanelRaycaster` 及其嵌套类型，并把那个方法改成裸 `ret`。工具在 `port/stripui/`，原件备份在 `port/backup/`。
- **`Assets/Plugins/Unity.Burst.Cecil{,.Mdb,.Pdb,.Rocks}.dll` 已删除**：与 `DseCecil.dll` 的 `Mono.Collections.Generic.Collection<T>` 冲突（CS0433），且全工程无 `Unity.Burst` 引用。
- **`Assets/Plugins/*.dll.meta`** 已把 Editor 平台打开（`enabled: 1`），否则 Unity Editor 里全库 CS0246。若 Unity 报重复定义（与内置包冲突），跑 `port/revert_plugin_metas.py` 翻回去。
- **TMP Dynamic 图集**（`m_AtlasPopulationMode: 1` + `isReadable: 1` + `m_IsMultiAtlasTexturesEnabled: 1`）在 IL2CPP 下运行时扩字尚未真机验证。
- **`Assets/Plugins/Assembly-CSharp-firstpass/`** 有 212 个文件缺 `.meta`（DOTween / EPOOutline / ES3Internal 源码），Unity 首次导入会自动生成。
- **`ProjectSettings/ProjectSettings.asset` 的 `targetDevice` 被 2022.3 升级改成了 1（iPhoneOnly）**，但每次构建 `iOSBuilder.ApplyPlayerSettings` 都会重设成 `iPadOnly`，产物正确。
- 剩余 25 个 `Hidden_PostProcessing_*` 占位 shader 零引用（两个组件已禁用），不影响运行，但会让 IL2CPP 多编几个空变体。
- **`Characters/` 与 `POICards` 两条 atlas 路径在原包里就不存在**：`Characters0*` sprite 在 `sharedassets0/1.assets` 与 `resources.assets` 里零命中；`POICards` 的 12 个名字（`asteroid`/`signal`/`small_ship`/`cargo_pod`/`debris_field`/`large_ship`/`fleet`/`hospital`/`merchant`/`medical_ship`/`repair_ship`/`drug_lab_ship`）同样零命中。原版 PC 走的是 `unknownSprite` 兜底，行为一致，未做补齐。
- **突袭（Raid）场景的对话推进**：`RaidScene.dialogueWindow` 原本只靠 `DialogueHandler` 监听 `advance_dialogue` 热键。`ipa-11` 起在窗口 handler 上挂了 `MDialogueTapAdvance`（`IPointerClickHandler`），点一下就推进；`DialogueHandler.Advance()` 抽出来与键盘共用同一份逻辑，`CanAdvanceByTap()` 在有选项待选时返回 false，避免误跳过选择。
- **工具箱 1..9 槽只能靠拖拽**：`ToolboxHelper.HandleHotkeys()` 只读 `toolbox_slot_N` 热键，没有触摸路径；槽位本身是 `GameSlotInventory`，可以把物品拖进去。

## 版本

- Unity 2022.3.35f1c1（原包 2021.3.45f2，本地打开时升级）
- bundle id `com.questinggoose.probablystolen`
- 最低 iOS 12.0，仅 iPad（`iOSTargetDevice.iPadOnly`，`UIDeviceFamily = [2]`），横屏锁定
- 原版 `bundleVersion` 0.46D → `CFBundleShortVersionString` 0.46.0

### 产物

| Release | 说明 | 大小 | sha256 |
| --- | --- | --- | --- |
| `ipa-11` | **当前版本**：突袭对话可点按推进 | 243,575,059 | `f82bb55ebfa75960af95f0077ccb0ac87cacf4b7d0d8e15cc080a8e4c5b84cec` |
| `ipa-10` | 修复进游戏闪退 + 纯触屏手势 | 243,566,101 | `c51ee5975075832957b335b37b116f90bc869938f5f1130830374832222caad4` |
| `ipa-9` | 首个可启动版本（进游戏闪退） | 243,575,917 | `e16fcb3584d0c21d6aa0cd5deb2eea84005bb08ec036e1dc7703ba31cf654799` |

`ipa-11` 解包校验：`UIDeviceFamily = [2]`、`MinimumOSVersion = 12.0`、`UIRequiresFullScreen = True`、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`、`ProbablyStolen` / `UnityFramework` 均为 `Mach-O 64-bit arm64`；`global-metadata.dat` 里 `MDialogueTapAdvance` 3 次、`MGestureDriver` 4 次、`MBlit` 7 次、`MVirtualKeys` / `MKeyButton` 0 次。
