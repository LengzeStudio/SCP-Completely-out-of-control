# SCP: Completely Out of Control

> 基于 Unity 6 的多人 SCP 题材游戏工程，包含客户端源码、场景、资源与编辑器工具。

项目仍在开发中（[Version.cs](Assets/Code/主程序/Version.cs) 中当前的版本类型为 `Development`），功能、接口和目录结构仍可能调整。仓库不提供现成的发行版或安装包。

## 当前代码包含

- **账号与登录界面**：登录界面、通行证客户端脚本、登录 token 本地保存、用户信息获取和定时心跳。
- **多人联机基础**：使用 Mirror 和 KCP 传输；支持本地主机/客户端连接，并同步玩家列表、回合状态和当前对局角色。
- **第一人称角色控制**：使用 Input System；移动由服务器权威模拟，客户端支持本地预测与和解，其他玩家角色做平滑跟随。
- **界面与本地化**：主题色、加载进度、背包环形悬浮交互，以及简体中文、繁体中文和英文本地化资源。
- **开发与调试工具**：调试信息面板、开发测试入口、ParrelSync（多编辑器实例联机测试）和若干编辑器快捷脚本。

## 环境要求

| 项目 | 要求 |
| --- | --- |
| Unity | **6000.0.75f1**，见 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) |
| 平台模块 | 按目标平台安装对应的 Build Support；Windows 构建需安装 Windows Build Support，使用 IL2CPP 时再安装 IL2CPP 模块 |
| 其他 | Git；Visual Studio 或 Rider（可选） |

首次打开项目时需要联网解析 OpenUPM 和 Git 依赖：YooAsset 来自 OpenUPM，LoopScrollRect 来自 GitHub，具体版本见 [Packages/manifest.json](Packages/manifest.json)。

## 快速开始

1. 克隆仓库并用 Unity Hub 打开**仓库根目录**（不要只打开 `Assets` 目录）：

   ```bash
   git clone https://github.com/LengzeStudio/SCP-Completely-out-of-control.git
   ```

2. 使用 Unity `6000.0.75f1` 打开项目，等待包解析、脚本编译和资源导入完成。

3. 打开入口场景 [登录界面.unity](Assets/Scenes/登录界面.unity)。编辑器脚本会自动把它设为 Play 模式的启动场景，直接点击 Play 即可。

4. 登录相关接口默认请求 `http://127.0.0.1:7891`，**中心服务器/通行证后端不在本仓库中**，没有兼容的后端时账号功能无法正常使用。

5. 仅调试多人玩法时，可点击登录界面的“进入游戏”按钮（由 [开发_UI_进入主界面_按钮.cs](Assets/Code/主程序/UI/开发_UI_进入主界面_按钮.cs) 处理）。资源包初始化完成后，它会直接加载 `SiteCN-21` 场景，不需要先登录。进入场景后可用开发测试按钮或 NetworkManagerHUD 开启主机、连接客户端。

> 想同时测试主机和客户端，可配合仓库自带的 ParrelSync 再开一个编辑器实例，或构建第二个客户端。

## 资源打包与构建

多人模式场景、模型和 UI 等资源由 YooAsset 以“多人模式包”的形式收集，收集根目录为 `Assets/HotUpdata/多人模式`。

1. 打开 `YooAsset > Bundle Collector`，确认“多人模式包”的收集配置。
2. 打开 `YooAsset > Bundle Builder`，选择“多人模式包”和目标平台，填写构建版本，并将内置资源复制选项设为 `ClearAndCopyAll`（或项目约定的等价选项）。
3. 执行构建。确认产物已复制到 `Assets/StreamingAssets/yoo/多人模式包`；如果只生成了 `Bundles/<平台>/多人模式包` 下的文件，需要把该包对应的产物同步到上述 StreamingAssets 目录。
4. 在 Unity 的 `File > Build Profiles` 中选择目标平台并构建游戏。当前构建场景列表中已包含入口场景 `Assets/Scenes/登录界面.unity`。

修改了 `Assets/HotUpdata/多人模式` 下的资源后，需要重新构建资源包，再构建客户端。切换平台时也应先按目标平台重新打包资源。

## 热更新现状

**当前分支没有启用 C# 代码热更新。** 运行时代码中已不再加载热更 DLL，旧 README 中“用 HybridCLR 构建并复制 DLL 到 `Assets/HotUpdata/多人模式/Code`”的流程不适用于当前版本；[Packages/manifest.json](Packages/manifest.json) 中也已没有 HybridCLR 依赖。

[热更新_多人模式.cs](Assets/Code/主程序/热更新_多人模式.cs) 这个名称被保留下来，但它目前只负责初始化 YooAsset 的“多人模式包”：

