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
        MWindowAtlas.cs         用原版图集页重建 110 个 Window/ 精灵并回填 RenderHandler
        MWindowSpriteTable.cs   生成的真值表：Window 精灵的 atlas/rect/border/pivot/ppu
        MUITree.cs              按 "A/B/C" 路径找 transform（含 inactive 与 prefab 过滤）
        MDebugAutoStart.cs      `-mautostart` 调试开关：自动进 InventoryScene 复现问题
        MDebugUIProbe.cs        `-mprobeui` / `-mdumpui` / `-mopenwanted` UI 取证开关
      Resources/Mobile/MBlit.shader   单 pass 拷贝 shader
      Resources/PaperUI/PaperAssetCatalog.asset   重建的纸页精灵目录（23 条 entries）
      Resources/Window/windowuiatlas.png   补回被剥离的 WindowUIAtlas 贴图
      Resources/Items/characteratlas/arrow.png   补回 Items/characteratlas 的 arrow
      Editor/iOSBuilder.cs      CI 构建入口（PlayerSettings + BuildPipeline）
      Editor/PSScriptingDefines.cs   PS_PROBE 符号开关（构建脚本与探针入口共用）
      Editor/PSProbeBuilder.cs  带探针的 Windows 播放器构建入口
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
  - 空手：**单指双击 = 开关教程提示**、**双指拖动 = 滚轮**、**双指轻点 = 右键**、**三指轻点 = Esc**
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

## 空白根因与修复（ipa-12）

真机进游戏后「整片空白」不是渲染崩溃（设备日志只有 24 行无害 warning，零 Error），是三条独立缺陷叠加：

1. **`PaperAssetCatalog` 资产从未导出**。`PaperAssets.Catalog` 走 `Resources.Load<PaperAssetCatalog>("PaperUI/PaperAssetCatalog")`，而原包与 AssetRipper 导出里都没有这个 ScriptableObject（`PaperAssetCatalog.cs` 的 meta guid `4629f4502344f2d4fa7dd78f54f081d8` 在工程里零引用，UnityPy 扫原包全部 `.assets` 也是 0 命中）。`Catalog == null` 时 `PaperAssets.Resolve(key)` 恒返回 null，`PaperUI.Build()` 的 `component.sprite = null` → 纸页只画 `new Color(0.9f, 0.85f, 0.75f, 1f)` 纯米色，chrome 按钮与插图全部不可见。`ResolveSizes` 也退化成 314×402 / 628×804（恰好与 `blank.json` 的 628×804 一致，所以尺寸看着正常、只是没内容）。→ `port/gen_paper_catalog.py` 读 `Assets/Sprite/*.asset` 的 rect 与 guid，重建 23 条 entries（17 张纸底 + 5 个按钮 + `guide_logo`）写到 `Assets/Resources/PaperUI/PaperAssetCatalog.asset`。

2. **`Window/*.asset` 的 `m_Rect` 是 AssetRipper 摊平 `SpriteAtlas` 后的新坐标**。原版这 44 个边框/网格/按钮 sprite 的 `m_RD.texture` 指向 `pathid 0`（由 `WindowUIAtlas` 提供），AssetRipper 把它们摊平到 `sactx-0-256x128-Uncompressed-WindowUIAtlas-41fdf8c5.png` 并按新布局重算了 rect（`inside` 变 `[116,20]`、`outside` 变 `[56,100]`），与原版 rect 完全不对应 —— 采到的是透明或错色像素，所以纸窗边框整层消失、`RenderHandler.inside`/`outside` 为 null 时 `Image` 退化成白方块。原版 atlas 的映射表不可恢复（`m_RenderDataMap` 按上标配对能取到 44 条 `textureRect`，但在 sactx 图集上采出来既非纸窗红褐也非纸纹），只能「原版 rect + 原版 atlas PNG」重造。→ `port/gen_window_table2.py` 产出 `MWindowSpriteTable.cs`（109 行真值表：name / atlas / rect / border / pivot / ppu），`MWindowAtlas.cs` 在 `RenderHandler.Awake()` 末尾用 `Resources.Load<Texture2D>` + `Sprite.Create` 重建 110 个精灵并回填 32 个字段。同时给 `RenderHandler.LoadFromAtlasRaw` 加了 `Window/` 前缀前置查表，后续所有 `LoadFromAtlas("Window/...")` 都命中重建版。

   哪张 PNG 承载哪个 sprite：`background_0.png`（128×94）承载纸窗边框 `inside`/`outside`/`outside_top*`/`outside_bottom*`/`outside_left`/`outside_right` 与全部 `grid_*`/色块；`elements_inner_0.png`（512×512）承载按钮与播放控件；`elements_outer_0.png`（512×512）承载圆角顶边、关闭叉、滚动条、`text_background_in`；`background_fill` 的正确来源是 `elements_outer_0.png` 的 `[96,448,16,16]`（棕褐 `(178,107,78,255)`），不是那两个红褐色同名变体。

