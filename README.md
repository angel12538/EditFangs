# EditFangs

[简体中文](#简体中文) | [English](#english)

---

## 简体中文

适用于 **Koikatsu（恋活！）** / **Koikatsu Sunshine（恋活！Sunshine）** 的 BepInEx 插件，可在捏人界面（Character Maker）中调节角色左右虎牙的长度与间距。

### 本分支（v1.1.2）修复内容

本仓库基于上游 [Njaecha/EditFangs](https://github.com/Njaecha/EditFangs) 与 [ManlyMarco 的 PR #2](https://github.com/Njaecha/EditFangs/pull/2)（提交 `695d80b`），并额外叠加了以下边界与空引用防护（提交 `0480eda`）：

- **包含 PR #2（`695d80b`）的修复**
  - 修复 `OnReload` 期间因网格/数据为空引发的 `NullReferenceException`，以及重载后虎牙位置错位的问题（使用 `fixFangAdjustmentCo()` 延迟校正）。
  - 改用 `ChaControl.objHead.transform.Find("N_tonn_face/N_cf_haed/cf_O_canine")` 定位虎牙网格。
  - 移除静态 `MakerSlider` 字段，改为通过 `BindToFunctionController<EditFangsController, float>` 绑定捏人滑块。
  - `FangData` 增加默认参数（`0.1f, 0.1f, 1f, 1f`）、`IsDefault()` 与 `Reset()`，默认状态下不写入冗余扩展数据。
- **本分支额外边界防护（`0480eda`）**
  - 将 `headID` 初值从 `1` 改为 `-1`，避免 1 号头模首次注册时被跳过。
  - 在 `registerFangs()` 中缓存并校验 `mesh.vertices` 与 `mesh.normals` 长度均为 `42`，且将 `tips.Length == 2`（恒真）修正为 `tipI.Count >= 2`，防止自定义头模触发越界异常；校验通过后再更新 `headID`。
  - 在 `OnReload()` 克隆网格前补调 `registerFangs()`，对 `data.data` 与 `byte[]` 反序列化及 `isActiveAndEnabled` 补充空值/状态保护；在 `fixFangAdjustmentCo()` 末尾兜底 `if (!registered) registerFangs()`。
  - 对 `ChaControl`、`objHead`、`SkinnedMeshRenderer`、`Mesh`、`CustomBase` 及 `EditFangsController` 统一使用 Unity 安全的 `== null` / `!= null` 判空（避免在 `UnityEngine.Object` 上使用 `?.`）。

### 前置依赖

- BepInEx 5
- Modding API：`KKAPI`（恋活！）/ `KKSAPI`（恋活！Sunshine）
- `ExtensibleSaveFormat`（BepisPlugins）

### 安装方式

前往本仓库的 [Releases](https://github.com/angel12538/EditFangs/releases) 页面下载对应游戏版本的 DLL，覆盖放入游戏目录的 `BepInEx/plugins/` 即可：

- Koikatsu Sunshine：`KKS_EditFangs.dll` → `BepInEx/plugins/KKS_EditFangs.dll`
- Koikatsu：`KK_EditFangs.dll` → `BepInEx/plugins/KK_EditFangs.dll`

### 使用方法

进入捏人界面 → **脸部（Face）** → **口部（Mouth）**，即可使用以下 4 个滑块调节虎牙：

- `Left Fang Length`（左虎牙长度，`0` ~ `1`）
- `Left Fang Spacing`（左虎牙间距，`0` ~ `1.3`）
- `Right Fang Length`（右虎牙长度，`0` ~ `1`）
- `Right Fang Spacing`（右虎牙间距，`0` ~ `1.3`）

### 致谢

- 原作者：[Njaecha/EditFangs](https://github.com/Njaecha/EditFangs)
- PR #2 修复作者：[ManlyMarco](https://github.com/Njaecha/EditFangs/pull/2)

---

## English

A BepInEx mod for **Koikatsu** / **Koikatsu Sunshine** that lets you adjust the length and spacing of a character's left and right fangs in Character Maker.

### Fixes in This Fork (v1.1.2)

This fork is based on upstream [Njaecha/EditFangs](https://github.com/Njaecha/EditFangs) plus [ManlyMarco's PR #2](https://github.com/Njaecha/EditFangs/pull/2) (commit `695d80b`), with additional edge-case and null-safety hardening on top (commit `0480eda`):

- **From PR #2 (`695d80b`)**
  - Fixed `OnReload` `NullReferenceException` crashes on missing meshes/data and misaligned fangs after reload (via `fixFangAdjustmentCo()`).
  - Located the canine mesh through `ChaControl.objHead.transform.Find("N_tonn_face/N_cf_haed/cf_O_canine")`.
  - Removed static `MakerSlider` fields and switched to `BindToFunctionController<EditFangsController, float>`.
  - Added defaults (`0.1f, 0.1f, 1f, 1f`), `IsDefault()`, and `Reset()` to `FangData`, clearing extended data when values are default.
- **Additional Hardening (`0480eda`)**
  - Changed initial `headID` from `1` to `-1` so head ID `1` is no longer skipped on initial registration.
  - Cached and validated that `mesh.vertices` and `mesh.normals` both have length `42` in `registerFangs()`, and replaced the always-true `tips.Length == 2` check with `tipI.Count >= 2` to prevent index errors on custom headmods; `headID` is only updated after validation succeeds.
  - Called `registerFangs()` in `OnReload()` before cloning the mesh, guarded `data.data` / `byte[]` deserialization and `isActiveAndEnabled` before `StartCoroutine(...)`, and added `if (!registered) registerFangs()` in `fixFangAdjustmentCo()`.
  - Replaced `?.` with Unity-safe `== null` / `!= null` checks on `UnityEngine.Object` references (`ChaControl`, `objHead`, `SkinnedMeshRenderer`, `Mesh`, `CustomBase`, `EditFangsController`).

### Requirements

- BepInEx 5
- Modding API: `KKAPI` (Koikatsu) / `KKSAPI` (Koikatsu Sunshine)
- `ExtensibleSaveFormat` (BepisPlugins)

### Installation

Download the matching DLL from the [Releases](https://github.com/angel12538/EditFangs/releases) page and place it into `BepInEx/plugins/`:

- Koikatsu Sunshine: `KKS_EditFangs.dll` → `BepInEx/plugins/KKS_EditFangs.dll`
- Koikatsu: `KK_EditFangs.dll` → `BepInEx/plugins/KK_EditFangs.dll`

### Usage

In Character Maker, open **Face** → **Mouth** to adjust the four fang sliders:

- `Left Fang Length` (`0` – `1`)
- `Left Fang Spacing` (`0` – `1.3`)
- `Right Fang Length` (`0` – `1`)
- `Right Fang Spacing` (`0` – `1.3`)

### Credits

- Original author: [Njaecha/EditFangs](https://github.com/Njaecha/EditFangs)
- PR #2 fixes: [ManlyMarco](https://github.com/Njaecha/EditFangs/pull/2)
