using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.WinForms.Controls.Input
{
    /// <summary>
    /// 세그먼트형 배타 토글 그룹 — 버튼들이 한 덩어리로 붙은 단일 선택 컨트롤.
    /// `RadioButton.Appearance = Button` 묶음(버튼형 라디오)의 드롭인 대체이며,
    /// 조회 조건의 소수 항목 배타 필터(All | Sent | Pending, 그룹 A/B/C 전환)에
    /// 쓴다. 항목이 많거나 세로 배치가 필요하면 `ModernRadioGroup`을 쓴다.
    ///
    /// 데이터 계약은 ModernRadioGroup과 같다: DataSource(DataTable/IList/
    /// IEnumerable) + DisplayMember/ValueMember + SelectedValue/
    /// SelectedValueChanged. SelectedValue를 DataSource보다 먼저 설정해도
    /// 데이터 도착 시 적용된다(계약 룰 3).
    ///
    /// 버튼류 섬 다이어트와 같은 이유로 **GDI+ 직접 그리기** 컨트롤이다.
    /// 시각 규칙: 선택 세그먼트 = 액센트 채움, 비선택 = 표면 + hover 반응,
    /// 세그먼트 사이 1px 구분선, 바깥 모서리만 둥글다(Radius.Md).
    /// </summary>
    [ToolboxItem(true)]
    [DesignerCategory("Code")]
    [DefaultEvent("SelectedValueChanged")]
    public class ModernToggleGroup : Control
    {
        // Radius.Md — 바깥 모서리 반경 (안쪽 세그먼트 경계는 직각).
        private const int cornerRadius = 4;

        // 화면에 그려지는 세그먼트 (표시 텍스트 + 값).
        private readonly List<SegmentItem> segments;

        private object dataSource;
        private string displayMember;
        private string valueMember;
        private object selectedValue;

        // SelectedValue가 DataSource보다 먼저 설정된 경우의 보류 값 (계약 룰 3).
        private object pendingValue;
        private bool hasPendingValue;

        private int hoverIndex;
        private double fontWidthRatio;

        /// <summary>선택 값이 바뀔 때 발생한다 (ModernRadioGroup 호환 이름).</summary>
        public event EventHandler SelectedValueChanged;

        /// <summary>적절한 기본 크기로 컨트롤을 생성한다.</summary>
        public ModernToggleGroup()
        {
            this.SetStyle(
                    ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.UserPaint
                    | ControlStyles.ResizeRedraw
                    | ControlStyles.Selectable
                    | ControlStyles.SupportsTransparentBackColor,
                    true);

            this.segments = new List<SegmentItem>();
            this.displayMember = string.Empty;
            this.valueMember = string.Empty;
            this.hoverIndex = -1;
            this.fontWidthRatio = 0d;

            this.Size = new Size(220, 32);
            this.TabStop = true;
            this.BackColor = Color.Transparent;
            this.Cursor = WindowsCursors.Hand;
        }

        /// <summary>
        /// 마우스 커서. Designer.cs 에 적힌 내장 손 그림(<c>Cursors.Hand</c>)은 실행 중에 Windows 손 모양으로 받는다
        /// (<see cref="WindowsCursors.Resolve"/>) — 화면 소스를 고치지 않아도 커서 테마 · 크기를 따른다.
        /// </summary>
        public override Cursor Cursor
        {
            get { return base.Cursor; }
            set { base.Cursor = WindowsCursors.Resolve(this, value); }
        }

        /// <summary>
        /// 항목 원본 — DataTable/DataView/IList/IEnumerable 모두 수용한다
        /// (공통 데이터 계약). 재할당 시 선택은 보류 값이 없으면 초기화된다.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object DataSource
        {
            get { return this.dataSource; }
            set
            {
                this.dataSource = value;
                this.RebuildSegments();
            }
        }

        /// <summary>표시 텍스트 컬럼/속성 이름 (빈 값 = 항목 ToString()).</summary>
        [Category("Modern")]
        [Description("Column/property name for the display text")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get { return this.displayMember; }
            set
            {
                this.displayMember = value ?? string.Empty;
                this.RebuildSegments();
            }
        }

        /// <summary>값 컬럼/속성 이름 (빈 값 = 항목 자체가 값).</summary>
        [Category("Modern")]
        [Description("Column/property name for the value")]
        [DefaultValue("")]
        public string ValueMember
        {
            get { return this.valueMember; }
            set
            {
                this.valueMember = value ?? string.Empty;
                this.RebuildSegments();
            }
        }

        /// <summary>
        /// 선택된 세그먼트의 값. 목록에 없는 값은 보류했다가 데이터 도착 시
        /// 적용한다(계약 룰 3). null = 선택 없음.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedValue
        {
            get { return this.selectedValue; }
            set
            {
                int index = this.IndexOfValue(value);

                if (index >= 0 || value == null)
                {
                    this.hasPendingValue = false;
                    this.pendingValue = null;
                    this.ApplySelection(index >= 0 ? this.segments[index].Value : null);
                    return;
                }

                // 아직 목록에 없는 값 — 데이터가 도착하면 적용한다.
                this.pendingValue = value;
                this.hasPendingValue = true;
            }
        }

        /// <summary>
        /// 장평(글자 가로 비율) 재정의. 0 = 전역(ModernTheme.FontWidthRatio) 사용.
        /// </summary>
        [Category("Modern")]
        [Description("Font width ratio override — 0 = use global, allowed 0.8~1.2")]
        [DefaultValue(0d)]
        public double FontWidthRatio
        {
            get { return this.fontWidthRatio; }
            set
            {
                this.fontWidthRatio = value;
                this.Invalidate();
            }
        }

        /// <summary>
        /// 기존 `.Designer.cs`가 직렬화해 둔 `xxx.Child = null;` 라인이 계속
        /// 컴파일되도록 남겨 둔 무동작 속성 (drop-in 계약).
        /// </summary>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object Child
        {
            get { return null; }
            set { }
        }

        /// <summary>색은 토큰이 결정한다 — 속성 그리드에서 숨긴다.</summary>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor
        {
            get { return base.ForeColor; }
            set { base.ForeColor = value; }
        }

        /// <summary>타이포그래피는 타입 램프 토큰이 결정한다 — 속성 그리드에서 숨긴다.</summary>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Font Font
        {
            get { return base.Font; }
            set { base.Font = value; }
        }

        // 소스를 훑어 세그먼트를 다시 만든다. null/빈 소스는 빈 그룹(예외 금지).
        private void RebuildSegments()
        {
            this.segments.Clear();

            IEnumerable items = DataSourceConverter.ToItemsSource(this.dataSource);

            if (items != null)
            {
                foreach (object row in items)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    string text = MemberPathReader.ReadDisplayText(row, this.displayMember);
                    object value = this.valueMember.Length > 0
                        ? MemberPathReader.Read(row, this.valueMember)
                        : row;

                    this.segments.Add(new SegmentItem(text, value));
                }
            }

            // 보류 값이 새 목록에 있으면 적용, 없으면 선택 초기화 (재할당 리셋).
            object target = this.hasPendingValue ? this.pendingValue : this.selectedValue;
            int index = this.IndexOfValue(target);

            if (index >= 0)
            {
                this.hasPendingValue = false;
                this.pendingValue = null;
            }

            this.ApplySelection(index >= 0 ? this.segments[index].Value : null);
            this.hoverIndex = -1;
            this.Invalidate();
        }

        // 값 비교는 문자열 표현 기준 — DataTable(문자열)과 코드 값(문자열/숫자)
        // 이 섞여도 일치한다 (콤보 계열과 같은 관용).
        private int IndexOfValue(object value)
        {
            if (value == null)
            {
                return -1;
            }

            string text = value.ToString();

            for (int index = 0; index < this.segments.Count; index++)
            {
                object segmentValue = this.segments[index].Value;

                if (segmentValue != null && string.Equals(segmentValue.ToString(), text, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        // 선택을 반영하고 실제로 바뀌었을 때만 이벤트를 올린다.
        private void ApplySelection(object value)
        {
            bool same = (this.selectedValue == null && value == null)
                    || (this.selectedValue != null && value != null
                            && string.Equals(this.selectedValue.ToString(), value.ToString(), StringComparison.Ordinal));

            this.selectedValue = value;
            this.Invalidate();

            if (!same && this.SelectedValueChanged != null)
            {
                this.SelectedValueChanged(this, EventArgs.Empty);
            }
        }

        private int SegmentIndexAt(Point location)
        {
            if (this.segments.Count == 0 || this.Width <= 0)
            {
                return -1;
            }

            int index = location.X * this.segments.Count / this.Width;
            return Math.Max(0, Math.Min(this.segments.Count - 1, index));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int index = this.SegmentIndexAt(e.Location);

            if (index != this.hoverIndex)
            {
                this.hoverIndex = index;
                this.Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hoverIndex = -1;
            this.Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left || !this.Enabled)
            {
                return;
            }

            this.Focus();

            int index = this.SegmentIndexAt(e.Location);

            if (index >= 0)
            {
                this.ApplySelection(this.segments[index].Value);
            }
        }

        /// <summary>좌우 방향키로 선택을 이동한다 (라디오 그룹과 같은 조작).</summary>
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;

            if (key == Keys.Left || key == Keys.Right)
            {
                return true;
            }

            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (this.segments.Count == 0 || !this.Enabled)
            {
                return;
            }

            int current = this.IndexOfValue(this.selectedValue);

            if (e.KeyCode == Keys.Left && current > 0)
            {
                this.ApplySelection(this.segments[current - 1].Value);
            }
            else if (e.KeyCode == Keys.Right && current < this.segments.Count - 1)
            {
                this.ApplySelection(this.segments[current + 1].Value);
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            this.Cursor = this.Enabled ? WindowsCursors.Hand : Cursors.Arrow;
            this.hoverIndex = -1;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (this.Width <= 1 || this.Height <= 1)
            {
                return;
            }

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
            Color surface = Token("Brush.Surface", Color.White);
            Color border = this.Enabled
                ? Token("Brush.Border", Color.FromArgb(209, 209, 209))
                : Token("Brush.BorderSubtle", Color.FromArgb(230, 230, 230));

            using (GraphicsPath outerPath = BuildRoundedPath(bounds, cornerRadius))
            {
                // 표면 채움.
                using (SolidBrush surfaceBrush = new SolidBrush(
                        this.Enabled ? surface : Token("Brush.DisabledBackground", Color.FromArgb(243, 243, 243))))
                {
                    graphics.FillPath(surfaceBrush, outerPath);
                }

                // 세그먼트 채움(선택/hover)은 바깥 라운드에 맞춰 클리핑한다.
                if (this.segments.Count > 0)
                {
                    graphics.SetClip(outerPath);

                    int selected = this.IndexOfValue(this.selectedValue);
                    double ratio = ModernTheme.ResolveFontWidthRatio(this.fontWidthRatio);

                    const TextFormatFlags flags = TextFormatFlags.NoPadding
                            | TextFormatFlags.SingleLine
                            | TextFormatFlags.NoPrefix
                            | TextFormatFlags.HorizontalCenter
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.EndEllipsis;

                    using (Font textFont = ModernFonts.Create(ModernFonts.BodyDiu, false, FontStyle.Regular))
                    {
                        for (int index = 0; index < this.segments.Count; index++)
                        {
                            Rectangle cell = this.SegmentBounds(index);
                            bool isSelected = index == selected;
                            bool isHovered = this.Enabled && index == this.hoverIndex && !isSelected;

                            Color textColor;

                            if (!this.Enabled)
                            {
                                textColor = Token("Brush.DisabledText", Color.FromArgb(161, 161, 161));
                            }
                            else if (isSelected)
                            {
                                using (SolidBrush fill = new SolidBrush(Token("Brush.Accent", Color.FromArgb(0, 120, 212))))
                                {
                                    graphics.FillRectangle(fill, cell);
                                }

                                textColor = Token("Brush.OnAccent", Color.White);
                            }
                            else if (isHovered)
                            {
                                using (SolidBrush fill = new SolidBrush(Token("Brush.HoverBackground", surface)))
                                {
                                    graphics.FillRectangle(fill, cell);
                                }

                                textColor = Token("Brush.TextPrimary", Color.Black);
                            }
                            else
                            {
                                textColor = Token("Brush.TextPrimary", Color.Black);
                            }

                            // 텍스트는 GDI 경로 — 앤티에일리어싱 설정과 무관하다.
                            graphics.SmoothingMode = SmoothingMode.Default;
                            ScaledTextRenderer.DrawText(
                                    graphics, this.segments[index].Text, textFont, cell,
                                    textColor, flags, ratio);
                            graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        }
                    }

                    graphics.ResetClip();

                    // 세그먼트 사이 1px 구분선 — 선택 세그먼트 경계는 액센트가
                    // 이미 구분하므로 생략한다.
                    using (Pen separatorPen = new Pen(Token("Brush.BorderSubtle", Color.FromArgb(230, 230, 230))))
                    {
                        for (int index = 1; index < this.segments.Count; index++)
                        {
                            if (index == selected || index - 1 == selected)
                            {
                                continue;
                            }

                            int x = this.SegmentBounds(index).Left;
                            graphics.DrawLine(separatorPen, x, 3, x, this.Height - 4);
                        }
                    }
                }

                // 바깥 1px 테두리.
                using (Pen borderPen = new Pen(border))
                {
                    graphics.DrawPath(borderPen, outerPath);
                }
            }
        }

        // 세그먼트 등분 폭 — 마지막 세그먼트가 남는 픽셀을 흡수한다.
        private Rectangle SegmentBounds(int index)
        {
            int count = this.segments.Count;
            int left = this.Width * index / count;
            int right = index == count - 1 ? this.Width : this.Width * (index + 1) / count;
            return new Rectangle(left, 0, right - left, this.Height);
        }

        private static Color Token(string key, Color fallback)
        {
            return ModernTokenColors.Get(key, fallback);
        }

        // 모서리가 둥근 사각형 경로 (ModernButton과 동일).
        private static GraphicsPath BuildRoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();

            if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        // 세그먼트 하나 (표시 텍스트 + 값).
        private struct SegmentItem
        {
            internal readonly string Text;
            internal readonly object Value;

            internal SegmentItem(string text, object value)
            {
                this.Text = text;
                this.Value = value;
            }
        }
    }
}
