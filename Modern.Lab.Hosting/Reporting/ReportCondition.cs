using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Display;
using Modern.Lab.WinForms.Controls.Input;
using Modern.Lab.WinForms.Controls.Selection;

namespace Modern.Lab.Hosting.Reporting
{
    public abstract class ReportCondition
    {
        public const string OptionValueColumn = "VALUE";
        public const string OptionLabelColumn = "LABEL";

        private const string DateFormat = "yyyy-MM-dd";
        private const string CheckedValue = "Y";

        private readonly string caption;
        private string topCaption;
        private bool required;
        private bool primary;
        private ModernLabel label;

        private ReportCondition(string caption)
                : this(caption, string.Empty)
        {
        }

        // 위 작은 글씨가 있는 라벨(두 줄) — 칸 선언에서 라벨을 읽는 조건이 쓴다(예: Request / Serial No).
        private ReportCondition(string caption, string topCaption)
        {
            this.caption = caption ?? string.Empty;
            this.topCaption = topCaption ?? string.Empty;
        }

        /// <summary>조건의 이름 — 위 작은 글씨가 있으면 그것과 라벨을 이은 글자다(<c>Request Date</c>). 칩 · 접힌 요약이 쓴다.</summary>
        public string Caption
        {
            get { return this.topCaption.Length == 0 ? this.caption : (this.topCaption + " " + this.caption).Trim(); }
        }

        internal bool IsRequired
        {
            get { return this.required; }
        }

        internal bool IsPrimary
        {
            get { return this.required || this.primary; }
        }

        internal ModernLabel Label
        {
            get { return this.label; }
        }

        internal abstract Control Editor { get; }

        internal abstract int EditorWidth { get; }

        /// <summary>라벨 앞에 서는 컨트롤(체크 달린 기간의 체크 상자). 없으면 null.</summary>
        internal virtual Control Lead
        {
            get { return null; }
        }

        internal virtual int LeadWidth
        {
            get { return 0; }
        }

        /// <summary>후보 콤보의 후보를 정하는 바탕 조건인지 — 후보 콤보 자신만 아니다.</summary>
        internal virtual bool IsBasis
        {
            get { return true; }
        }

        internal abstract bool IsComplete { get; }

        internal abstract bool HasValue { get; }

        internal abstract string ValueText { get; }

        internal abstract void ApplyDefault();

        internal abstract void Clear();

        /// <summary>
        /// 연결로 열 때 넘겨받은 조건 묶음의 값으로 맞춘다 — 제 키가 그 묶음에 들어 있어야 한다(없으면 묶음이 예외를 낸다).
        /// 지금은 기간만 구현한다. 구현하지 않은 조건은 값을 그대로 둔다.
        /// </summary>
        internal virtual void ApplyValues(RequestParameters values)
        {
        }

        internal abstract void AppendValues(List<object> pairs);

        internal abstract void BuildEditor(ReportFormBase form);

        internal void FocusEditor()
        {
            if (this.Editor != null && this.Editor.CanFocus)
            {
                this.Editor.Focus();
            }
        }

        internal void Build(ReportFormBase form)
        {
            this.label = new ModernLabel();
            this.label.Kind = LabelKind.Label;
            this.label.Text = this.caption;
            this.label.TopLabel = this.topCaption;
            this.BuildEditor(form);
        }

        private static string DateText(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString(DateFormat, CultureInfo.InvariantCulture) : string.Empty;
        }

        private static DateTime? ParseDate(string text)
        {
            DateTime date;

            return DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                    ? (DateTime?)date
                    : null;
        }

        public abstract class Fluent<T> : ReportCondition where T : Fluent<T>
        {
            protected Fluent(string caption)
                    : base(caption)
            {
            }

            protected Fluent(string caption, string topCaption)
                    : base(caption, topCaption)
            {
            }

            public T Required()
            {
                this.required = true;
                return (T)this;
            }

            public T Primary()
            {
                this.primary = true;
                return (T)this;
            }

            /// <summary>
            /// 라벨 위의 작은 글씨 — 라벨이 두 줄이 되어 폭이 줄어든다(<c>Request</c> 위에 <c>Date</c>). 조건의 이름은 둘을 이은 글자다.
            /// </summary>
            public T TopLabel(string text)
            {
                this.topCaption = text ?? string.Empty;
                return (T)this;
            }
        }

