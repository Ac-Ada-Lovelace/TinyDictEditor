# spec.mvvm.md

## 0. 目标与边界

这个 MVVM “框架”只解决 tiny demo 必要的 4 件事：

* **属性变更通知**：ViewModel 属性变化能驱动 UI 更新
* **集合变更通知**：列表增删能驱动 UI 更新
* **命令系统**：按钮/快捷键能绑定到逻辑，并支持 CanExecute
* **选择状态**：ListBox/TreeView 这种“选中项”能稳定双向绑定

不做（刻意不做）：

* DI 容器、导航、模块化、复杂生命周期
* 复杂响应式流（Observable pipelines）
* 自动生成代码（Source Generator）/ AOP
* 过度抽象（例如 IRepository/Service 层）——demo 里只要能演示结构即可

**核心原则**：少即是多；所有“框架代码”放在 `App.Mvvm/` 下，保证观众一眼能看懂。

---

## 1. 文件与命名约定

### 1.1 项目结构建议（最小但不乱）

* `App.Mvvm/`：MVVM 基础设施（基类、命令、工具）
* `App.Core/`：纯业务模型（与 UI 框架无关）
* `App.Wpf/`：WPF 壳（可选）
* `App.Avalonia/`：Avalonia 壳（可选）

你现在先写 tiny demo，也可以先合并成一个项目，等演示需要再拆。关键是：**MVVM 基础设施要做到跨 UI 框架可复用**。

### 1.2 约定

* ViewModel：`XxxViewModel`
* View：`XxxView`
* 命令：`XxxCommand` 或 `Xxx`（属性名）
* 所有可绑定属性都必须触发 `PropertyChanged`

---

## 2. MVVM 基础设施 API 规范

### 2.1 `ObservableObject`（属性通知基类）

职责：实现 `INotifyPropertyChanged`，提供 `SetProperty`。

**要求**

* `SetProperty(ref field, value, propertyName)`：如果值没变，不触发通知
* 触发顺序：先更新字段，再触发 `PropertyChanged`
* 允许派生类覆写 hook（例如 `OnPropertyChanged`）

**接口**

* `INotifyPropertyChanged PropertyChanged`
* `protected bool SetProperty<T>(ref T field, T value, string? propertyName = null)`
* `protected void RaisePropertyChanged(string propertyName)`
* （可选）`protected virtual void OnPropertyChanged(string propertyName)`

> 备注：不要强依赖 CallerMemberName 也行，但建议用它，减少样板。

---

### 2.2 `RelayCommand`（无参数命令）

职责：绑定按钮点击等行为；支持 `CanExecute` 与刷新。

**要求**

* 构造：`RelayCommand(Action execute, Func<bool>? canExecute = null)`
* `CanExecuteChanged` 必须可触发（UI 才会更新按钮 enabled 状态）
* 提供 `RaiseCanExecuteChanged()` 显式刷新

---

### 2.3 `RelayCommand<T>`（带参数命令）

职责：例如从列表中对某一项执行删除/重命名（通过 CommandParameter 传入）。

**要求**

* 构造：`RelayCommand<T>(Action<T?> execute, Func<T?, bool>? canExecute = null)`
* 对于 `null` 参数要有明确定义（允许 or 拒绝）
* Avalonia / WPF 都能传 `CommandParameter`

---

### 2.4 `AsyncRelayCommand`（可选，但很有“现代感”）

如果你 demo 里有“加载/保存”之类异步操作，这个很值；否则可以不实现。

**要求**

* 执行中禁用按钮（避免重入）
* 捕获异常要有出口（抛到 UI 层 / 事件 / 可注入处理器）
* 属性：`IsRunning`

---

### 2.5 Dispatcher/同步上下文策略（跨 WPF/Avalonia）

最小策略：**不要在框架里封装 Dispatcher**。
你的 demo 操作基本都在 UI 线程上完成（增删改）。如果未来需要后台线程更新集合，再引入一个很薄的 `IUiDispatcher`。

**可选接口**

