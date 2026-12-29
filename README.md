# MelvorSpeed

《Melvor Idle 2》非官方倍速模组，适用于 Steam Windows 版。**在线、离线、在线战斗、离线战斗**可以分别设置 1× 到 100× 的整数倍率，也可以共用倍率。面板使用简体中文，每个角色独立记忆设置。

**[下载最新版](https://github.com/Twispra/MelvorSpeed/releases/latest)** · [下载前置加载器](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) · [反馈问题](https://github.com/Twispra/MelvorSpeed/issues) · [English](#english)

## 安装

首次使用请先备份存档，然后退出游戏。已装好 Melvor Mod Loader 的玩家可以跳过第 2 步。

1. 在 Steam 库右键《Melvor Idle 2》，选择 **管理 → 浏览本地文件**。找到放着 `Melvor2.exe` 的目录。
2. 从 [Nexus Mods](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) 的 Main Files 下载 **Melvor Mod Loader**，解压到上面的目录。确认 `override.cfg` 和 `Melvor2.exe` 在同一层。
3. 从 [Releases](https://github.com/Twispra/MelvorSpeed/releases/latest) 的 Assets 下载 **`MelvorSpeed-1.2.1.zip`**，也解压到游戏根目录，合并 `mods` 文件夹。GitHub 自动生成的 Source code 压缩包只含源码。
4. 从 Steam 启动游戏，进入角色，等离线结算完成，按 **F10** 打开面板。也可以按 **F1** 打开 Mods 菜单。

安装后的关键文件应为

```text
Melvor Idle 2/
├─ Melvor2.exe
├─ override.cfg
├─ data_MelvorModLoader_windows_x86_64/
└─ mods/
   └─ MelvorSpeed/
      ├─ MelvorSpeed.dll
      └─ 使用说明.md
```

## 分别设置四种倍率

按 **F10** 打开面板，先点要调整的项目，再点击预设倍率、拖动滑块或点加减按钮。切换项目不会改变倍率。

面板顶部显示当前倍率和限速提示。再按 **F10** 收起面板，倍速继续生效，屏幕底部的每小时收益栏不会再被遮挡。面板关闭时也能按 **F9** 恢复 1×。

| 项目 | 适用场景 | 默认跟随规则 | 示例 |
| --- | --- | --- | --- |
| 在线 | 游戏运行时的非战斗活动 | 基础倍率，初始为 1× | 10× |
| 离线 | 离线结算时的非战斗活动 | 跟随「在线」 | 50× |
| 在线战斗 | 游戏运行时的战斗 | 跟随「在线」 | 5× |
| 离线战斗 | 开始离线结算时正在战斗 | 有单独设置的「在线战斗」时跟随它，否则跟随「离线」 | 2× |

后三项只要手动调过倍率，就会独立保存。点 **「恢复跟随」** 可让当前项重新按表中的规则变化。例如按上表设置后，在「离线战斗」点一次「恢复跟随」，它会变成 5×。再让「在线战斗」恢复跟随，「离线战斗」就会变成 50×。

**F9** 将当前角色的四项倍率全部恢复到 1×，并恢复默认跟随规则。三个开关保持不变。切换角色后，面板回到「在线」，并读取该角色自己的设置。

## 哪些倍率会生效

| 开关 | 初始状态 | 效果 |
| --- | --- | --- |
| 离线加速 | 开 | 关闭后，所有离线活动按 1× 结算 |
| 战斗加速 | 关 | 关闭后，战斗和等待敌人重生期间保持 1×。在线战斗结束后恢复非战斗倍率 |
| 取消离线时长上限 | 关 | 开启后按完整离线时长计算，倍率为 1× 时也可使用 |

**要加速离线战斗，必须同时开启「离线加速」和「战斗加速」。** 关闭开关会保留已选倍率。若开启了「取消离线时长上限」，按 F9 后仍会按完整离线时长结算。

### 离线 1 小时怎样按 100 小时计算？

在「离线」选择 100×，打开「离线加速」和「取消离线时长上限」，再正常退出游戏。如果要让离线战斗也按 100× 计算，在「离线战斗」选择 100× 并打开「战斗加速」。首次安装且还没有保存倍率的角色，第一次读档按 1× 结算。

以非战斗活动为例，假设角色原有上限为 24 小时，「离线」设为 100×。

| 实际离线 | 离线加速 | 取消上限 | 结算目标 |
| --- | --- | --- | --- |
| 1 小时 | 开 | 关 | 24 小时 |
| 1 小时 | 开 | 开 | 100 小时 |
| 30 小时 | 关 | 开 | 30 小时 |
| 30 小时 | 开 | 开 | 3,000 小时 |

## 使用前须知

- 加速会影响游戏平衡。**战斗加速也会加快敌人攻击和食物消耗，增加角色死亡风险。** 建议先在非战斗技能上试 2×。实际产出受材料、背包和行动停止条件影响。
- 游戏会逐步模拟离线进度。高倍率叠加长时间离线可能需要很久。点击 **停止追加** 可以放弃未完成的额外时长，保留原版应得时长和已经完成的进度。恢复 1× 或卸载不会撤销已保存的结果。
- 只有游戏触发离线结算时，离线设置才会生效。当前版本读档相隔不足 10 秒通常不会触发。游戏按结算开始时的活动选择本次离线倍率。电脑休眠后，游戏在等待窗口重新获得焦点期间另行追加的时长沿用原速。
- 在线加速有每个物理帧约 5 毫秒的额外计算预算，实际倍率可能低于目标。不要同时启用其他全局倍速或修改离线时长的模组。
- 设置保存在本机 `mods/MelvorSpeed/settings/`，不写入角色存档，不随云存档同步。模组不会更改系统时钟或替换原版 DLL。

## 升级、卸载与排查

退出游戏后将新版压缩包解压到游戏根目录，覆盖旧版同名文件即可。保留 `settings` 文件夹，新版会沿用已有的倍率和开关，未单独设置的倍率默认跟随。若 F9 或 F10 冲突，可在 **F1 → Mods** 中重新绑定。

仅停用本模组时，将 `MelvorSpeed.dll` 改名为 `MelvorSpeed.dll.off` 即可。彻底卸载可移走整个 `mods/MelvorSpeed` 文件夹。若游戏更新后无法启动，把根目录的 `override.cfg` 改名为 `override.cfg.off` 可临时停用加载器和所有依赖它的模组。

没有面板时，检查有无多套一层 `mods` 目录，以及游戏目录下 `MelvorModLoader.log` 是否含 `Mod loaded: MelvorSpeed`。反馈问题请提供游戏版本、加载器版本、模组版本和复现步骤，请勿上传私密信息或完整存档。

## 兼容性与测试

基于 Melvor Idle 2 **0.11.9-alpha.7**、[falorfrozen 的 Melvor Mod Loader 0.3.2](https://github.com/falorfrozen-cmd/MelvorModLoader) 和 Godot 4.8 .NET 开发。安装包不含游戏或加载器。游戏更新可能影响兼容性。

已在独立 Godot 场景中使用游戏的原版计时器、离线计数器和结算循环进行测试，使用内存测试角色。长时间用例检查结算目标，未跑完数千小时的实际角色模拟。开发和测试步骤见 [BUILD.md](BUILD.md)。

## English

Unofficial **Melvor Idle 2** speed mod for Windows on Steam, with a Simplified Chinese panel. Back up your save and close the game. Extract [Melvor Mod Loader](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) and then [MelvorSpeed-1.2.1.zip](https://github.com/Twispra/MelvorSpeed/releases/latest) from the release assets beside `Melvor2.exe`. Check for `mods/MelvorSpeed/MelvorSpeed.dll`.

Open a character, wait for offline progress to finish and press **F10**. Select a tab, then click a preset, drag the slider or use +/− to set a whole number from 1× to 100×. Switching tabs alone leaves speeds unchanged.

The panel header shows the current speed and any performance limit. Press **F10** again to close the panel. Your speed stays active, the hourly income bar stays clear and **F9** still works.

| Tab | Activity | Default | Example |
| --- | --- | --- | --- |
| 在线 | Online, outside combat | Base speed, initially 1× | 10× |
| 离线 | Offline, outside combat | Follows 在线 | 50× |
| 在线战斗 | Online combat | Follows 在线 | 5× |
| 离线战斗 | Offline combat | Follows a custom 在线战斗 speed if set, otherwise 离线 | 2× |

Changing any of the last three speeds makes it independent. Click **恢复跟随** to restore that tab's default behavior. **F9** resets all four speeds to 1× and restores the default links, keeping the switches unchanged. **F1** opens the loader's hotkey menu.

- **离线加速** enables offline acceleration and starts on. **战斗加速** enables combat acceleration and starts off. **To speed up offline combat, turn both on.** Turning a switch off keeps your saved speeds.
- **取消离线时长上限** removes the character's offline time cap and starts off. Enable it with offline acceleration and set 离线 to 100× to simulate 100 hours of non-combat activity per hour away.
- Combat acceleration also speeds up enemies and food use. The activity at the start of offline processing determines the multiplier for that run. Long runs can take time. Click **停止追加** to stop extra processing while keeping normal and already simulated progress.

Settings are local to each character. Keep `settings` when upgrading from an earlier release. To uninstall, close the game and move `mods/MelvorSpeed` out of the game folder.
