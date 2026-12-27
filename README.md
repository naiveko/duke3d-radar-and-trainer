# Duke Nukem 3D: 20th Anniversary World Tour 雷达 Mod 与 Cheat Engine 修改器

本仓库包含《Duke Nukem 3D: 20th Anniversary World Tour》（`duke3d.exe`，32 位 EDuke32 衍生引擎，游戏内 Build 1281109）的两个单机工具：

- **HUD 雷达覆盖层（外部只读，不注入 DLL、不写游戏内存、不改游戏文件）**：实时标出距离玩家最近的存活敌人；按固定队列逐个指引秘密；标出尚未拾取的钥匙卡（蓝 / 红 / 黄）。覆盖层贴合游戏窗口客户区，按 `` ` `` 键开关。
- **Cheat Engine 修改器（.CT，CE 7.6）**：基于跨重启稳定的模块静态 RVA，提供「★ 一键应用并锁定」（满血 100 / 护甲 100 / 钥匙卡全开 / 全武器 / 全弹药满），以及生命值、护甲、12 种弹药、13 种武器共 32 条记录。

> 仅用于单人离线游戏与学习交流，请自备正版游戏。本仓库不包含游戏本体、`duke3d.pdb` 或任何游戏资源文件。本项目与游戏开发商、发行商无关联。

## 仓库内容

| 路径 | 内容 |
| --- | --- |
| `radar-mod/` | HUD 雷达 Mod v1.0.0：C# 源码、编译脚本、可执行文件、启动脚本、截图与详细说明 |
| `radar-mod/bin/Duke3DRadar.exe` | 雷达覆盖层程序（`Duke3DRadar.ini` 放同目录），直接运行 |
| `radar-mod/README.md` | 雷达判定规则、内存依据、安装、配置、验证记录与已知限制 |
| `cheat-table/Duke Nukem 3D 修改器.CT` | Cheat Engine 7.6 修改表（`CheatEngineTableVersion="46"`，32 条记录） |
| `cheat-table/使用说明.md` | 修改器条目表、偏移、静态 RVA、CE 内验证记录与已知限制 |
| `LICENSE` | GNU GPL-3.0 |

## 雷达 Mod

### 功能

- 红色标记：距离玩家最近的存活敌人（`敌人 xx m`）。
- 黄色标记：按固定队列逐个指引的秘密（`秘密 i/n xx m`，`i = ps.secret_rooms + 1`，`n = ps.max_secret_rooms`）；只指向 `ps.secretsects[]` 中的当前项，不会因为玩家靠近其他秘密切换。
- 青绿色标记：尚未拾取的钥匙卡（`ACCESSCARD`，picnum 60；`pal 0` 蓝、`pal 21` 红、`pal 23` 黄）；`got_access` 已有对应位时自动隐藏。本版不标锁门。
- 目标在画面内画菱形 + 标签；在画面外或背后在屏幕边缘画同色方向箭头 + 标签。
- 左上角摘要条一行显示 敌人 / 秘密 / 钥匙 状态；多个标签自动上下避让。
- 按 `` ` `` 键（Esc 下方，GRAVE）开关全部指引（状态写回 ini）；托盘图标双击切换、右键退出。
- 每 200ms 刷新一次；游戏进程退出后自动等待、重开后自动重新附着（RVA 相对模块基址，兼容 ASLR）。
- 高 DPI：Per-Monitor V2 感知，按物理客户区定位与缩放。

> **请用窗口化模式**：游戏全屏时 GDI 覆盖层不会显示在游戏画面之上，按 Alt+Enter 切到窗口化即可。

### 判定规则摘要

| 目标 | 判定 |
| --- | --- |
| 敌人 | `statnum == 2`、`picnum` 落在存活区间、`extra > 0`，取平面距离最近者 |
| 秘密 | `ps.secretsects[ps.secret_rooms]`（队列按已找到数推进） |
| 钥匙卡 | `statnum == 2 && picnum == 60`，按 `pal` 区分颜色，`got_access` 对应位已置位则隐藏 |

### 截图

E1L1 出生点：摘要条 + 三个离屏箭头：

![E1L1 出生点](radar-mod/screenshots/01-start-three-targets.png)

站在敌人面前：红色菱形压在敌人身上（`敌人 0.8m`）：

![敌人画面内标记](radar-mod/screenshots/02-enemy-marker-onscreen.png)

安装、配置（`Duke3DRadar.ini`）、完整 picnum 区间与验证记录见 [`radar-mod/README.md`](radar-mod/README.md)。

## Cheat Engine 修改器

对应文件：`cheat-table/Duke Nukem 3D 修改器.CT`，适用于 Cheat Engine 7.6（表版本 46）与 Build 1281109 的 `duke3d.exe`（32 位）。

### 使用步骤

