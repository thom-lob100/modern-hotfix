using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.WinForms.Controls.Layout
{
    /// <summary>
    /// 접이식 그룹박스 — WPF `Expander` 대응 (WinForms에는 표준 대응물이 없어
    /// WPF 표준명을 따른다). <see cref="ModernGroupBox"/>를 상속한 **순수 WinForms
    /// 패널**이라 어떤 WinForms 자식이든 담을 수 있고, 헤더를 클릭하면 본문이
    /// 접히고 펼쳐진다(높이 토글 — 자주 안 보는 상세 조건 영역을 접어 둘 때).
    ///
    /// 접힘 = 높이를 헤더만 남기고 줄이는 것이므로, 아래에 있는 컨트롤이 따라
    /// 올라오게 하려면 폼 쪽 배치가 흐름형이어야 한다(TableLayoutPanel의 AutoSize
    /// 행 또는 Dock=Top 스택). 고정 좌표(Location) 배치에서는 빈 자리가 남는다.
    /// </summary>
    [ToolboxItem(true)]
    public class ModernExpander : ModernGroupBox
    {
        // 셰브론 글리프 자리(폭 16 + 여백 8) — TitleRightText가 이만큼 왼쪽으로 밀린다.
        private const int chevronWidth = 16;
        private const int chevronReserve = chevronWidth + 8;

        // 접힘 높이 — 헤더 32 + 카드 하단(테두리 1 + 엘리베이션 그림자 2) + 여유 1.
        private int CollapsedHeight
        {
            get { return this.HeaderHeight + 4; }
        }

        private bool expanded;
        private int expandedHeight;
        private bool headerHot;

        /// <summary>접힘/펼침이 바뀔 때 발생.</summary>
        [Category("Modern")]
        [Description("Raised when IsExpanded changes")]
        public event EventHandler ExpandedChanged;

        /// <summary>펼친 상태로 생성한다.</summary>
        public ModernExpander()
        {
            this.expanded = true;
            this.expandedHeight = 0;
            this.Text = "Expander";
        }

        /// <summary>
        /// 펼침 여부 (기본 true). false로 바꾸면 높이가 헤더만 남게 줄고,
        /// 다시 true로 바꾸면 접기 직전 높이(또는 <see cref="ExpandedHeight"/>)로
        /// 복원된다. 헤더 클릭 토글과 같은 경로다.
        /// </summary>
        [Category("Modern")]
        [Description("Expanded state — false collapses to the header only")]
        [DefaultValue(true)]
        public bool IsExpanded
        {
            get
            {
                return this.expanded;
            }
            set
            {
                if (value == this.expanded)
                {
                    return;
                }

                this.expanded = value;
                this.ApplyExpandedState();

                if (this.ExpandedChanged != null)
                {
                    this.ExpandedChanged(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// 펼쳤을 때 복원할 높이 (기본 0 = 접는 시점의 높이를 자동 저장).
        /// 디자이너에서 접힌 채(IsExpanded=false)로 시작하는 폼은 이 값을
        /// **IsExpanded보다 먼저** 지정해야 펼칠 높이를 알 수 있다.
        /// </summary>
        [Category("Modern")]
        [Description("Height restored when expanded — 0 = remember the height at collapse time")]
        [DefaultValue(0)]
        public int ExpandedHeight
        {
            get
            {
                return this.expandedHeight;
            }
            set
            {
                this.expandedHeight = value < 0 ? 0 : value;
            }
        }

        /// <summary>셰브론 자리만큼 헤더 오른쪽을 예약한다 (TitleRightText가 왼쪽으로 밀림).</summary>
        protected override int HeaderRightReserve
        {
            get { return chevronReserve; }
        }

        /// <summary>접힌 동안은 헤더 구분선을 끈다 — 본문 없이 선만 남으면 이중선으로 보인다.</summary>
        protected override bool PaintHeaderSeparator
        {
            get { return this.expanded; }
        }

        // 접힘/펼침을 실제 높이에 반영한다. 접을 때 현재 높이를 저장해 두고
        // 펼칠 때 복원한다 — Anchor 자식은 높이 복원과 함께 원위치로 돌아온다.
        private void ApplyExpandedState()
        {
            if (this.expanded)
            {
                if (this.expandedHeight > this.CollapsedHeight)
                {
                    this.Height = this.expandedHeight;
                }
            }
            else
            {
                if (this.Height > this.CollapsedHeight)
                {
                    this.expandedHeight = this.Height;
                }

                this.Height = this.CollapsedHeight;
            }

            this.Invalidate();
        }

        /// <summary>헤더 왼쪽 클릭 = 접힘/펼침 토글.</summary>
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            if (e.Button == MouseButtons.Left && e.Y < HeaderHeight)
            {
                this.IsExpanded = !this.expanded;
            }
        }

        /// <summary>헤더 위에서만 손 커서 + 셰브론 강조로 "클릭 가능"을 알린다.</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool hot = e.Y < HeaderHeight;

            if (hot != this.headerHot)
            {
                this.headerHot = hot;
                this.Cursor = hot ? WindowsCursors.HandFor(this) : Cursors.Default;
                this.Invalidate(new Rectangle(this.Width - 12 - chevronWidth, 0, chevronWidth, HeaderHeight));
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            if (this.headerHot)
            {
                this.headerHot = false;
                this.Cursor = Cursors.Default;
                this.Invalidate(new Rectangle(this.Width - 12 - chevronWidth, 0, chevronWidth, HeaderHeight));
            }
        }

        /// <summary>헤더 오른쪽 끝에 접힘 상태 셰브론(Segoe MDL2 Assets)을 그린다.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (this.Width <= chevronReserve + 12)
            {
                return;
            }

            // 펼침 = 위쪽(E70E), 접힘 = 아래쪽(E70D) — Fluent Expander 문법.
            string glyph = this.expanded ? "" : "";
            Color chevronColor = this.headerHot
                    ? Modern.Lab.Theming.ModernTheme.Accent
                    : Modern.Lab.Theming.ModernTheme.TextSecondary;
            Rectangle chevronRect = new Rectangle(
                    this.Width - 12 - chevronWidth, 0, chevronWidth, HeaderHeight);
            double widthRatio = Modern.Lab.Theming.ModernTheme.ResolveFontWidthRatio(this.FontWidthRatio);

            using (Font iconFont = ModernFonts.CreateIcon(12d))
            {
                ScaledTextRenderer.DrawText(
                        e.Graphics, glyph, iconFont, chevronRect, chevronColor,
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
                            | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter,
                        widthRatio);
            }
        }
    }
}