        public sealed class DateRangeCondition : Fluent<DateRangeCondition>
        {
            private const int CheckWidth = 20;

            private readonly Field fromField;
            private readonly Field toField;
            private int defaultMonths;
            private int defaultDays;
            private bool checkable;
            private bool defaultChecked;
            private bool applying;
            private int width = 300;
            private ModernDateRangePicker picker;
            private ModernCheckBox check;

            internal DateRangeCondition(string caption, Field fromField, Field toField)
                    : base(caption)
            {
                this.fromField = fromField;
                this.toField = toField;
            }

            public DateRangeCondition LastMonths(int months)
            {
                this.defaultMonths = months;
                this.defaultDays = 0;
                return this;
            }

            public DateRangeCondition LastDays(int days)
            {
                this.defaultDays = days;
                this.defaultMonths = 0;
                return this;
            }

            /// <summary>기간 칸의 폭(기본 300) — 조건이 한 줄에 들어가게 줄일 때 쓴다. 두 날짜와 프리셋 단추가 다 보이는 폭이어야 한다.</summary>
            public DateRangeCondition Width(int logicalWidth)
            {
                this.width = logicalWidth;
                return this;
            }

            /// <summary>
            /// 라벨 앞에 체크 상자를 둔다 — 켜면 기간으로 조회하고, 끄면 기간 칸이 잠기며 두 날짜를 빈 값으로 싣는다.
            /// 켤 때 기간이 비어 있으면 기본 기간(<c>LastMonths</c> · <c>LastDays</c>, 없으면 한 달)을 채우고, 프리셋으로 기간을 비우면 체크가 꺼진다.
            /// </summary>
            public DateRangeCondition Checkable(bool checkedByDefault)
            {
                this.checkable = true;
                this.defaultChecked = checkedByDefault;
                return this;
            }

            internal override Control Editor
            {
                get { return this.picker; }
            }

            internal override int EditorWidth
            {
                get { return this.width; }
            }

            internal override Control Lead
            {
                get { return this.check; }
            }

            internal override int LeadWidth
            {
                get { return this.checkable ? CheckWidth : 0; }
            }

            internal override bool IsComplete
            {
                get { return !this.IsRequired || (this.IsActive && this.picker.FromDate.HasValue && this.picker.ToDate.HasValue); }
            }

            internal override bool HasValue
            {
                get { return this.IsActive && (this.picker.FromDate.HasValue || this.picker.ToDate.HasValue); }
            }

            internal override string ValueText
            {
                get { return (DateText(this.picker.FromDate) + " ~ " + DateText(this.picker.ToDate)).Trim(); }
            }

            private bool IsActive
            {
                get { return !this.checkable || this.check.Checked; }
            }

            internal override void Clear()
            {
                if (this.checkable)
                {
                    this.check.Checked = false;
                    return;
                }

                this.picker.SetRange(null, null);
            }

            internal override void ApplyDefault()
            {
                this.applying = true;

                try
                {
                    if (this.checkable)
                    {
                        this.check.Checked = this.defaultChecked;
                        this.picker.Enabled = this.defaultChecked;
                    }

                    if (this.checkable && !this.defaultChecked)
                    {
                        this.picker.SetRange(null, null);
                    }
                    else if (this.defaultMonths > 0 || this.defaultDays > 0 || this.checkable)
                    {
                        this.SetDefaultRange();
                    }
                    else
                    {
                        this.picker.SetRange(null, null);
                    }
                }
                finally
                {
                    this.applying = false;
                }
            }

            /// <summary>
            /// 넘겨받은 두 날짜로 맞춘다 — 둘 다 비었으면 체크를 끄고(체크 없는 기간은 비우고), 하나라도 있으면 체크를 켜고 그 경계를 그대로 넣는다.
            /// 켤 때 기본 기간을 채우는 규칙은 타지 않는다 — 넘겨받은 값이 그대로 조건이다.
            /// </summary>
            internal override void ApplyValues(RequestParameters values)
            {
                DateTime? from = ParseDate(values.Value(this.fromField));
                DateTime? to = ParseDate(values.Value(this.toField));
                bool active = from.HasValue || to.HasValue;

                this.applying = true;

                try
                {
                    if (this.checkable)
                    {
                        this.check.Checked = active;
                        this.picker.Enabled = active;
                    }

                    this.picker.SetRange(from, to);
                }
                finally
                {
                    this.applying = false;
                }
            }

