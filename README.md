# MelvorSpeed

《Melvor Idle 2》非官方倍速模组，适用于 Steam Windows 版。可在游戏内调节 **1× 到 100×**，离线倍速、取消离线上限和战斗加速都可以单独开关。界面为简体中文，每个角色独立记忆设置。

**[下载最新版](https://github.com/Twispra/MelvorSpeed/releases/latest)** · [下载前置加载器](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) · [反馈问题](https://github.com/Twispra/MelvorSpeed/issues) · [English](#english)

## 安装

首次使用请先备份存档，然后退出游戏。已装好 Melvor Mod Loader 的玩家可以跳过第 2 步。

1. 在 Steam 库右键《Melvor Idle 2》，选择 **管理 → 浏览本地文件**。找到放着 `Melvor2.exe` 的目录。
2. 从 [Nexus Mods](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) 的 Main Files 下载 **Melvor Mod Loader**，解压到上面的目录。确认 `override.cfg` 和 `Melvor2.exe` 在同一层。
3. 从 [Releases](https://github.com/Twispra/MelvorSpeed/releases/latest) 的 Assets 下载 **`MelvorSpeed-1.1.0.zip`**，也解压到游戏根目录，合并 `mods` 文件夹。GitHub 自动生成的 Source code 压缩包只含源码。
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

## 倍速设置

| 操作 | 默认值 | 效果 |
| --- | --- | --- |
| F10 打开或收起面板 | 1× | 预设、滑块和加减按钮即时生效。关闭面板后继续运行 |
| 离线使用相同倍速 | 开 | 按退出前保存的倍率计算下一次离线进度 |
| 取消离线时长上限 | 关 | 开启后按完整离线时长结算，也可单独搭配 1× 使用 |
| 战斗加速（含离线） | 关 | 关闭时，在战斗及等待敌人重生期间全局保持 1×，战斗结束恢复所选倍率 |
| F9 恢复 1× | — | 将当前角色的倍率保存为 1×，保留三个开关 |

**想让离线 1 小时按 100 小时计算？** 选择 100×，打开「离线使用相同倍速」和「取消离线时长上限」，再正常退出游戏。如果角色正在战斗，还要打开「战斗加速（含离线）」。首次安装时还没有保存过倍率，第一次读档会使用 1×。

假设角色原有上限为 24 小时，正在进行非战斗活动，所选倍率为 100×。

| 实际离线 | 离线倍速 | 取消上限 | 结算目标 |
| --- | --- | --- | --- |
| 1 小时 | 开 | 关 | 24 小时 |
| 1 小时 | 开 | 开 | 100 小时 |
| 30 小时 | 关 | 开 | 30 小时 |
| 30 小时 | 开 | 开 | 3,000 小时 |

## 使用前须知

- 加速会影响游戏平衡。**开启战斗加速后，敌人攻击、角色死亡风险和食物消耗也会随之加快。** 建议先在非战斗技能上试 2×。实际产出受材料、背包和行动停止条件影响。
- 游戏会逐步模拟离线进度。高倍率叠加长时间离线可能需要很久。点击 **停止追加** 可以放弃未完成的额外时长，保留原版应得时长和已经完成的进度。恢复 1× 或卸载不会撤销已保存的结果。
- 仅在游戏触发原版离线结算时生效。当前版本读档相隔不足 10 秒通常不会触发。是否加速战斗按离线结算开始时的活动判定。电脑休眠后，游戏在等待窗口重新获得焦点期间另行追加的尾段沿用原速。
- 在线加速有每个物理帧约 5 毫秒的额外计算预算，实际倍率可能低于目标。不要同时启用其他全局倍速或修改离线时长的模组。
- 设置保存在本机 `mods/MelvorSpeed/settings/`，不写入角色存档，不随云存档同步。模组不会更改系统时钟或替换原版 DLL。

## 升级、卸载与排查

退出游戏后将新版压缩包解压到游戏根目录，覆盖旧版同名文件即可。保留 `settings` 文件夹可保留角色设置。若 F9 或 F10 冲突，可在 **F1 → Mods** 中重新绑定。

仅停用本模组时，将 `MelvorSpeed.dll` 改名为 `MelvorSpeed.dll.off` 即可。彻底卸载可移走整个 `mods/MelvorSpeed` 文件夹。若游戏更新后无法启动，把根目录的 `override.cfg` 改名为 `override.cfg.off` 可临时停用加载器和所有依赖它的模组。

没有面板时，检查有无多套一层 `mods` 目录，以及游戏目录下 `MelvorModLoader.log` 是否含 `Mod loaded: MelvorSpeed`。反馈问题请提供游戏版本、加载器版本、模组版本和复现步骤，请勿上传私密信息或完整存档。

## 兼容性与测试

基于 Melvor Idle 2 **0.11.9-alpha.7**、[falorfrozen 的 Melvor Mod Loader 0.3.2](https://github.com/falorfrozen-cmd/MelvorModLoader) 和 Godot 4.8 .NET 开发。安装包不含游戏或加载器。游戏更新可能影响兼容性。

已在独立 Godot 场景中使用游戏的原版计时器、离线计数器和结算循环进行测试，使用内存测试角色。长时间用例检查结算目标，未跑完数千小时的实际角色模拟。开发和测试步骤见 [BUILD.md](BUILD.md)。

## English

Unofficial **Melvor Idle 2** speed mod for Windows on Steam. The in-game panel is in Simplified Chinese. Back up your save and close the game. Extract [Melvor Mod Loader](https://www.nexusmods.com/melvoridle2/mods/2?tab=files) and then the [MelvorSpeed release ZIP](https://github.com/Twispra/MelvorSpeed/releases/latest) beside `Melvor2.exe`. Check for `mods/MelvorSpeed/MelvorSpeed.dll`.

Open a character and press **F10** to choose 1–100×. The switches, from top to bottom, control offline scaling (on), removal of the offline cap (off), and combat acceleration (off). Enable the first two for a full 100 hours of simulated time per hour away at 100×. Combat stays at 1× unless enabled. Higher speeds affect enemies and resource use too.

**F9** saves 1× for this character. **F1** opens the loader's hotkey menu. Very long offline calculations can take a while. Click **停止追加** to stop extra processing without losing normal or already simulated progress. Preferences are local to each character. Remove the mod folder while the game is closed to uninstall.