3. **`Resources` 目录名小写、代码字面量全大写**。`Assets/Resources` 下是 `items`/`window`/`paperui`，而代码里 `"Items/` 1008 处、`"Window/` 65 处、`"PaperUI/` 5 处。Windows 文件系统大小写不敏感所以 PC 上跑得通，iOS 上全部失败。→ 目录改名为 `Items`/`Window`/`PaperUI`（`paperui/starters` → `PaperUI/Starters`），比改 1000+ 处代码安全。

修完探针（Windows Standalone + `-mdumpui -mopenwanted`）实测：`[MWindowAtlas] installed 110 retail sprites from 5 pages`；`SPR fill=background_fill_paper rect=(96,448,16,16) tex=elements_outer_0`、`outside`/`inside` 指向 `background_0`；`No sprite found for key` 计数 0；`_WantedPanel` 打开后 `wanted.png`（666×930 米色纸页）与 3×3 顾客卡片、价格标签全部正常。

## 提示开关（ipa-12 → ipa-14）

`StoreUIManager.ToggleControlHintOverlay()` 本身是幂等开关，问题在触摸侧没有入口（只绑 `control_hints` 热键，默认 `O`）。

`ipa-12` 曾用**单指双击 = `control_hints`**（`touch.tapCount >= 2` 注入 `MInput.TapVirtual`）补这个入口，但双击同时是游戏自己「打开垃圾桶 / 展示柜」的交互 —— 每次双击开物件都会顺手把提示面板切一次。`ipa-14` 删掉整条双击映射，单指完全交还给引擎的 touch→mouse 转换，改由常驻按钮开关。

`MHintButton` 不新建按钮：场景里 `CanvasScreenLayer2/_ControlOverLay/CloseOverlayButton` 已经绑好 `ToggleControlHintOverlay`，也带 Image 三态图和 `ButtonTextColor`。把它克隆一份挂到 `CanvasScreenLayer2` 下（脱离 `_ControlOverLay` 的 active 开关，那是面板显隐的唯一控制点），原件 `SetActive(false)` 避免重叠，锚到右下角 `(-24, 24)` 并交给 `MSafeArea.Track` 追踪安全区。文案随面板状态在「操作提示」/「关闭提示」之间切换。

克隆件的 Text 上挂着 `LocalizeStringEvent`，`SetActive` 后会把文案刷回表里的模板值 —— 和 `TMPLocalizer` / `ScriptFontSwap` 一样必须先停用再写。

## 触摸操作第二轮（ipa-14）

除了提示开关改常驻，`ipa-14` 还补了两条触屏上真正缺的入口。

### 拖拽操作条 `MDragActionBar`

拖拽物品时旋转要双指左右滑、翻转要双指轻点、复位要三指轻点，而拖拽本身已经占住一根手指 —— 每次转物品都要双手配合，落点还不好控，比 PC 上按 E/Q/F/R 差得远。

现在拖拽期间右下角出现四个按钮「左转 / 右转 / 翻转 / 复位」，`Tap(int)` 直接注入 `rotate_ccw` / `rotate_cw` / `flip_item` / `reset_orientation` 虚拟键，走 `ItemMouseDragHandler.OnEventPress` 的 `isDragging` 分支原有的按键路径，不碰拖拽状态机。