            internal override void AppendValues(List<object> pairs)
            {
                pairs.Add(this.fromField);
                pairs.Add(this.IsActive ? DateText(this.picker.FromDate) : string.Empty);
                pairs.Add(this.toField);
                pairs.Add(this.IsActive ? DateText(this.picker.ToDate) : string.Empty);
            }

            internal override void BuildEditor(ReportFormBase form)
            {
                this.picker = new ModernDateRangePicker();
                this.picker.Required = this.IsRequired;
                this.picker.ShowPresets = true;
                this.picker.RangeChanged += delegate { this.OnRangeChanged(form); };

                if (this.checkable)
                {
                    this.check = new ModernCheckBox();
                    this.check.Text = string.Empty;
                    this.check.CheckedChanged += delegate { this.OnCheckChanged(form); };
                }
            }

            private void SetDefaultRange()
            {
                DateTime today = DateTime.Today;

                if (this.defaultDays > 0)
                {
                    this.picker.SetRange(today.AddDays(-this.defaultDays), today);
                    return;
                }

                this.picker.SetRange(today.AddMonths(-(this.defaultMonths > 0 ? this.defaultMonths : 1)), today);
            }

            private void OnCheckChanged(ReportFormBase form)
            {
                this.picker.Enabled = this.check.Checked;

                if (!this.applying && this.check.Checked && !this.picker.FromDate.HasValue && !this.picker.ToDate.HasValue)
                {
                    this.applying = true;

                    try
                    {
                        this.SetDefaultRange();
                    }
                    finally
                    {
                        this.applying = false;
                    }
                }

                form.OnConditionChanged();
            }

            private void OnRangeChanged(ReportFormBase form)
            {
                if (this.checkable && !this.applying && this.check.Checked
                        && !this.picker.FromDate.HasValue && !this.picker.ToDate.HasValue)
                {
                    this.check.Checked = false;
                    return;
                }

                form.OnConditionChanged();
            }
        }

        /// <summary>
        /// 쳐서 고르는 콤보 조건 — 목록(후보)에서 고른 값 하나만 싣는다. 쳐 넣은 글자는 자동완성용이고 목록에 없으면 선택 없음(빈 값)이다.
        /// 후보 목록은 <see cref="ReportCandidates"/> 가 채운다.
        /// </summary>
        public sealed class PickCondition : Fluent<PickCondition>
        {
            private readonly Field field;
            private string placeholder = string.Empty;
            private int width = 150;
            private ModernComboBox combo;
            private Action changed;
            private bool binding;

            // 라벨 글자는 칸 선언에서 읽는다 — 캡션(없으면 칸 이름을 푼 글자)과 위 작은 글씨. 같은 칸을 쓰는 다른 화면의 라벨 · 머리와 같은 말이 된다.
            internal PickCondition(Field field)
                    : base(field.CaptionSetting ?? GridCaptionCatalog.Humanize(field.Name), field.TopLabelSetting)
            {
                this.field = field;
            }

            public PickCondition Placeholder(string text)
            {
                this.placeholder = text ?? string.Empty;
                return this;
            }

            public PickCondition Width(int logicalWidth)
            {
                this.width = logicalWidth;
                return this;
            }

            internal Field Field
            {
                get { return this.field; }
            }

            internal string TypedText
            {
                get { return this.combo == null ? string.Empty : (this.combo.Text ?? string.Empty).Trim(); }
            }

            /// <summary>친 글자와 (대소문자 무시) 같은 후보의 값. 없으면 빈 글자.</summary>
            internal string SelectedValue
            {
                get
                {
                    string typed = this.TypedText;
                    DataTable items = this.combo == null ? null : this.combo.DataSource as DataTable;

                    if (typed.Length == 0 || items == null || !items.Columns.Contains(this.field.Name))
                    {
                        return string.Empty;
                    }

                    foreach (DataRow row in items.Rows)
                    {
                        string value = (Convert.ToString(row[this.field.Name], CultureInfo.InvariantCulture) ?? string.Empty).Trim();

                        if (string.Equals(value, typed, StringComparison.OrdinalIgnoreCase))
                        {
                            return value;
                        }
                    }

                    return string.Empty;
                }
            }

            internal override Control Editor
            {
                get { return this.combo; }
            }

            internal override int EditorWidth
            {
                get { return this.width; }
            }

            internal override bool IsBasis
            {
                get { return false; }
            }

