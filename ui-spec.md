---

# spec.ui.md

## 0. UI 目标

做一个两栏界面，左边是 Key 列表，右边是 Value 列表；上方/下方各有输入与按钮完成增删改。
重点不是“好看”，而是：

* 结构清晰：两层列表关系一眼懂
* 操作闭环：增删改 Key / 增删改 Value 都能演示
* 自动化友好：控件树稳定，控件命名稳定（Spy 体验好）

---

## 1. 页面结构（视觉布局）

窗口名：`TinyDictEditor`

整体布局：三段垂直

1. **Header 区**（标题 + 状态）
2. **Main 区**（左右两列：Keys / Values）
3. **Footer 区**（提示信息/版本号/快捷键提示，可选）

### 1.1 Header 区

* 左侧：标题文本 `Tiny Dict Editor (MVVM Demo)`
* 右侧：`StatusMessage`（可绑定 VM 的状态提示，如“Key 已重命名”“Key 重复”等）
* 状态文本颜色可选：成功/错误不同，但非必须

### 1.2 Main 区（核心）

两列等宽（或左 40% / 右 60%），中间留 gutter。

* **左列：KeysPanel**

  * 标题行：`Keys`
  * 操作行：`KeyInput` + `AddKey` + `RenameKey`
  * 列表：`KeysList`
  * 底部操作：`RemoveKey`

* **右列：ValuesPanel**

  * 标题行：`Values (for <SelectedKey>)`
  * 操作行：`ValueInput` + `AddValue` + `RenameValue`
  * 列表：`ValuesList`
  * 底部操作：`RemoveValue`

### 1.3 Footer 区（可选）

* 文本：快捷键提示（比如 `Enter=Add`, `Del=Remove`），以及 “WPF/Avalonia build” 信息
* 这块可做成可折叠/淡化显示，不影响主流程

---

## 2. 交互与状态规则（UI 层应该如何呈现）

### 2.1 初始状态

* 左侧 Keys 为空或内置 1～2 个示例 Key（推荐内置，演示更顺）
* 未选中 Key 时：

  * 右侧 ValuesPanel 显示 “No key selected”
  * ValuesList 为空（或禁用）
  * AddValue/RenameValue/RemoveValue 全部禁用
  * ValueInput 禁用

### 2.2 选中 Key 后

* ValuesPanel 标题显示当前 key 名（只读展示）
* ValuesList 显示对应 values
* Value 相关按钮与输入框根据规则启用/禁用（见 2.4）

### 2.3 输入框行为

* `KeyInput` 用于：

  * 新增 Key：输入后点击 AddKey（或 Enter）
  * 重命名 Key：需要选中 Key；输入新名后点击 RenameKey
* `ValueInput` 用于：

  * 新增 Value：输入后 AddValue（或 Enter）
  * 重命名 Value：需要选中 Value；输入新值后 RenameValue

（你也可以做成两个输入框：NewKey vs RenameKey，但 tiny demo 建议一个输入框复用即可，控件更少、树更清晰。）

### 2.4 按钮 enable/disable 规则（UI 需要表现出来）

Key 区：

* AddKey：`KeyInput` 非空 && Key 不重复（重复时禁用或点击给错误）
* RenameKey：`SelectedKey != null` && `KeyInput` 非空 && 不重复
* RemoveKey：`SelectedKey != null`

Value 区：

* AddValue：`SelectedKey != null` && `ValueInput` 非空
* RenameValue：`SelectedKey != null` && `SelectedValue != null` && `ValueInput` 非空
* RemoveValue：`SelectedKey != null` && `SelectedValue != null`

### 2.5 删除行为的 UI 反馈（避免演示尴尬）

* RemoveKey：

  * 删除后 SelectedKey 自动切到下一个 Key（若存在），否则清空
* RemoveValue：

  * 删除后 SelectedValue 自动切到下一个 Value（若存在），否则清空
* 以上变化必须可见：列表选中状态会变化，右侧内容会跟随变化

---

## 3. 控件树与命名规范（为 Spy/自动化准备）

### 3.1 命名总原则

* 每个关键控件给一个稳定 ID：`Name`（WPF）/ `x:Name`（Avalonia）
* 若你想演示 UIA 的 `AutomationId`：

  * WPF：建议显式设置 `AutomationProperties.AutomationId`
  * Avalonia：使用 Avalonia 的 AutomationProperties（如果你会用 UIA 测试工具）
* ID 命名用 PascalCase，前缀标记区域

### 3.2 建议的控件 ID 清单

窗口：

* `MainWindow`（窗口根）

Header：

* `TitleText`
* `StatusText`

KeysPanel：

* `KeysPanelRoot`
* `KeyInput`
* `AddKeyButton`
* `RenameKeyButton`
* `KeysList`
* `RemoveKeyButton`

ValuesPanel：

* `ValuesPanelRoot`
* `SelectedKeyText`
* `ValueInput`
* `AddValueButton`
* `RenameValueButton`
* `ValuesList`
* `RemoveValueButton`
* `NoKeySelectedHint`（仅在无选择时可见）

Footer（可选）：

* `FooterText`

> 你之后用 Accessibility Insights / FlaUInspect 时，直接按这些名字找，就能稳定演示控件树。

---

## 4. 绑定点（UI 和 VM 的契约）

### 4.1 Keys 侧绑定

* `KeysList.ItemsSource` ← `Keys`
* `KeysList.SelectedItem` ↔ `SelectedKey`
* `KeyInput.Text` ↔ `KeyInputText`
* `AddKeyButton.Command` ← `AddKeyCommand`
* `RenameKeyButton.Command` ← `RenameKeyCommand`
* `RemoveKeyButton.Command` ← `RemoveKeyCommand`

### 4.2 Values 侧绑定

* `ValuesList.ItemsSource` ← `SelectedValues`（或 `SelectedKey.Values` 的投影）
* `ValuesList.SelectedItem` ↔ `SelectedValue`
* `ValueInput.Text` ↔ `ValueInputText`
* `AddValueButton.Command` ← `AddValueCommand`
* `RenameValueButton.Command` ← `RenameValueCommand`
* `RemoveValueButton.Command` ← `RemoveValueCommand`
* `SelectedKeyText.Text` ← `SelectedKey.DisplayName`（空时显示 placeholder）
* `NoKeySelectedHint.IsVisible` ← `SelectedKey == null`（WPF 用触发器/转换器）

### 4.3 Header 绑定

* `StatusText.Text` ← `StatusMessage`
* （可选）`StatusText` 样式由 `IsError` 控制

---

## 5. 快捷键（可选，但演示会更“现代”）

Key 区：

* `Enter`（KeyInput 聚焦时）→ AddKey
* `F2` → RenameKey（有 SelectedKey 时）
* `Delete`（KeysList 聚焦时）→ RemoveKey

Value 区：

* `Enter`（ValueInput 聚焦时）→ AddValue
* `F2` → RenameValue（有 SelectedValue 时）
* `Delete`（ValuesList 聚焦时）→ RemoveValue

（实现方式：WPF 用 InputBindings；Avalonia 用 KeyBindings。你如果不想写这些，也可以先不做。）

---

## 6. 最小视觉样式（避免丑到影响演示）

* 两列 panel 用 Card/GroupBox 风格（边框 + 标题）
* 列表高度占满 Main 区剩余空间（让增删效果明显）
* 按钮统一宽度（如 80）并放在输入框右侧
* StatusText 默认灰色，小号字体；出错时变醒目（可选）

