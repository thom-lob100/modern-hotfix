using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.WinForms.Controls.Display
{
    /// <summary>
    /// ModernWaferRailControl(WPF)의 WinForms 래퍼 — 한 Lot 의 Wafer · Chip · Lamella 를 세로 레일 위 줄로 보이는
    /// **표시 전용** 목록. 직접 대응하는 WinForms 컨트롤은 없다(2026-11-26, 장비랏 Lot Id 팝업이 처음 쓴다).
    ///
    /// 사용 흐름: 폼이 조회 결과에서 <see cref="WaferRailEntry"/>(번호 · 전체 Id · 둘째 줄 값 · 오른쪽 칸 · 노드 옆 칸 · 상태)를
    /// 채워 <see cref="SetEntries"/> 로 넘긴다(재조회 = 재할당). 상태는 폼이 정한다 — Target 은 채움, Running 은 노드 둘레를
    /// 도는 빛, Excluded 는 옅게. 서버 컬럼은 모른다.
    /// </summary>
    [ToolboxItem(true)]
    public class ModernWaferRail : WpfElementHostBase<ModernWaferRailControl>
    {
        // 디자인 타임 WPF 생성 실패 시에도 속성 그리드가 동작하는 폴백 저장소.
        private WaferRailShape fallbackNodeShape = WaferRailShape.Circle;
        private string fallbackEmptyText = "Nothing is listed.";
        private string fallbackTargetText = "In job";
        private string fallbackRunningText = "Running";

        /// <summary>적절한 기본 크기로 만든다.</summary>
        public ModernWaferRail()
        {
            this.Size = new Size(440, 360);
        }

        /// <summary>노드 모양 — Wafer 원 · Chip 둥근 사각 · Lamella 막대.</summary>
        [Category("Modern")]
        [Description("Node shape — Circle (wafer), Square (chip), Bar (lamella)")]
        [DefaultValue(WaferRailShape.Circle)]
        public WaferRailShape NodeShape
        {
            get
            {
                return this.Wpf != null ? this.Wpf.NodeShape : this.fallbackNodeShape;
            }
            set
            {
                this.fallbackNodeShape = value;

                if (this.Wpf != null)
                {
                    this.Wpf.NodeShape = value;
                }

                this.InvalidateDesignTimePreview();
            }
        }

        /// <summary>목록이 비었을 때 가운데 보이는 문구.</summary>
        [Category("Modern")]
        [Description("Text shown when the list is empty")]
        [Localizable(true)]
        [DefaultValue("Nothing is listed.")]
        public string EmptyText
        {
            get
            {
                return this.Wpf != null ? this.Wpf.EmptyText : this.fallbackEmptyText;
            }
            set
            {
                this.fallbackEmptyText = value;

                if (this.Wpf != null)
                {
                    this.Wpf.EmptyText = value;
                }

                this.InvalidateDesignTimePreview();
            }
        }

        /// <summary>작업 대상(Target) 줄 오른쪽 글자.</summary>
        [Category("Modern")]
        [Description("Text on the right of a target row")]
        [Localizable(true)]
        [DefaultValue("In job")]
        public string TargetText
        {
            get
            {
                return this.Wpf != null ? this.Wpf.TargetText : this.fallbackTargetText;
            }
            set
            {
                this.fallbackTargetText = value;

                if (this.Wpf != null)
                {
                    this.Wpf.TargetText = value;
                }

                this.InvalidateDesignTimePreview();
            }
        }

        /// <summary>진행 중(Running) 줄 오른쪽 글자.</summary>
        [Category("Modern")]
        [Description("Text on the right of a running row")]
        [Localizable(true)]
        [DefaultValue("Running")]
        public string RunningText
        {
            get
            {
                return this.Wpf != null ? this.Wpf.RunningText : this.fallbackRunningText;
            }
            set
            {
                this.fallbackRunningText = value;

                if (this.Wpf != null)
                {
                    this.Wpf.RunningText = value;
                }

                this.InvalidateDesignTimePreview();
            }
        }

        /// <summary>지금 보이는 줄 수.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int EntryCount
        {
            get { return this.Wpf != null ? this.Wpf.EntryCount : 0; }
        }

        /// <summary>회전 중인(Running) 노드 수 — 컨트롤이 보이지 않으면 0 이다.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SpinningCount
        {
            get { return this.Wpf != null ? this.Wpf.SpinningCount : 0; }
        }

        /// <summary>줄 목록을 통째로 바꾼다. null 이면 비운다.</summary>
        public void SetEntries(IEnumerable<WaferRailEntry> entries)
        {
            if (this.Wpf != null)
            {
                this.Wpf.SetEntries(entries);
            }
        }
    }
}
