# CardHtml 卡片报表重构：生成期结构收集 + 嵌套卡片渲染

## Context（背景）

CardHtml（移动端卡片报表）目前的实现是"先生成普通 sheet，再从 sheet 反向自动探测结构"（`AutoDetectAllBlocksGroup`），本质是用启发式规则猜结构，已暴露多个不可调和的问题：

- 明细表格行被按键值对错位配对（`001 螺丝 100 个` → (001,螺丝)、(100,个)）
- 第 0 列为空的报表整体丢弃；80 行截断；标题误判吞数据行
- 探测规则（单格=标题、全行同值=标题）与真实数据天然冲突，修不胜修

用户决策：**取消自动探测，在生成报表时收集必要参数**。报表模型本身就有完整层级（`TableElement.DetailRows → GridRowElement.Elements → GridElement/GroupElement`，`GroupElement` 可递归嵌套），生成期正向收集是确定性的，不需要猜。

输出结构要求：标题（head）底下的键值内容在同一个卡片容器内；明细表一行一个卡片；二级标题嵌套在父级卡片内，层层嵌套。

## 方案概述

结构信息从**报表模型**正向读取（设计期已知），数据内容从**生成后的 sheet** 读取（数据绑定已由绘制引擎求值，避免重新实现求值逻辑）。两者的对齐通过绘制期的**行号锚点**完成：在共用的 `DrawElements` 递归入口加 2 个只读 hook（仅在 `FileType.CardHtml` 时激活），记录每个模型元素绘制后占据的 sheet 行区间，同步构建卡片结构树。渲染时递归遍历结构树输出嵌套 HTML。

**对其他报表类型零影响**：hook 点用 `if (m_CardCollector != null)` 包裹，非 CardHtml 时收集器为 null，零开销、零行为变化。

## 改动文件

仅 [GenerateExcelReportA.cs](file:///Y:/MesStandard/Report/Report/StandardReport/Excel/GenerateExcelReportA.cs) 一个文件。

## 实施步骤

### 1. 新增卡片结构模型与收集器（GenerateExcelReportA 类内私有）

```csharp
private enum CardBlockKind { Group, KvRows, Table }
private class CardBlock
{
    CardBlockKind Kind;
    string Title;                 // Group 标题
    List<CardBlock> Children;     // Group 嵌套子块
    int StartRow, EndRow;         // KvRows/Table 的 sheet 行区间
    int HeaderRowCount;           // Table 表头行数（取模型 GridElement.GridHeadRows.Count）
}
private class CardCollector
{
    // 维护帧栈：进入一次 DrawElements 递归 push 一帧（关联触发递归的父元素），离开 pop
    // 帧内记录该层级每个元素的 (element, startRow, endRow)
    // GroupElement 帧 → 生成 Group 块；GridElement → Table 块；GridRowElement(非grid内) → KvRows 块
}
```

### 2. 共用绘制代码插入 2 个 hook（唯一侵入点，开关包裹）

[DrawElements](file:///Y:/MesStandard/Report/Report/StandardReport/Excel/GenerateExcelReportA.cs#L1099) 方法体首尾：

```csharp
private void DrawElements(...)
{
    m_CardCollector?.EnterFrame();   // hook1：仅 CardHtml 非 null
    elements = elements.Where(s => s.Visibility).OrderBy(s => s.ElementId).ToList();
    foreach (var element in elements)
    {
        int rowBefore = m_CardCollector?.CurrentRow ?? -1;   // hook2：记录元素起始行
        DrawElement(...);                                     // 原有调用，完全不变
        m_CardCollector?.OnElementDrawn(element, rowBefore); // hook2：记录元素行区间
    }
    m_CardCollector?.ExitFrame();    // hook1
}
```

- 行号取 `m_Table.Cells.MaxDataRow`（已绘制到的最大行），比 `m_Row` 可靠（`m_Row` 会被 `GetExcelRow` 重置）
- `m_CardCollector` 字段在 `GenerateBody` 开始时（仅 `Param.FileType == FileType.CardHtml`）创建，绘制结束后取出结构树
- 分页（CardHtml+Paging，每 dr 一个 sheet）：收集器检测 `m_Table` 引用切换，按 sheet 分桶，渲染时逐 sheet 输出并加分页符

### 3. BuildCardHtml 重写为递归渲染

- 入参改为结构树（不再调 `AutoDetectAllBlocksGroup`）
- `Group` → `<div class='report-group level-N'>`（CSS 按层级缩进/左侧边框）+ 标题 + 递归渲染 Children
- `KvRows` → 逐行键值对，**同组内容合并在一个卡片容器内**（复用现有 `GetRowNonEmptyColumns` + 配对逻辑：label 取下一个非空列、合并长文本整行展示、空值保留）
- `Table` → 前 `HeaderRowCount` 行为表头，**每个数据行一张卡片**（label 取表头，复用现有 Table 渲染逻辑；整行空跳过）
- 保留已完成的骨架修复：DOCTYPE/charset/viewport、异常返回空页面、CSS 兜底

### 4. 删除自动探测代码

删除：`AutoDetectAllBlocksGroup`、`SplitRowRangeIntoBlocks`、`CheckGlobalGroupTitle`、`TitleScanItem`、`ReportGroupBlock`、`ReportBlockItem`、`ReportBlockKind`（先确认无其他引用）。
保留复用：`GetCellRealValue`、`GetRowNonEmptyColumns`、`GetRowLastColumn`、`SafeHtmlEncode`。

### 5. 降级策略（不崩原则）

- `GridElement` 横向扩展（`ExpandDirection.Horizontal`）/聚合行/PageFixRow 等复杂分支：行区间照常记录，表头划分按 `GridHeadRows.Count`；无法可靠划分时该区间整体按 KvRows 键值对展示，不丢数据
- 空数据集（`dt` 为空）：区间为空，自然跳过
- 收集过程异常：catch 后 BuildCardHtml 返回完整空页面（沿用现有零异常原则）

## 关键复用点

| 现有成员 | 用途 |
|---|---|
| `m_Config.LayoutData.PageTemplate.PageHeader/PageFooter.TableElement.DetailRows` | 页眉/页脚模型 |
| `m_Config.Report.ReportDesign.PageDetail.TableElement.DetailRows` | 明细区模型（含嵌套 GroupElement） |
| `GridElement.GridHeadRows` / `GridElement.GridType` | 明细表表头行数/类型 |
| `GroupElement.GroupName` / `GroupField` | 分组标题 |
| `GetCellRealValue` / `GetRowNonEmptyColumns` / `GetRowLastColumn` / `SafeHtmlEncode` | sheet 数据取值与转义 |

## 验证

1. VS 编译（企业透明加密，命令行无法编译，需 VS 验证）
2. 用一张含「页眉键值区 + 明细表 + 分组合并（嵌套分组）」的真实报表，分别输出 Html 与 CardHtml：
   - CardHtml 层级与报表结构一致（标题→键值同卡→明细一行一卡→子标题嵌套）
   - 数据与 Html 版逐格一致，不丢不重
3. 回归确认 Excel/Pdf/Word/Html 输出与改动前完全一致（收集器为 null 路径）
4. 分页预览（CardHtml+Paging）逐页检查
