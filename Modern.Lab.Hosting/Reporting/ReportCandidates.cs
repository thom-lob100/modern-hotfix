using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Data;

namespace Modern.Lab.Hosting.Reporting
{
    /// <summary>
    /// 후보 콤보 쌍 — 서로 거르는 두 "쳐서 고르는 콤보"(Lot Management 의 Lot Id · Serial No 와 같은 구조, 2026-11-20).
    /// 후보는 (자식, 부모) 쌍의 표 하나로 받는다. 부모 하나에 자식이 여럿이다(Lot : Serial No = 1 : N).
    /// 자식을 고르면 그 부모가 하나일 때 부모를 채우고, 부모가 없는 자식이면 부모 선택을 지운다. 부모를 고르면 자식 후보가 그 부모 것만 남고,
    /// 부모를 비우면 자식도 비운다. 고른 값이 바뀌면 틀이 바로 조회한다.
    /// 바탕 조건(기간 등)이 바뀌면 틀이 두 콤보를 비우고 잠근 뒤 후보를 다시 받아 푼다.
    /// </summary>
    internal sealed class ReportCandidates
    {
        private const string EmptyKey = "|";

        private readonly ReportCondition.PickCondition child;
        private readonly ReportCondition.PickCondition parent;
        private DataTable pairs;
        private string appliedKey = EmptyKey;
        private string lastChildText = string.Empty;
        private string lastParentText = string.Empty;
        private ReportFormBase form;

        internal ReportCandidates(ReportCondition.PickCondition child, ReportCondition.PickCondition parent)
        {
            this.child = child;
            this.parent = parent;
        }

        internal void Attach(ReportFormBase owner)
        {
            this.form = owner;
            this.child.OnChanged(this.OnChildChanged);
            this.parent.OnChanged(this.OnParentChanged);
        }

        /// <summary>두 선택을 비우고 잠근다 — 바탕 조건이 바뀐 그 자리에서 부른다. 새 후보가 올 때까지 이전 선택이 조회에 실리지 않는다.</summary>
        internal void Lock()
        {
            this.pairs = null;
            this.child.SetText(string.Empty);
            this.parent.SetText(string.Empty);
            this.child.Bind(this.Candidates(this.child.Field.Name, this.parent.Field.Name, string.Empty));
            this.parent.Bind(this.Candidates(this.parent.Field.Name, this.child.Field.Name, string.Empty));
            this.child.SetLocked(true);
            this.parent.SetLocked(true);
            this.Remember();
            this.appliedKey = EmptyKey;
        }

        /// <summary>받은 후보 쌍을 두 콤보에 묶고 잠금을 푼다. null 이면 빈 목록으로 푼다(후보 조회 실패).</summary>
        internal void Apply(DataTable candidatePairs)
        {
            this.pairs = candidatePairs;
            this.child.Bind(this.Candidates(this.child.Field.Name, this.parent.Field.Name, this.parent.TypedText));
            this.parent.Bind(this.Candidates(this.parent.Field.Name, this.child.Field.Name, this.child.TypedText));
            this.child.SetLocked(false);
            this.parent.SetLocked(false);
            this.Remember();
        }

        /// <summary>조건을 기본값으로 되돌린 뒤 — 두 콤보의 글자는 조건이 이미 비웠다.</summary>
        internal void Reset()
        {
            this.child.Bind(this.Candidates(this.child.Field.Name, this.parent.Field.Name, string.Empty));
            this.parent.Bind(this.Candidates(this.parent.Field.Name, this.child.Field.Name, string.Empty));
            this.Remember();
            this.appliedKey = EmptyKey;
        }

        /// <summary>지금 고른 값으로 조회를 보냈다 — 같은 선택으로 다시 조회하지 않는다.</summary>
        internal void MarkApplied()
        {
            this.appliedKey = this.PickKey();
        }

