using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 묶음 띠 담당(2026-12-02 처음 · 2026-12-03 표시 전용으로 다시) — <c>RowBandMembers</c> 의 칸으로 보이는 줄을 묶고, 묶음이 바뀌는
    /// 첫 줄 위에 그 묶음의 띠(<see cref="GridRowBand"/>)를 세운다. 데이터 줄은 그대로다 — 띠는 행 템플릿 안의 그림
    /// (<see cref="GridRowBandElement"/>)일 뿐이라 선택 · 복사 · 엑셀 · 칸 필터 · 찾기 · 상태바의 행 수는 받은 줄 그대로다. 접기는 없다.
    /// 띠가 선 줄은 띠 높이만큼 길다 — 셀 병합 · 묶음 강조 · 키 경계 선 · 찾기 스크롤이 줄의 자리를 셀 때 쓰도록 줄마다 띠 높이
    /// (<see cref="BandHeightAbove"/>)를 알려 주고, 띠 자리가 바뀌면 <c>layoutChanged</c> 로 알린다.
    /// </summary>
    internal sealed class GridRowBandController
    {
        private readonly DataGrid grid;
        private readonly FrameworkElement resourceSource;
        private readonly Action layoutChanged;
        private readonly Func<bool> listLook;
        private readonly Dictionary<string, GridRowBand> bands = new Dictionary<string, GridRowBand>(StringComparer.Ordinal);
        private readonly Dictionary<DataRow, RowInfo> infos = new Dictionary<DataRow, RowInfo>();
        private readonly List<GridRowBandElement> live = new List<GridRowBandElement>();
        private readonly List<double> heights = new List<double>();
        private string[] members = new string[0];
        private ScrollViewer scrollViewer;
        private double bandWidth = double.NaN;
        private bool anyBand;

        internal GridRowBandController(DataGrid grid, FrameworkElement resourceSource, Action layoutChanged, Func<bool> listLook)
        {
            this.grid = grid;
            this.resourceSource = resourceSource;
            this.layoutChanged = layoutChanged;
            this.listLook = listLook;
        }

        /// <summary>그리드가 목록 모양인지 — 띠 그림이 그리는 방식을 고른다.</summary>
        internal bool ListLook
        {
            get { return this.listLook != null && this.listLook(); }
        }

        /// <summary>모양이 바뀌었다 — 띠 높이가 달라지므로 자리를 다시 세고 화면의 띠를 다시 그린다.</summary>
        internal void OnLookChanged()
        {
            if (this.IsActive)
            {
                this.Layout();
            }
        }

        internal bool IsActive
        {
            get { return this.members.Length > 0; }
        }

        /// <summary>띠가 선 줄이 하나라도 있는지 — 없으면 줄의 자리는 줄 번호 × 줄 높이 그대로다.</summary>
        internal bool HasBands
        {
            get { return this.anyBand; }
        }

        /// <summary>띠의 폭 — 그리드에 보이는 폭(가로 스크롤의 뷰포트)이다. 아직 모르면 NaN.</summary>
        internal double BandWidth
        {
            get
            {
                this.EnsureScrollHook();
                return this.bandWidth;
            }
        }

        /// <summary>보이는 순서 <paramref name="index"/> 번째 줄 위에 선 띠의 높이 합 — 띠가 없으면 0.</summary>
        internal double BandHeightAbove(int index)
        {
            return index >= 0 && index < this.heights.Count ? this.heights[index] : 0d;
        }

        internal void SetMembers(string value)
        {
            List<string> names = new List<string>();

            foreach (string part in (value ?? string.Empty).Split(','))
            {
                string name = part.Trim();

                if (name.Length > 0)
                {
                    names.Add(name);
                }
            }

            this.members = names.ToArray();
            this.Layout();
        }

        internal void SetBands(IEnumerable value)
        {
            this.bands.Clear();

            if (value != null)
            {
                foreach (object entry in value)
                {
                    GridRowBand band = entry as GridRowBand;

                    if (band != null)
                    {
                        this.bands[IdOf(band.Level, band.Key)] = band;
                    }
                }
            }

            this.Layout();
        }

        internal void OnItemsChanged()
        {
            this.Layout();
        }

        internal RowInfo InfoOf(object item)
        {
            DataRowView view = item as DataRowView;
            RowInfo info;

            if (view == null || !this.IsActive || !this.infos.TryGetValue(view.Row, out info))
            {
                return null;
            }

            return info;
        }

        internal void Register(GridRowBandElement element)
        {
            if (!this.live.Contains(element))
            {
                this.live.Add(element);
            }
        }

        internal void Unregister(GridRowBandElement element)
        {
            this.live.Remove(element);
        }

        internal void Detach()
        {
            if (this.scrollViewer != null)
            {
                this.scrollViewer.ScrollChanged -= this.OnScrollChanged;
                this.scrollViewer = null;
            }

            this.live.Clear();
        }

        /// <summary>
        /// 띠 하나의 높이 — 첫 단계는 컨트롤 높이 토큰, 안쪽 단계는 줄 높이 토큰(띠 그림과 같은 값). 목록 모양은 단계와 무관하게
        /// 목록 띠 높이 토큰이다.
        /// </summary>
        internal double HeightOf(GridRowBand band)
        {
            object value = this.resourceSource.TryFindResource(
                    this.ListLook ? "Size.List.BandHeight" : band.Level == 0 ? "Size.ControlHeight" : "Size.RowHeight");
            return value is double ? (double)value : 0d;
        }

        // 보이는 순서로 줄마다 띠를 정하고, 줄마다 띠 높이를 적은 뒤 화면에 있는 띠 그림을 다시 그린다.
        private void Layout()
        {
            this.infos.Clear();
            this.heights.Clear();
            this.anyBand = false;

            if (this.IsActive)
            {
                string[] previousKeys = null;

                foreach (object item in this.grid.Items)
                {
                    DataRowView view = item as DataRowView;

                    if (view == null)
                    {
                        previousKeys = null;
                        this.heights.Add(0d);
                        continue;
                    }

                    string[] keys = this.KeysOf(view);
                    int changed = keys.Length;

                    for (int level = 0; level < keys.Length; level++)
                    {
                        if (previousKeys == null || !string.Equals(keys[level], previousKeys[level], StringComparison.Ordinal))
                        {
                            changed = level;
                            break;
                        }
                    }

                    RowInfo info = new RowInfo();
                    double height = 0d;

                    for (int level = changed; level < keys.Length; level++)
                    {
                        GridRowBand band;

                        if (this.bands.TryGetValue(IdOf(level, keys[level]), out band))
                        {
                            info.Bands.Add(band);
                            height += this.HeightOf(band);
                        }
                    }

                    this.infos[view.Row] = info;
                    this.heights.Add(height);
                    this.anyBand = this.anyBand || height > 0d;
                    previousKeys = keys;
                }
            }

            foreach (GridRowBandElement element in this.live.ToArray())
            {
                element.Refresh();
            }

            if (this.layoutChanged != null)
            {
                this.layoutChanged();
            }
        }

        // 줄의 묶음 키 — 단계마다 바깥 묶음부터 그 단계까지의 값 글자를 이은 것(띠의 키와 같은 규칙).
        private string[] KeysOf(DataRowView view)
        {
            string[] keys = new string[this.members.Length];
            StringBuilder joined = new StringBuilder();

            for (int level = 0; level < this.members.Length; level++)
            {
                if (level > 0)
                {
                    joined.Append(GridRowBand.KeySeparator);
                }

                joined.Append(GridRowBand.KeyText(ValueOf(view.Row, this.members[level])));
                keys[level] = joined.ToString();
            }

            return keys;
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
                this.bandWidth = this.scrollViewer.ViewportWidth > 0d ? this.scrollViewer.ViewportWidth : double.NaN;
            }
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ViewportWidthChange == 0d)
            {
                return;
            }

            this.bandWidth = this.scrollViewer.ViewportWidth > 0d ? this.scrollViewer.ViewportWidth : double.NaN;

            foreach (GridRowBandElement element in this.live.ToArray())
            {
                element.ApplyWidth(this.bandWidth);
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

        private static object ValueOf(DataRow row, string column)
        {
            if (row == null || row.RowState == DataRowState.Detached || !row.Table.Columns.Contains(column))
            {
                return null;
            }

            return row.RowState == DataRowState.Deleted ? row[column, DataRowVersion.Original] : row[column];
        }

        private static string IdOf(int level, string key)
        {
            return level.ToString(System.Globalization.CultureInfo.InvariantCulture) + GridRowBand.KeySeparator + key;
        }

        /// <summary>줄 하나의 띠 배치 — 이 줄 위에 설 띠(바깥 단계부터).</summary>
        internal sealed class RowInfo
        {
            private readonly List<GridRowBand> bands = new List<GridRowBand>();

            internal List<GridRowBand> Bands
            {
                get { return this.bands; }
            }
        }
    }
}