操作条在场时手势层让出双指翻转与双指旋转（`if (!MDragActionBar.Visible)`）：这两条手势和四个按钮到达的是同一组动作，按在按钮上的手指不该再被读成双指轻点 —— 否则一次点击会翻两次。操作条是主路径，手势只在操作条不在场时作为回落。

按钮是从 `CloseOverlayButton` 克隆的，而那个模板的 `onClick` 里有一条**序列化保存的持久化调用**（`StoreUIManager.ToggleControlHintOverlay`）。`UnityEvent.RemoveAllListeners()` 只清运行时 `AddListener` 进来的监听器，`m_PersistentCalls` 那条不在清理范围内 —— `ipa-14` 因此带了个 bug：点「左转」会同时转物品和切提示面板。`ipa-15` 改成整个换掉事件对象（`button.onClick = new Button.ButtonClickedEvent()`），持久化调用随旧对象一起丢掉。`-mtestdragbar` 探针现在会 dump 每个按钮的 `GetPersistentEventCount()`：旧写法四个按钮都是 1，新写法都是 0。

### 单指长按 = 右键

idle 状态下单指除了拖动没有别的语义，长按是唯一空闲的动作；而双指轻点在单手操作（另一只手扶着 iPad）时做不到。

`LONG_PRESS_DURATION = 0.7f`、`LONG_PRESS_MAX_MOVEMENT = 8f`。两个数都是对着拖拽调的：`ItemMouseDragHandler.dragThreshold` 序列化值只有 10 屏幕像素，容错必须比它小，否则手指微动就已经进入拖拽；时长必须长于 `TAP_MAX_DURATION = 0.35f`，否则会抢走慢速拖拽的起手。

触发后到手指抬起之间用 `MInput.SetMouseSuppressed(true)` 压掉左键 —— 否则同一次触摸的抬起还会被 `ItemMouseDoubleClickHandler.OnEventRelease` 当成单击，右键菜单当场被「打开物品」顶掉。`mouseMuted` 期间双指手势整层让出（第二根手指是去点菜单的），`OnApplicationPause` / `OnApplicationFocus(false)` 都要 `ReleaseMute()`，否则长按后切走应用会让左键死掉整个会话。

手指落在提示按钮或操作条上时（`MHintButton.HitTest` / `MDragActionBar.HitTest`，走 `RectTransformUtility.RectangleContainsScreenPoint`）不触发长按 —— 那是在按按钮。

## 触摸快速转移（ipa-13）

PC 上 `quick_move_inventory` / `quick_move_showcase` / `quick_move_storage` 是 Ctrl / Shift / Alt + 点击，触屏没有修饰键，`MQuickTransfer` 提供两条入口：

- **上下文菜单**（可发现路径）：双指轻点物品，菜单从 8 行变 11 行，末尾多出「送入背包 / 放上展柜 / 收进仓库」。`ItemContextHandler.OnEventInit()` 用 `touchQuickMove = MPortSettings.IsTouchPlatform` 门控，桌面构建仍是 8 行、热键照旧。
- **拖拽中双指长按 0.6s**（快路径）：等价 Ctrl + 点击，直接送入背包。`MGestureDriver.QUICK_HOLD_DURATION = 0.6f` 刻意长于 `TAP_MAX_DURATION = 0.35f`，否则会抢掉双指轻点（翻转）与双指拖动（旋转）。

目标容器选择逐条照搬三个 PC handler 的比较链，调用同一批 `GraphUtils` 入口。移植时踩到三个 PC 路径上碰不到的坑：

