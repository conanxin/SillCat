# Ginger · 长毛橘猫动画

Windows 用户直接运行发行包即可。想调整猫的花纹、毛长或姿态，可以在 Linux 或 WSL 中重新绘制资源。项目提供 C++17 源码和生成后的 25 张透明 PNG，合计 438 帧。

## 生成

在有 g++、OpenMP 和 zlib 开发文件的环境中，从仓库根目录运行下列命令。

```sh
sh tools/fur/bake.sh --proof
sh tools/fur/bake.sh Walk
sh tools/fur/bake.sh
```

第一条命令生成 12 格动作样张 `build/proof.png`。第二条只更新步行动画。第三条重绘整套资源，默认同时使用三个线程。可通过 `OMP_NUM_THREADS` 调整。在 Windows 中运行 `.\build.ps1 -Test`，新图会嵌入程序。不同编译器与数学库可能产生少量像素差异。

## 修改外观

| 文件 | 修改位置 |
| --- | --- |
| [rig.h](rig.h) | 四只爪的错相步态、头颈角度、尾巴控制点、翻身时身体绕长轴的转动。坐在图标上时使用独立的收爪姿态 |
| [groom.h](groom.h) | 橘色、奶油色和虎斑色值，局部坐标中的条纹，随身体表面法线变化的毛流，鼻子、耳朵、眼睑和胡须 |
| [raster.h](raster.h) | 正交投影、深度缓冲、4 × 4 子像素采样、带透明度的 PNG 输出 |
| [bake.cpp](bake.cpp) | 连接躯干与四肢的体积、每组帧数、是否循环、输出布局 |
| [Longhair.cs](../../src/Longhair.cs) | Windows 上的动作选择、帧索引、左右镜像和缓存 |

模型以椭球和带厚度的关节构造，毛发根部用固定种子采样，减少相邻帧之间纹理闪动。胡须靠近地面时沿接触面弯曲。每个动作保存为一张按行排列、每行最多 8 格的图。单格 304 × 168 像素，双脚之间的参考点是 (170, 160)。向左时绕该点镜像。坐下和趴下的逆序帧也用来表现起身与醒来。

## 步态与攀爬

`gait` 的散步、小跑、攀爬周期对应 85、128、103 个模型单位。爪子着地的一段用匀速反向位移抵消身体前进，回收时抬爪并伸向下一处接触点。小跑时前后腿按对角线配对，攀爬时髋部和肩部向接触面靠近。渲染器以爪底为接触面，播放器在抓住侧边和翻上窗沿时逐渐转动坐标系。新的步态和站姿动作给长毛增加随身体摆动的偏移量，保留短毛层的轮廓。

## 帧数

| 动作 | 组数 | 每组帧数 |
| --- | ---: | ---: |
| Climb、Watch、Wash、Groom | 4 | 24 |
| Nap、Paw、Love、Leap、Flinch | 5 | 16 |
| Blink、Trot、Wiggle | 3 | 20
| Bow | 1 | 28 |
| Aim、PerchedAim、Settle | 3 | 8 |
| Gather、Land、PerchedGather、PerchedLand | 4 | 6 |
| Carry | 1 | 12 |
| Stretch、Walk | 2 | 32 |
| Roll | 1 | 40 |
| Lie | 1 | 10 |

If you only want to build the Windows app, use the checked-in sheets under `assets/ginger`. To edit the coat and poses, run the three commands above from the project root on Linux or WSL. The offline generator uses C++17, OpenMP and zlib. Each tile has a paw anchor at (170, 160). Keep the frame counts in sync with the Windows player and tests.
