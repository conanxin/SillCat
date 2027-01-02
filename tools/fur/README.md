# SillCat · 毛发与动作

Windows 用户直接运行发行包即可。想调整猫的花纹、毛长或姿态，可以在 Linux 或 WSL 中重新绘制资源。项目提供 C++17 源码和生成后的 135 张透明 PNG。长毛橘猫、英短蓝猫和海豹双色布偶各 45 张，每种包含 1,027 帧身体与尾巴动作，另有 1,192 个耳部图块。三种合计 3,081 帧动作和 3,576 个耳部图块。

## 生成

在有 g++、OpenMP 和 zlib 开发文件的环境中，从仓库根目录运行下列命令。

```sh
sh tools/fur/bake.sh --proof
sh tools/fur/bake.sh --check
sh tools/fur/bake.sh Walk
sh tools/fur/bake.sh Pivot blue
sh tools/fur/bake.sh all ragdoll
sh tools/fur/bake.sh daily
sh tools/fur/bake.sh toys
sh tools/fur/bake.sh
```

第一条命令生成 12 格橘猫动作样张 `build/proof.png`。第二条为散步、小跑和攀爬各采样 4,096 次，检查支撑脚位移、离地高度和首尾衔接。其余命令依次演示重绘所有外观的步行、仅重绘英短的转身、重绘布偶全套动作、重绘 0.6 的五组动作、重绘 0.7 的三组动作、重绘全部资源。外观名可用 `ginger`、`blue`、`ragdoll` 或 `all`。默认同时使用三个线程。可通过 `OMP_NUM_THREADS` 调整。在 Windows 中运行 `.\build.ps1 -Test`，新图会嵌入程序。不同编译器与数学库可能产生少量像素差异。

## 修改外观

| 文件 | 修改位置 |
| --- | --- |
| [rig.h](rig.h) | 四只爪的错相步态、头颈角度、尾巴控制点、翻身时身体绕长轴的转动。坐在图标上时使用独立的收爪姿态 |
| [groom.h](groom.h) | 不同毛长、面纹和眼睛颜色，局部坐标中的条纹，随身体表面法线变化的毛流，鼻子、耳朵、眼睑和胡须 |
| [raster.h](raster.h) | 正交投影、深度缓冲、4 × 4 子像素采样、带透明度的 PNG 输出 |
| [palette.h](palette.h) | 按动作统计颜色，分开量化实色和半透明边缘，写出带透明度表的索引 PNG |
| [bake.cpp](bake.cpp) | 连接躯干与四肢的体积、每组帧数、是否循环、输出布局 |
| [Longhair.cs](../../src/Longhair.cs) | Windows 上的动作选择、帧索引、左右镜像和缓存 |

模型以椭球和带厚度的关节构造，毛发根部用固定种子采样，减少相邻帧之间纹理闪动。胡须靠近地面时沿接触面弯曲。身体与尾巴动作按行排列，每行最多 8 格，单格 304 × 168 像素，双脚之间的参考点是 (170, 160)。向左时绕该点镜像。坐下和趴下的逆序帧也用来表现起身与醒来。

## 步态与攀爬

`gait` 的散步、小跑、攀爬周期对应 85、128、103 个模型单位。爪子着地的一段用匀速反向位移抵消身体前进，回收时抬爪并伸向下一处接触点。小跑时前后腿按对角线配对，攀爬时髋部和肩部向接触面靠近。渲染器以爪底为接触面，播放器在抓住侧边和翻上窗沿时逐渐转动坐标系。新的步态和站姿动作给长毛增加随身体摆动的偏移量，保留短毛层的轮廓。

### 独立的耳朵与尾巴

`Walk`、`Trot`、`Watch`、`Gaze` 各有一张同名的 `Ears` 图。身体帧决定行号，每行 8 格，前后各四格对应两只耳朵的四种角度。每格 88 × 76，移动和静坐时的左上角分别在主体坐标 (205, 5) 和 (157, 0)。绘制前先根据头部朝向判断哪只耳朵较远。生成器会检查有没有耳尖越出图块。修改模型和图层尺寸时要同步更新播放器。

