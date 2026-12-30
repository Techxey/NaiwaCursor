# 奶小蛙光标 · NaiwaCursor

一只跟着鼠标跑的桌面小蛙。移动时它迈着小短腿追你，急停时可能摔一跤，闲久了还会枕着奶蛋睡着。

**Windows 与 macOS** · **26 个互动动作** · **1,134 帧预渲染动画** · [MIT](LICENSE)

<p align="center"><img src="docs/feast.gif" alt="文件大餐，奶小蛙吞下文件图标，鼓起肚子变成奶蛋"></p>

A tiny cursor companion for Windows and macOS (preview). It follows your pointer without replacing it or blocking clicks.

[版本与校验文件](https://github.com/Techxey/NaiwaCursor/releases/tag/v1.2.0) · [构建与自检](#从源码构建) · [动作列表](#26-个动作) · [文件大餐与隐私](#文件大餐) · [许可](#许可与致谢)

## 下载 v1.2.0

| 系统 | 下载 | 启动方式 |
| --- | --- | --- |
| Windows 10 / 11 x64 | [NaiwaCursor.exe · 32.8 MiB](https://github.com/Techxey/NaiwaCursor/releases/download/v1.2.0/NaiwaCursor.exe) | 放在可写目录，双击运行。需要 .NET Framework 4.x |
| macOS 12+ · Apple 芯片和 Intel | [通用版 ZIP · 37.8 MiB · 体验版](https://github.com/Techxey/NaiwaCursor/releases/download/v1.2.0/NaiwaCursor-macOS-Universal.zip) | 解压后将整个 `NaiwaCursor.app` 拖入“应用程序”，双击打开 |

两版均可离线运行。Windows EXE 未签名。**macOS 体验版**在 Windows 上交叉编译，已校验两套架构、动画资源和动作逻辑，尚未在 Mac 实机运行。应用仅使用临时签名，未使用 Developer ID 签名或完成 Apple 公证。如果系统阻止打开，请保留系统安全设置，可按文末步骤在 Mac 上从源码构建。详见 [macOS 使用和测试说明](macOS/README.md)。

![动作库面板](docs/panel.png)

## 先玩一下

左边的荷塘里展示当前动作。鼠标悬停在右侧的卡片上可以先看小动画，点击后切换左边的大预览。左下角会显示触发方式。想依次看遍 26 个动作，可以点右上角的 **连续播放**。点击 **停止连播** 后，只循环当前动作。

荷叶下方的按钮可以切换、暂停或继续预览，和标题栏里的桌面跟随开关相互独立。左右方向键切换动作，按空格重播。也可以用 Tab 选中控件，按 Enter 操作。即使关闭了随机彩蛋或奶蛋同行，动作库仍然可以试放对应动画。

把鼠标移出面板，或按 **Esc** 收起面板，奶小蛙就会跟在系统指针旁边。透明窗口不拦截点击。试手势时可以选桌面空白处。

| 系统 | 找到小黄蛙 | 暂停或恢复跟随 | 设置保存位置 |
| --- | --- | --- | --- |
| Windows | 系统托盘 | Ctrl + Alt + F8 | EXE 旁的 `Naiwa.settings` |
| macOS | 屏幕顶部菜单栏 | Control + Option + F8，部分键盘需同时按 Fn | macOS 用户偏好 |

- 单击小黄蛙打开动作库，右键可以快速开关桌面跟随、随机彩蛋和奶蛋同行。快捷键冲突时也可用此菜单。
- 点窗口右上角的 **−** 收起面板。点 **×** 或在菜单中选 **退出奶小蛙** 即可退出。
- 点标题栏的 **设置** 调整尺寸、延迟和联动，点设置页的返回箭头回到动作库。
- 默认启用随机彩蛋和奶蛋同行。默认尺寸为 56，延迟为 100 ms。尺寸随屏幕缩放比例调整，延迟越小，跟随越紧。

## 文件大餐

在 **彩蛋** 页点击 **文件大餐**，或带 `--feast` 参数启动程序，即可预览完整动作，不需要真的删文件。卡片右侧的 **自动触发** 默认开启，独立于随机彩蛋和奶蛋同行。关闭该开关、暂停桌面跟随或退出程序会停止监听。旧版设置会自动沿用。

删除桌面最外层的文件时，奶小蛙会吞下对应类型的图标，托住慢慢鼓起来的肚子，变成奶蛋。变身约需 4 秒，奶蛋随后会留在光标旁眨眼，再移动或点击鼠标就能弹回奶小蛙。批量删除时最多叠放三张图标。桌面子文件夹内的文件、文件夹本身、常见缓存和临时文件不触发。

Windows 监听个人桌面和公共桌面。macOS 仅监听当前用户桌面，自动触发需要桌面文件夹访问权限。拒绝权限仍可预览全部动作，之后可在系统设置中允许访问，再开启自动触发。

程序在本机接收目录变化通知，按扩展名取得系统的文件类型图标，不读取被删文件的内容，不保存文件名或路径，也不执行删除或清空回收站。在本地 NTFS 上会通过文件标识排除可识别的同盘移动。跨盘剪切、同步软件移除本地文件或不支持扩展通知的文件系统，有时也会产生删除通知。

## 26 个动作

![全部动作一览](docs/actions.png)

| 编号 | 动作 | 桌面触发方式 |
| --- | --- | --- |
| 01 | 企鹅散步 | 慢慢移动鼠标 |
| 02 | 疯狂倒腾 | 快速移动 |
| 03 | 紧急刹车 | 短距离快跑后急停 |
| 04 | 惯性甩头 | 快速横移后马上反向 |
| 05 | 伸手拍点 | 单击左键 |
| 06 | 疑惑歪头 | 单击右键 |
| 07 | 开心拍手 | 双击左键 |
| 08 | 努力搬运 | 按住左键拖动 |
| 09 | 空中蹬腿 | 上下滚动滚轮 |
| 10 | 捧腹大笑 | 约 1.5 秒内小幅左右摇动，换向至少五次 |
| 11 | 晕头转向 | 在约 2.6 秒内连续向同一方向画两个圈 |
| 12 | 摔倒装没事 | 单独快跑后急停，偶尔触发 |
| 13 | 变成奶蛋 | 按住左键约 1 秒不动，松开后弹起 |
| 14 | 撞墙反弹 | 快速移到屏幕边缘 |
| 15 | 探头偷窥 | 停在屏幕边缘 2 秒 |
| 16 | 左顾右盼 | 静止 5 秒 |
| 17 | 拍拍肚皮 | 静止 10 秒 |
| 18 | 坐下晃脚 | 静止 20 秒 |
| 19 | 抱住奶蛋 | 开启奶蛋同行，静止 30 秒 |
| 20 | 打哈欠入睡 | 静止 60 秒，关闭同行时独自睡觉 |
| 21 | 突然惊醒 | 睡着后移动鼠标 |
| 22 | 奶蛋跟跑 | 开启奶蛋同行，持续快速移动约半秒 |
| 23 | 追尾碰撞 | 奶蛋跟上后急停 |
| 24 | 围观摔跤 | 奶蛋跟跑时急停，偶尔触发 |
| 25 | 奶蛋枕头 | 开启奶蛋同行，入睡后再等 8 秒 |
| 26 | 文件大餐 | 删除桌面上的文件，自动触发开关独立控制 |

10–15 和 24 需要开启随机彩蛋。12 和 24 在满足急停条件时有约五分之一机会出现，两次摔跤之间至少相隔 5 秒。静止时间按鼠标活动计算。

程序在本地读取鼠标位置、按键和滚轮，用于驱动动作。它不会更换系统指针、写入开机启动项或保存鼠标轨迹。Windows 版在系统隐藏指针时会隐藏跟随角色。独占全屏应用和 Windows 安全桌面可能无法显示跟随角色。

## 从源码构建

请使用包含 `macOS/` 的 [main 分支源码](https://github.com/Techxey/NaiwaCursor/archive/refs/heads/main.zip)。原始 v1.2.0 标签早于 Mac 移植，Release 底部自动生成的源码包仅含 Windows 版。以下命令在仓库根目录执行。

### macOS

安装 Xcode 命令行工具后，在终端执行以下命令。仓库内已包含动画和控件素材，无需在本机重新渲染。

```sh
bash macOS/build.sh
open macOS/build/NaiwaCursor.app
```

脚本构建通用应用，执行本地临时签名、签名验证和动画解码自检。更多说明见 [macOS 构建与实机验收](macOS/README.md)。

### Windows

在 Windows 10 或 11 x64 上，使用 .NET Framework 4.x 自带的 64 位 C# 编译器，在 PowerShell 执行以下命令。

```powershell
.\build.ps1 -Check
```

默认复用仓库内的动画帧和图标，生成 `bin\NaiwaCursor.exe`。加上 `-Check` 可在有图形桌面的环境里验证输入序列、全部动画帧、面板控件和文件通知。报告和截图保存在 `.work\check-*` 内，文件通知测试只操作测试目录中的临时样本。

只改 C# 时运行 `.\build.ps1` 即可复用动画。修改模型或动作后，准备 Node.js 24 和 npm，先执行 `npm ci`，再运行 `.\build.ps1 -RebuildArt -Check`。重新编译前请先退出正在使用该输出文件的程序。

```powershell
# 体验文件大餐，无需删除文件
.\bin\NaiwaCursor.exe --feast

# 导出一组动作预览
Start-Process .\bin\NaiwaCursor.exe -ArgumentList '--preview .work\frames' -Wait
node art/preview.cjs .work/frames .work/preview.gif
```

## 项目结构

| 文件 | 用途 |
| --- | --- |
| [macOS/](macOS/) | AppKit 应用、菜单栏、桌面通知、动作引擎及构建和测试脚本 |
| `art/poses.pak` | 两个平台共用的预渲染动画帧 |
| `art/model.js`、`art/poses.js`、`art/bake.cjs` | 三维模型、姿势和离线渲染 |
| `src/Motion.cs`、`src/Scene.cs` | 动作触发、动画帧和特效合成 |
| `src/Desktop.cs`、`src/DesktopMeals.cs` | 透明窗口、原生鼠标输入和桌面文件通知 |
| `src/Studio.cs`、`src/Panel.cs`、`src/QuickMenu.cs`、`src/Visuals.cs` | 动作库、设置和托盘菜单 |
| `src/Checks.cs`、`src/PanelChecks.cs` | 自动自检与面板截图 |

## 许可与致谢

本项目的原创代码、构建脚本和文档文字采用 [MIT 许可证](LICENSE)。灵感来自 [brocketdesign/cat-cursor](https://github.com/brocketdesign/cat-cursor)。

角色造型参考了奶小蛙和奶蛋的三视图。MIT 许可不授予第三方角色形象、名称或商标的权利。使用或再发行相关形象及预览素材前，请自行确认相应授权。荷塘背景由 AI 生成，见[生成说明](art/pond-prompt.md)。第三方依赖沿用各自的许可证。
