# 2D Shader 与开发预览

本目录包含 25 种 FNA SpriteBatch 效果、Boss 场地边界和游戏内预览。
算法参考 [HuaYiNB 的 2D Shader 演示](https://gitee.com/HuaYiNB/2-d_-shader)，已适配 Terraria 的动画帧、光照颜色与预乘透明度。

## 查看 Demo

构建并在 tModLoader 中重新加载模组，进入世界后用聊天命令打开面板。

```text
/shaderdemo
```

顶部切换「基础 Shader」和「场地 Shader」。左侧选效果，中间实时预览，右侧拖动滑条。鼠标停在列表上滚动可切换效果，停在滑条上滚动可逐步微调。点击「暂停」可定格画面，仍能调整参数。点「重置参数」恢复当前效果的默认值并重新播放。

| 分类 | 可调内容 | 预览方式 |
|---|---|---|
| 基础 Shader | 25 种效果各有自己的参数，支持改色的效果有「调色」页 | 使用 `ShaderRenderer.Draw`，可切换测试图、Hugos 和 Boss 动画，对照原图或只看效果 |
| 场地 Shader | 9 种风格，共用半径、靠近灵敏度、最大外飘、增强距离、线宽、动画速度、像素大小和颜色 | 使用 `ArenaBoundary` 同一套 Shader，支持模拟玩家距离、切换昼夜背景和进入世界预览 |

「调色」页可点选色块或逐通道调节。区域换色可分别调三个区域，四角渐变可分别调四角。这两种只使用 RGB，其余带颜色的效果还支持 A 通道。场地「主色」默认跟随风格，「线芯」默认跟随主色自动提亮。手动修改会锁定对应颜色，切换风格时仍然保留。点击「跟随预设」或「自动提亮」即可分别恢复。

溶解会在完整显示和完全消失之间往返。调节「溶解量」会暂停，点击「继续」会从手动设置的进度接着播放。调节烧边和噪声不会打断播放。

「复制代码」将当前配置写入剪贴板。基础效果复制当前帧的 `ShaderPresets` 表达式，色相旋转、溶解往返、扫光和旋涡的演示动画需要调用方自行推进。场地复制 `ArenaBoundary.Show(SceneCenter, ExitDistance, ...);`，沿用实际战斗的圆心和半径。预览半径、模拟距离、背景和暂停状态仅用于观察。

参数只在当前模组加载期间保留。面板不会改写源文件，也不改变实际 Boss 的战斗逻辑。修改 C# 后需要重新构建并加载模组，修改 `.fx` 时还需先重新编译 Shader。

面板内的左右键不会传给背包或世界。即使按住鼠标拖出面板或点击关闭，也会持续捕获到松开。按 Esc、点击 X 或输入 `/shaderdemo off` 可退出。

## Boss 圆形场地边界

在「场地 Shader」面板中点击「世界预览」，也可直接输入 `/shaderdemo arena`。初始风格为光雾，预览半径为 2000 世界像素，右侧圆周位于角色右方 120 像素处。圆心固定在世界中，可以靠近、穿过边界或沿弧移动，观察本地距离带来的变化。预览不生成 Boss，也不限制移动。

点击底部工具条的左右箭头或在工具条上滚动鼠标，可以在同一圆心切换风格。点击像素大小按钮会在 `2 px`、`3 px`、`4 px` 和「平滑」之间循环。点击「调参数」回到场地面板，可进一步调至 `8 px`。修改预览半径后返回世界会保持右侧圆周位置不变。「基础面板」可返回精灵效果。关闭后重新打开世界预览会按角色当前位置重新定位。

| 命令 | 行为 |
|---|---|
| `/shaderdemo` | 打开基础 Shader 或关闭当前调参面板 |
| `/shaderdemo arena panel` | 直接进入场地 Shader 调参面板 |
| `/shaderdemo arena` | 打开或关闭世界中的场地预览 |
| `/shaderdemo arena blood` | 打开血浆预览，也可把 `blood` 换为其他风格名 |
| `/shaderdemo arena next` 或 `/shaderdemo arena prev` | 保持圆心并切换风格 |
| `/shaderdemo arena list` | 查看可用风格 |
| `/shaderdemo off` | 关闭调参面板和世界预览 |

风格名不区分大小写。聊天命令和工具条使用同一份预览状态。

| 风格 | 枚举值 | 外观 |
|---|---|---|
| 光雾 | `ArenaStyle.Mist` | 青色亮线和柔和的外飘光雾 |
| 血浆 | `ArenaStyle.Blood` | 红色血膜、拉丝和液滴 |
| 赛博 | `ArenaStyle.Cyber` | 电路轨道、刻度和扫描光带 |
| 雷暴 | `ArenaStyle.Lightning` | 折线电弧和分叉 |
| 符文 | `ArenaStyle.Runes` | 环形轨道和交替发光的符号 |
| 冰晶 | `ArenaStyle.Ice` | 分面晶片和扫过的高光 |
| 幽魂 | `ArenaStyle.Spectral` | 波动光带和带尾迹的幽影 |
| 熔岩 | `ArenaStyle.Lava` | 流动裂隙和外飘火星 |
| 虚空 | `ArenaStyle.Void` | 裂口轮廓、旋线和向内游动的光点 |

在 Boss 的 `AI()` 中每个需要显示的游戏刻调用一次，放在多人客户端提前返回之前。引用 `ScourgeMod.Content.Shaders` 后即可使用已有的场地圆心和越界半径。

```csharp
ArenaBoundary.Show(SceneCenter, ExitDistance);
```

```csharp
ArenaBoundary.Show(SceneCenter, ExitDistance, style: ArenaStyle.Blood);
```

```csharp
// 保留赛博造型，主色改为荧光绿，动画使用 1.5 倍速。
ArenaBoundary.Show(
    SceneCenter,
    ExitDistance,
    Color.Lime,
    style: ArenaStyle.Cyber,
    speed: 1.5f
);
```

| 参数 | 含义 |
|---|---|
| `Vector2 center` | 场地圆心的世界坐标，工具内部处理相机和缩放 |
| `float radius` | 圆心到核心亮线的世界像素距离，建议复用越界判定半径 |
| `Color? color = null` | 覆盖风格主色，不传时使用预设配色，光雾默认为 `Color.Cyan`，A 通道控制整个圆环强度 |
| `float sensitivity = 1f` | 靠近时的响应，越大越早增强，0 仅保留细线 |
| `float maxDrift = 180f` | 装饰向圆外延伸的最大世界像素数，0 关闭外延装饰 |
| `float fadeDistance = 600f` | 圆周各点到本地玩家的增强范围，范围外保留细淡轮廓 |
| `float widthScale = 1f` | 亮线和光晕的宽度倍率，不改变半径，正值限制在 0.25 到 4 之间 |
| `Color? coreColor = null` | 亮线底色，默认将主色 RGB 向白色混合 75%，A 通道仅控制亮线强度 |
| `ArenaStyle style = ArenaStyle.Mist` | 九种外观之一，默认保留光雾效果 |
| `float speed = 1f` | 动画速度倍率，0 冻结初始画面，正值最多取 8 |
| `int pixelSize = 2` | 世界像素块大小，默认 2，0 或 1 保留原来的平滑效果，正值最多取 8 |

主色和亮线颜色可以分别指定。自动配色的线芯靠近时会亮到接近白色，两侧保留主色。自定义底色越接近白色，高光越强，`Color.Gold` 等饱和色可以保留鲜明的线芯。主色 A 通道统一控制整体，亮线 A 通道只影响核心，`coreColor` 设为 `Color.Transparent` 时保留主色光晕和风格装饰。

```csharp
ArenaBoundary.Show(
    SceneCenter,
    ExitDistance,
    Color.Purple,
    coreColor: Color.Gold,
    style: ArenaStyle.Runes
);
```

`maxDrift = 0` 关闭向圆外延伸的光雾或装饰，保留亮线和静态光晕。`speed = 0` 保留当前风格的造型和外延范围，固定在动画初始画面。两种设置下，靠近或远离仍会改变局部粗细和亮度。

像素网格跟随场地圆心，随世界缩放，远处的细线会平滑过渡以免断开。单个场地可传入 `pixelSize: 0` 恢复平滑模式。将 `ArenaBoundary.DefaultPixelSize` 改为 `0` 后重新构建并加载模组，可以让所有省略此参数的调用恢复平滑模式。

```csharp
// 冰晶预览，保留静态图案并使用 4 像素网格。
ArenaBoundary.Show(SceneCenter, ExitDistance, style: ArenaStyle.Ice, speed: 0f, pixelSize: 4);
```

```csharp
// 平滑血浆，靠近时更早增强。
ArenaBoundary.Show(SceneCenter, ExitDistance, sensitivity: 2f, style: ArenaStyle.Blood, pixelSize: 0);
```

停止调用后，边界在下一次完整世界更新时消失。暂停时保留最后一次提交的场地和动画进度。完全相同的调用在同一游戏刻只绘制一次，不同风格或速度会分别保留，也可以同时提交多个不同场地。

专用服务器会跳过显示调用。主色完全透明、非正半径、非正增强范围、非正宽度倍率、负灵敏度、负飘动距离、负速度、负像素大小、非法风格和非有限数值会被忽略。

`ArenaBoundary` 在 `PostDrawTiles` 统一绘制，即使 Boss 位于屏幕外，也能看到屏幕内的弧段。各客户端根据自己的 `Main.LocalPlayer.Center` 计算效果。圆心和半径如有变化，仍由 Boss 同步，越界、伤害和脱战规则由战斗逻辑处理。

九种风格使用各自独立的 technique，光雾对应 `ArenaBoundary`，其余名称与枚举值一致。每次只执行选中的像素着色器。绘制前先排除完全离屏的圆环，再按相机矩阵生成可见弧段的三角形，分离弧段之间不会连线。跨越屏幕边缘的三角形由 GPU 裁剪。每个可见圆环只提交一次绘制并复用顶点数组，不生成粉尘。

## 在 NPC 中使用

引用以下命名空间：

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ScourgeMod.Content.Shaders;
using Terraria;
using Terraria.GameContent;
```

在 `ModNPC.PreDraw` 中绘制带描边的当前动画帧：

```csharp
public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
{
    Texture2D texture = TextureAssets.Npc[Type].Value;

    ShaderRenderer.Draw(
        spriteBatch,
        texture,
        NPC.Center - screenPos,
        ShaderPresets.Outline(color: Color.Cyan, width: 2f),
        sourceRectangle: NPC.frame,
        color: drawColor,
        rotation: NPC.rotation,
        origin: NPC.frame.Size() * 0.5f,
        scale: new Vector2(NPC.scale)
    );

    return false;
}
```

根据贴图原本的朝向，通过 `effects` 参数传入 `SpriteEffects.FlipHorizontally`。`origin` 始终使用未扩边的当前帧坐标；绘制器会补偿扩边，不需要调整 NPC 的位置或碰撞箱。

弹幕、物品和其他单张精灵使用相同入口，传入各自的贴图、帧和绘制参数即可。

## 替换效果

通过 `ShaderPresets` 创建不可变配置，例如：

```csharp
ShaderSettings dissolve = ShaderPresets.Fade(amount: 0.45f, edgeColor: Color.Orange);
ShaderSettings glow = ShaderPresets.Glow(color: Color.Cyan, intensity: 1.5f);
ShaderSettings shake = ShaderPresets.Shake(amplitude: new Vector2(3f, 2f), frequency: 5f);
ShaderSettings blur = ShaderPresets.Blur(radius: 3f);
```

这些配置可缓存；需要动画时，根据 AI 进度或时间重新创建配置。`default(ShaderSettings)` 表示不改变颜色。

| 工厂 | 行为与主要参数 |
|---|---|
| `HueShift` | 色相角度、饱和度、亮度 |
| `ColorSwap` | RGB 分区遮罩与三个目标颜色；缺省使用源图 RGB |
| `Gradient` | 当前帧四角渐变与混合比例 |
| `Fade` | 噪声溶解、烧边颜色；进度 0 完整、1 消失 |
| `Outline` | 八方向外描边，可使用噪声扰动 |
| `InnerOutline` | 根据 RGB 差异增强轮廓和内部纹理边缘 |
| `Glow` | 发光遮罩增亮，支持滚动噪声 |
| `Shine` | 扫光位置、宽度、角度与强度 |
| `Shadow` | 偏移剪影阴影 |
| `Ghost` | 根据亮度提亮和透明化 |
| `Hologram` | 全息颜色与移动扫描条纹 |
| `Glitch` | 分块随机水平错位 |
| `Pixel` | 当前帧内的马赛克方块 |
| `Blur` | 固定 25 次采样的 5x5 高斯近似，半径最多 8 像素 |
| `TikTok` | 红蓝通道水平分离 |
| `Scroll` | 当前帧内循环滚动 |
| `Shake` | UV 正弦抖动 |
| `Distortion` | 噪声 UV 扭曲 |
| `Fill` | 从左、右、上、下裁剪 |
| `Zoom` | 围绕指定中心缩放 UV |
| `Twist` | 围绕指定中心旋涡变形 |
| `Pinch` | 向中心捏缩 |
| `FishEye` | 鱼眼鼓起 |
| `Wave` | 从指定中心向外传播的径向水波 |
| `HandDrawn` | 以指定帧率更新的手绘抖线 |

距离以未缩放的源帧像素为单位；角度以度为单位；时间以秒为单位。速度的具体单位见工厂的 XML 注释。
参数超出支持范围时会限制到范围内；NaN 或无穷值会抛出参数异常。

溶解、描边、发光和扭曲自带确定性的噪声贴图，也可以传入 `noiseTexture`。发光可以传入 `mask`，缺省使用白色遮罩。自定义遮罩使用当前帧的 0 到 1 坐标，因此应传入与当前帧对应的遮罩；原图自身作为遮罩时会自动使用当前动画帧。
使用 tModLoader 正常加载的预乘透明度贴图；自行创建带透明度的贴图时也应预乘 RGB。

## 绘制状态与 UI

`Draw` 必须在图形线程、已经 `Begin` 的 `SpriteBatch` 内调用。它会结束当前批次，以效果绘制一次，再按指定状态重新开启批次。

- 普通世界绘制默认恢复 `ShaderBatchState.World`，位置需要减去相机坐标。
- UI 绘制传入 `restoreState: ShaderBatchState.UI`，位置使用 UI 坐标。
- 自定义绘制阶段应显式传入 `ShaderBatchState`，填写原先的排序、混合、采样、深度、裁剪、Effect 和矩阵。绘制器不会猜测调用方的私有状态。
- `transform` 可单独指定当前效果使用的矩阵；恢复时仍使用 `restoreState` 的矩阵。
- `timeSeconds` 可指定动画时间，适合暂停、同步预览或由 AI 计时驱动。
- 默认使用 `PointClamp` 保留像素边缘；需要平滑采样时传入 `sampler: SamplerState.LinearClamp`。

当前帧外的采样视为透明，并限制线性采样范围，避免采到相邻动画帧。描边、阴影、模糊和位移效果会自动增加绘制边界；也可用 `padding` 显式覆盖，单位为源帧像素。

每次调用都会切换批次，适合单个 NPC、弹幕或 UI 元素。大量尘埃、拖尾点等场景应先评估批次切换成本。
资源仅在客户端加载；专用服务器上的绘制调用直接跳过。卸载时会释放本目录创建的 GPU 纹理。

## 实现范围

25 种效果均可单独调用。`Glow` 是遮罩增亮，`Ghost` 是幽灵化，`Shadow` 是偏移阴影，分别不包含屏幕泛光、历史运动残影和场景光源投影。
模糊采用有界采样的近似算法，修正了原演示中固定 1/256 纹理尺寸的假设。渐变、中心变形和透明度也做了适配修正。

`ShaderRenderer.Draw` 处理单张精灵，不会自动接管完整玩家的多个绘制图层，也不会自动捕获整个屏幕。跨效果叠加、整个人物合成和全屏滤镜需要单独的渲染流程。

## Shader 资源

`Effects/SpriteEffects.fx` 是可编辑的 HLSL 源码，25 个独立 technique 与 `ShaderEffectKind` 名称对应。
`Effects/ArenaBoundary.fx` 是场地圆环的独立顶点和像素着色器。两份源码各自对应同名的 `.fxc` 编译产物与 `.fxc.json` 校验清单。分发时保留这些文件，运行时不需要安装 Shader 编译器。
修改 `.fx` 后必须更新 `.fxc`；普通 C# 编译不会自动重新编译 HLSL。

编译需要生成兼容 D3D9 Effect 的 `fx_2_0` 容器，其中像素程序使用 `ps_3_0`。不要用 DXIL、SPIR-V 或 MonoGame 的 MGFX 文件替换该资源。
脚本使用 `/Op` 禁用 FXC preshader，避免旧版 Effect 路径中的三角函数计算差异。

从 Windows SDK 安装或取得微软的 `fxc.exe` 后，在项目根目录执行：

```sh
python3 Content/Shaders/Tools/compile-shaders.py --fxc "编译器的绝对路径/fxc.exe"
```

Windows 可把 `python3` 换为 `py`。macOS/Linux 额外传入 Wine 路径：

```sh
python3 Content/Shaders/Tools/compile-shaders.py --fxc "/path/to/fxc.exe" --wine "/path/to/wine64"
```

默认处理两份效果文件，附加 `--effect ArenaBoundary` 或 `--effect SpriteEffects` 可单独编译或校验。脚本只在成功编译后替换相应的 `.fxc`，同时更新源码和字节码的 SHA-256 清单。随时可检查交付资源是否与源码对应：

```sh
python3 Content/Shaders/Tools/compile-shaders.py --check
```
