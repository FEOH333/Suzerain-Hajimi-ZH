# 《宗主国 / Suzerain》4.00 哈基米汉化整合包（Suzerain-Hajimi-ZH）

[![Version](https://img.shields.io/badge/Release-V6.2-2ea44f?style=flat-square)](https://github.com/FEOH333/Suzerain-Hajimi-ZH/releases/latest)
[![Game](https://img.shields.io/badge/Suzerain-4.0.0.1.220%20(Build%20220%20%2F%20db%2091)-blue?style=flat-square)](https://store.steampowered.com/app/1207650/Suzerain/)
[![ChoiceEffects](https://img.shields.io/badge/天眼通-v0.7.0%20BepInEx%206-purple?style=flat-square)](./src/ChoiceEffects.BepInEx)
[![License](https://img.shields.io/badge/License-MITNC--1.1-orange?style=flat-square)](./LICENSE)

面向 Steam 正版 **《宗主国 / Suzerain》4.00（Build 220 / `4.0.0.1.220` / `database_version 91`）** 的全三篇文学精校汉化整合包开源项目，覆盖 **索德兰共和国（本体）+ 里齐亚王国 DLC + 中立视角 DLC** 全流程。

- **翻译模型**：`Gemini 4 Neon`（对照英文原文、贴吧 V175 / 261202 官方术语表与社区译本深度文学精译与逐条审校）
- **玩家即用完整整合包下载（含全四套 8K 汉化地图与原生 BepInEx 6 天眼通）**：
  👉 **[前往 GitHub Releases 下载最新 V6.2 完整整合包](https://github.com/FEOH333/Suzerain-Hajimi-ZH/releases/latest)**

> 本仓库为**轻量源码仓**（收录天眼通 v0.7.0 完整 C# 源码、一键安装/卸载引擎、UI 词典、术语表/罗盘图与构建校验脚本）；体积较大的 Unity 数据包与运行库随 **[GitHub Release `v6.2`](https://github.com/FEOH333/Suzerain-Hajimi-ZH/releases/latest)** 打包分发，下载解压后双击 `一键安装.bat` 即可一步到位。

---

## 核心特性一览（V6.2）

### 1. 100% 适配官方 Build 220（`4.0.0.1.220` / `db 91`）
- **无损继承全部官方修复**：以纯净 `db 91` 为母版三路合并，原样保留新版 `CompassConfigurationData` 居中偏移算法、全部新增变量、158 条条件修复与 153 条指令修复（完整生效雷娜塔尾声与第 3 回合晚餐修复、达拉-基里婚礼反馈与守卫判定修复、ATO-CSP 峰会后对白一致性修复、无赞助商选项修复等），并重新注入 `SaltanaToPlayer` 双值旧存档兼容修复。
- **Build 220 全量文本精翻**：全量精翻官方新增的 **17** 条对白，逐条精修官方重写的 **687** 条文案（第 2 期节目五大板块全面重写 + 43 篇节目反响/编审报告 + 5 份受众研究部收视滑坡简报），延续 V6 的 **761** 条新闻/信件/报告深度润色（按 8 大报社鲜明立场差异化改写），全表 739 条百科维持 **0 蓝字关键词冲突**。

### 2. 全四套 8K 高清汉化地图实装（33 个 Unity 6 原生包）
全部采用 Unity 6 原生 `UnityFS v8`（`flags=579`）`.resS` 流式编码，总计 `35.59 MB`，支持独立备份与一键还原：
- **中立视角·康斯坦丁姆**（`8192×8192`，4 块）：逐区 1:1 精修六大高密度街区断裂路网与公园步道。
- **索德兰本体**（`8192×8192`，4 块底图 + 4 块动态赫吉岛覆层）：彻底清除底图烘死残留，4 种外交/战时归属状态零重叠。
- **里齐亚王国**（`8192×8192`，4 块底图 + 6 块动态领土覆层）：跨变体无损路网克隆，伊扎城邦 / 帕雷三态 / 齐勒双态公路铁路全连贯。
- **梅尔科帕世界地图**（`12288×8192`，6 块底图 + 5 块动态覆层）：四图合一，零接缝零错位。

### 3. 内置原生 BepInEx 6「天眼通（ChoiceEffects v0.7.0）」
- **全 465 变量三态极性纠错**：
  - 正面变量（267 个）：上升绿 `#6fcf6f`、下降红 `#ef7a7a`；
  - 负面/负担变量（48 个）：`压力 +1` / `父亲欠债 +1` / `国家动荡 +2` / `提图斯疑心 +1` / `贵族对改革的疑心 +1` / `帕雷获国联支持 +1` 等均标**警示红**，缓解/清零标**利好绿**；
  - 中性倾向/立场变量（150 个）：统一标**柔和金** `#d8bd7c`（如 `报道倾向·ATO`）。
- **防遗漏增强 + 局内双热键实时切换**：
  - 紫色 `#d9a0e6` 提示**结局与尾声影响**；展开隐藏/连锁数值、表决影响与「选后/不选触发对话」摘要，并提示未满足条件分支数量；
  - 游戏中按 **`F8`** 一键显隐全部标注，按 **`F7`** 瞬时切换**详细 / 精简模式**（无需重启游戏）。
- **Build 220 逻辑同步**：同步至 `db_version=91`（5,192 选项），更新达拉-基里守卫条件、迁移第 2 期节目替换选项并移除 4 处官方已删的旧倾向变动，`.NET 6.0` 全量实测 `0` 报错。

### 4. 九通道零误识一键安装 / 全谱系平滑升级 / 分项卸载
- **9 通道高冗余探测**（运行进程反查 + 上级回溯 + Unity `Player.log` + Windows 卸载注册表 + Steam 离线盘容错 `libraryfolders.vdf`/`appmanifest_1207650.acf` + GOG/Epic 清单 + `MuiCache`/防火墙规则 + `.lnk` 快捷方式 + 全盘常见目录浅扫），全部经两阶段严检防误识。
- **24 个历史版本识别与自愈升级**：支持从英文原版、哈基米 V1–V6.1、伊扎全系列（含 `b220` 与 `.bak_hanyu` 备份接管）、大肥鱼 v0.1、RoR 及 Steam 刚热修覆盖/强装旧版/中断半残的环境一键自愈升级，并自动去重伊扎 r7 独立版 `ChoiceEffects.dll`（保护 `Oikonomia.dll` 与 `Suzerain.PatchBus.dll`）。
- **4 种分项卸载模式**：仅卸天眼通 / 仅还原 33 块地图 / 卸汉化留天眼通 / 彻底还原纯净 Build 220 英文原版。

---

## 中立视角罗盘称号参考

![中立视角罗盘九宫格称号](./docs/中立视角-罗盘称号.png)

---

## 快速安装（面向玩家）

1. 前往 **[Releases](https://github.com/FEOH333/Suzerain-Hajimi-ZH/releases/latest)** 下载 `Suzerain-4.00-Hajimi-ZH-V6.2.zip` 并**完整解压**到任意文件夹（切勿在压缩软件内直接运行）。
2. 完全退出游戏后，双击 **`一键安装.bat`**，按提示回车确认（默认 `[1]` 完整安装：全文本 + 全四套 8K 地图 + 天眼通 v0.7.0；若游戏在 `C:\Program Files (x86)` 下请右键以管理员身份运行）。
3. 首次启动游戏时 BepInEx 6 会离线生成 Unity 6 适配缓存，黑屏等待约 15–30 秒属正常现象，此后每次启动都会秒开。
4. 如需分项卸载或还原纯净英文原版，随时双击 **`一键卸载.bat`**。

---

## 仓库目录结构（面向开发者与协作者）

```text
Suzerain-Hajimi-ZH/
├── LICENSE                         # MIT + No Capture License (MITNC-1.1)
├── THIRD_PARTY_LICENSES.md         # 第三方运行库与社区致谢声明
├── README.md                       # 项目主页说明
├── CHANGELOG.md                    # V1 ~ V6.2 完整更新日志
├── installer/                      # Windows 一键安装/卸载引擎与校验清单
│   ├── 一键安装.bat
│   ├── 一键卸载.bat
│   ├── v62_installer.ps1           # 9 通道零误识安装/升级/自愈/分项卸载引擎
│   ├── v62_manifest.json           # 全部 34 个受管数据包与天眼通 SHA256 清单
│   └── README_安装说明.txt
├── src/
│   └── ChoiceEffects.BepInEx/      # 原生 BepInEx 6 天眼通 v0.7.0 完整 C# 源码
│       ├── ChoiceEffects.BepInEx.csproj
│       ├── ChoiceEffects.cfg
│       ├── Core/                   # Lua 表达式求值器、极性格式化器、规则解析引擎
│       └── Mod/                    # Harmony 挂钩、F7/F8 实时热键与富文本排版
├── translations/
│   └── ui/                         # XUnity.AutoTranslator 全部 33 份中文 UI 词典与配置
│       ├── AutoTranslatorConfig.ini
│       └── zh/Text/
├── docs/                           # 定稿术语表（MD / CSV）与中立视角罗盘称号图
└── scripts/                        # 脱敏构建与校验工具
    ├── merge_and_pack_db.py        # 通用三路数据库合并、百科防冲突校验与 UnityFS v8 打包
    └── verify_release_manifest.py  # 发布包全量 SHA256 完整性校验工具
```

---

## 从源码编译与校验

### 编译天眼通插件（`ChoiceEffects.BepInEx.dll`）
前置条件：已安装 `.NET 6.0+ SDK`，且目标 Suzerain 4.00 目录已随 BepInEx 6 启动过一次（生成了 `BepInEx\interop\`）：

```powershell
dotnet build src/ChoiceEffects.BepInEx/ChoiceEffects.BepInEx.csproj `
  -c Release `
  -p:SuzerainDir="D:\SteamLibrary\steamapps\common\Suzerain"
```

### 校验本地发布包完整性（34 个数据包 + 天眼通组件）

```powershell
python scripts/verify_release_manifest.py `
  --release-dir "path\to\宗主国4.00哈基米汉化整合包(地图UI汉化.内置天眼通)V6.2"
```

---

## V6.2 核心校验信息（SHA256）

| 文件 | 大小 | SHA256 |
| :--- | ---: | :--- |
| Steam `4.0.0.1.220` 原版核心库（`db 91`） | `19,430,658 B` | `1b18351c7e6793a03e112323e94091b4cf8115157ffaefe277ba17fd5c9ae51e` |
| **V6.2 核心汉化数据包（`db 91`）** | `18,449,591 B` | `f442bb5382d61164746b4bec528ff5f9d4f3ea516615fb4beba82da3fd16a4a8` |
| **天眼通插件 `ChoiceEffects.BepInEx.dll` v0.7.0** | `71,680 B` | `997d2f4b45172c5d47bcb191b2d39047093190ccf63a90080e3e507753943c8f` |
| **天眼通数据集 `choice_effects.json`（`db 91`）** | `7,242,230 B` | `e0eb8fea6f0460d3245b8254d8d210d4024c6f48fafc18ae85dc328241d320d4` |
| **全四套 8K 汉化地图与动态覆层（33 包）** | `37,323,782 B` | 完整逐包哈希详见 [`installer/v62_manifest.json`](./installer/v62_manifest.json) |
| **适用 `catalog.hash`** | — | `2c28b01cb7492891918513027a942138` |

---

## 开源协议与致谢

- 本项目原创代码、安装脚本、精校译文与构建工具采用 **[MIT + No Capture License (MITNC-1.1)](./LICENSE)**（`SPDX-License-Identifier: LicenseRef-MITNC-1.1`）。
- 第三方开源组件、游戏本体版权声明与完整社区致谢详见 **[`THIRD_PARTY_LICENSES.md`](./THIRD_PARTY_LICENSES.md)**。