`Trail` 的 40 帧对应不同的抬尾高度。运行时按警觉程度和小跑状态调节抬尾，用阻尼控制回落，尾根跟随髋部高度。两只猫独立计时。随步态重绘的毛发保留固定毛根，较长的毛束有独立的弯曲和边缘亮光。

## 转身、听声与睡眠

- `Pivot` 每格按同一角度投影身体、毛发、眼睛和胡须。第二半已经镜像存储，播放到中点时 `Cat.DrawingFace` 同时调整图像方向和分层窗口的原点。
- `Watch`、`Listen` 和 `Gaze` 只存身体。先绘制 `Swish` 再叠加身体，避免尾巴遮住后腿。尾巴的独立相位不随听声重置。
- `Uncurl` 从蜷睡过渡到 `Sprawl`，醒来时倒放同一组帧。侧卧呼吸以每秒 6 格循环，耳尖和一只前爪偶尔轻动。
- 每张表最多使用 183 个不透明色、72 个半透明色和一个全透明色。调色板在一组动作内固定，避免逐帧调色导致的跳色。

## 眼神、生活动作和双猫互动

- `Gaze` 按 9 个水平角度、5 个仰角排成逻辑网格。头颈、瞳孔和眼睛高光随角度偏移。文件仍然每行 8 帧，计算时先取得逻辑编号，再定位图块。
- `Yawn` 的下颌向下移动，上唇下方绘制口腔、舌头和两颗犬牙。眼睛、耳朵、胸口与张口幅度联动。
- `Scratch` 把近侧后爪抬到耳后，膝与跗关节一起折叠，头随五次挠动小幅摆动。
- `Bask` 让脸仰起、眼睛合上，模拟的暖光随毛发表面法线与动作进度变化。
- `Nuzzle` 固定爪子，颈部前倾。两个实例镜像使用同一时间进度。改动鼻子或头的位置时要同时检查 [Pair.cs](../../src/Pair.cs) 的足距计算。

## 碗、羽毛和纸箱

`Eat` 让头颈向前下探，`Wand` 绘出单次挥爪，`Box` 在坐姿和躲藏姿势之间切换。三组动作共增加 144 帧。器物在 Windows 端由 [Props.cs](../../src/Props.cs) 分层绘制。检查嘴和碗沿的相对位置、挥爪时的接触点和箱口遮挡时，用 `-Preview` 输出带器物的完整画面。

## 每种写实外观的帧数

| 动作 | 组数 | 每组帧数 |
| --- | ---: | ---: |
| Climb、Watch、Wash、Groom、Pivot、Sprawl、Listen、Swish | 8 | 24 |
| Nap、Paw、Love、Leap、Flinch、Uncurl | 6 | 16 |
| Blink、Wiggle | 2 | 20 |
| Bow | 1 | 28 |
| Aim、PerchedAim、Settle | 3 | 8 |
| Gather、Land、PerchedGather、PerchedLand | 4 | 6 |
| Carry | 1 | 12 |
| Stretch、Trot、Yawn、Nuzzle、Wand | 5 | 32 |
| Roll、Scratch、Bask、Trail、Glance | 5 | 40 |
| Sniff | 1 | 36 |
| Gaze | 1 | 45 |
| Walk、Eat | 2 | 48 |
| Box | 1 | 64 |
| Lie | 1 | 10 |

If you only want to build the Windows app, use the checked-in sheets under `assets/ginger`, `assets/blue` and `assets/ragdoll`. To edit the coat and poses, use the examples above from the project root on Linux or WSL. The offline generator uses C++17, OpenMP and zlib. Each body tile has a paw anchor at (170, 160). Keep the frame counts in sync with the Windows player and tests.