1. 启动游戏并**进入关卡**（主菜单 `ps[0].active != 1`，脚本会报错提示先进入关卡）。
2. 打开 Cheat Engine 7.6（需管理员）→ 加载 `cheat-table/Duke Nukem 3D 修改器.CT` → 选择进程 `duke3d.exe`。
3. 勾选 **★ 一键应用并锁定**，或单独勾选某个条目。取消勾选「★ 一键应用并锁定」会同时关闭它带起来的所有子项。

### 功能

- **★ 一键应用并锁定（满血 100 / 护甲 100 / 钥匙全开 / 全武器 / 全弹满）**：写 `shield_amount=100`、`got_access=7`、`gotweapon[0..12]=1`、`ammo_amount[1..12]=max_ammo_amount[i]`，再激活下列记录保持冻结。
- **生命值 100（锁定）**：`sprite[ps[0].spriteIndex].extra`（int16），100ms Lua 定时器在 `0 < hp < 100` 时写回 100。
- **护甲 100**、**钥匙卡全开（蓝+红+黄）**：`ps[0]+0x382`、`ps[0]+0x31E` 冻结。
- **弹药补满 ×12**：`ammo_amount[1..12]` 冻结在各自上限（手枪 200、霰弹枪 50、转管机枪 200、火箭筒 50、管状炸弹 50、缩小枪 50、毁灭者 99、遥控炸弹 10、冷冻枪 99、遥控引爆器 50、扩增枪 50、火焰喷射器 99）。
- **解锁全部武器 ×13**：`gotweapon[0..12]`。

完整记录表、`player_struct` / `sprite` 偏移与静态 RVA 见 [`cheat-table/使用说明.md`](cheat-table/使用说明.md)。

### 已知限制

- 血量锁定是 100ms 轮询写回，不是瞬时无敌：一帧内受到 ≥100 的致命伤害仍可能死亡；死亡后不再写回。
- 弹药冻结值 = 各槽上限，不建议超过上限。
- `gotweapon` 全 1 只是「持有」标记，切枪后即可使用新武器。
- 表内地址是 `duke3d.exe` 的 32 位静态 RVA（如 `ps` = `0x5FB5B0`），换其它版本需按 `使用说明.md` 重新核对 RVA。

## 验证状态

**雷达 Mod**

- 已验证（本机实机 E1L1，窗口化 1280×720）：进程附着与 ASLR 重算；摘要条「敌人 9.6m｜秘密 0/8｜红卡 13m」与独立 Python 从内存计算一致；画面内投影（菱形 + `敌人 0.8m`）、离屏箭头与标签避让；`` ` `` 键开关 + ini 写回；非前台自动隐藏；高 DPI 定位。
- 未验证 / 已知限制：全屏模式覆盖层不可见（用窗口化）；不标锁门（门扇区颜色映射未确认）；死亡 / 暂停界面不隐藏；秘密队列按计数推进；不处理视角俯仰；敌人 picnum 区间基于 DEFS.CON / GAME.CON，DLC / MOD 额外 actor 不识别。

**Cheat Engine 修改器**

- 已验证（2026-12-27，CE 7.6 管理员进程内）：`loadTable` 加载 32 条记录全部解析；勾选「★ 一键应用并锁定」后 hp=100 / shield=100 / got_access=7 / 武器全 1 / 弹药=各槽上限（Active 记录 29 条）；破坏写 hp=37 / shield=0 / 手枪=5 后 1~2s 被写回 100 / 100 / 200；取消勾选后写回值不再被拉回（冻结与血量定时器都停止）；再次勾选恢复生效；测试后内存已还原基线。
- 未验证 / 已知限制：仅在 E1L1 开局（含 PAUSE 菜单）验证；其它关卡、死亡重开、读档未逐一走查。

## 目录结构

```text
duke3d-radar-and-trainer/
├─ README.md
├─ LICENSE                         # GNU GPL-3.0
├─ cheat-table/
│  ├─ Duke Nukem 3D 修改器.CT
│  └─ 使用说明.md
└─ radar-mod/
   ├─ README.md
   ├─ build.ps1
   ├─ preview.png
   ├─ 启动雷达.bat
   ├─ 以管理员身份启动雷达.bat
   ├─ src/Duke3DRadar.cs
   ├─ bin/Duke3DRadar.exe
   ├─ bin/Duke3DRadar.ini
   └─ screenshots/
      ├─ 01-start-three-targets.png
      └─ 02-enemy-marker-onscreen.png
```

> 文档与脚本里出现的 `G:\Duke Nukem 3D - 20th Anniversary World Tour\`、`C:\Users\GUGU\...` 等路径为作者本机工作目录示例。

## 许可协议

本项目原创的雷达 Mod 源码与二进制、Cheat Engine 表与文档均采用 **GNU General Public License v3.0（GPL-3.0-only）**，完整条款见 [`LICENSE`](LICENSE)。

## 免责声明

- 本项目仅供单人离线游戏与学习交流使用，请勿用于联机、绕过 DRM 或侵犯他人权益的场景。
- 使用修改器可能影响游戏成就、存档或体验，请自行承担风险。
- 游戏名称与相关商标、版权归其各自权利人所有；本项目与官方无关。