        private void OnChildChanged()
        {
            string typed = this.child.TypedText;

            if (string.Equals(typed, this.lastChildText, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string picked = this.child.SelectedValue;

            if (picked.Length > 0)
            {
                string onlyParent = this.OnlyParentOf(picked);

                if (onlyParent.Length > 0)
                {
                    if (!string.Equals(onlyParent, this.parent.TypedText, StringComparison.OrdinalIgnoreCase))
                    {
                        this.parent.SetText(onlyParent);
                    }
                }
                else if (!this.HasParent(picked) && this.parent.TypedText.Length > 0)
                {
                    this.parent.SetText(string.Empty);
                }
            }

            this.parent.Bind(this.Candidates(this.parent.Field.Name, this.child.Field.Name, this.child.TypedText));
            this.Remember();
            this.SearchIfChanged();
        }

        private void OnParentChanged()
        {
            string typed = this.parent.TypedText;

            if (string.Equals(typed, this.lastParentText, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string childText = this.child.TypedText;

            if ((typed.Length == 0 && childText.Length > 0) || !this.BelongsTo(typed, childText))
            {
                this.child.SetText(string.Empty);
            }

            this.child.Bind(this.Candidates(this.child.Field.Name, this.parent.Field.Name, this.parent.TypedText));
            this.Remember();
            this.SearchIfChanged();
        }

        private void SearchIfChanged()
        {
            string key = this.PickKey();

            if (key == this.appliedKey)
            {
                return;
            }

            this.appliedKey = key;

            if (this.form != null)
            {
                this.form.OnCandidatePicked();
            }
        }

        private string PickKey()
        {
            return this.child.SelectedValue + "|" + this.parent.SelectedValue;
        }

        private void Remember()
        {
            this.lastChildText = this.child.TypedText;
            this.lastParentText = this.parent.TypedText;
        }

        /// <summary>그 자식의 부모가 후보에 꼭 하나일 때 그 부모. 없거나 둘 이상이면 빈 글자.</summary>
        private string OnlyParentOf(string childValue)
        {
            string found = string.Empty;

            foreach (DataRow row in this.PairRows())
            {
                if (!Same(this.Cell(row, this.child.Field.Name), childValue))
                {
                    continue;
                }

                string value = this.Cell(row, this.parent.Field.Name);

                if (value.Length == 0 || Same(value, found))
                {
                    continue;
                }

                if (found.Length > 0)
                {
                    return string.Empty;
                }

                found = value;
            }

            return found;
        }

        private bool HasParent(string childValue)
        {
            foreach (DataRow row in this.PairRows())
            {
                if (Same(this.Cell(row, this.child.Field.Name), childValue) && this.Cell(row, this.parent.Field.Name).Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>둘 다 후보에 있는 값일 때 그 쌍이 실제로 있는지. 한쪽이 비었거나 후보에 없는 글자면 판단하지 않는다(true).</summary>
        private bool BelongsTo(string parentValue, string childValue)
        {
            if (parentValue.Length == 0 || childValue.Length == 0
                    || !this.Has(this.parent.Field.Name, parentValue) || !this.Has(this.child.Field.Name, childValue))
            {
                return true;
            }

            foreach (DataRow row in this.PairRows())
            {
                if (Same(this.Cell(row, this.parent.Field.Name), parentValue) && Same(this.Cell(row, this.child.Field.Name), childValue))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>한 콤보의 후보 — 중복 없이, 상대 콤보의 값이 후보에 있는 값이면 그 값의 쌍만.</summary>
        private DataTable Candidates(string column, string filterColumn, string filterValue)
        {
            DataTable result = new DataTable();
            result.Locale = CultureInfo.InvariantCulture;
            result.Columns.Add(column, typeof(string));

            bool filtered = this.Has(filterColumn, filterValue);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow row in this.PairRows())
            {
                if (filtered && !Same(this.Cell(row, filterColumn), filterValue))
                {
                    continue;
                }

                string value = this.Cell(row, column);

                if (value.Length > 0 && seen.Add(value))
                {
                    result.Rows.Add(value);
                }
            }

            return result;
        }

        private bool Has(string column, string value)
        {
            if (value.Length == 0)
            {
                return false;
            }

            foreach (DataRow row in this.PairRows())
            {
                if (Same(this.Cell(row, column), value))
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerable<DataRow> PairRows()
        {
            if (this.pairs == null)
            {
                yield break;
            }

            foreach (DataRow row in this.pairs.Rows)
            {
                yield return row;
            }
        }

        private string Cell(DataRow row, string column)
        {
            return row.Table.Columns.Contains(column) ? TableHelper.CellText(row, column).Trim() : string.Empty;
        }

        private static bool Same(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }
}
