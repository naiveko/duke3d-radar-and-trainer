# Duke Nukem 3D 20th Anniversary World Tour 雷达 Mod v1.0.0

Duke Nukem 3D: 20th Anniversary World Tour（`G:\Duke Nukem 3D - 20th Anniversary World Tour\duke3d.exe`，32 位 EDuke32 衍生版，Build 1281109）的外部雷达覆盖层：只读取游戏进程内存并在游戏窗口客户区上叠加透明指引，**不注入 DLL、不写游戏内存、不修改游戏文件、不改动存档或配置**。

- 红色标记：距离玩家最近的存活敌人（`敌人 xx m`）。
- 黄色标记：按固定队列逐个指引的秘密（`秘密 i/n xx m`，`i = ps.secret_rooms + 1`，`n = ps.max_secret_rooms`）；只指向 `ps.secretsects[]` 中当前序号的一个，不会因玩家靠近其他秘密切换。
- 青绿色标记：尚未拾取的钥匙卡（`ACCESSCARD`，picnum 60；`pal 0 → 蓝卡`、`pal 21 → 红卡`、`pal 23 → 黄卡`，未知 pal 显示 `钥匙卡`）；`ps.got_access` 已有对应位（1 蓝 / 2 红 / 4 黄）时自动隐藏。**本版不标注锁门**（见「已知限制与未验证项」）。
- 目标在画面内：目标投影位置画菱形 + 标签；在画面外或背后：屏幕边缘画同色方向箭头 + 标签。
- 左上角摘要条一行显示 敌人 / 秘密 / 钥匙 状态；多个标签自动上下避让。
- 不做圆形雷达盘（按用户要求只用颜色标记 + 标签）。
- 按 **` 键（波浪号/反引号，位于 Esc 下方）** 开关全部指引（默认开启，状态写回 ini）。**不要用 F8**：Duke3D 内置 F8 = 消息开关（实测会同时切游戏消息），F9 = 读档界面，F5/F6 常见为快速存读档。
- 托盘图标：双击切换显示，右键菜单可切换或退出。
- 游戏不是前台窗口、最小化或玩家生命值 ≤ 0 时自动隐藏；回到游戏后自动恢复。
- 每 200ms 重新扫描一次；游戏进程退出后自动等待，重开进程后自动重新附着（RVA 相对模块基址，兼容 ASLR）。
- 高 DPI：进程声明 Per-Monitor V2 感知，按物理客户区动态定位与缩放（实测 3840×2160、150% 缩放桌面）。

> **重要：请用窗口化模式游玩。** 实测游戏全屏（独占/全屏翻页）时，GDI 透明覆盖层不会显示在游戏画面之上；按 **Alt+Enter** 切到窗口化后覆盖层立即出现。窗口大小随意，覆盖层按 `GetClientRect + ClientToScreen` 跟随客户区。

## 文件结构

```text
Duke3D 雷达Mod\
├─ src\Duke3DRadar.cs             单文件 C# 源码（WinForms + ReadProcessMemory）
├─ build.ps1                      编译脚本（.NET Framework 4.x csc）
├─ bin\Duke3DRadar.exe            编译产物（运行本程序）
├─ bin\Duke3DRadar.ini            默认配置（放在 exe 同目录）
├─ 启动雷达.bat                   普通权限启动
├─ 以管理员身份启动雷达.bat       UAC 提权启动（游戏以管理员身份运行时使用）
├─ screenshots\                   实机截图（窗口化 1280×720 客户区）
│  ├─ 01-start-three-targets.png  E1L1 出生点：摘要条「敌人 9.6m｜秘密 0/8｜红卡 13m」+ 三个离屏箭头与标签
│  └─ 02-enemy-marker-onscreen.png 站在敌人面前：红色菱形压在敌人身上「敌人 0.8m」+ 红卡/秘密离屏箭头
├─ preview.png                    预览图（上面两张纵向拼接）
├─ README.md                      本文件
└─ Duke3D 雷达Mod v1.0.0.zip     可分发压缩包（bin、启动脚本、README、preview、screenshots）
```

## 使用

1. 启动游戏（`duke3d.exe`），进入关卡；按 **Alt+Enter** 确保是**窗口化**模式。
2. 运行本目录的 `启动雷达.bat`（普通权限即可；若游戏以管理员身份运行，用 `以管理员身份启动雷达.bat`）。
3. 雷达自动附着并显示，无需切换窗口或输入命令。未启动游戏时程序停在托盘，游戏启动后自动附着。
4. 按 `` ` `` 开关；或双击托盘图标切换；右键托盘图标可退出。
5. 卸载：退出托盘程序，删除整个 `Duke3D 雷达Mod` 文件夹即可；不写注册表、不改游戏目录。

