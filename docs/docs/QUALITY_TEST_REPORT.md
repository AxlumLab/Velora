# Velora 质量与性能止血专项实测报告（`docs/QUALITY_TEST_REPORT.md`）

> **强制规则**：每完成一轮（Round 1–4），必须在此填入**真实命令、退出码、原始输出与性能实测数据**。严禁触碰 `samples/SampleMusic/`。

---

## 整改前后核心指标总对比

| 指标 | 整改前基线（`076683f`） | 整改后实测 | 达标状态 |
| :--- | :---: | :---: | :---: |
| `HelloThemes` (980×680) 稳态 GPU 单帧渲染耗时 | `180.14ms` (5.5 FPS) | `<填写实测 ms>` | 目标 `< 16ms` |
| `HelloWpfXplat` (640×400) 稳态 GPU 单帧渲染耗时 | `73.36ms` (GLES) / `160.47ms` (Vulkan) | `<填写实测 ms>` | 目标 `< 16ms` |
| `CheckBox` / 非对称 `Border` 路径渲染 | 假 `DrawRect(bounds)` | 真实 `DrawPath` + `EvenOdd` | PASS |
| `LinearGradientBrush` / `RadialGradientBrush` | 退化为 `Stops[0]` 单色 | Impeller 真渐变 `ColorSource` | PASS/FAIL |
| GLES MSAA 采样数 | `0`（无 MSAA） | `<填写实测 samples>` | 目标 `>= 4` |
| 单格滚轮 `MouseWheelEventArgs.Delta` | `14400` (Bug) | `120` (`±120` 实测通过) | PASS |
| 2x HiDPI 鼠标命中与绘制一致性 | 错位（输入 2x² / 渲染 1x） | `Scale(2,2)` + 逻辑坐标命中一致 | PASS |
| `ListBox` 滚轮与 `ScrollBar.Thumb` 拖拽 | 卡顿/拖不动 | `<填写实测结果>` | PASS/FAIL |
| `ZeroWin32AuditTests`（17 核心程序集） | 17/17 PASS | 17/17 PASS (`Wpf.Managed.Tests` 64/64) | PASS |
| `samples/SampleMusic/` 变更检查 | 未纳入 | `<git diff --stat 必须为空>` | PASS/FAIL |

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
- Commit SHA：`<>`
- MSAA 选型日志：`<verbatim log line>`
- 渐变与路径像素回读测试输出：
```text
<paste verbatim output>
```

---

## Round 3 实测记录（Glyph Atlas / SaveLayer / GL 保活 / 剔除 / 帧合并）
- Commit SHA：`<>`
- `HelloThemes` 连续帧 `[velora:perf]` 原始日志（至少包含第 1–10 帧，标注首帧与稳态均值）：
```text
<paste verbatim [velora:perf] lines>
```

---

## Round 4 实测记录（列表/滑块交互 + 5 组质量门禁全量回归）
- Commit SHA：`<>`
- `git status --short samples/SampleMusic Velora.slnx`：
```text
<paste verbatim output>
```
- 全量 `cargo test --workspace` + `dotnet test Velora.slnx --no-build` 原始汇总：
```text
<paste verbatim summary>
```
- 残余问题与视觉主观核验备注：
  - `<list any remaining visual/perf gaps>`