1. `GraphUtils.TryAcceptOnce` 返回的是**未接受的数量**，全部接受时返回 0。PC handler 忽略返回值，所以这个语义陷阱在桌面不显形；移植版最初按 `> 0` 判成功，方向正好相反。现统一走 `MQuickTransfer.Accepted()` 判 `== 0`。
2. `GraphUtils.CanInsertToActiveContainer` 对 `FindLast` 的结果先解引用再判空（`pixelWindow.canMove` 在 `pixelWindow != null` 之前），没有其他窗口能放下物品时直接 NRE。PC 侧因为热键路径只在兼容窗口恰好打开时才走到这里，从不触发；触屏没有这个前置条件。现改用本地空安全副本。
3. 新存档里 `backInvWindow` 可能为 null，`IsVisible()` 前补判空。

探针 `-mtestquick`（`MDebugUIProbe`）验证：菜单 `grid=1x11`，三个新按钮 `w=45`（4 汉字）vs 其余 `w=25`；合成一个 probe 物品塞进 `frontInvinvElement` 并标记 `IS_OWNED_TAG` 后，`Inventory:ok` / `Showcase:ok` / `Storage:ok` 三条链全部走通，`Exception` 计数 0。

## 闪退根因与修复（ipa-10）

点「开始游戏」后闪退不是 iOS 特有，PC 上同样必崩。用本机 Unity 出 Windows Standalone 播放器 + `-mautostart` 自动进 `InventoryScene` 复现，日志 81850 行 / 14866 条 `NullReferenceException`。四个独立缺陷：

1. **`RenderHandler.Awake()` 中断**（首因）。它用 `Dictionary.Add` 建 sprite 索引，而 `Resources.LoadAll<Sprite>("Window/background")` 里出现了两个同名 `background`（AssetRipper 把 `spriteMode: 2` 图集摊平成独立 `.asset`，同时贴图 `.meta` 被改回 `spriteMode: 1`，Unity 又自动生成一个），`ArgumentException: An item with the same key has already been added. Key: background` 直接抛出，`Awake` 在 `:291` 中断，30 个 sprite 字段全为 null。改为幂等覆盖 `dict[s.name] = s` + 空过滤，并加同目录兜底索引（同名时保留贴图面积更大的那个）。
2. **44 个 window UI 切片贴图被剥离**。这些切片指向 `Assets/Texture2D/sactx-0-256x128-Uncompressed-WindowUIAtlas-41fdf8c5.png`，不在任何 `Resources/` 目录下，打包时被裁掉。复制为 `Assets/Resources/window/windowuiatlas.png` 并保留原 guid `844aef7e6a3f0dc48a1acd019d061f93`。
3. **PostProcessing 的 8808 条 `invalid pass index`**。`InventoryScene` 里确实挂了 `PostProcessLayer` 与 `PostProcessVolume`（Bloom + Vignette），而 `Hidden_PostProcessing_*` shader 全是 AssetRipper 单 pass 占位，Bloom 按 pass 2/4 调用。两个组件的 `m_Enabled` 改成 0（保留资产与 guid）。
4. **`Graphics.Blit` 单参材质 pass 无效**。`PaperSpriteEffects.cs:152` 与 `RunSummaryUI.cs:992` 走 `(Texture, RenderTexture)` 重载时没有 `_MainTex`，pass 数对不上。新增 `Mobile/BlitCopy` shader + `MobilePort.MBlit.Blit` 包一层，`Shader.Find` 失败时回落 `Resources.Load`。

修完日志降到 57 行，`NullReferenceException` / `ArgumentException` / `was not found. Loading dummy sprite` / `Invalid pass number` 全部为 0。

## 工程卫生（ipa-16）

`ipa-15` 出包后逐条清掉了一批「能跑但会反噬」的东西。五类：

### 探针代码不再进正式包

`MDebugUIProbe.cs`（779 行）与 `MDebugAutoStart.cs` 整份包进 `#if UNITY_EDITOR || PS_PROBE`，`MDragActionBar.ForceVisible` 同步条件化（只有探针写它，正式包里字段不存在，`LateUpdate` 的 `bool dragging` 拆成两分支）。`iOSBuilder.Build()` 在 `ApplyPlayerSettings` 之后显式 `PSScriptingDefines.SetProbe(BuildTargetGroup.iOS, false)`，符号清理不再依赖「上一次谁忘了改」。