- 编辑器中使用模拟资源系统；
- 构建版本使用 `OfflinePlayMode` 和内置文件系统，从随包发布的 StreamingAssets 读取资源；
- 项目尚未配置远程资源服务器、CDN 或资源版本更新服务。

因此，目前修改 C# 后必须重新构建并发布客户端；资源打包也不等于已经接通联网热更新。`Assets/HotUpdata` 目录及相关脚本名称是历史命名，不代表当前具备远程热更能力。

## 项目结构

| 路径 | 说明 |
| --- | --- |
| [Assets/Scenes](Assets/Scenes) | 入口场景 `登录界面.unity` |
| [Assets/Code/主程序](Assets/Code/主程序) | 主程序集：账号通行证、多人游戏、角色移动、UI、本地化等 |
| [Assets/Code/Dev](Assets/Code/Dev) | 开发辅助程序集，仅在启用 `ENABLE_DEV_TOOLS` 时参与编译 |
| [Assets/Editor](Assets/Editor) | 编辑器快捷工具和编译符号同步脚本 |
| [Assets/HotUpdata/多人模式](Assets/HotUpdata/多人模式) | YooAsset 资源收集目录，包含场景、模型、预制体、图像和音频 |
| [Assets/StreamingAssets/yoo](Assets/StreamingAssets/yoo) | 随包发布的内置资源包 |
| [Assets/Mirror](Assets/Mirror) | Mirror 联机框架及其传输层 |
| [Assets/ParrelSync](Assets/ParrelSync) | 多开 Unity 编辑器进行本地联机测试的工具 |
| [Packages](Packages) | 包清单和锁定文件 |
| [ProjectSettings](ProjectSettings) | Unity 版本、构建场景和项目设置 |
| [LICENSE](LICENSE) | PolyForm Noncommercial License 1.0.0 许可证原文 |
| [NOTICE](NOTICE) | 原作者署名和 `Required Notice` |
| [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) | 第三方组件、字体和素材的许可说明 |

## 开发提示

- 版本号、版本类型和 `ENABLE_DEV_TOOLS` 的同步逻辑见 [Version.cs](Assets/Code/主程序/Version.cs) 和 [DevVersionDefineSync.cs](Assets/Editor/DevVersionDefineSync.cs)。只有版本类型为 `Development` 时，开发程序集才会被编译。
- 编辑器菜单 `Tools > 版本 > 同步开发版编译符号` 可手动触发编译符号同步；`Tools > Steam > 开启/关闭 IS_STEAM` 用于切换 Steam 相关代码。
- 通行证服务器地址定义在 [通行证_获取_服务器地址.cs](Assets/Code/主程序/中心服务器/通行证_获取_服务器地址.cs) 中，接入自己的后端时需要修改该地址或使用场景内的开发设置。
- `Tools > 快捷文件夹 > 打开构建` 目前写死了作者本机路径，使用前请在 [打开用户数据文件夹.cs](Assets/Editor/打开用户数据文件夹.cs) 中改为自己的路径；其中打开代码构建目录的入口属于遗留功能。
- `Library/`、`Temp/`、`Logs/`、`obj/`、`Bundles/` 等 Unity 生成目录已由 [.gitignore](.gitignore) 排除，不需要提交。

## 许可证

除另有说明外，Lengze Studio 拥有版权的原创源代码和资源采用 [PolyForm Noncommercial License 1.0.0](LICENSE) 授权（SPDX 标识符：`PolyForm-Noncommercial-1.0.0`）。

- **允许二次开发**：可以修改、制作衍生作品，并在非商业目的下分发。
- **禁止商业使用**：未经 Lengze Studio 事先书面许可，不得将本项目或其衍生作品用于商业目的，包括销售、广告变现、订阅、内购、付费服务，或将本项目作为商业产品的一部分。
- **必须保留署名**：分发本项目或其修改版本时，必须一并保留 [LICENSE](LICENSE)、[NOTICE](NOTICE) 中的 `Required Notice` 及原作者署名，不得删除或遮盖。
- **衍生作品不强制同许可证**：本许可证不要求衍生作品采用相同许可证，但任何再分发仍须遵守非商业和署名要求。

本许可证覆盖的范围仅限 Lengze Studio 拥有版权的原创内容。第三方组件、字体、模型和美术资源仍受各自许可证约束，详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。仓库中部分第三方素材的授权状态尚不明确，这类素材不在本项目许可证的授权范围内，公开分发前应取得授权或予以替换。

本项目属于 **source-available（公开源码）**，不是 OSI 定义的开源软件。如需商业授权，请联系 Lengze Studio。
