# SillCat · 窗台猫

橘猫沿着任务栏走。把鼠标慢慢挪到它鼻尖前，它会停下闻一闻。把身后的文件夹挪近一点，它也许会回头看一眼，再沿着原来的路走下去。

[**下载 Windows 免安装包**](https://github.com/conanxin/SillCat/releases/latest/download/SillCat-Windows.zip) · [版本记录与校验值](https://github.com/conanxin/SillCat/releases) · [设计与实现](docs/design.md) · [English](#english)

![橘猫散步，布偶转动耳朵，蓝猫闻指针，橘猫回头看新位置的文件夹，最后两只猫一起小跑](docs/sillcat.gif)

[看 25 秒演示](https://github.com/conanxin/SillCat/releases/download/v0.8.0/SillCat-v0.8.0.mp4) · [玩具和小窝](https://github.com/conanxin/SillCat/releases/download/v0.7.0/SillCat-v0.7.0.mp4) · [碰鼻子与晒太阳](https://github.com/conanxin/SillCat/releases/download/v0.6.0/SillCat-v0.6.0.mp4) · [转身与侧卧](https://github.com/conanxin/SillCat/releases/download/v0.5.0/SillCat-v0.5.0.mp4) · [窗沿散步](https://github.com/conanxin/SillCat/releases/download/v0.4.0/SillCat-v0.4.0.mp4)

演示使用程序的实际动作和绘图代码，桌面、指针与字幕单独绘制。

## 0.8.0 · 闻一闻，回头看看

首次使用时，解压后双击 `SillCat.exe`，按 **Win + D** 看桌面。升级前从通知区域退出旧版。原有设置与两只猫的习惯都会保留。

等一只写实猫在地面自由散步，试试下面几种互动。

| 你做什么 | 留意猫的动作 |
| --- | --- |
| 在鼻尖前方一点，水平慢慢靠近 | 它会探头轻嗅两次，停一停再继续走 |
| 从尾巴一侧缓慢靠近 | 先回头看，身体还朝着原来的方向 |
| 在猫上方来回移动指针 | 它的目光会跟着你，两只耳朵先后转动 |
| 改变附近一个文件夹的位置 | 下一次图标刷新时，它可能停下来看看。刷新通常间隔约 7 秒 |

想马上看到动作，右键猫或托盘图标，选 **小动作 → 闻一闻** 或 **回头看看**。自动反应会给回窝、跳跃、睡觉和双猫追逐让路。同一只猫两次主动停下观察至少间隔 7 秒。

在 **玩耍与窗口** 中可单独关闭 **留意图标变化**。这项功能默认开启，沿用现有的桌面图标位置读取，需同时开启 **把图标当台阶** 和 **主动追逐和玩耍**。启用昼夜作息时，夜间不会因图标变化停下。指针触发的新动作还需开启 **目光跟随鼠标** 并关闭 **鼠标穿透**。

橘猫、英短蓝猫和布偶猫都重新绘制了毛发。散步时留意肩胛和髋部交替起伏，跑动时尾巴慢慢扬起。动作取决于移动距离和当下的反应，两只猫不会总在同一刻甩尾巴。

## 各有各的小窝

1. 右键猫或通知区域图标，选 **猫伙伴 → 英短蓝猫**，再选 **猫伙伴 → 互相追逐**。两只猫跑到另一端，转个身再跑回来。拖走一只就能结束追逐。
2. 把两只猫分别拖到两个相隔较远的文件夹上，等它们站稳。在 **小窝与作息** 和 **猫伙伴 → 伙伴的小窝** 里分别选择 **把这里设为小窝**。下次试试各自的 **回窝打盹**。
3. 在 **猫伙伴 → 伙伴的性格** 中选好奇、慢热或慵懒。切回 **单猫模式** 后再请回伙伴，即使换了毛色，它仍记得小窝、作息、熟悉度和常玩的玩具。

两只猫照常可以碰鼻子、一起晒太阳。平时会转身让路、避开伙伴占着的图标。回窝路上遇到伙伴挡路，空间够大时会跳过去。手动拖动、空中交会或进出窗口仍可能短暂重叠。窗沿散步由主猫使用。

如果追逐变灰，先让两只猫用写实外观，等它们落地、结束玩具互动或回窝。处于持续打盹时，选 **过来走走** 或 **猫伙伴 → 让伙伴走走**。空间不足时可以调小猫的尺寸。

### 喂食、逗猫和藏猫猫

主猫的入口是 **照料与玩具**，伙伴的入口是 **猫伙伴 → 照料与玩具**。同一份菜单可以控制两只猫。

| 选择 | 试一试 |
| --- | --- |
| 喂点鱼干 | 看猫低头吃，碗里的鱼干会一点点减少 |
| 逗猫棒 | 在前爪上方移动鼠标，引它扑羽毛。停下后羽毛自己摆动，约 10 秒后收起 |
| 钻进纸箱 | 等猫藏好，轻点箱子让它再探一次头。开启鼠标穿透时需先从托盘关闭穿透 |

两只猫各有一个「最爱」标记，随你最近常选的活动变化。连续选同一项两次后，猫有时会在日常玩耍时自己再玩一次。两次主动重玩至少相隔 90 秒。开启昼夜作息时，夜间不会触发。可在 **伙伴的小窝** 里 **只清除伙伴的记忆**，主猫的记录不受影响。

## 看它抬头

在猫上方的桌面空白处缓慢移动指针。它会坐下，先看向指针，再跟着转头。把指针移入其他应用，它就收回目光。右键 **小动作** 还能让它 **打哈欠**、**挠挠耳朵** 或 **晒太阳**。阳光是模拟的暖色光照，不读取相机、天气或屏幕图像。

**玩耍与窗口** 里可以分别关闭 **目光跟随鼠标** 和 **跟随昼夜作息**。开启作息后，猫会按照电脑本地时间调整活动。

| 时间 | 常见表现 |
| --- | --- |
| 06–09 时、17–22 时 | 更常主动扑萤火虫 |
| 09–17 时 | 偶尔仰头晒太阳，中午更爱打盹 |
| 22 时至次日 06 时 | 走慢些，常打盹，不主动发起双猫互动或放萤火虫。手动指令仍然可用 |

## 切换外观和动作

右键选 **外观**。默认的长毛橘猫有一圈蓬松的胸毛。换成英短蓝猫，可以看到圆脸、短毛和琥珀色眼睛。海豹双色布偶有蓝眼睛、白色面纹和深色蓬尾。原来的插画猫也保留在菜单里。

还可以试试这些 **小动作**。

- **转个身**。先看向你，交替挪动前后爪，再朝反方向走几步。地面散步需要折返时，它也会自己转身。
- **听一听**。歪头时，两只耳朵先后轻动。再点一次，留意尾巴还会顺着原来的节奏摆动。
- **侧卧小睡**。它先蜷起身体，再把爪子伸出去，侧卧约 16 秒。试试在它熟睡时换成另一种写实外观，呼吸会接着上一帧继续。选 **过来走走** 可以叫醒它。

三种写实外观共用动作、性格和小窝。插画猫保留简化动作。

## 窗沿散步

想看猫从窗口侧边爬上去，可以给它留一条路。

1. 打开一个普通窗口，取消最大化。把它放在屏幕中下方，底边靠近任务栏，侧面和上方各留一只猫的位置。
2. 右键猫或通知区域图标，选 **玩耍与窗口 → 沿窗口散步**。这项功能默认关闭。
3. 等它在地面上开始探索，或者选 **现在去窗沿**。猫会走到窗口旁，抓住侧边往上爬，翻上去再沿顶边走。等它站稳后慢慢移动窗口，它会跟着走。

窗口太高时可以直接把猫拖到上沿。选项变灰时，试试放宽窗口、把它移低，或者让猫先回到地面。窗口关闭、最小化或被另一扇普通窗口替代时，它会落回地面。窗口只供临时停留，常睡点和指定的小窝仍然有效。

### 和它玩一会儿

- 在猫前方的桌面空白处连续移动鼠标，它会小跑几步，伸爪试着碰指针。指针移到工作窗口里，它会停下。开启鼠标穿透后不会追逐。
- 等猫站在地面上，选 **玩耍与窗口 → 放一只萤火虫**。它会压低身子，摆摆尾巴，小跑、扑跳，最后试着抓住那点光。
- 平时它也会自己玩。关闭 **主动追逐和玩耍** 可停用自动追逐、随机萤火虫、自主玩玩具和自主双猫会面。仍可手动放出萤火虫，轻轻靠近时也能看到慢眨眼。
- 三种写实外观都有站姿伸展，散步、小跑和侧边攀爬各有独立步态。四种外观都能爬窗和追逐。

## 性格与习惯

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
- **过来走走** 和睡觉指令会逐渐改变当前四小时时段的偏好。**小窝与作息** 里能看到时段、偏好和熟悉程度。**清除所有小窝与习惯** 会清除两只猫在各屏幕的小窝、作息、熟悉程度和玩具偏好，即使伙伴已经收起。性格与外观会保留。
- 从旧版更新时，先从通知区域退出旧版，再启动新版。原有设置和本机习惯会保留。

## 给它搭一条路

1. 解压后双击 `SillCat.exe`。按 **Win + D** 看桌面。它平时待在工作窗口后面。
2. 在任务栏上方一格摆一个文件夹，再往斜上方一格摆另一个。等几秒，让它发现新位置。
3. 右键通知区域的小猫，选 **过来走走**。它会自己挑选能跳上的地方。也可以把猫直接拖到图标上沿。

图标不用改名。位置接近的两列可以构成一段楼梯，离地太高或太远的图标则够不着。开启了系统的自动排列时，可以直接试试现成的图标列。

| 操作 | 反应 |
| --- | --- |
| 把指针挪到猫面前 | 轻轻靠近会慢眨眼，较快时可能伸爪或缩头 |
| 单击猫 | 眯眼仰头或冒出一颗心。清醒时相隔至少 3 秒的抚摸会增加熟悉程度 |
| 按住拖动、松手 | 靠近图标或启用的窗口上沿会落在上面，其他地方回到地面 |
| 右键猫或通知区域图标 | 选性格、指定小窝、换大小、切换显示器、隐藏或退出 |
| 打开「小动作」或「外观」 | 让猫转身、倾听、侧卧、伸懒腰、翻身、舔毛，或切换外观 |
| 关闭「把图标当台阶」 | 停止轮询桌面图标。窗口散步可单独控制 |
| 打开「鼠标穿透」 | 点击直接交给下层窗口。从通知区域关闭此选项 |
| 打开「总在最前面」 | 允许猫盖在工作窗口上，检测到占满屏幕的前台窗口时仍暂时隐藏 |

通知区域的小猫有时在 **∧** 里面。暂时隐藏后，单击该图标即可恢复。中文系统显示中文菜单，其他语言默认英文。

## 运行条件和边界

- 面向 Windows 10 / 11 和 .NET Framework 4.8 或更高版本。无需管理员权限、安装向导或联网。当前发布包未做代码签名。
- 默认从主显示器开始。猫以工作区下沿为地面。任务栏在侧边、顶部或自动隐藏时，猫仍沿工作区底边活动。
- 攀爬图标时只请求资源管理器桌面图标的屏幕矩形，不读取文件内容、名称或路径，不移动桌面文件。桌面图标不可见、外壳不兼容或布局读取失败时，会跳过图标。
- 开启窗口散步后，额外检查当前屏幕前方的普通窗口边界和可见状态。不读取标题、进程名与窗口内容，不移动窗口，也不存储窗口位置。无边框应用、浮动工具条和第三方桌面可能无法识别。
- 外观、伙伴选择、目光、图标反应、作息开关、性格、大小、玩耍、图标、窗口、置顶和穿透设置保存在 `%LOCALAPPDATA%\SillCat\settings.txt`。同目录的 `habits.txt` 和 `companion-habits.txt` 分别保存主猫和伙伴的记录，只存相对位置、显示器序号、落脚类型和有限的分数，不保存文件名、鼠标轨迹、时间戳或截图。无联网、遥测和开机启动项。退出后删除程序即可移除，设置目录可一并删除。
- 两只猫在同一块屏幕上。用菜单切换屏幕时一起移动。松手跨屏时先落回新屏幕的地面，下一轮再获取图标。桌面布局刷新约需 7 秒。小窝按显示器序号区分，重新接线后若屏幕顺序发生变化，可能需要重新指定。
- 隐藏应用或检测到前台程序完整覆盖工作区时，暂停动画。第三方桌面、全屏应用和混合 DPI 环境的表现可能不同。

## 从源码构建

在 Windows PowerShell 中进入项目根目录。使用系统 .NET Framework 的 C# 编译器，无需 NuGet 或 Visual Studio。仓库包含预先绘制的 PNG，构建时自动嵌入 EXE。仅在[重新生成 3,081 帧主体及尾巴动画和耳部图层](tools/fur/README.md)时需要 C++ 工具。

```powershell
.\build.ps1 -Test -Package
.\build\SillCat.exe
```

- `-Test` 检查行为、边界和透明绘制。可在无交互的 Windows 构建机器上运行。
- `-Smoke` 额外在当前 Windows 会话中读取桌面图标矩形并探测窗口边界，在隐藏窗口测试分层绘制、菜单与穿透样式，不显示猫。
- `-Package` 生成 `build/SillCat-Windows.zip` 和 SHA-256 校验文件。
- `-Preview` 用相同的猫和模拟桌面在 `build/frames` 生成 625 帧。合成动图见[设计说明](docs/design.md)。

## English

SillCat is a tiny, offline Windows desktop companion. Your icon layout determines which ledges it can reach. It walks along the bottom of the work area, climbs, washes a paw and naps behind your windows.

[Download the portable ZIP](https://github.com/conanxin/SillCat/releases/latest/download/SillCat-Windows.zip), extract it, and run **SillCat.exe** on Windows 10 or 11 with .NET Framework 4.8+. Press **Win + D** if a window is in the way. Arrange a couple of folders like steps above the taskbar. After a few seconds, choose **Go exploring** from the tray menu or drag the cat to a folder. Move the pointer near its face or click to pet it.

**New in 0.8.0.** While a rendered cat is out for a casual walk, move your pointer slowly toward its nose or approach from behind at head height. It can pause to sniff or look back, then resume its route. Try **Actions → Sniff the air** and **Look back**. Moving a nearby desktop icon may catch its attention at the next layout refresh. Turn off **Play and windows → Notice icon changes** to keep icon climbing without these reactions. The feature reuses icon positions already read by the app.

**Add a companion.** Right-click a cat or the tray icon and choose **Companion → British Blue**. Choose **Chase each other** to watch the leader change on the way back. Try **Touch noses** or **Bask together**. Both cats need a rendered coat and enough space. The cats take turns on the ground and avoid occupied icons. Dragging, jumps and window visits can still put them briefly on top of each other.

**Separate beds.** Drag each cat to a different folder and use **Make this spot home** under **Home and habits** for the main cat or **Companion → Companion home** for the second. Set **Companion personality** independently. **One cat** hides the companion and keeps its habits, even after restarting or picking another coat. Only the main cat walks on windows.

**Care and toys** controls the main cat. Open **Companion → Care and toys** for the other one. Choose **Give a treat**, move the pointer above the paws with **Feather wand**, or click the **Cardboard box** once the cat hides to make it peek out. Each menu marks that cat's most popular choice. Repeated choices can replace an occasional daytime firefly with a familiar activity. Switch off **Chase and play on its own** to keep these activities manual. **Forget companion habits only** leaves the main cat's memory intact.

Move the pointer slowly above a cat on the desktop to catch its gaze. Try **Actions → Yawn**, **Scratch an ear** or **Bask in the sun**. Under **Play and windows**, toggle **Follow pointer with eyes** and **Follow local time** independently. The cats walk more slowly at night and can relax in simulated sunlight during the day.

**Window walks are opt-in.** Open **Play and windows → Walk on windows**. Place a wide, restored window near the taskbar with room above it and to one side. Try **Climb a window now** while the cat is on the ground, or drag it to the top edge. Once it lands, move the window. A window visit never changes a saved bed.

Move the pointer across the desktop near the cat for a short chase, or choose **Release a firefly**. Turn off **Chase and play on its own** for quieter company. Manual fireflies are still available.

Choose **Personality → Curious, Shy or Sleepy**. A shy cat may flinch at a quick approach. Slowly move the pointer toward its face for a blink. Space your pets at least three seconds apart to build familiarity.

Let it sleep somewhere for eight visible seconds or choose **Home and habits → Make this spot home**. Move it away, then try **Nap at home**. It finds a route across the current icons or sleeps on the floor below a missing ledge. **Stay asleep** keeps it where it is until you wake it. Your play and sleep requests influence six local four-hour periods. **Forget all homes and habits** clears both cats’ homes, preferences and familiarity on all displays.

Under **Appearance**, pick the default Ginger longhair, British Blue, Seal bicolor Ragdoll or Classic illustration. Each of the three rendered coats has 1,027 body and tail frames plus independent ear layers. Switch between them mid-stride or mid-nap without restarting the animation. Quit an older copy before launching this version.

Try **Actions → Turn around**, **Listen** or **Nap on one side** with a rendered coat. The ears twitch in turn while the tail keeps its own rhythm. The cat comes down from a ledge to turn or sprawl. A side nap lasts about 16 seconds. Choose **Go exploring** to wake the cat, or **Stay asleep** to let it rest longer.

Right-click the cat or its tray icon for size, display, nap, always-on-top, click-through, hide and quit. If click-through is on, use the tray icon. The app uses desktop icon bounds and, optionally, window geometry. Window titles and contents are never collected. No network, tracking, file moves, setup or autostart. Settings and two small numeric habit files live under `%LOCALAPPDATA%\SillCat`. Display order changes can affect which home is recalled. This build is unsigned.

Build with `.\build.ps1 -Test -Package` in Windows PowerShell. No external packages. The animated preview uses a synthetic desktop and the app's actual renderer and movement code.

## 灵感与许可

灵感来自 Mac 上的 [Kinako](https://cat-kinako.app/en/)。SillCat 是独立制作的 Windows 项目，猫的四套造型、毛发渲染工具、动画、行为逻辑和示例桌面均随源码提供。MIT 许可见 [LICENSE](LICENSE)。
