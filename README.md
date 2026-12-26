# 封锁区（Outpost 301）

一个用 Unity 做的 2D 俯视角射击 Demo。每局的目标是干掉 30 名感染者，活着撤离。最后一只倒下后还有 8 秒，可以回头捡漏。

场地里的木箱能挡子弹。看到紫圈怪拉出红线，往旁边翻滚，或者躲到箱子后面都行。别在墙角待太久，近战怪会绕过来。

## 跑起来

在 Windows 上用 Unity **2022.3.62f3c1** 打开仓库根目录，打开 [Outpost.unity](Assets/Scenes/Outpost.unity)，点 Play，再选「开始行动」。

想打包的话，点编辑器菜单里的 `Outpost → Build Windows`。生成的程序在 `Build/Outpost.exe`，拷到别的电脑时记得带上整个 `Build` 文件夹。

## 操作

| 按键 | 用法 |
| --- | --- |
| WASD / 方向键 | 移动 |
| 鼠标 | 指哪打哪，按住左键连射 |
| 空格 | 朝移动方向翻滚，站着不动时朝准星翻滚 |
| B / Tab | 开关背包，查看背包时战斗暂停 |
| Esc | 关闭背包，或暂停、继续游戏 |
| F3 | 切换 30、60、120 FPS 上限 |

靠近掉落物就能自动拾取。背包有 30 格，同类物品会先堆在一起，装不下的留在地上。已经捡到的东西会存进 SQLite，阵亡、重开或退出游戏都不会丢。

存档位置是 `%USERPROFILE%\AppData\LocalLow\FieldLab\Outpost301\outpost.db`。

## 压力测试

主菜单里可以直接选 100、500 或 1000 个敌人。打死多少就补多少，玩家会保留最后 1 点血，方便一直跑下去。手动压测和普通对局共用背包。

想看优化前后的差别，可以在打包后的 `Build` 目录里打开 PowerShell，运行下面这条命令。测试时保持窗口可见，跑完会自动退出，结果在 `bench.log` 里。这套自动测试用的是独立存档。

```powershell
.\Outpost.exe -trial bench -logFile "$PWD\bench.log"
```

为了让怪物互相避让，每只怪都得知道附近有谁。千人测试会跑两遍，第一遍逐一检查其他 999 只怪，第二遍只查所在格和周围八格。搜日志里的 `BENCH` 就能对比两次的平均帧率和帧耗时。

## 改参数

移动速度、翻滚距离、射击间隔和镜头跟随都能在场景里调。选中 `Outpost 301`，展开 Inspector 里的 `Cfg`。翻滚距离由速度和持续时间共同决定。

物品和掉落规则在 [Loot.xlsx](Config/Loot.xlsx) 里。改完表格后，在仓库根目录执行下面两行，等 Unity 重新导入 [Loot.json](Assets/Resources/Loot.json) 就能试玩。只跑游戏不用装 Python。

```powershell
python -m pip install openpyxl
python Config/import_loot.py .
```
