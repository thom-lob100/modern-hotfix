using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.WinForms.Controls.Selection;

namespace Modern.Lab.Hosting
{
    /// <summary>
    /// 후보 필터 콤보 — 목록에서 "이 액션의 목록 조건을 통과하는 행"만 남긴다(2026-11-24).
    /// 그리드를 모른다: 화면이 조회해 둔 표를 넘기면 그리드에 넣을 표를 돌려주고, 대입은 화면이 한다.
    ///
    /// - 항목: 첫 항목 <c>All</c>(거르지 않는다) + 화면이 넘긴 액션. 액션 글자 뒤에 후보 행 수가 붙는다(<c>Exchange (12)</c>).
    ///   화면은 자기 액션 목록과 <c>RulesFor</c> 로 항목을 만들어 넘긴다 — 액션을 더하거나 지우면 콤보가 따라간다.
    ///   규칙 안내 창의 목록(<see cref="ActionRuleCatalog"/>)은 쓰지 않는다 — 그쪽은 다른 목록에 통째로 들어간 목록을 숨긴다.
    /// - 후보: 그 액션의 목록 조건(<see cref="ActionRule"/> 목록)을 통과한 행이다. 행을 고른 뒤에 보는 조건(내용물 조회 등)은
    ///   모른다 — 그래서 이름이 "열리는 행"이 아니라 후보다. 키 컬럼이 비었거나 받은 표에 그 컬럼이 없는 행은 후보가 아니다.
    /// - 건수: 조회 결과 전체에서 액션마다 따로 센다. 고른 액션 · 그리드의 컬럼 값 필터와 무관하다.
    /// - 거르기: 서버 조회 없이, 받은 표에서 후보 행만 담은 새 표를 만든다.
    ///
    /// 화면이 할 일:
    /// 1. 한 번 <see cref="BindActionFilter"/> — 콤보 · 액션 · 키 컬럼 · "고른 액션이 바뀌었다" 콜백.
    /// 2. 목록을 받거나 비울 때 <see cref="CountActionFilter"/> 로 건수를 다시 적고, <see cref="FilterActionRows"/> 가 준 표를 대입한다.
    /// 3. 콜백에서는 들고 있는 목록을 <see cref="FilterActionRows"/> 에 다시 넘겨 대입한다(건수는 다시 세지 않는다).
    /// 4. Reset 에서 <see cref="ResetActionFilter"/>.
    /// </summary>
    public partial class ModernFormBase
    {
        private const string actionFilterAllText = "All";

        private readonly List<ActionFilterBinding> actionFilters = new List<ActionFilterBinding>();

        /// <summary>
        /// 후보 필터 콤보를 잇는다 — 콤보마다 한 번만 부른다(다시 부르면 무시한다).
        /// <paramref name="actions"/> 는 콤보에 나올 액션이다: <see cref="ActionRuleGroup.Key"/> 는 액션 키,
        /// <see cref="ActionRuleGroup.Name"/> 은 보이는 글자, <see cref="ActionRuleGroup.Rules"/> 는 그 액션의 목록 조건 전부
        /// (공통 조건이 있으면 합쳐서 넘긴다). <paramref name="keyColumn"/> 은 목록의 키 컬럼(쉼표 목록이면 첫 컬럼)이고,
        /// <paramref name="changed"/> 는 고른 액션이 바뀌었을 때(사용자가 고름 · <see cref="ResetActionFilter"/>) 불린다.
        /// </summary>
        protected void BindActionFilter(ModernComboBox combo, IList<ActionRuleGroup> actions, string keyColumn, Action changed)
        {
            if (combo == null || IsDesignTime() || this.DesignMode || this.FindActionFilter(combo) != null)
            {
                return;
            }

            ActionFilterBinding binding = new ActionFilterBinding(combo, actions, keyColumn, changed);
            this.actionFilters.Add(binding);
            binding.Attach();
        }

        /// <summary>
        /// 액션마다 후보 행 수를 다시 세어 콤보 글자에 적는다 — 목록을 받았을 때와 비웠을 때(<c>null</c>) 부른다.
        /// 고른 액션은 그대로이고 <c>changed</c> 는 불리지 않는다.
        /// </summary>
        protected void CountActionFilter(ModernComboBox combo, DataTable rows)
        {
            ActionFilterBinding binding = this.FindActionFilter(combo);

            if (binding != null)
            {
                binding.Count(rows);
            }
        }

        /// <summary>
        /// 그리드에 넣을 표를 돌려준다 — 액션을 골랐으면 후보 행만 담은 새 표, <c>All</c> 이면 받은 표다.
        /// <b>같은 표를 두 번 내주지 않는다</b>: <c>All</c> 로 이미 내준 표를 다시 받으면 복사본을 준다.
        /// 한 번 대입한 표의 <c>DefaultView</c> 에는 그리드가 건 컬럼 값 필터 식과 정렬이 남고,
        /// 그 표를 다시 대입하면 그리드에 걸린 필터가 없어도 그 식이 풀리지 않는다.
        /// </summary>
        protected DataTable FilterActionRows(ModernComboBox combo, DataTable rows)
        {
            ActionFilterBinding binding = this.FindActionFilter(combo);

            return binding == null ? rows : binding.Filter(rows);
        }

        /// <summary>후보 필터를 <c>All</c> 로 되돌린다 — 화면의 Reset 에서 부른다. 바뀌었으면 <c>changed</c> 가 불린다.</summary>
        protected void ResetActionFilter(ModernComboBox combo)
        {
            ActionFilterBinding binding = this.FindActionFilter(combo);

            if (binding != null)
            {
                binding.Select(string.Empty);
            }
        }