排查时仍要能编出带探针的包，所以新增 `PSProbeBuilder`（菜单 `Probably Stolen/Probe/Build Windows Probe`）：进来时记住 `PS_PROBE` 是否已存在，加符号 → `BuildPipeline.BuildPlayer` → `finally` 里按进来时的状态还原。环境变量 `PS_PROBE_OUTPUT` 指输出路径，`PS_PROBE_SCENES` 覆盖场景列表。

验证：`ipa-16` 的 `global-metadata.dat`（11,605,720 字节，比 `ipa-15` 少 9,712）里 `MDebugUIProbe` / `MDebugAutoStart` / `GetPersistentEventCount` / `ForceVisible` 全部 0 次；Xcode 工程 `Il2CppOutputProject/Source/il2cppOutput/` 的 440 个 `.cpp` 里 grep 同名全空（同一目录 grep `MUITree` 能命中 4 个文件，是对照组）。

`Data/globalgamemanagers.assets` 里 `MDebugUIProbe` / `MDebugAutoStart` 仍各出现 2 次 —— 那是 Unity 的 MonoScript 名称表，不是类定义：`MBlit` / `MGestureDriver` 同样各 2 次，而 `iOSBuilder` / `PSScriptingDefines` / `PSProbeBuilder` 三个 Editor-only 类是 0 次（Editor 程序集根本不进播放器）。名称残留无害，IL2CPP 输出为空才是判定依据。

### 状态栏

`ipa-15` 的 `Info.plist` 里 `UIStatusBarHidden` 是 `false`，而 `UIRequiresFullScreen` 已经是 `true` —— 只约束了「不许分屏」，状态栏照样画在顶端，把 16:9 的黑边区挤歪，也在刘海/圆角机型的 safe area 之外多一条不可控占位。`iOSBuilder.ApplyPlayerSettings` 补了 `PlayerSettings.statusBarHidden = true` 与 `PlayerSettings.iOS.statusBarStyle = iOSStatusBarStyle.LightContent`（游戏是深色纸质界面，浅色状态栏文字在需要显示时也读得清）。

### `targetDevice` 与符号落盘

`iOSTargetDevice` 的枚举顺序是 `iPadOnly = 0` / `iPhoneAndiPad = 1` / `iPhoneOnly = 2`，而 2022.3 升级把 `ProjectSettings.asset` 写成了 `targetDevice: 1` —— 那不是「iPhoneOnly」，是「iPhone + iPad」。之前靠 `iOSBuilder.cs` 每次构建纠正，现在直接改成 0，`uIStatusBarHidden` / `uIStatusBarStyle` 一并落盘，工程文件本身就说实话。

### `FindByPath` 收敛

`MDragActionBar` / `MHintButton` / `MSafeArea` / `MTouchHintText` 各自抄了一份逐字节相同的 `FindByPath`，四份都是 `Resources.FindObjectsOfTypeAll<GameObject>()` 线性扫描 + 逐段 `transform.Find`。抽成 `MUITree.FindByPath`（`Assets/Scripts/Mobile/MUITree.cs`），四份私有实现全删。

不能换 `GameObject.Find`：`CanvasScreenLayer2/_ControlOverLay` 平时是 inactive 的，`GameObject.Find` 只找 active 对象。也不能去掉 `candidate.scene.IsValid()` 过滤：`FindObjectsOfTypeAll` 会返回 `Resources/` 下的 prefab 资产，它们的 `transform.parent` 为 null，会被误判成场景根。

### 安全区去抖

`MSafeArea.Apply()` 原来在每次分辨率变化、每次场景加载、每次 `Track()` 注册时都全量跑一遍，且每次都 `Debug.Log` 一行。`MDragActionBar` 一帧连克隆 4 个按钮 + `MHintButton` 1 个，就是 5 次全量重排 + 5 行日志。

