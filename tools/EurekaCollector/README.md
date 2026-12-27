# 优雷卡 NM 回放采集

从已结束的 BossModReborn 回放里提取 NPC 事件，再用游戏表补全技能属性。采集器不控制角色，不连接 MCP，不修改插件设置，不自动提交或上传。每个对话使用自己的两个克隆目录。公开 fork 的 `eureka` 分支保留模块和工具，所有样本仅进入已授权的私有数据仓库。

## 直接转给其他对话

> 只负责采集分配给你的岛或 FATE。使用 qimingzitaimafanle/BossmodReborn 的 eureka 分支里 tools/EurekaCollector 按此说明离线提取并核验。不要操作其他对话的游戏客户端或共享 Git 工作区。只向私有 qimingzitaimafanle/EurekaNM-Data 提交自己新增的 samples 下的 JSON。不要提交回放、人物资料、日志或截图。汇报岛名、FATE ID、新增文件数、缺少的机制和提交 SHA。不要把文件数当作独立击杀次数。

## 准备

1. 使用 Windows x64、Git、.NET 10 SDK、Dalamud 和 BossModReborn。工具按 `7.5.8.21` 的回放接口构建，无须编译或安装 fork。其他 BMR 版本可能改变内部回放接口。
2. 需要新录制时，在 BMR 的 Replays 设置检查 `Auto record duties, field operation combat and outdoor encounters`，建议开启 `Anonymize replays`。尽量在开战前进入附近并留到战斗结束。无须使用在线上传。已有本地回放可直接提取。
3. 选一个新的工作目录。每个采集者独立克隆，确认数据仓库在 GitHub 上仍为私有。以下命令都从两个仓库的共同父目录执行。

```powershell
git clone --depth 1 --single-branch --branch eureka https://github.com/qimingzitaimafanle/BossmodReborn.git
git clone https://github.com/qimingzitaimafanle/EurekaNM-Data.git
$collector = '.\BossmodReborn\tools\EurekaCollector\Collect.ps1'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File $collector -Island Pyros
```

`-Island` 可选 `Anemos` 常风、`Pagos` 恒冰、`Pyros` 涌火、`Hydatos` 丰水或小写 `all`。可选 `-Fate 1400` 只提取樵夫杰科，`-Latest 20` 只解析该岛最新的 20 个回放文件，先取最新文件再按 FATE 过滤。回放写入中或刚改动的文件会跳过，结束后等至少 15 秒再重跑。输入为空、校验不通过或指定范围内无可核验样本时命令返回失败。

默认读取 `%APPDATA%\XIVLauncher\pluginConfigs\BossModReborn\replays` 下文件名含 `EurekaPyros` 等岛名的 `.log`。可用 `-ReplayFolder`、`-BmrDir`（DLL 所在目录）、`-DalamudDir`、`-DataRoot` 指定不同目录。运行中的游戏只有一个安装路径时，脚本从进程路径找到 `game\sqpack`。游戏未启动或安装路径不唯一时，传 `-Sqpack 'D:\Games\FFXIV\game\sqpack'` 或设置 `FFXIV_SQPACK`。脚本只对当前 PowerShell 进程生效，不更改系统执行策略。

## 核验与提交

脚本检查数据仓库的 origin 和标记文件，执行采集并核验指纹、字段、地图、FATE、相对路径、技能表及额外字段。只有 `errors 0`、`rejected 0` 才继续。若旧样本的游戏表版本和本机不同，先核对版本，保留已有数据。只复核可用 `-VerifyOnly`。

```powershell
git -C EurekaNM-Data status --short --untracked-files=all
git -C EurekaNM-Data add -- samples/Pyros
git -C EurekaNM-Data diff --cached --name-only
```

把上面的岛名替换成分配给你的岛，检查暂存区只有自己新增的规范样本。如果 `written 0` 且没有新增文件，直接结束。否则提交并同步。更新工具时先对两个干净的克隆执行 `git pull --ff-only`，以便识别新版的可选字段。工具从同一回放补充缺失字段时会保留原文件名，只有原内容逐字节匹配才可补录。旧样本批量补录由维护者统一提交。

```powershell
git -C EurekaNM-Data commit -m "Add Pyros NM observations"
git -C EurekaNM-Data pull --rebase origin main
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File $collector -Island Pyros -VerifyOnly
git -C EurekaNM-Data push origin HEAD:main
```

并行推送被拒时再次拉取、核验、推送。同一个指纹的内容不同时先核对工具版本和游戏表，不要强推。公开 fork 不接收任何观察样本。原始日志即使经过插件匿名化，也不要提交。

## 如何读样本

文件位于 `samples/<岛>/<FATE>/<24 位指纹>.json`。每个文件对应一段回放中的一个 FATE，同一战斗可能被多个视角或分段记录。按核心事件内容去重，表格补充不改变指纹。

- `zone` 为 TerritoryType，`fate` 为 FATE ID。`bosses` 列出曾可选中且 BNpcName 与该 NM 匹配的 OID。双 Boss 可能有两个。角色可见范围之外的事件可能缺失。
- `events` 中 `actor` 只在单份样本内表示 NPC 序号，`oid` 为 BNpcBase，`nameId` 为 BNpcName。施法分身与本体可能同名，注意核对 `spawn.type`、`targetable` 与 `maxHP`。没有角色名、个人 ID、聊天、原始时间或源文件路径。
- `t` 以本场首个 NPC 事件为零点，单位毫秒。`pos` 和 `aim` 为世界 X、Z，`facing` 和 `direction` 为弧度。`target` 仅为类型。非地面技能的 `aim` 可能没有意义。
- `cast` 使用原始 `duration` 和 `elapsed` 毫秒值，`castEnd` 是读条状态消失，可能被打断。`effect` 为结算事件，可与开始读条的实际施法者不同。没有 `death` 不能推断结果。
- `radius` 是 NPC 首次出现时的碰撞半径。大小变化后请读 `activeRadius ?? radius` 获取当前半径。`interruptible` 是本次读条的可打断标记。旧样本未提供此标记时记为未知。
- `targetIndicators` 与 `hitIndicators` 为从零起的 `indicators` 数组下标，分别表示过去 15 秒内同一主目标或结算目标收到的标记。只比较回放内能精确匹配的对象，销毁后清空关联。下标仅指向标记事件，不能用作玩家标识。目标相同不足以证明某个标记由该技能产生。
- `damageExtent` 仅汇总能在同帧对象表匹配到的伤害目标。距离、横向偏移以施法者为原点，`maxAngle` 是相对结算朝向的最大绝对角度（度）。只反映命中的位置，不说明安全区边界，也不适用于直接推断地面技能的半径。
- `effects` 中 `kb:行号:附加距离` 表示击退，`status:编号` 和 `self:编号` 分别表示施加给目标和自身的状态。`candidate` 表示无 FATE 标签的临近辅助施法者。`indicators` 只保留附近玩家出现标记的相对时间和标记编号。两者都需额外证据才能归因。
- `actions` 来自当前本地英文游戏表，不保证等同于旧回放发生时的版本。`CastType`、`EffectRange`、`XAxisModifier`、`Omen` 要与施法者碰撞半径、时序、实际结算交叉核对。无法匹配目标或没看到命中时，保留未知。