        private ActionFilterBinding FindActionFilter(ModernComboBox combo)
        {
            foreach (ActionFilterBinding binding in this.actionFilters)
            {
                if (object.ReferenceEquals(binding.Combo, combo))
                {
                    return binding;
                }
            }

            return null;
        }

        // 콤보 하나의 상태 — 항목 표(KEY · TEXT)와 고른 액션.
        private sealed class ActionFilterBinding
        {
            private const string keyColumn = "KEY";
            private const string textColumn = "TEXT";

            private readonly ModernComboBox combo;
            private readonly List<ActionRuleGroup> actions = new List<ActionRuleGroup>();
            private readonly string rowKey;
            private readonly Action changed;
            private string selectedKey = string.Empty;
            private bool updating;
            private DataTable handedOut;

            internal ActionFilterBinding(ModernComboBox combo, IList<ActionRuleGroup> actions, string rowKeyColumn, Action changed)
            {
                this.combo = combo;
                this.rowKey = FirstKey(rowKeyColumn);
                this.changed = changed;

                if (actions == null)
                {
                    return;
                }

                foreach (ActionRuleGroup action in actions)
                {
                    if (action != null && action.Key.Length > 0)
                    {
                        this.actions.Add(action);
                    }
                }
            }

            internal ModernComboBox Combo
            {
                get { return this.combo; }
            }

            internal void Attach()
            {
                this.combo.DisplayMember = textColumn;
                this.combo.ValueMember = keyColumn;
                this.combo.SelectedIndexChanged += this.OnComboChanged;
                this.Count(null);
            }

            // 항목 표를 새로 만들어 대입한다 — 건수가 글자에 들어 있어 표를 통째로 바꾼다.
            // 콤보는 표를 대입하면 첫 항목(All)을 고르고 변경을 알린다 — 그 동안의 알림은 버리고 고른 액션을 되돌려 놓는다.
            internal void Count(DataTable rows)
            {
                DataTable items = new DataTable();
                items.Locale = CultureInfo.InvariantCulture;
                items.Columns.Add(keyColumn, typeof(string));
                items.Columns.Add(textColumn, typeof(string));
                items.Rows.Add(string.Empty, actionFilterAllText);

                foreach (ActionRuleGroup action in this.actions)
                {
                    int count = 0;

                    if (rows != null)
                    {
                        foreach (DataRow row in rows.Rows)
                        {
                            if (this.IsCandidate(row, action.Rules))
                            {
                                count++;
                            }
                        }
                    }

                    items.Rows.Add(
                            action.Key,
                            action.Name + " (" + count.ToString("N0", CultureInfo.InvariantCulture) + ")");
                }

                this.updating = true;

                try
                {
                    this.combo.DataSource = items;
                    this.combo.SelectedValue = this.selectedKey;
                }
                finally
                {
                    this.updating = false;
                }
            }

            internal DataTable Filter(DataTable rows)
            {
                if (rows == null)
                {
                    this.handedOut = null;
                    return null;
                }

                ActionRuleGroup action = this.Find(this.selectedKey);

                if (action == null)
                {
                    if (object.ReferenceEquals(this.handedOut, rows))
                    {
                        return rows.Copy();
                    }

                    this.handedOut = rows;
                    return rows;
                }

                DataTable candidates = rows.Clone();

                foreach (DataRow row in rows.Rows)
                {
                    if (this.IsCandidate(row, action.Rules))
                    {
                        candidates.ImportRow(row);
                    }
                }

                return candidates;
            }

            internal void Select(string key)
            {
                key = this.Find(key) == null ? string.Empty : key;

                if (key == this.selectedKey)
                {
                    return;
                }

                this.selectedKey = key;
                this.updating = true;

                try
                {
                    this.combo.SelectedValue = key;
                }
                finally
                {
                    this.updating = false;
                }

                this.Notify();
            }

            private void OnComboChanged(object sender, EventArgs e)
            {
                if (this.updating)
                {
                    return;
                }

                string key = Convert.ToString(this.combo.SelectedValue, CultureInfo.InvariantCulture) ?? string.Empty;
                key = this.Find(key) == null ? string.Empty : key;

                if (key == this.selectedKey)
                {
                    return;
                }

                this.selectedKey = key;
                this.Notify();
            }

            private void Notify()
            {
                if (this.changed != null)
                {
                    this.changed();
                }
            }

            private ActionRuleGroup Find(string key)
            {
                foreach (ActionRuleGroup action in this.actions)
                {
                    if (action.Key == key)
                    {
                        return action;
                    }
                }

                return null;
            }

            // 후보 — 지워지지 않은 행이고, 키가 비어 있지 않고, 그 액션의 목록 조건을 통과한다.
            private bool IsCandidate(DataRow row, ActionRule[] rules)
            {
                if (row.RowState == DataRowState.Deleted || row.RowState == DataRowState.Detached)
                {
                    return false;
                }

                return this.HasKey(row) && ActionRule.IsOpen(rules, row);
            }

            // 키 컬럼을 주지 않았으면 모든 행을 유효한 행으로 본다. 준 키 컬럼이 받은 표에 없으면 고를 수 없는 행이다.
            private bool HasKey(DataRow row)
            {
                if (this.rowKey.Length == 0)
                {
                    return true;
                }

                if (!row.Table.Columns.Contains(this.rowKey))
                {
                    return false;
                }

                return Convert.ToString(row[this.rowKey], CultureInfo.InvariantCulture).Trim().Length > 0;
            }

            private static string FirstKey(string rowKeyColumn)
            {
                foreach (string part in (rowKeyColumn ?? string.Empty).Split(new char[] { ',', ';' }))
                {
                    string trimmed = part.Trim();

                    if (trimmed.Length > 0)
                    {
                        return trimmed;
                    }
                }

                return string.Empty;
            }
        }
    }
}