- 日志改走 `Verbose(string)`，方法带 `[System.Diagnostics.Conditional("UNITY_EDITOR")]` 与 `[System.Diagnostics.Conditional("PS_PROBE")]` 两个 attribute。选 `[Conditional]` 而不是 `if (const bool)`：调用点连同字符串拼接整段被编译器删掉，正式包既不付 log 也不付装箱。
- `Track()` 末尾不再 `instance.Apply()`，改成 `instance.dirty = true`；`LateUpdate()` 的早退条件加上 `!dirty`。本组件 execution order 是 31600，早于 UI 组件，`LateUpdate` 同帧执行，克隆按钮仍在首次绘制前完成定位。

## 已知限制

- **`0Harmony.dll` 不能进 iOS 包**：它的 `MonoMod.Core.Interop.CoreCLR/V60/RelativeFixupPointer::FIXUP_POINTER_INDIRECTION` 是 `IntPtr` 常量字段，IL2CPP 生成元数据时报 `Cannot create a constant value for types of System.IntPtr`，与代码是否调用无关。已在 `Assets/Plugins/0Harmony.dll.meta` 里关掉 iPhone/tvOS 平台，并加 `Assets/Scripts/Mobile/HarmonyStub.cs`（`#if UNITY_IOS`，`namespace HarmonyLib` 空壳）兜住 `ModLoader` / `LoadedMod` / `ModScanner` 的编译引用。`link.xml` 里也不再保留 0Harmony。
- **`UnityEngine.UI.dll` 已改写**：游戏自带的是 2021.3 版 uGUI，其 `EventSystem.CreateUIToolkitPanelGameObject` 用 `ldtoken` 引用 `PanelEventHandler`/`PanelRaycaster`，而 2022.3 引擎里 `NavigationTabEvent` 不再继承 `EventBase`，IL2CPP 生成的 struct 没有基类，`UnityEngine.UI__3.cpp` 编译失败。游戏零使用 UIToolkit（唯一的 `CombatEndedUIController` 无任何引用），所以从 dll 里摘掉了 `PanelEventHandler`、`PanelRaycaster` 及其嵌套类型，并把那个方法改成裸 `ret`。工具在 `port/stripui/`，原件备份在 `port/backup/`。
- **`Assets/Plugins/Unity.Burst.Cecil{,.Mdb,.Pdb,.Rocks}.dll` 已删除**：与 `DseCecil.dll` 的 `Mono.Collections.Generic.Collection<T>` 冲突（CS0433），且全工程无 `Unity.Burst` 引用。
- **`Assets/Plugins/*.dll.meta`** 已把 Editor 平台打开（`enabled: 1`），否则 Unity Editor 里全库 CS0246。若 Unity 报重复定义（与内置包冲突），跑 `port/revert_plugin_metas.py` 翻回去。
- **TMP Dynamic 图集**（`m_AtlasPopulationMode: 1` + `isReadable: 1` + `m_IsMultiAtlasTexturesEnabled: 1`）在 IL2CPP 下运行时扩字尚未真机验证。
- **`Assets/Plugins/Assembly-CSharp-firstpass/`** 有 212 个文件缺 `.meta`（DOTween / EPOOutline / ES3Internal 源码），Unity 首次导入会自动生成。
- 剩余 25 个 `Hidden_PostProcessing_*` 占位 shader 零引用（两个组件已禁用），不影响运行，但会让 IL2CPP 多编几个空变体。
- **`Characters/` 与 `POICards` 两条 atlas 路径在原包里就不存在**：`Characters0*` sprite 在 `sharedassets0/1.assets` 与 `resources.assets` 里零命中；`POICards` 的 12 个名字（`asteroid`/`signal`/`small_ship`/`cargo_pod`/`debris_field`/`large_ship`/`fleet`/`hospital`/`merchant`/`medical_ship`/`repair_ship`/`drug_lab_ship`）同样零命中。原版 PC 走的是 `unknownSprite` 兜底，行为一致，未做补齐。
- **突袭（Raid）场景的对话推进**：`RaidScene.dialogueWindow` 原本只靠 `DialogueHandler` 监听 `advance_dialogue` 热键。`ipa-11` 起在窗口 handler 上挂了 `MDialogueTapAdvance`（`IPointerClickHandler`），点一下就推进；`DialogueHandler.Advance()` 抽出来与键盘共用同一份逻辑，`CanAdvanceByTap()` 在有选项待选时返回 false，避免误跳过选择。
- **工具箱 1..9 槽只能靠拖拽**：`ToolboxHelper.HandleHotkeys()` 只读 `toolbox_slot_N` 热键，没有触摸路径；槽位本身是 `GameSlotInventory`，可以把物品拖进去。
- **单指长按与拖拽的边界只在探针里验过**：`LONG_PRESS_MAX_MOVEMENT = 8f` 低于序列化的 `dragThreshold: 10`，理论上拖拽永远先赢，但真机上手指的抖动幅度和探针的静态坐标不是一回事，需实测。

