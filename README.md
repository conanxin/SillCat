# SillCat · 窗台猫

一只住在 Windows 桌面上的长毛橘猫。它沿着任务栏散步，把你摆放的图标当作台阶，挑个高处蜷起来睡觉。

[**下载 Windows 免安装包**](https://github.com/conanxin/SillCat/releases/latest/download/SillCat-Windows.zip) · [版本记录与校验值](https://github.com/conanxin/SillCat/releases) · [设计与实现](docs/design.md) · [English](#english)

![慢热的橘猫从缩头到伸爪，最后沿着两层文件夹跳回熟悉的小窝](docs/sillcat.gif)

*[21 秒演示](https://github.com/conanxin/SillCat/releases/download/v0.3.0/SillCat-v0.3.0.mp4)。模拟桌面和时间，使用程序的实际动作与寻路代码。字幕只出现在演示中。*

## 0.3.0 · 有性格的猫

在 **性格** 里选一只慢热的猫。第一次快速把指针移到它面前，它可能会缩一下脖子。隔几秒摸摸它，等它和你熟了，再用同样的速度靠近，它可能会伸爪碰你。

| 性格 | 看它走动 | 把指针移到它面前 |
| --- | --- | --- |
| 好奇 · 默认 | 步子快，在高处也爱往上探 | 容易伸爪 |
| 慢热 | 先观察，偶尔尝试再跳一级 | 刚认识时容易退缩，熟悉后更愿意玩 |
| 慵懒 | 走得慢，常常睡得更久 | 更常慢眨眼，回应的间隔也长一些 |

### 留一个小窝

把猫拖到一只文件夹上，等它落稳。右键选 **打个盹**，让它在桌面上睡足 8 秒。再把它拖回地面，等落稳后选 **小窝与作息 → 回窝打盹**。只要有路，它就会踩着图标回去。退出再打开，记忆还在。

- **把这里设为小窝** 可以立即指定位置。选 **让它自己选** 恢复自然偏好。小窝记的是位置，移走文件夹后，它会寻找附近的落脚点，够不着就在下面睡。
- **打个盹** 让它留在原处睡到你叫醒它。**回窝打盹** 是一次短睡。平常困了，它也可能自己回去。
- **过来走走** 和睡觉指令会逐渐改变当前四小时时段的偏好。**小窝与作息** 里能看到时段、偏好和熟悉程度。**清除所有小窝与习惯** 会同时清除各屏幕的小窝、作息和熟悉程度，保留性格与外观。
- 从旧版更新时，先从通知区域退出旧版，再启动新版。原来的五项设置会保留。

## 给它搭一条路

1. 解压后双击 `SillCat.exe`。按 **Win + D** 看桌面。它平时待在工作窗口后面。
2. 在任务栏上方一格摆一个文件夹，再往斜上方一格摆另一个。等几秒，让它发现新位置。
3. 右键通知区域的小猫，选 **过来走走**。它会自己挑选能跳上的地方。也可以把猫直接拖到图标上沿。

图标不用改名。位置接近的两列可以构成一段楼梯，离地太高或太远的图标则够不着。开启了系统的自动排列时，可以直接试试现成的图标列。

| 操作 | 反应 |
| --- | --- |
| 把指针挪到猫面前 | 轻轻靠近会慢眨眼，较快时可能伸爪或缩头 |
| 单击猫 | 眯眼仰头或冒出一颗心。清醒时相隔至少 3 秒的抚摸会增加熟悉程度 |
| 按住拖动、松手 | 靠近图标会落在上面，其他地方会回到地面 |
| 右键猫或通知区域图标 | 选性格、指定小窝、换大小、切换显示器、隐藏或退出 |
| 打开「小动作」或「外观」 | 让长毛猫伸懒腰、翻身、舔毛，或换成插画猫 |
| 关闭「把图标当台阶」 | 只沿工作区底边活动，停止轮询桌面图标 |
| 打开「鼠标穿透」 | 点击直接交给下层窗口。从通知区域关闭此选项 |
| 打开「总在最前面」 | 允许猫盖在工作窗口上，检测到占满屏幕的前台窗口时仍暂时隐藏 |

通知区域的小猫有时在 **∧** 里面。暂时隐藏后，单击该图标即可恢复。中文系统显示中文菜单，其他语言默认英文。

## 运行条件和边界

- 面向 Windows 10 / 11 和 .NET Framework 4.8 或更高版本。无需管理员权限、安装向导或联网。当前发布包未做代码签名。
- 默认从主显示器开始。猫以工作区下沿为地面。任务栏在侧边、顶部或自动隐藏时，猫仍沿工作区底边活动。
- 程序仅请求资源管理器桌面图标的屏幕矩形，不读取文件内容、名称或路径，不移动桌面文件。桌面图标不可见、外壳不兼容或布局读取失败时，自动改为只在地面活动。
- 外观、性格、大小、图标开关、置顶和穿透保存在 `%LOCALAPPDATA%\SillCat\settings.txt`。同目录的 `habits.txt` 只存相对位置、显示器序号、落脚类型和有限的分数，不保存文件名、鼠标轨迹、时间戳或截图。无联网、遥测和开机启动项。退出后删除程序即可移除，设置目录可一并删除。
- 多屏只显示一只猫。可以用菜单切换屏幕。松手跨屏时先落回新屏幕的地面，下一轮再获取图标。桌面布局刷新约需 7 秒。小窝按显示器序号区分，重新接线后若屏幕顺序发生变化，可能需要重新指定。
- 隐藏应用或检测到前台程序完整覆盖工作区时，暂停动画。第三方桌面、全屏应用和混合 DPI 环境的表现可能不同。

## 从源码构建

在 Windows PowerShell 中进入项目根目录。使用系统 .NET Framework 的 C# 编译器，无需 NuGet 或 Visual Studio。仓库包含预先绘制的 PNG，构建时自动嵌入 EXE。仅在[重新生成 338 帧毛发动画](tools/fur/README.md)时需要 C++ 工具。

```powershell
.\build.ps1 -Test -Package
.\build\SillCat.exe
```

- `-Test` 检查行为、边界和透明绘制。可在无交互的 Windows 构建机器上运行。
- `-Smoke` 额外在当前 Windows 会话中读取桌面图标矩形，在隐藏窗口测试分层绘制、菜单与穿透样式，不显示猫。
- `-Package` 生成 `build/SillCat-Windows.zip` 和 SHA-256 校验文件。
- `-Preview` 用相同的猫和模拟桌面在 `build/frames` 生成 525 帧。合成动图见[设计说明](docs/design.md)。

## English

SillCat is a tiny, offline Windows desktop companion. Your icon layout determines which ledges it can reach. It walks along the bottom of the work area, climbs, washes a paw and naps behind your windows.

[Download the portable ZIP](https://github.com/conanxin/SillCat/releases/latest/download/SillCat-Windows.zip), extract it, and run **SillCat.exe** on Windows 10 or 11 with .NET Framework 4.8+. Press **Win + D** if a window is in the way. Arrange a couple of folders like steps above the taskbar. After a few seconds, choose **Go exploring** from the tray menu or drag the cat to a folder. Move the pointer near its face or click to pet it.

Choose **Personality → Curious, Shy or Sleepy**. A shy cat may flinch at a quick approach. Slowly move the pointer toward its face for a blink. Space your pets at least three seconds apart to build familiarity.

Let it sleep somewhere for eight visible seconds or choose **Home and habits → Make this spot home**. Move it away, then try **Nap at home**. It finds a route across the current icons or sleeps on the floor below a missing ledge. **Stay asleep** keeps it where it is until you wake it. Your play and sleep requests influence six local four-hour periods. **Forget all homes and habits** resets those preferences and familiarity on all displays.

The default ginger longhair includes 338 transparent frames. Use **Actions** to stretch, roll over or groom. The cat comes down from an icon before stretching or rolling. Choose **Appearance → Classic illustration** for the original style. Quit an older copy before launching this version.

Right-click the cat or its tray icon for size, display, nap, always-on-top, click-through, hide and quit. If click-through is on, use the tray icon. Only desktop item bounds are requested. No network, tracking, file moves, setup or autostart. Settings and a small numeric habit file live under `%LOCALAPPDATA%\SillCat`. Display order changes can affect which home is recalled. This build is unsigned.

Build with `.\build.ps1 -Test -Package` in Windows PowerShell. No external packages. The animated preview uses a synthetic desktop and the app's actual renderer and movement code.

## 灵感与许可

灵感来自 Mac 上的 [Kinako](https://cat-kinako.app/en/)。SillCat 是独立制作的 Windows 项目，猫的两套造型、毛发渲染工具、动画、行为逻辑和示例桌面均随源码提供。MIT 许可见 [LICENSE](LICENSE)。
