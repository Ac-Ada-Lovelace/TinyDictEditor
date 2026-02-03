# spec.project-structure.md

## 0. 总原则

- **共享层**（完全一致）
  - 业务数据结构与编辑规则：`dict<string, list<string>>` 的抽象与操作
  - MVVM 基础设施：`ObservableObject`、`RelayCommand` 等
  - 所有 ViewModel：`MainViewModel`、`KeyItemViewModel`、`ValueItemViewModel` 等
  - 任何业务逻辑禁止落在 View code-behind

- **差异层**（仅 View）
  - WPF：`MainWindow.xaml` / `App.xaml` / themes
  - Avalonia：`MainWindow.axaml` / `App.axaml` / styles
  - 允许少量“启动 wiring”差异（入口、资源加载、窗口创建），但不包含业务逻辑

---

## 1. 解决方案结构（Solution）

建议一个 `TinyDictEditor.sln`，包含 4 个项目：

### 1.1 `TinyDictEditor.Core`（纯业务，零 UI 依赖）

职责：定义数据模型与编辑操作，不依赖 WPF/Avalonia，也不依赖任何 MVVM。

内容建议：

- `TinyDict`：对外暴露的业务对象（内部持有 `Dictionary<string, List<string>>`）
- `EditResult` / `ErrorCode`（可选）：新增/删除/重命名的结果（成功/失败原因）
- `TinyDictEditorService`（或 `TinyDictOps`）：对字典的增删改键、增删改值的纯逻辑实现

约束：

- 不引用 `System.Windows`、`Avalonia`、`INotifyPropertyChanged`
- 单元测试（如果你想）也只测这个项目即可

---

### 1.2 `TinyDictEditor.Mvvm`（MVVM 基础设施，跨 UI 框架共享）

职责：提供你前面 spec.mvvm 里那套最小 MVVM 支撑。

内容建议：

- `ObservableObject`
- `RelayCommand`
- `RelayCommand<T>`
- （可选）`AsyncRelayCommand`
- （可选）`IUiDispatcher` 仅接口定义（不实现）

约束：

- 不引用 WPF/Avalonia
- 不包含任何业务 VM

---

### 1.3 `TinyDictEditor.Presentation`（共享 ViewModel 层，跨 UI 框架一致）

职责：所有 ViewModel 都放这里，并且只依赖 `Core` + `Mvvm`。

内容建议（按你 demo 的需要）：

- `MainViewModel`
  - `ObservableCollection<KeyItemViewModel> Keys`
  - `KeyItemViewModel? SelectedKey`
  - `ObservableCollection<ValueItemViewModel> SelectedValues`（或投影）
  - `ValueItemViewModel? SelectedValue`
  - `string KeyInputText / ValueInputText`
  - `string StatusMessage`、`bool IsError`（可选）
  - 各种 Commands（Add/Rename/Remove Key/Value）

- `KeyItemViewModel`
  - `string DisplayName`
  - `ObservableCollection<ValueItemViewModel> Values`

- `ValueItemViewModel`
  - `string Text`

依赖关系（必须保持）：

- `Presentation` → `Core`
- `Presentation` → `Mvvm`
- `Presentation` **不允许**引用 WPF/Avalonia 类型

---

### 1.4 UI 壳：两个实现、只写 View

#### `TinyDictEditor.Wpf`（WPF View 实现）

职责：只负责 WPF 的 XAML View、样式资源、启动入口。

内容建议：

- `App.xaml` / `App.xaml.cs`：启动，创建主窗口
- `MainWindow.xaml` / `MainWindow.xaml.cs`：布局与绑定
- `Resources/`：样式、字体、（可选）主题

约束：

- code-behind 只能做：
  - `InitializeComponent()`
  - `DataContext = new MainViewModel(...)` 这一类 wiring

- 不写任何增删改逻辑、不操作字典

#### `TinyDictEditor.Avalonia`（Avalonia View 实现）

职责：同上，只负责 Avalonia 的 View、样式、入口。

内容建议：

- `Program.cs`：Avalonia AppBuilder 入口
- `App.axaml` / `App.axaml.cs`
- `MainWindow.axaml` / `MainWindow.axaml.cs`
- `Styles/`：主题、样式资源

同样约束：

- code-behind 只允许初始化与 DataContext wiring

---

## 2. 依赖图（你要的“底层一致”落到工程上）

必须满足：

- `Core`：不依赖任何其他项目（可被所有人引用）
- `Mvvm`：不依赖其他项目（或最多依赖 `System.*`）
- `Presentation`：只依赖 `Core` 和 `Mvvm`
- `Wpf`：依赖 `Presentation`（可再间接依赖 Core/Mvvm，但不推荐）
- `Avalonia`：依赖 `Presentation`

你演示时可以一句话解释：

> “业务逻辑 + VM 完全共享；两套 UI 只是不同 XAML 实现同一份绑定契约。”

---

## 3. View 层“绑定契约”保证一致

为确保两套 View 都只换 XAML，不换逻辑：

- `MainViewModel` 的公开属性与命令名必须固定（UI spec 里那些）
- 两套 View 的控件 ID 命名遵循同一套清单（便于 Spy）
  - `KeysList`, `KeyInput`, `AddKeyButton`, ...
  - `ValuesList`, `ValueInput`, `AddValueButton`, ...
  - `StatusText`, `SelectedKeyText`, ...

WPF / Avalonia 的差异只体现在：

- XAML 语法、样式系统、可见性/触发器实现方式
- 启动入口（App.xaml vs Program.cs）

---

## 4. 组装与启动规范（两边都必须“只接线”）

### 4.1 统一的 VM 构造方式

建议 `MainViewModel` 构造函数只接收纯业务依赖，例如：

- `TinyDictEditorService`（Core 层）
- 初始数据（可选）

然后两边 UI 项目都只做：

- new service
- new vm
- 设置 DataContext

### 4.2 禁止 View 直接 new Model 并做编辑

所有编辑必须走 `MainViewModel` 命令 → 调用 `Core` 服务 → 更新集合/状态。

---

## 5. 命名与文件布局建议（让 repo 看起来“就是为演示准备的”）

顶层：

- `src/`
  - `TinyDictEditor.Core/`
  - `TinyDictEditor.Mvvm/`
  - `TinyDictEditor.Presentation/`
  - `TinyDictEditor.Wpf/`
  - `TinyDictEditor.Avalonia/`

- `docs/`
  - `spec.mvvm.md`
  - `spec.ui.md`
  - `spec.project-structure.md`

（你也可以把 spec 放在根目录，但 `docs/` 更像“演示项目”。）

---

## 6. 小建议：让“Spy 演示”更稳的两点

- WPF：关键控件尽量显式设置 `AutomationProperties.AutomationId`（避免仅靠 Name/UId 兜底引起的差异）
- Avalonia：控件 `Name`（或 `x:Name`）保持同名；若你会用 UIA 工具展示，尽量让每个关键控件都是稳定可见/可命中的节点（少用动态生成的复杂模板）