## 版本

- Unity 2022.3.35f1c1（原包 2021.3.45f2，本地打开时升级）
- bundle id `com.questinggoose.probablystolen`
- 最低 iOS 12.0，仅 iPad（`iOSTargetDevice.iPadOnly`，`UIDeviceFamily = [2]`），横屏锁定
- 原版 `bundleVersion` 0.46D → `CFBundleShortVersionString` 0.46.0

### 产物

| Release | 说明 | 大小 | sha256 |
| --- | --- | --- | --- |
| `ipa-16` | **当前版本**：探针不进正式包、隐藏状态栏、`targetDevice` 落盘 iPadOnly、`FindByPath` 收敛、安全区去抖 | 243,602,350 | `64b7a4edd3f066a89caa138889c2c01b42a431a9c51fc0b59fd9dc271fd4948a` |
| `ipa-15` | 修操作条按钮连带切提示面板（持久化调用未清） | 243,624,883 | `807c5e15d2cb82edb15e4f825b4c1b4bfd965d8fea26ad31a4f0598cd0afb2a2` |
| `ipa-14` | 提示开关改常驻按钮、拖拽操作条、单指长按出右键菜单 | 243,626,157 | `9d6c989ac681aa893195e96536a78829856174e4a880a79b4e138c1f97111f96` |
| `ipa-13` | 触摸快速转移、提示面板缺字与排版、安全区、画布缩放 | 243,620,069 | `2802321b71e486fcbc75659d225a21918cd57c8fd1490a381277fc1cda6568e1` |
| `ipa-12` | 修复进游戏全空白（纸窗/纸页/资源大小写）+ 双击开关提示 | 243,595,657 | `c8843c455a18e7a31c2f8ec87a4dc345d18da953e7fcc974ab995ee3990ec509` |
| `ipa-11` | 突袭对话可点按推进 | 243,575,059 | `f82bb55ebfa75960af95f0077ccb0ac87cacf4b7d0d8e15cc080a8e4c5b84cec` |
| `ipa-10` | 修复进游戏闪退 + 纯触屏手势 | 243,566,101 | `c51ee5975075832957b335b37b116f90bc869938f5f1130830374832222caad4` |
| `ipa-9` | 首个可启动版本（进游戏闪退） | 243,575,917 | `e16fcb3584d0c21d6aa0cd5deb2eea84005bb08ec036e1dc7703ba31cf654799` |

`ipa-12` 解包校验：`CFBundleIdentifier = com.questinggoose.probablystolen`、`CFBundleShortVersionString = 0.46.0`、`CFBundleVersion = 1`、`MinimumOSVersion = 12.0`、`UIDeviceFamily = [2]`、`UIRequiresFullScreen = True`、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`；`global-metadata.dat` 里 `MWindowAtlas` 4 次、`MWindowSpriteTable` 4 次、`MDialogueTapAdvance` 3 次、`PaperAssetCatalog` 9 次、`MGestureDriver` 4 次、`MBlit` 7 次、`MVirtualKeys` / `MKeyButton` 0 次；`Data/resources.assets` 里 `PaperAssetCatalog` 命中 1。

`ipa-13` 解包校验：`CFBundleIdentifier = com.questinggoose.probablystolen`、`CFBundleShortVersionString = 0.46.0`、`CFBundleVersion = 1`、`MinimumOSVersion = 12.0`、`UIDeviceFamily = [2]`、`UIRequiresFullScreen = True`、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`；`Data/Managed/Metadata/global-metadata.dat`（11,611,240 字节）里 `MQuickTransfer` 4 次、`MTouchHintText` 4 次、`MSafeArea` 5 次、`MCanvasTuner` 4 次、`MGestureDriver` 4 次、`nodeButtonQuickBag` / `canQuickMove` / `CanInsertToActiveContainer` 各 1 次；`Data/sharedassets0.assets` 里 `NotoSansSC` 命中 5、`NotoSansSC-VariableFont_wght Atlas 1`（第二图集页）命中 1，确认多图集随包发出。