            internal override bool IsComplete
            {
                get { return !this.IsRequired || this.HasValue; }
            }

            internal override bool HasValue
            {
                get { return this.SelectedValue.Length > 0; }
            }

            internal override string ValueText
            {
                get { return this.SelectedValue; }
            }

            internal override void Clear()
            {
                this.SetText(string.Empty);
            }

            internal override void ApplyDefault()
            {
                this.SetText(string.Empty);
            }

            internal override void AppendValues(List<object> pairs)
            {
                pairs.Add(this.field);
                pairs.Add(this.SelectedValue);
            }

            internal override void BuildEditor(ReportFormBase form)
            {
                this.combo = new ModernComboBox();
                this.combo.DropDownStyle = ComboBoxStyle.DropDown;
                this.combo.AutoCompleteMode = AutoCompleteMode.Suggest;
                this.combo.AutoCompleteSource = AutoCompleteSource.ListItems;
                this.combo.CharacterCasing = CharacterCasing.Upper;
                this.combo.PlaceholderText = this.placeholder;
                this.combo.DisplayMember = this.field.Name;
                this.combo.ValueMember = this.field.Name;
                this.combo.SelectedIndexChanged += delegate { this.QueueChanged(); };
                this.combo.DropDownClosed += delegate { this.QueueChanged(); };
                this.combo.Leave += delegate { this.QueueChanged(); };
            }

            /// <summary>사용자가 고르거나 지웠을 때 부를 자리 — 틀이 글자를 바꾸는 동안에는 부르지 않는다.</summary>
            internal void OnChanged(Action handler)
            {
                this.changed = handler;
            }

            internal void SetText(string text)
            {
                if (this.combo == null)
                {
                    return;
                }

                this.binding = true;

                try
                {
                    this.combo.SelectedIndex = -1;
                    this.combo.Text = text ?? string.Empty;
                }
                finally
                {
                    this.binding = false;
                }
            }

            /// <summary>후보 목록을 바꾼다 — 치던 글자는 그대로 둔다.</summary>
            internal void Bind(DataTable items)
            {
                if (this.combo == null)
                {
                    return;
                }

                string typed = this.combo.Text;
                this.binding = true;

                try
                {
                    this.combo.DataSource = items;
                    this.combo.SelectedIndex = -1;
                    this.combo.Text = typed;
                }
                finally
                {
                    this.binding = false;
                }
            }

            internal void SetLocked(bool locked)
            {
                if (this.combo != null)
                {
                    this.combo.Enabled = !locked;
                }
            }

            // 콤보는 선택이 바뀌었다고 알린 뒤에 칸의 글자를 고친다 — 알림 안에서 글자를 읽으면 한 박자 늦은 값이다.
            // 그래서 알림이 끝난 뒤(메시지 한 바퀴 뒤)에 읽는다. 틀이 글자를 바꾸는 동안의 알림은 버린다.
            private void QueueChanged()
            {
                if (this.binding || this.changed == null)
                {
                    return;
                }

                if (this.combo.IsHandleCreated)
                {
                    this.combo.BeginInvoke(new MethodInvoker(this.RaiseChanged));
                    return;
                }

                this.RaiseChanged();
            }

            private void RaiseChanged()
            {
                if (!this.binding && this.changed != null && this.combo != null && !this.combo.IsDisposed)
                {
                    this.changed();
                }
            }
        }

        public sealed class TextCondition : Fluent<TextCondition>
        {
            private readonly Field field;
            private string placeholder = string.Empty;
            private bool upper;
            private int width = 300;
            private ModernTextBox textBox;

            internal TextCondition(string caption, Field field)
                    : base(caption)
            {
                this.field = field;
            }

            public TextCondition Placeholder(string text)
            {
                this.placeholder = text ?? string.Empty;
                return this;
            }

            public TextCondition Upper()
            {
                this.upper = true;
                return this;
            }

            public TextCondition Width(int logicalWidth)
            {
                this.width = logicalWidth;
                return this;
            }

            internal override Control Editor
            {
                get { return this.textBox; }
            }

            internal override int EditorWidth
            {
                get { return this.width; }
            }

            internal override bool IsComplete
            {
                get { return !this.IsRequired || this.textBox.Text.Trim().Length > 0; }
            }

            internal override bool HasValue
            {
                get { return this.textBox.Text.Trim().Length > 0; }
            }

            internal override string ValueText
            {
                get { return this.textBox.Text.Trim(); }
            }

