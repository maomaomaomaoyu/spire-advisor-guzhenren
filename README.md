# 蛊真人实时顾问（STS2）

一个可在 Slay the Spire 2 游戏内运行的《蛊真人》角色决策模组。它读取当前公开局面，在战斗、地图、事件、奖励、商店、休息点和宝箱中选择下一步；默认暂停等待手动操作，按 F9 执行一个建议，按 F8 开启或暂停连续自动游玩。

## 当前实现

- C# 游戏模组直接读取当前游戏状态，并通过游戏自己的命令和界面处理器操作合法选项。
- 战斗会按卡牌类型、费用、玩家生命、敌方生命和目标类型评分，并选择卡牌目标。
- 事件会按选项文本和生命风险评分；休息、地图路线、奖励、商店购买和跳过卡牌奖励也有评分策略。
- `src/guzhenren_advisor/audit.py` 保留为额外的词汇兼容性检查工具。

**决策器目前是可解释的规则策略，不是经过蛊真人对局数据训练的 SpireNet 模型。** 当前发行的 SpireAdvisor 检查点针对其自身词汇和角色训练；蛊真人专属卡牌会映射为未知词元，不能据此声称模型懂蛊真人机制。仓库提供的是现在可玩的完整流程顾问原型，策略强度仍需实战验证和迭代。

## 环境要求

- Slay the Spire 2 Windows 版和 .NET 9 SDK
- Workshop《蛊真人》模组 `GuZhenRen`，本机验证版本为 0.8.2
- 模组依赖会由游戏加载；项目清单要求 `GuZhenRen` 0.8.2 或更新版本

## 构建和安装

在 Windows PowerShell 中运行：

```powershell
dotnet build mod/GuZhenRenPilot/GuZhenRenPilot.csproj -c Release
```

项目默认从 `D:\steam\steamapps\common\Slay the Spire 2` 读取游戏程序集，并把 DLL 和模组清单复制到游戏的 `mods/GuZhenRenPilot`。其他 Steam 库可传入 `-p:Sts2Dir="完整游戏目录"`。

启动游戏并启用模组后，在一局蛊真人游戏里按 **F9** 执行一个决策；按 **F8** 切换连续自动游玩。左上角状态栏会显示当前模式和最近执行的选择。出现卡牌选择等基础游戏覆盖层时，模组调用游戏内置选择处理器。

## 验证

```powershell
dotnet build mod/GuZhenRenPilot/GuZhenRenPilot.csproj -c Release
$env:PYTHONPATH='src'; python -m unittest discover -s tests -v
```

编译已针对本机 STS2 0.115.0 游戏程序集完成。尚未完成载入游戏后的逐房间回归；地图事件文本、卡牌类型名和模组更新可能需要继续校准。

## 公平性

模组通过游戏公开状态、可见选项和游戏提供的合法命令作决策。它不读取抽牌顺序、随机种子或未揭示房间，也不修改存档。自动游玩由玩家按 F8 主动启用。

## 许可

本仓库原创代码采用 MIT 许可证。没有复制《蛊真人》Workshop 模组的代码或美术资源；请从作者的 Workshop 项目获取游戏模组本体。