`ipa-14` 解包校验：`CFBundleIdentifier = com.questinggoose.probablystolen`、`CFBundleShortVersionString = 0.46.0`、`CFBundleVersion = 1`、`MinimumOSVersion = 12.0`、`UIDeviceFamily = [2]`、`UIRequiresFullScreen = True`、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`；`Data/Managed/Metadata/global-metadata.dat`（11,614,868 字节）里 `MDragActionBar` 2 次、`MHintButton` 1 次、`MHintToggleButton` 2 次、`HandleSingleFinger` / `singlePressBlocked` / `mouseMuted` / `ReleaseMute` / `HitTest` / `ForceVisible` / `LONG_PRESS_DURATION` / `LONG_PRESS_MAX_MOVEMENT` 各 1 次；中文字面量 `关闭提示` / `操作提示` / `左转` / `右转` / `翻转` / `复位` / `单指长按` / `拖拽点按钮` / `一键送背包` / `右下角按钮开关本提示` 全部命中 1 次，确认新文案随包发出。

`ipa-15` 解包校验：`CFBundleIdentifier = com.questinggoose.probablystolen`、`CFBundleShortVersionString = 0.46.0`、`CFBundleVersion = 1`、`MinimumOSVersion = 12.0`、`UIDeviceFamily = [2]`、`UIRequiresFullScreen = True`、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`；`Data/Managed/Metadata/global-metadata.dat`（11,615,432 字节）里 `MDragActionBar` 5 次、`MHintButton` 4 次、`HandleSingleFinger` 1 次、`GetPersistentEventCount` 1 次（探针那条 dump 一起进了包）；中文字面量 `左转` / `右转` / `翻转` / `复位` / `关闭提示` / `操作提示` 各命中。

`ipa-16` 解包校验：`CFBundleIdentifier = com.questinggoose.probablystolen`、`CFBundleShortVersionString = 0.46.0`、`CFBundleVersion = 1`、`MinimumOSVersion = 12.0`、`UIDeviceFamily = [2]`、`UIRequiresFullScreen = True`、**`UIStatusBarHidden = True`**、**`UIStatusBarStyle = UIStatusBarStyleLightContent`**、`UISupportedInterfaceOrientations = [LandscapeRight, LandscapeLeft]`、`UIRequiredDeviceCapabilities = [arm64, metal]`；`Data/Managed/Metadata/global-metadata.dat`（11,605,720 字节，比 ipa-15 少 9,712）里 **`MDebugUIProbe` / `MDebugAutoStart` / `GetPersistentEventCount` / `ForceVisible` 全部 0 次**，`MUITree` 1 次、`MDragActionBar` 2 次、`MHintButton` 1 次、`MSafeArea` 1 次；`Data/globalgamemanagers.assets` 里 `MDebugUIProbe` / `MDebugAutoStart` 各仍 2 次 —— 这是 Unity 的 MonoScript 名称表（`MBlit` / `MGestureDriver` 同样各 2 次，而 `iOSBuilder` / `PSScriptingDefines` / `PSProbeBuilder` 三个 Editor-only 类是 0 次），名称残留但没有任何类定义，`il2cppOutput` 的 440 个 `.cpp` 里 grep `MDebugUIProbe` 为空可以交叉印证。