            internal override void Clear()
            {
                this.textBox.Text = string.Empty;
            }

            internal override void ApplyDefault()
            {
                this.textBox.Text = string.Empty;
            }

            internal override void AppendValues(List<object> pairs)
            {
                pairs.Add(this.field);
                pairs.Add(this.textBox.Text.Trim());
            }

            internal override void BuildEditor(ReportFormBase form)
            {
                this.textBox = new ModernTextBox();
                this.textBox.PlaceholderText = this.placeholder;

                if (this.upper)
                {
                    this.textBox.CharacterCasing = CharacterCasing.Upper;
                }

                this.textBox.EnterPressed += delegate { form.OnConditionEnter(); };
                this.textBox.TextChanged += delegate { form.OnConditionChanged(); };
            }
        }

        public sealed class CodesCondition : Fluent<CodesCondition>
        {
            private const int MaxChipLabels = 2;

            private readonly Field field;
            private readonly DataTable options;
            private string placeholder = string.Empty;
            private ModernCheckComboBox combo;

            internal CodesCondition(string caption, Field field, DataTable options)
                    : base(caption)
            {
                this.field = field;
                this.options = options;
            }

            public CodesCondition Placeholder(string text)
            {
                this.placeholder = text ?? string.Empty;
                return this;
            }

            internal override Control Editor
            {
                get { return this.combo; }
            }

            internal override int EditorWidth
            {
                get { return 300; }
            }

            internal override bool IsComplete
            {
                get { return !this.IsRequired || this.HasValue; }
            }

            internal override bool HasValue
            {
                get
                {
                    object[] values = this.combo.CheckedValues;
                    return values != null && values.Length > 0;
                }
            }

            internal override string ValueText
            {
                get
                {
                    object[] values = this.combo.CheckedValues;
                    int count = values == null ? 0 : values.Length;
                    return count > MaxChipLabels ? count.ToString("N0", CultureInfo.InvariantCulture) + " selected" : this.combo.Text;
                }
            }

            internal override void Clear()
            {
                this.combo.UncheckAll();
            }

            internal override void ApplyDefault()
            {
                this.combo.UncheckAll();
            }

            internal override void AppendValues(List<object> pairs)
            {
                pairs.Add(this.field);
                pairs.Add(Joined(this.combo.CheckedValues));
            }

            internal override void BuildEditor(ReportFormBase form)
            {
                this.combo = new ModernCheckComboBox();
                this.combo.PlaceholderText = this.placeholder;
                this.combo.DisplayMember = OptionLabelColumn;
                this.combo.ValueMember = OptionValueColumn;
                this.combo.DataSource = this.options;
                this.combo.CheckedChanged += delegate { form.OnConditionChanged(); };
            }

            private static string Joined(object[] values)
            {
                if (values == null || values.Length == 0)
                {
                    return string.Empty;
                }

                List<string> codes = new List<string>();

                foreach (object value in values)
                {
                    string code = (Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty).Trim();

                    if (code.Length > 0)
                    {
                        codes.Add(code);
                    }
                }

                return string.Join(",", codes.ToArray());
            }
        }

        public sealed class CheckCondition : Fluent<CheckCondition>
        {
            private readonly Field field;
            private ModernCheckBox checkBox;

            internal CheckCondition(string caption, Field field)
                    : base(caption)
            {
                this.field = field;
            }

            internal override Control Editor
            {
                get { return this.checkBox; }
            }

            internal override int EditorWidth
            {
                get { return 32; }
            }

            internal override bool IsComplete
            {
                get { return !this.IsRequired || this.checkBox.Checked; }
            }

            internal override bool HasValue
            {
                get { return this.checkBox.Checked; }
            }

            internal override string ValueText
            {
                get { return string.Empty; }
            }

            internal override void Clear()
            {
                this.checkBox.Checked = false;
            }

            internal override void ApplyDefault()
            {
                this.checkBox.Checked = false;
            }

            internal override void AppendValues(List<object> pairs)
            {
                pairs.Add(this.field);
                pairs.Add(this.checkBox.Checked ? CheckedValue : string.Empty);
            }

            internal override void BuildEditor(ReportFormBase form)
            {
                this.checkBox = new ModernCheckBox();
                this.checkBox.Text = string.Empty;
                this.checkBox.CheckedChanged += delegate { form.OnConditionChanged(); };
            }
        }
    }
}