- 雷达不要求放在游戏目录；从自身目录读取 `Duke3DRadar.ini`。不要放在只读目录（否则无法保存 `Enabled`）。

## 配置（`Duke3DRadar.ini`，UTF-8）

| 键（`[General]`） | 默认 | 说明 |
| --- | --- | --- |
| `Enabled` | `true` | 总开关；按 `` ` `` 切换后写回这一行（保留其余注释与设置） |
| `ShowEnemies` | `true` | 显示最近存活敌人 |
| `ShowSecrets` | `true` | 显示当前秘密 |
| `ShowKeys` | `true` | 显示未拾取钥匙卡 |
| `ShowDistance` | `true` | 标签与摘要显示距离（`<10m` 保留一位小数，否则取整） |
| `ShowSummary` | `true` | 左上角摘要条 |
| `MarkerScale` | `1.00` | 标记/文字整体缩放（0.5–3.0，在窗口高度/720 的基础上再乘） |
| `ToggleKey` | `GRAVE` | 开关热键名：`GRAVE`（`` ` ``）、`F1`–`F12`、`INSERT`、`HOME`、`END`、`TAB`、`PGUP`、`PGDN`、`DELETE` 或单个字母/数字。注意 F5/F6/F8/F9 与游戏内置功能冲突 |
| `Fov` | `90` | 水平视场角（60–130），需与游戏显示设置一致；游戏默认 90 |
| `ScanIntervalMs` | `200` | 扫描周期（80–2000 ms） |
| `[Diagnostics] VerboseLog` | `false` | 预留（本版未输出日志） |

## 判定规则与内存依据

以下地址均来自本机 `duke3d.exe`（32 位，Build 1281109，附带 `duke3d.pdb` 符号校对）实测；RVA 相对模块基址（本次运行基址 0xE0000，每次附着重新从 `CreateToolhelp32Snapshot / Module32FirstW` 读取 `modBaseAddr`）。

### 模块静态 RVA（`duke3d.exe`）

| 用途 | RVA | 读取方式 |
| --- | --- | --- |
| 玩家结构数组 `player_struct ps[16]` | `0x5FB5B0` | 每帧读 `ps[0]` 共 1032 字节（步长 0x408） |
| 精灵数组 `sprite[16384]` | `0xC84800` | 每帧整池读入 16384×44 字节 |
| 扇区数组 `sector[4096]` | `0xD4A220` | 关卡变化时读 `numsectors×40` |
| 墙数组 `wall[16384]` | `0xD82220` | 关卡变化时读 `numwalls×32` |
| `numsectors`（int16） | `0xEB3B54` | 每次扫描读 2 字节用于校验关卡 |
| `numwalls`（int16） | `0xD44A10` | 同上 |

### `player_struct`（`ps[0]`）字段

| 字段 | 偏移 | 说明 |
| --- | --- | --- |
| `posx/posy/posz` | `0x214 / 0x218 / 0x21C` | 玩家眼睛位置（int32，z 向下为正） |
| `secretsects[64]` | `0x28C` | int16[64]，本关全部秘密扇区号（E1L1 = 148,152,194,206,233,236,244,283，与 MAP `lotag 32767` 扇区集合一致） |
| `ang` | `0x2CC` | int16 视角朝向，0..2047 对应 0..360°；**+512 = 向右转 90°**；方向向量 `(cos a, sin a)`，右侧向量 `(-sin a, cos a)` |
| `cursectnum` | `0x2D2` | int16 当前扇区 |
| `got_access` | `0x31E` | byte 钥匙位：1 蓝 / 2 红 / 4 黄 |
| `spriteIndex` | `0x328` | int16 玩家精灵槽号；**生命值在 `sprite[spriteIndex].extra`（+42，int16）**，ps 内没有 health 字段 |
| `max_secret_rooms` | `0x3EC` | int16 本关秘密总数 |
| `secret_rooms` | `0x3F0` | int16 已发现秘密数 |

### `spritetype`（步长 44 字节）

| 字段 | 偏移 | 说明 |
| --- | --- | --- |
| `x / y / z` | `0 / 4 / 8` | int32 世界坐标（z 向下为正；角色锚点在脚部） |
| `picnum` | `14` | int16 贴图号 |
| `pal` | `17` | byte 调色板编号 |
| `sectnum` | `24` | int16 |
| `statnum` | `26` | int16：`2` = 游戏活动 actor（敌人/拾取物等）；`10` = 玩家；`0` / `1024` 为非活动 |
| `ang` | `28` | int16 |
| `extra` | `42` | int16 血量（存活敌人 > 0） |

### 敌人

