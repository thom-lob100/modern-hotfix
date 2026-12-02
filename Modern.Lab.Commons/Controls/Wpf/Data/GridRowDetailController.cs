using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Modern.Lab.Controls.Wpf.Common;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 줄 펼침 담당(2026-12-02) — 그리드의 <c>RowDetails</c>(<see cref="GridRowDetail"/> 목록)를 행 키로 줄에 맞추고, 누른 줄 하나를 그 줄
    /// 바로 아래에 펼친다. WPF 기본 행 세부(<c>RowDetailsTemplate</c>)를 쓰되 표시 모드는 늘 <c>Collapsed</c> 로 두고 펼칠 줄만 행마다
    /// <c>DetailsVisibility</c> 를 켠다 — 그래서 선택(첫 줄 자동 선택 · 선택 복원)은 펼침을 바꾸지 않는다.
    /// 펼친 줄은 행 키 글자 하나(<see cref="expandedKey"/>)로 기억한다. 새 데이터 · 칸 필터 · 펼침 내용이 바뀌면 지금 보이는 줄에 같은 키가
    /// 있고 그 키의 내용이 있을 때만 다시 펼치고, 아니면 닫는다(번호나 첫 줄로 대신하지 않는다). 재사용된 행 컨테이너에는 행이 실체화될 때와
    /// 다시 그리기 때 같은 키 기준으로 다시 입힌다. 펼친 내용 안의 입력(클릭 · 가로 스크롤 · 휠)은 행 선택 · 펼침을 바꾸지 않는다.
    /// </summary>
    internal sealed class GridRowDetailController
    {
        /// <summary>첫 표시 칸 왼쪽에 더하는 표식 자리 — 표식 폭과 글자와의 간격.</summary>
        internal const double GlyphReserve = 14d;

        private readonly DataGrid grid;
        private readonly Func<string[]> rowKeyMembersGetter;
        private readonly Dictionary<string, GridRowDetail> details = new Dictionary<string, GridRowDetail>(StringComparer.Ordinal);
        private readonly List<GridRowDetailElement> live = new List<GridRowDetailElement>();
        private IEnumerable source;
        private string expandedKey = string.Empty;
        private double expandedHeight;
        private object pressedItem;
        private bool applyQueued;
        private ScrollViewer scrollViewer;
        private double viewportWidth = double.NaN;
        private DataTemplate template;

        internal GridRowDetailController(DataGrid grid, Func<string[]> rowKeyMembersGetter)
        {
            this.grid = grid;
            this.rowKeyMembersGetter = rowKeyMembersGetter;
            this.grid.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler(this.OnGridMouseDown), true);
            this.grid.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(this.OnGridMouseUp), true);
        }

        /// <summary>펼친 줄이 바뀌었을 때 — 표식 · 펼침 내용이 다시 읽는다.</summary>
        internal event EventHandler ExpandedChanged;

        /// <summary>펼침 내용이 있는지(<c>RowDetails</c> 가 비지 않았는지).</summary>
        internal bool IsActive
        {
            get { return this.source != null; }
        }

        /// <summary>
        /// 펼친 내용의 폭 — 그리드에 보이는 폭(가로 스크롤의 뷰포트)이다. 세로 스크롤바가 아직 없으면 그 폭만큼 비워 둔다 — 펼친 뒤 세로
        /// 스크롤바가 생겨도 줄의 폭이 보이는 폭을 넘지 않아 가로 스크롤바가 생기지 않는다(행 패널은 한 번 넓어진 폭을 줄이지 않는다). 아직 모르면 NaN.
        /// </summary>
        internal double ViewportWidth
        {
            get
            {
                this.EnsureScrollHook();
                return this.viewportWidth;
            }
        }

        internal void SetDetails(IEnumerable value)
        {
            this.source = value;
            this.details.Clear();

            if (value != null)
            {
                foreach (object item in value)
                {
                    GridRowDetail detail = item as GridRowDetail;

                    if (detail != null && !this.details.ContainsKey(detail.Key))
                    {
                        this.details.Add(detail.Key, detail);
                    }
                }
            }

            if (value != null && this.grid.RowDetailsTemplate == null)
            {
                this.grid.RowDetailsTemplate = this.Template();
                this.grid.AreRowDetailsFrozen = true;
            }
            else if (value == null && this.grid.RowDetailsTemplate != null)
            {
                this.grid.RowDetailsTemplate = null;
                this.grid.AreRowDetailsFrozen = false;
            }

            this.Reconcile();
            this.QueueApply(true);
        }

        /// <summary>새 소스가 붙고 칸 필터가 다시 걸린 뒤 — 같은 키가 보일 때만 펼침을 남긴다.</summary>
        internal void OnItemsSourceChanged()
        {
            this.Reconcile();
            this.QueueApply(true);
        }

        /// <summary>보이는 줄이 바뀌었을 때(칸 필터 · 줄 추가 · 삭제) — 펼친 키가 사라졌으면 닫는다.</summary>
        internal void OnItemsChanged(NotifyCollectionChangedAction action)
        {
            if (action == NotifyCollectionChangedAction.Add)
            {
                return;
            }

            this.Reconcile();
            this.QueueApply(true);
        }

        /// <summary>행이 실체화될 때(재사용 포함) — 그 줄의 펼침을 키 기준으로 다시 입힌다.</summary>
        internal void OnLoadingRow(DataGridRow row)
        {
            this.ApplyRow(row);
        }

        /// <summary>그 줄에 펼침 내용이 있는지.</summary>
        internal bool HasDetail(object item)
        {
            if (this.details.Count == 0)
            {
                return false;
            }

            string key = this.KeyOf(item);
            return key != null && this.details.ContainsKey(key);
        }

        /// <summary>그 줄이 펼쳐져 있는지.</summary>
        internal bool IsExpanded(object item)
        {
            if (this.expandedKey.Length == 0 || this.details.Count == 0)
            {
                return false;
            }

            string key = this.KeyOf(item);
            return key != null && string.Equals(key, this.expandedKey, StringComparison.Ordinal) && this.details.ContainsKey(key);
        }

        /// <summary>그 줄의 펼침 내용 — 없으면 null.</summary>
        internal GridRowDetail DetailOf(object item)
        {
            string key = this.KeyOf(item);
            GridRowDetail detail;
            return key != null && this.details.TryGetValue(key, out detail) ? detail : null;
        }

        /// <summary>그 줄을 펼치거나(다른 줄은 닫힌다) 닫는다.</summary>
        internal void Toggle(object item)
        {
            string key = this.KeyOf(item);

            if (key == null || !this.details.ContainsKey(key))
            {
                return;
            }

            bool closing = string.Equals(key, this.expandedKey, StringComparison.Ordinal);
            this.KeepPressedRowInPlace(item);
            this.expandedKey = closing ? string.Empty : key;
            this.expandedHeight = 0d;
            this.ApplyRealized();
            this.RaiseExpandedChanged();

            if (!closing)
            {
                this.grid.Dispatcher.BeginInvoke(
                        new Action(delegate { this.RevealExpanded(item); }),
                        DispatcherPriority.Loaded);
            }
        }

        /// <summary>펼친 내용의 높이를 기억한다 — 위쪽 줄의 펼침을 닫을 때 누른 줄을 제자리에 두는 데 쓴다.</summary>
        internal void ReportExpandedHeight(double height)
        {
            this.expandedHeight = height;
        }

        internal void Register(GridRowDetailElement element)
        {
            if (!this.live.Contains(element))
            {
                this.live.Add(element);
            }
        }

        internal void Unregister(GridRowDetailElement element)
        {
            this.live.Remove(element);
        }

        internal void Detach()
        {
            this.grid.RemoveHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler(this.OnGridMouseDown));
            this.grid.RemoveHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(this.OnGridMouseUp));

            if (this.scrollViewer != null)
            {
                this.scrollViewer.ScrollChanged -= this.OnScrollChanged;
                this.scrollViewer = null;
            }

            this.live.Clear();
            this.ExpandedChanged = null;
        }

        /// <summary>행의 키 글자 — 행 키 칸의 값 글자를 구분자로 잇는다. 행 키가 없거나 읽을 수 없으면 null.</summary>
        internal string KeyOf(object item)
        {
            string[] members = this.rowKeyMembersGetter();

            if (item == null || members.Length == 0 || item == CollectionView.NewItemPlaceholder)
            {
                return null;
            }

            string[] texts = new string[members.Length];
            DataRowView view = item as DataRowView;

            for (int index = 0; index < members.Length; index++)
            {
                object value;

                if (view != null)
                {
                    DataRow row = view.Row;

                    if (row.RowState == DataRowState.Detached && row.Table == null)
                    {
                        return null;
                    }

                    value = row.Table.Columns.Contains(members[index]) && row.RowState != DataRowState.Deleted
                            ? row[members[index]]
                            : null;
                }
                else
                {
                    value = MemberPathReader.Read(item, members[index]);
                }

                texts[index] = GridRowDetail.KeyText(value);
            }

            return string.Join(GridRowDetail.KeySeparator, texts);
        }

        private void Reconcile()
        {
            if (this.expandedKey.Length == 0)
            {
                return;
            }

            bool keep = this.details.ContainsKey(this.expandedKey);

            if (keep)
            {
                keep = false;

                foreach (object item in this.grid.Items)
                {
                    if (string.Equals(this.KeyOf(item), this.expandedKey, StringComparison.Ordinal))
                    {
                        keep = true;
                        break;
                    }
                }
            }

            if (!keep)
            {
                this.expandedKey = string.Empty;
                this.expandedHeight = 0d;
            }
        }

        // 다시 입히기는 레이아웃 뒤 한 번으로 합친다 — 새로 고침은 소스 교체와 내용 교체가 잇달아 와도 그리기는 한 번이다.
        private void QueueApply(bool notify)
        {
            if (this.applyQueued)
            {
                return;
            }

            this.applyQueued = true;
            this.grid.Dispatcher.BeginInvoke(
                    new Action(delegate
                    {
                        this.applyQueued = false;
                        this.ApplyRealized();

                        if (notify)
                        {
                            this.RaiseExpandedChanged();
                        }
                    }),
                    DispatcherPriority.Loaded);
        }

        private void ApplyRealized()
        {
            DataGridRowsPresenter presenter = FindDescendant<DataGridRowsPresenter>(this.grid);

            if (presenter == null)
            {
                return;
            }

            foreach (UIElement child in presenter.Children)
            {
                DataGridRow row = child as DataGridRow;

                if (row != null)
                {
                    this.ApplyRow(row);
                }
            }
        }

        private void ApplyRow(DataGridRow row)
        {
            if (this.source == null)
            {
                row.ClearValue(DataGridRow.DetailsVisibilityProperty);
                return;
            }

            row.DetailsVisibility = this.IsExpanded(row.Item) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RaiseExpandedChanged()
        {
            EventHandler handler = this.ExpandedChanged;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        // 위쪽 줄의 펼침이 닫히면 그 높이만큼 아래 줄이 올라간다 — 누른 줄이 제자리에 있도록 세로 위치를 같이 줄인다.
        private void KeepPressedRowInPlace(object item)
        {
            this.EnsureScrollHook();

            if (this.scrollViewer == null || this.expandedKey.Length == 0 || this.expandedHeight <= 0d)
            {
                return;
            }

            int pressed = this.grid.Items.IndexOf(item);
            int open = -1;

            for (int index = 0; index < this.grid.Items.Count; index++)
            {
                if (string.Equals(this.KeyOf(this.grid.Items[index]), this.expandedKey, StringComparison.Ordinal))
                {
                    open = index;
                    break;
                }
            }

            if (open >= 0 && pressed > open)
            {
                this.scrollViewer.ScrollToVerticalOffset(Math.Max(0d, this.scrollViewer.VerticalOffset - this.expandedHeight));
            }
        }

        // 펼친 내용의 아래 끝이 화면 밖이면 세로로만 내린다(가로 위치는 그대로).
        private void RevealExpanded(object item)
        {
            this.EnsureScrollHook();
            DataGridRow row = this.grid.ItemContainerGenerator.ContainerFromItem(item) as DataGridRow;

            if (row == null || this.scrollViewer == null || !row.IsVisible)
            {
                return;
            }

            ScrollContentPresenter content = FindDescendant<ScrollContentPresenter>(this.scrollViewer);

            if (content == null)
            {
                return;
            }

            Point top = row.TranslatePoint(new Point(0d, 0d), content);
            double bottom = top.Y + row.ActualHeight;
            double overflow = bottom - content.ActualHeight;

            if (overflow > 0d)
            {
                double move = Math.Min(overflow, Math.Max(0d, top.Y));
                this.scrollViewer.ScrollToVerticalOffset(this.scrollViewer.VerticalOffset + move);
            }
        }

        // 누른 자리 — 셀 줄 위의 왼쪽 단추 한 번만 기억한다. 펼친 내용 · 머리글 · 스크롤바 · 단추/링크/체크/콤보 칸은 제외한다.
        private void OnGridMouseDown(object sender, MouseButtonEventArgs e)
        {
            this.pressedItem = null;

            if (this.source == null || e.ClickCount != 1)
            {
                return;
            }

            DataGridRow row = this.CellRowAt(e.OriginalSource as DependencyObject);

            if (row != null && this.HasDetail(row.Item))
            {
                this.pressedItem = row.Item;
            }
        }

        // 같은 줄의 셀 줄 위에서 떼면 펼침을 바꾼다 — 끌어서 다른 줄에서 떼면 바꾸지 않는다.
        private void OnGridMouseUp(object sender, MouseButtonEventArgs e)
        {
            object pressed = this.pressedItem;
            this.pressedItem = null;

            if (pressed == null)
            {
                return;
            }

            DataGridRow row = this.CellRowAt(e.OriginalSource as DependencyObject);

            if (row != null && object.Equals(row.Item, pressed))
            {
                this.Toggle(pressed);
            }
        }

        private DataGridRow CellRowAt(DependencyObject start)
        {
            DependencyObject node = start;
            DataGridCell cell = null;

            while (node != null && !(node is DataGridRow))
            {
                if (node is GridRowDetailElement || node is DataGridDetailsPresenter || node is DataGridColumnHeader
                        || node is ScrollBar || node is ButtonBase || node is ComboBox || node is TextBox
                        || node is System.Windows.Documents.Hyperlink)
                {
                    return null;
                }

                if (cell == null)
                {
                    cell = node as DataGridCell;
                }

                node = ParentOf(node);
            }

            return cell == null ? null : node as DataGridRow;
        }

        // 시각 트리 부모 — 글자 안의 링크(Hyperlink)처럼 시각 요소가 아닌 것은 논리 부모로 오른다.
        private static DependencyObject ParentOf(DependencyObject node)
        {
            if (node is Visual || node is System.Windows.Media.Media3D.Visual3D)
            {
                return VisualTreeHelper.GetParent(node);
            }

            return LogicalTreeHelper.GetParent(node);
        }

        private DataTemplate Template()
        {
            if (this.template == null)
            {
                FrameworkElementFactory element = new FrameworkElementFactory(typeof(GridRowDetailElement));
                this.template = new DataTemplate();
                this.template.VisualTree = element;
                this.template.Seal();
            }

            return this.template;
        }

        private void EnsureScrollHook()
        {
            if (this.scrollViewer != null)
            {
                return;
            }

            this.scrollViewer = FindDescendant<ScrollViewer>(this.grid);

            if (this.scrollViewer != null)
            {
                this.scrollViewer.ScrollChanged += this.OnScrollChanged;
                this.viewportWidth = this.DetailWidth();
            }
        }

        private double DetailWidth()
        {
            double width = this.scrollViewer.ViewportWidth;

            if (width <= 0d)
            {
                return double.NaN;
            }

            return this.scrollViewer.ComputedVerticalScrollBarVisibility == Visibility.Visible
                    ? width
                    : Math.Max(0d, width - SystemParameters.VerticalScrollBarWidth);
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ViewportWidthChange == 0d && e.ViewportHeightChange == 0d && e.ExtentHeightChange == 0d)
            {
                return;
            }

            double width = this.DetailWidth();

            if (width.Equals(this.viewportWidth))
            {
                return;
            }

            this.viewportWidth = width;

            foreach (GridRowDetailElement element in this.live.ToArray())
            {
                element.ApplyWidth(this.viewportWidth);
            }
        }

        private static T FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null)
            {
                return null;
            }

            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, index);
                T found = child as T ?? FindDescendant<T>(child);

                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
