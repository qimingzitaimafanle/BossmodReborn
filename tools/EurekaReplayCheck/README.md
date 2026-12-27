# EurekaReplayCheck

用已编译的 fork 离线重放本地 BMR 记录，检查按 OID 注册、FATE 归属、模块激活、AI 危险区域和伤害提示。直接从本地 DLL 加载模块，使用 BMR 的默认成熟度与启用条件，不读取个人设置，不操作游戏客户端，不输出原始回放内容。

## 运行

在 Windows x64 安装 .NET 10 SDK 和 Dalamud，先按仓库方法构建 Release x64 插件。在仓库根目录执行以下命令。

```powershell
dotnet run --project tools/EurekaReplayCheck -c Release -- all
dotnet run --project tools/EurekaReplayCheck -c Release -- Pyros --require-zones 1399,1400,1401,1402,1404
dotnet run --project tools/EurekaReplayCheck -c Release -- Pyros --mode manager --require 1399,1402
dotnet run --project tools/EurekaReplayCheck -c Release -- Pagos --require 1358 --input 'D:\Replays'
```

默认 DLL 路径为 `BossMod/bin/x64/Release`，默认回放路径为 `%APPDATA%\XIVLauncher\pluginConfigs\BossModReborn\replays`。可通过 MSBuild 参数 `-p:BmrDir=...` 指向另一份编译结果。非默认 Dalamud 路径用环境变量 `DALAMUD_HOME`。第一个参数支持 `Anemos`、`Pagos`、`Pyros`、`Hydatos` 和 `all`，加 `--latest N` 限制到最新 N 个匹配文件。正在写入、刚更新、空文件和超过 256 MiB 的回放会被跳过。

## 如何判读

- 默认 `--mode registry` 按 OID 直接构建模块，可以用远处录到的战斗检查机制。`--mode manager` 改用 BMR 的 BossModuleManager，由默认配置决定是否加载和选中某个模块，只有被选中且状态机激活的帧计入活动统计。要验证自动选择，务必再跑后者。
- `closestEngaged` 为该 FATE 的可选中本体在战斗中距录制者最近的三维距离，单位码。没有观测时为 `-`。录到技能并不保证录制者进入了模块自动加载范围。
- `inFateTicks` 统计能读取本地角色、且客户端将当前 FATE 记录为该目标的帧数。恒冰模块会核对当前 FATE，远处录到的技能不会使它接管其他战斗。该列为零时只能说明录像中没有相应入场记录。两种模式都保留此条件，均不会根据怪物标签伪造入场事件。
- 每个 FATE 一行。`loaded` 是创建模块实例的次数，`active` 是激活过的实例数，`ticks` 为激活状态下处理的帧数。一个 FATE 可有多个实例，同一场也可能录了多段。
- `casts` 是带该 FATE 标签的不同读条技能数，包含辅助施法者。`components` 为激活组件数的峰值。`forbiddenTicks` 与 `damageTicks` 分别统计产生禁区与预测伤害的帧数，`maxSimultaneous` 为同帧禁区峰值。
- `--require` 要求指定 FATE 至少实际激活并启用组件。`--require-zones` 额外要求至少产生过一次禁区。只有伤害提示、没有地面躲避机制的目标请使用前者。
- 无回放激活任何模块、缺少所要求的 FATE、处理异常、模块报错或在角色位置计算出 NaN 距离均会返回非零退出码。未指定必须覆盖的 FATE 时，未录到的单个 FATE 不影响其他样本的检查。
- 该检查重放地图、帧、Actor、队伍槽位和客户端当前 FATE 的变更事件。它不会重建完整的游戏渲染、实时输入、寻路或仇恨管理。禁区出现不代表方向、大小、持续时间、站位和每个机制的处理均正确，仍需结合技能表与专项验证。
