# SillCat · 毛发与动作

Windows 用户直接运行发行包即可。想调整猫的花纹、毛长或姿态，可以在 Linux 或 WSL 中重新绘制资源。项目提供 C++17 源码和生成后的 90 张透明 PNG。长毛橘猫、英短蓝猫和海豹双色布偶各 30 张、550 帧，合计 1,650 帧。

## 生成

在有 g++、OpenMP 和 zlib 开发文件的环境中，从仓库根目录运行下列命令。

```sh
sh tools/fur/bake.sh --proof
sh tools/fur/bake.sh Walk
sh tools/fur/bake.sh Pivot blue
sh tools/fur/bake.sh all ragdoll
sh tools/fur/bake.sh
```

第一条命令生成 12 格橘猫动作样张 `build/proof.png`。其余命令依次演示重绘所有外观的步行、仅重绘英短的转身、重绘布偶全套动作、重绘全部资源。外观名可用 `ginger`、`blue`、`ragdoll` 或 `all`。默认同时使用三个线程。可通过 `OMP_NUM_THREADS` 调整。在 Windows 中运行 `.\build.ps1 -Test`，新图会嵌入程序。不同编译器与数学库可能产生少量像素差异。

## 修改外观

| 文件 | 修改位置 |
| --- | --- |
| [rig.h](rig.h) | 四只爪的错相步态、头颈角度、尾巴控制点、翻身时身体绕长轴的转动。坐在图标上时使用独立的收爪姿态 |
| [groom.h](groom.h) | 不同毛长、面纹和眼睛颜色，局部坐标中的条纹，随身体表面法线变化的毛流，鼻子、耳朵、眼睑和胡须 |
| [raster.h](raster.h) | 正交投影、深度缓冲、4 × 4 子像素采样、带透明度的 PNG 输出 |
| [palette.h](palette.h) | 按动作统计颜色，分开量化实色和半透明边缘，写出带透明度表的索引 PNG |
| [bake.cpp](bake.cpp) | 连接躯干与四肢的体积、每组帧数、是否循环、输出布局 |
| [Longhair.cs](../../src/Longhair.cs) | Windows 上的动作选择、帧索引、左右镜像和缓存 |

模型以椭球和带厚度的关节构造，毛发根部用固定种子采样，减少相邻帧之间纹理闪动。胡须靠近地面时沿接触面弯曲。每个动作保存为一张按行排列、每行最多 8 格的图。单格 304 × 168 像素，双脚之间的参考点是 (170, 160)。向左时绕该点镜像。坐下和趴下的逆序帧也用来表现起身与醒来。

## 步态与攀爬

`gait` 的散步、小跑、攀爬周期对应 85、128、103 个模型单位。爪子着地的一段用匀速反向位移抵消身体前进，回收时抬爪并伸向下一处接触点。小跑时前后腿按对角线配对，攀爬时髋部和肩部向接触面靠近。渲染器以爪底为接触面，播放器在抓住侧边和翻上窗沿时逐渐转动坐标系。新的步态和站姿动作给长毛增加随身体摆动的偏移量，保留短毛层的轮廓。

## 转身、听声与睡眠

- `Pivot` 每格按同一角度投影身体、毛发、眼睛和胡须。第二半已经镜像存储，播放到中点时 `Cat.DrawingFace` 同时调整图像方向和分层窗口的原点。
- `Watch` 和 `Listen` 只存身体。先绘制 `Swish` 再叠加身体，避免尾巴遮住后腿。尾巴的独立相位不随听声重置。
- `Uncurl` 从蜷睡过渡到 `Sprawl`，醒来时倒放同一组帧。侧卧呼吸以每秒 6 格循环，耳尖和一只前爪偶尔轻动。
- 每张表最多使用 183 个不透明色、72 个半透明色和一个全透明色。调色板在一组动作内固定，避免逐帧调色导致的跳色。

## 每种写实外观的帧数

| 动作 | 组数 | 每组帧数 |
| --- | ---: | ---: |
| Climb、Watch、Wash、Groom、Pivot、Sprawl、Listen、Swish | 8 | 24 |
| Nap、Paw、Love、Leap、Flinch、Uncurl | 6 | 16 |
| Blink、Trot、Wiggle | 3 | 20 |
| Bow | 1 | 28 |
| Aim、PerchedAim、Settle | 3 | 8 |
| Gather、Land、PerchedGather、PerchedLand | 4 | 6 |
| Carry | 1 | 12 |
| Stretch、Walk | 2 | 32 |
| Roll | 1 | 40 |
| Lie | 1 | 10 |

If you only want to build the Windows app, use the checked-in sheets under `assets/ginger`, `assets/blue` and `assets/ragdoll`. To edit the coat and poses, use the examples above from the project root on Linux or WSL. The offline generator uses C++17, OpenMP and zlib. Each tile has a paw anchor at (170, 160). Keep the frame counts in sync with the Windows player and tests.