* `IUiDispatcher.Post(Action action)`
* WPF 实现用 `Dispatcher`
* Avalonia 实现用 `Dispatcher.UIThread`

---

## 3. “列表 + 选择” 绑定规范（本 demo 的关键）

你这个 demo（两层字符串列表）会出现典型 UI 状态：

* 左侧：Key 列表（`ObservableCollection<KeyItemViewModel>`）
* 右侧：选中 Key 的 Values 列表（`ObservableCollection<ValueItemViewModel>` 或直接 string 列表）
* 顶部/底部：编辑框（新建/重命名）和按钮（Add/Remove/Rename）

**规范：所有选择状态必须可绑定、可观察**：

* `SelectedKey : KeyItemViewModel?`
* `SelectedValue : ValueItemViewModel?`（或 `string?`）

并且这些选择项变化要触发：

* 右侧 Values 列表刷新（或 ItemsSource 切换）
* 命令可用性刷新（比如删除按钮只有选中项时可用）

---

## 4. ViewModel 层的设计约束（框架要支持的能力）

框架不实现具体业务，但要支持以下写法顺畅：

### 4.1 典型属性类型

* `string`：编辑框输入
* `ObservableCollection<T>`：列表显示与动态更新
* `IReadOnlyList<T>`（可选）：如果你想把“只读视图”暴露给 View

### 4.2 典型命令模式

* `AddKeyCommand`
* `RemoveKeyCommand`
* `RenameKeyCommand`
* `AddValueCommand`
* `RemoveValueCommand`
* `RenameValueCommand`

每个命令的 `CanExecute` 依赖 ViewModel 状态时，必须能做到：

* 状态变化 → `RaiseCanExecuteChanged()` 被调用
* UI 按钮 enable/disable 正确更新

### 4.3 校验与错误提示（demo 级别）

框架层可以不提供完整验证系统，但需要你在 VM 里能轻松做这些判断：

* Key 不能为空、不能重复
* Value 不能为空（是否允许重复由业务决定）
* Rename 时新名字合法

如果你希望 UI 能显示红框/错误文本，可以考虑（可选）支持 `INotifyDataErrorInfo`，但 demo 阶段你也可以只用 `StatusMessage` + `IsError` 来演示。

---

## 5. View 层绑定约定（WPF/Avalonia 都通用的那一套）

### 5.1 DataContext 绑定

* `MainView` 的 DataContext = `MainViewModel`
* 不引入 Service Locator；简单 demo 用代码-behind 一行就够

### 5.2 ItemsControl / ListBox

* ItemsSource 绑定到 `ObservableCollection`
* SelectedItem 双向绑定到 `SelectedKey / SelectedValue`

### 5.3 Command

* Button.Command 绑定到命令
* CommandParameter：用于对具体项操作（可选）

### 5.4 显示属性

* Key 列表显示 `KeyItemViewModel.DisplayName`
* Value 列表显示 `ValueItemViewModel.Text`
  （或者你就用 string 列表，那就直接绑定 string）

---

## 6. 性能与稳定性约束（防 demo 翻车）

* 不要在 `PropertyChanged` 里做重活（比如重建整个集合）
* 大部分操作只做增删改某一项，避免全量刷新
* `ObservableCollection` 的修改必须发生在 UI 线程（否则 WPF/Avalonia 都可能炸）
* 命令的 CanExecute 变化尽量集中刷新（例如 `RefreshCommands()` 一处调用多个 Raise）

---

## 7. 最小交付清单（你写框架时的“Done”标准）

实现并通过一个最小自测：

1. `ObservableObject`：设置属性能触发通知
2. `RelayCommand`：按钮能触发逻辑，CanExecute 能控制 enabled
3. `RelayCommand<T>`：能通过 CommandParameter 操作选中项
4. 在 ViewModel 中：`SelectedKey` 改变会刷新 Values 视图，并刷新命令状态
5. WPF 与 Avalonia 两边的 View，都能只靠绑定工作（不写业务逻辑在 code-behind）

---