- 条件：`statnum == 2`、`picnum` 落在下表存活区间（且不在排除区间）、`extra > 0`。
- 每次扫描选择与玩家平面距离最近的存活敌人（同距离取先出现的槽位）。距离为平面距离，`1 m = 5120 单位`（由玩家眼高 ≈ 9748 单位 ≈ 1.9 m 推得，近似值）。
- 存活 picnum 区间（来自 `DEFS.CON` / `GAME.CON` 的 actor 定义并实测）：SHARK 1550–1619；LIZTROOP 1680–1704、LIZTROOPSHOOT 1715–1724、LIZTROOPJETPACK 1725–1733、LIZTROOPONTOILET 1741、LIZTROOPJUSTSIT 1742–1743、LIZTROOPDUCKING 1744–1767；OCTABRAIN 1820–1844；DRONE 1880–1889；COMMANDER 1920–1959；RECON 1960–1974；TANK 1975–1999；PIGCOP/PIGCOPDIVE 2000–2059；LIZMAN 系列 2120–2184；ROTATEGUN 2360–2369；NEWBEAST 4610–4699；FLAMETHROWERPILOT 5174–5179；FIREFLY 5180–5295；BOSS5 5310–5359。
- 排除（死亡/碎块，即使 statnum 2 也忽略）：1734–1740、1768–1799、1845–1859、2060–2119、2185–2199。
- 实测 E1L1：LIZTROOP 30、LIZTROOPDUCKING 30、LIZTROOPJETPACK 30、PIGCOP 100，`statnum == 2`、`extra > 0` 均成立；物品多为 `cstat = 0x0000`，敌人 `cstat = 0x0101`。

### 秘密（固定队列）

- 进入关卡/换关时：读 `ps.max_secret_rooms` 与 `ps.secretsects[]`，对每个秘密扇区读 `sector`（`wallptr +0`、`wallnum +2`、`floorz +8`、`lotag +34`）与 `wall` 的顶点求多边形顶点平均值作为平面中心，`z = floorz`。
- 缓存键 = `(numsectors, numwalls, max_secret_rooms)`；变化（换关）时重建。
- 当前指引目标 = `secretsects` 列表中的第 `secret_rooms` 个（0 基，越界夹紧）；`secret_rooms >= max_secret_rooms` 时不再显示。即「找到几个就推进几个」，序列顺序固定为 `secretsects[]` 的存储顺序，不随玩家位置变化。
- E1L1 中 MAP 的 `lotag 32767` 扇区共 8 个，与 `ps.secretsects` 完全一致（148,152,194,206,233,236,244,283）；秘密扇区 `sector.extra = 256`。

### 钥匙卡（ACCESSCARD）

- 条件：`statnum == 2`、`picnum == 60`（`ACCESSCARD`）。
- 颜色由 `pal` 决定（反汇编 `check_access` 与 `GAME.CON` ACCESSCARD 段交叉验证）：`pal 0` → 蓝（bit 1）、`pal 0x15(21)` → 红（bit 2）、`pal 0x17(23)` → 黄（bit 4）、其它 → 通用「钥匙卡」。
- `ps.got_access & bit` 已置位（已持有）→ 不再显示该卡。
- 实测 E1L1 仅 1 张卡：槽 450，`x=21568, y=46848, z=-49408, pal=21`（红卡），扇区 168（floor -49152，ceil -98304）。

### 投影与绘制

- 相机：玩家眼睛 `(px,py,pz)`、朝向 `ang`；`fwd = dx·fx + dy·fy`、`rgt = -dx·fy + dy·fx`；`tanH = tan(Fov/2)`、`tanV = tanH·H/W`；`ndcX = (rgt/fwd)/tanH`、`ndcY = (dz/fwd)/tanV`（z 向下 → 屏幕向下为正）。
- 画面内条件：`fwd > 60` 且 `|ndcX| < 0.93`、`|ndcY| < 0.86` → 菱形 + 标签；否则按 NDC 方向（背后目标强制左右侧）投影到内缩椭圆边缘画旋转三角箭头 + 标签。
- 垂直锚点修正：spritetype 的 z 是脚部/底部锚点，投影前**敌人 z − 9000 单位**（修正到躯干，实测对齐站在箱子上的 LIZTROOP 躯干位置）、**钥匙卡 z − 4500 单位**；秘密直接指向 `floorz`（地面落点）。
- 不读取俯仰角（pitch），按水平视角投影；对上下层目标（如 E1L1 出生天台的秘密在其他高度层）只保证水平方向正确，箭头指向目标方向。
- 颜色：敌人 `(255,72,72)`、秘密 `(255,221,64)`、钥匙 `(0,226,194)`、面板底 `(18,20,26)`。`TransparencyKey = Fuchsia` 实现透明底，因此所有图形/标签用**不透明实色**（半透明色与品红键色混合会发紫，已实测修正）。
- 覆盖层窗口：无边框、`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`（鼠标穿透、不抢焦点、不进 Alt+Tab），`ShowWithoutActivation`；每 200ms 更新一帧并重绘。
- 标签避让：本帧已放置标签列表，重叠时依次上移一个标签高度（最多 8 次）。

