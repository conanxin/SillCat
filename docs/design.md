# 为什么要为猫整理桌面

[Kinako 的介绍和 FAQ](https://cat-kinako.app/en/) 提供了理解那张 Mac 截图的关键细节。猫可以沿 Dock 行走，借助图标向上跳，在文件夹上睡觉。普通工作窗口会把它挡住。移动鼠标靠近它，可能会换来一爪。官网将 Windows 版本列为尚未确定。

截图里那句“为了猫整理了桌面”说的是一种由用户完成的布置。把文件夹向右挪一格，猫就有了新的路线。SillCat 让 Windows 用户也能试试这个小实验。

## 三个取舍

| 观察 | Windows 实现 | 用户可以验证的结果 |
| --- | --- | --- |
| Dock 像一道窗台 | 以所选显示器的工作区底边为地面 | 改变任务栏高度，猫会重新找到地面 |
| 图标的排列决定可达范围 | 用可访问性接口读取图标上沿，在可达点中逐跳挑选 | 把两个图标摆成楼梯，再挪走其中一个，观察路径变化 |
| 被窗口遮住仍像住在桌面上 | 普通模式将一扇小分层窗口放到桌面图标层的上方，避免置顶和激活 | 在猫前面打开一扇窗口，再移开它 |

## 两套外观如何共用一个桌面

原来的插画猫采用橘白虎斑、白袜子和青绿色项圈。它由 GDI+ 实时绘制，托盘图标也沿用这张猫脸。自 0.2.0 起，长毛橘猫作为默认外观。两套外观共用图标位置、跳跃轨迹和脚掌锚点，切换外观不会改变正在进行的跳跃。

长毛猫使用三维姿态、毛发和光照预先绘制出 19 组透明图，共 302 帧。生成方式见 [动画工具](../tools/fur/README.md)。Windows 运行时只解码需要的动作，保留最近两组。毛发是程序生成的风格化近写实效果，放大后能看出逐帧纹理和轮廓的局限。

图标上沿较窄，起跳、看向目标和落地都使用收爪姿态。在高处选择翻身或伸展时，猫先坐起并跳回地面，再完成动作。手动拖走或切换外观会取消未执行的地面动作。

## 路线与运动

`src/Cat.cs` 以两脚之间的地面接触点为坐标原点，只保存屏幕几何。每次选下一步时扫描一遍图标，使用蓄水池抽样选一个合适的点。它会探索，未必走最短路径，也不记住具体文件的身份。

- 以中等大小、100% 缩放为例，最大单次上升约 176 像素。站在地面时会先靠近目标。站在图标上时，水平可达距离随高度差增加而缩短。屏幕顶端会预留头部空间。
- 起跳轨迹由两端高度、顶点净空和重力决定。长毛猫准备向上跳时发起一次异步位置刷新。如果起跳前发现目标消失，它会留在当前落脚点。若已经腾空或脚下图标也被移走，它会落回地面。位置查询与动画并行，资源管理器响应较慢时仍可能短暂落在旧位置。
- 步态与移动距离绑定。脚掌着地期间相对身体向后移动，抵消身体向前的速度。四足错相，尾巴沿三次贝塞尔曲线摆动。
- `src/Art.cs` 包含插画猫的轮廓、配色与各姿态的绘图代码。修改毛色后重新编译，托盘图标和程序图标也会更新。

## 和 Windows 相处

- `src/Desktop.cs` 只定位桌面宿主的图标列表。后台线程用 UI Automation 请求列表项的 [BoundingRectangle](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.automationelement.automationelementinformation.boundingrectangle)，约每 7 秒刷新。图标上沿是几何近似，图标本身的透明边距可能造成几像素间隙。
- `src/Windows.cs` 在有符号的虚拟桌面坐标中使用[显示器工作区](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-monitorinfo)。默认位于桌面宿主上方，置顶可选。资源管理器版本、第三方桌面和虚拟桌面切换会影响窗口顺序。
- `src/Layer.cs` 复用一块预乘透明度位图，调用 [UpdateLayeredWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-updatelayeredwindow)。完全透明区域遵循[系统命中测试](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows)。点击穿透选项对整只猫生效。
- `src/App.cs` 负责托盘、计时、显示器切换和拖放。鼠标靠近时，先确认其所在窗口是桌面或猫自身。全屏判断依据前台窗口矩形，无法保证识别所有游戏与浮层。

## 复现演示

在 Windows 中运行 `.\build.ps1 -Preview`。程序在合成桌面放置两个虚拟图标，选择能连续跳跃并洗脸的种子，再按时间触发伸爪、抚摸、蜷睡、伸展、舔毛和翻身。全程不访问真实桌面。要压成动图，可在已安装 FFmpeg 的环境中运行以下命令。

```powershell
ffmpeg -framerate 25 -i build/frames/%04d.png -vf "fps=6,palettegen=max_colors=236:stats_mode=diff" -frames:v 1 build/palette.png
ffmpeg -framerate 25 -i build/frames/%04d.png -i build/palette.png -filter_complex "[0:v][1:v]paletteuse=dither=bayer:bayer_scale=3:diff_mode=rectangle" -loop 0 docs/sillcat.gif
```

## 验证范围

0.2.0 在 Windows 10 22H2 中编译。自动检查覆盖动作与几何、负坐标模拟、图标移位、逐像素透明绘图、资源管理器图标读取、隐藏分层窗口、菜单重建和穿透样式。没有用真实用户的桌面制作演示。隐藏窗口测试不能代替实际点击、工作窗口遮挡、Win + D 切换和多显示器混合缩放的人工验收。

在不同环境试用时，可依次确认以下场景。

- 猫四周的空白处能直接框选桌面，按住猫本身可以拖动。
- 普通窗口遮住猫后，在窗口内移动鼠标，猫不回应。移开窗口，猫重新出现。
- 开启鼠标穿透后，能从通知区域关闭穿透。暂时隐藏后，能从通知区域恢复。
- 在不同缩放比例的显示器之间切换，脚掌仍贴着工作区底边。拔掉当前显示器后能回到主屏。
