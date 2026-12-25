# 第三方组件、版权声明与致谢（Third-Party Notices）

本项目原创代码、安装脚本、精校译文、词典与构建工具依据根目录 [`LICENSE`](./LICENSE)（**MIT + No Capture License / MITNC-1.1**，`SPDX-License-Identifier: LicenseRef-MITNC-1.1`）开源发布。以下第三方作品与社区成果分别保留其原作者版权与各自许可证：

## 1. 游戏本体版权声明

- **《宗主国》（Suzerain）及其全部 DLC（Kingdom of Rizia / The Neutral Lens）** 的全部游戏程序、美术资源、原始英文文本与商标版权均归 **Torpor Games** 所有。
- 本项目为非官方粉丝本地化与辅助 Mod 工具，不构成官方认可或发行；请支持正版游戏。GitHub Release 分发的整合包仅用于为正版游戏提供中文本地化体验。

## 2. Release 整合包内置的第三方开源运行库

| 组件 | 开源协议 | 用途 |
| :--- | :--- | :--- |
| [BepInEx 6 (Unity IL2CPP)](https://github.com/BepInEx/BepInEx) | LGPL-2.1 | Unity 6 IL2CPP 插件加载框架 |
| [XUnity.AutoTranslator](https://github.com/bbepis/XUnity.AutoTranslator) | MIT | 游戏内硬编码 UI 动态文本汉化 |
| [.NET 6 Runtime](https://github.com/dotnet/runtime) | MIT | BepInEx 6 IL2CPP 本地运行时 |
| [Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json) | MIT | `ChoiceEffects.BepInEx` 数据集解析依赖 |

## 3. 衍生作品与社区特别致谢

本汉化整合包凝聚了社区众多汉化作者、Mod 开发者与热心玩家的心血，在此致以诚挚感谢：

- **ChoiceEffects（天眼通 Mod v0.5.5）原作者 `qinxiao`**：感谢其精妙的选项效果解析引擎与多面板 Hook 架构。本仓库 `src/ChoiceEffects.BepInEx` 在保留核心解析思想的基础上完成了原生 BepInEx 6 移植、465 变量三态极性纠错、结局紫色标注、双热键实时切换与 Build 220 同步。
- **伊扎版《中立视角》/ 三合一汉化 / 原生本地化作者**：引入其广受好评的《中立视角》九宫格罗盘称号（八卦者/煽动者/揭露者/投机者/中立视角/携信者/耳语者/定场者/直书者）与坐标轴，借鉴其百科蓝字超链接消歧与安装器工程思路（随仓库附罗盘示意图）。
- **《中立之镜》AI 精翻版作者**：前期版本参考了其 40,743 条文本底本、4.00 硬编码 UI 排查清单与 PowerShell 原子校验思路。
- **宗主国贴吧汉化组 261202 官方术语表 & 3.10 V175 贴吧汉化组**：索德兰本体与里齐亚王国 DLC 的经典译文奠基于 V175 贴吧成果，全三篇专有名词遵循《贴吧汉化术语表 261202》。
- **大肥鱼（Suzerain 4.0 汉化 mod v0.1）作者**：感谢其第一时间搭建 Unity 6000.3.27f2 的 BepInEx 6 运行环境与 4.00 首发适配框架。
- **社区地图汉化作者与热心群友**：感谢提供梅尔科帕世界地图、索德兰本体地图与里齐亚王国地图汉化底本的创作者，以及贡献离线盘符容错扫描方案与实机测试反馈的各位群友。
