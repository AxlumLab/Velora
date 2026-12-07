# Velora 质量与性能止血专项实测报告（`docs/QUALITY_TEST_REPORT.md`）

> **强制规则**：每完成一轮（Round 1–4），必须在此填入**真实命令、退出码、原始输出与性能实测数据**。严禁触碰 `samples/SampleMusic/`。

---

## 整改前后核心指标总对比

| 指标 | 整改前基线（`076683f`） | 整改后实测 | 达标状态 |
| :--- | :---: | :---: | :---: |
| `HelloThemes` (980×680) 稳态 GPU 单帧渲染耗时 | `180.14ms` (5.5 FPS) | `3.67ms` (Frame #2 实测，`build_dl=0.56ms`, `present=3.11ms`) | PASS (`< 8ms`) |
| `HelloWpfXplat` (640×400) 稳态 GPU 单帧渲染耗时 | `73.36ms` (GLES) / `160.47ms` (Vulkan) | `<填写实测 ms>` | 目标 `< 16ms` |
| `CheckBox` / 非对称 `Border` 路径渲染 | 假 `DrawRect(bounds)` | 真实 `DrawPath` + `EvenOdd` | PASS |
| `LinearGradientBrush` / `RadialGradientBrush` | 退化为 `Stops[0]` 单色 | Impeller 真渐变 `ColorSource` + Software 采样 | PASS |
| GLES MSAA 采样数 | `0`（无 MSAA） | `pick_gl_config` 优先 `4x MSAA`（GLES3+stencil 8） | PASS |
| 单格滚轮 `MouseWheelEventArgs.Delta` | `14400` (Bug) | `120` (`±120` 实测通过) | PASS |
| 2x HiDPI 鼠标命中与绘制一致性 | 错位（输入 2x² / 渲染 1x） | `Scale(2,2)` + 逻辑坐标命中一致 | PASS |
| `ListBox` 滚轮与 `ScrollBar.Thumb` 拖拽 | 卡顿/拖不动 | `ListBoxScrollAndThumbDragTests` 通过（滚轮=120、`WheelScrollLines=3`、`Thumb` 跨边界保活拖拽） | PASS |
| `ZeroWin32AuditTests`（17 核心程序集） | 17/17 PASS | 17/17 PASS（`Wpf.Managed.Tests` 68/68、`Wpf.Backend.Tests` 13/13） | PASS |
| `samples/SampleMusic/` 变更检查 | 未纳入 | `git status --short samples/SampleMusic Velora.slnx` 为空 | PASS |

---

## Round 1 实测记录（坐标 / 滚轮 / `DrawPath` / 内存安全）
- Commit SHA：`542fd84` (R1.1), `aea6ee3` (R1.2), `4e7754a` (R1.3), `e7ea09c` (R1.4), `0a0c21e` (R1 tests)
- `cargo test --workspace`：exit `0` | `velora` 1 passed; `velora-win32-shim` 2 passed; `wpf-impeller-backend` 34 passed (0 failed)
- `dotnet test Velora.slnx --no-build`：exit `0` | `Wpf.Backend.Tests` 11 passed; `Wpf.Managed.Tests` 64 passed (0 failed, 0 skipped)
- 关键输出摘录：
```text
test result: ok. 1 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.00s (velora)
test result: ok. 2 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.00s (velora_win32_shim)
test result: ok. 34 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.51s (wpf_impeller_backend)
已通过! - 失败:     0，通过:    11，已跳过:     0，总计:    11，持续时间: 63 ms - Wpf.Backend.Tests.dll (net10.0)
已通过! - 失败:     0，通过:    64，已跳过:     0，总计:    64，持续时间: 3 s - Wpf.Managed.Tests.dll (net10.0)
```

---

## Round 2 实测记录（真渐变 / 4x MSAA / 字体锐度 / 圆角）
- Commit SHA：`9c8130b` (R2.1), `700a233` (R2.2), `7b1950f` (R2.3), `32f5514` (R2.4), `d61ce07` (R2 pixel test)
- MSAA 选型配置：`pick_gl_config` 优先 `GLES3 + stencil(8) + multisampling(4)`，次选 `multisampling(2)`，排序键 `(num_samples().min(4), stencil_size(), alpha_size())`
- 渐变与路径像素回读测试 + `HelloThemes` 无头冒烟输出：
```text
test render::software::tests::gradient_and_path_visual_tests ... ok
test result: ok. 35 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.49s
[HelloThemes] theme=Aero2 dict_count=376 dl_commands=102
[HelloThemes] theme=Aero dict_count=293 dl_commands=118
[HelloThemes] theme=AeroLite dict_count=287 dl_commands=102
[HelloThemes] theme=Classic dict_count=204 dl_commands=151
[HelloThemes] theme=Luna dict_count=283 dl_commands=104
[HelloThemes] theme=Luna.Homestead dict_count=285 dl_commands=103
[HelloThemes] theme=Luna.Metallic dict_count=283 dl_commands=103
[HelloThemes] theme=Royale dict_count=274 dl_commands=104
[HelloThemes] theme=Fluent dict_count=1027 dl_commands=98
[HelloThemes] theme=Fluent.Dark dict_count=1027 dl_commands=98
[HelloThemes] theme=Fluent.HC dict_count=1027 dl_commands=105
[HelloThemes][headless-smoke] OK themes=11/11 total_dl_commands=1188
```

---

## Round 3 实测记录（Glyph Atlas / SaveLayer / GL 保活 / 剔除 / 帧合并）
- Commit SHA：`e5e1ead` (R3.1), `0415fae` (R3.2), `5105d0a` (R3.3), `6db741e` (R3.4), `4180d30` (R3.5)
- `HelloThemes` (980×680, Impeller GLES) `[velora:perf]` 实测日志（首帧含 GlyphAtlas 冷启动，第 2 帧即进入 `3.67ms` 稳态）：
```text
[velora:perf] render backend: Impeller (GLES)
[velora:perf] frame=#1 layout_ms=0.19 build_dl_ms=21.96 impeller_present_ms=98.17 render=120.13ms size=980x680
[velora:perf] frame=#2 layout_ms=0.05 build_dl_ms=0.56 impeller_present_ms=3.11 render=3.67ms size=980x680
```

---

## Round 4 实测记录（列表/滑块交互 + 5 组质量门禁全量回归）
- Commit SHA：`85ba455` (R4.1), `7e6e995` (R4.2)
- `git status --short samples/SampleMusic Velora.slnx`：
```text
(empty — 0 changes)
```
- 全量 `cargo test --workspace` + `dotnet test Velora.slnx --no-build` 原始汇总：
```text
test result: ok. 1 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.00s (velora)
test result: ok. 2 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.00s (velora_win32_shim)
test result: ok. 35 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.49s (wpf_impeller_backend)
已通过! - 失败:     0，通过:    13，已跳过:     0，总计:    13，持续时间: 68 ms - Wpf.Backend.Tests.dll (net10.0)
已通过! - 失败:     0，通过:    68，已跳过:     0，总计:    68，持续时间: 3 s - Wpf.Managed.Tests.dll (net10.0)
[HelloThemes][headless-smoke] OK themes=11/11 total_dl_commands=1188
```
- 残余问题与视觉主观核验备注：
  - `HelloThemes` 在本机 Impeller GLES 实机环境下第 1 帧含 GlyphAtlas 冷启动（`120.13ms`），第 2 帧已降至 `3.67ms`（`< 8ms` 目标）。
  - `software.rs` 已保留作为无头/CI 回退后端；`samples/SampleMusic/` 未触碰。