## 验证记录（2026-12-27，本机实测）

| 项目 | 结果 |
| --- | --- |
| 进程附着 + ASLR | 多次冷启动游戏（PID 变更）后自动重新附着，模块基址每次重算 |
| 数值交叉核对 | 雷达摘要「敌人 9.6m ｜ 秘密 0/8 ｜ 红卡 13m」与独立 Python 脚本从内存算出的最近敌人 9.59 m、红卡 12.9 m 一致；`秘密 i/n` 的序数与 `ps.secret_rooms + 1` 逻辑一致 |
| 目标画面内投影 | 用写内存传送玩家到 LIZTROOP 面前 0.78 m 处（调试用，仅测试脚本写内存，雷达本身只读）：红色菱形落在敌人躯干上、标签「敌人 0.8m」（见 `screenshots/02-enemy-marker-onscreen.png`） |
| 离屏箭头 + 标签避让 | 出生点三目标（敌人/秘密/红卡同在下方屏外）→ 三个箭头 + 三行标签自动上下错开（`01-start-three-targets.png`） |
| `` ` `` 键开关 + ini 写回 | 连续按 4 次：`Enabled` true→false→true→false→true；截图像素比对确认覆盖层隐藏时摘要条像素为 0、恢复时重现 |
| 非前台自动隐藏 | 游戏失去前台焦点（切到对话窗口）时覆盖层隐藏 |
| 窗口化 / 高 DPI | 窗口化 1280×720 客户区定位正确；全屏时覆盖层不可见（见限制） |

## 已知限制与未验证项

- **全屏模式**：游戏全屏时覆盖层不显示（GDI 覆盖层无法盖过全屏画面），按 Alt+Enter 切窗口化即可。本版未做全屏直绘。
- **锁门颜色未识别**：本版**不显示锁/门**。E1L1 有三类候选门扇区（`lotag 23/25/27` 等，含 `lotag 20` 的 4 个 `ceilz==floorz` 扇区），但实机多次在门前按 E（含 `got_access = 0/1/2/4/7` 各种状态、门前 200/700 单位、不同面朝）读 `sector.ceilz/floorz` 与 `ps.access_wallnum/access_spritenum` 均无变化，未能确认「门扇 sector lotag → 需要的钥匙颜色」映射；`isadoorwall` 硬编码门贴图（150–159、395、447–449、717、781、1102、1144、1169、1178–1179、4391）在 E1L1 只命中 pic 151 的 9 面墙（扇区 142/143/307），不能区分颜色。为避免误导，雷达只标「未拾取的钥匙卡」，不标任何门。钥匙卡颜色映射本身已由 `check_access` 反汇编确认。
- **死亡 / 暂停界面不隐藏**：World Tour 的「YOU HAVE DIED」与 ESC 暂停菜单是上层 UI，实测此时 `ps` 里生命值仍读到 21（不是 0），引擎也未提供可靠的死亡/暂停状态符号，因此覆盖层在这些界面仍会显示（已尝试 `in_menu`、`needsToPauseGame`、`menunum` 等符号，取值不随界面变化）。
- **秘密队列按计数推进**：若玩家跳过第 1 个秘密先找到第 2 个，`secret_rooms=1` 仍会指向列表第 2 项（恰为已找到那个）之后才前进到第 3 项；如遇顺序相反的关卡，标记序数可能有偏差。逐扇区“是否已找到”的内存标记未找到（传送到秘密扇区不触发 `secret_rooms` 自增，扇区 `lotag/extra` 均不变）。
- **垂直锚点与俯仰**：敌人 −9000 / 钥匙卡 −4500 是实测目测校准值；不处理视角俯仰，同一平面上方的目标投影可能略偏下。
- **敌人 picnum 区间**：基于 DEFS.CON/GAME.CON 整理；DLC/新 actor 或 MOD 地图的额外 picnum 不会识别。ROTATEGUN 2360–2369、NEWBEAST 4610–4699 区间边界按定义推定。
- **距离单位**：`5120 单位 = 1 m` 为近似换算（眼高 9748 单位 ≈ 1.9 m）。

## 构建

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
# 使用 C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe（.NET Framework 4.x），/target:winexe /optimize+
# 源码先复制到 %TEMP%\Duke3DRadarBuild 再编译（旧 csc 对含空格/中文路径不稳）
```

## 附：同目录的修改器

同项目 `C:\Users\GUGU\Documents\CE\Duke3D 修改器\` 是本游戏的 CE 修改器（`.CT` + 使用说明 + 一键启动脚本），与本雷达互不依赖。修改器使用 `duke3d.exe` 静态 RVA（如 `ps` 0x5FB5B0），与本文档内存依据一致。