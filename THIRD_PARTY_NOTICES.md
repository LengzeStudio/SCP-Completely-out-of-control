# Third-Party Notices

This repository contains third-party software, fonts and assets. Those components remain under their own licenses and terms. The PolyForm Noncommercial License 1.0.0 in [LICENSE](LICENSE) applies only to original work owned by Lengze Studio; it does not override any third-party license.

This file is a summary, not a substitute for the full license texts shipped with each component. For version details, see [Packages/packages-lock.json](Packages/packages-lock.json) and the package manifests. If a license file is included with a component, that file controls.

## Main components

| Component | Location | License | License reference |
| --- | --- | --- | --- |
| Mirror | `Assets/Mirror` | MIT | [Assets/Mirror/LICENSE](Assets/Mirror/LICENSE) |
| kcp2k | `Assets/Mirror/Transports/KCP/kcp2k` | MIT | [LICENSE.txt](Assets/Mirror/Transports/KCP/kcp2k/LICENSE.txt) |
| Telepathy | `Assets/Mirror/Transports/Telepathy/Telepathy` | MIT | [LICENSE](Assets/Mirror/Transports/Telepathy/Telepathy/LICENSE) |
| SimpleWebTransport | `Assets/Mirror/Transports/SimpleWeb/SimpleWeb` | MIT | [LICENSE](Assets/Mirror/Transports/SimpleWeb/SimpleWeb/LICENSE) |
| xNode | `Assets/xNode` | MIT | [LICENSE.md](Assets/xNode/LICENSE.md) |
| LoopScrollRect | Git package `me.qiankanglai.loopscrollrect` | MIT | [Upstream LICENSE](https://github.com/qiankanglai/LoopScrollRect/blob/master/LICENSE.md) |
| ParrelSync | `Assets/ParrelSync` | MIT | [Upstream LICENSE](https://github.com/VeriorPies/ParrelSync/blob/master/LICENSE.md) |
| YooAsset 3.0.5 | Package `com.tuyoogame.yooasset` | Apache-2.0 | [Upstream LICENSE](https://github.com/tuyoogame/YooAsset/blob/master/LICENSE.md) |
| Runtime Inspector & Hierarchy | `Assets/Plugins/RuntimeInspector` | Unity Asset Store EULA; bundled Unity_ColorWheel is BSD-3-Clause | [ThirdPartyNotices.txt](Assets/Plugins/RuntimeInspector/ThirdPartyNotices.txt) |

## Unity packages

Unity Engine modules and Unity registry packages (including URP, Input System, UGUI, TextMesh Pro, Addressables, Localization, Netcode for GameObjects, Test Framework, ProBuilder, Timeline, Visual Scripting and others) are governed by Unity's applicable license terms and each package's own license. They are not relicensed by this project.

## Other third-party dependencies and assets

- Third-party .NET libraries under `Assets/Packages` (such as Newtonsoft.Json, NPOI, BouncyCastle.Cryptography and SharpZipLib) retain their respective licenses.
- TextMesh Pro example fonts and other bundled fonts retain their respective font licenses; see the license and attribution files next to those fonts.
- Mirror examples, Edgegap hosting components and other files under `Assets/Mirror` may include additional third-party components with their own license or attribution files. Those files remain applicable.

## Content requiring further authorization

Some assets in the repository appear to originate from third parties, but no authorization document for them was found in the repository. They are **not** covered by the project's PolyForm Noncommercial License and should not be redistributed until permission is obtained or they are replaced:

- The background image [Assets/背景图片.jpg](Assets/背景图片.jpg), which contains third-party character artwork and branding.
- The character model and related materials under [Assets/HotUpdata/多人模式/模型/角色/九条裟罗](Assets/HotUpdata/多人模式/模型/角色/九条裟罗), which appear to be based on a third-party character.

This is not a complete legal audit of every asset. If the project uses text or settings from the SCP Wiki, those may also be subject to the SCP Wiki's own licensing requirements. Maintainers should confirm the provenance and license of all bundled assets before distributing the project or any build.
