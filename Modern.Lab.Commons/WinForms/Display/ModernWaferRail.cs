using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.WinForms.Controls.Display
{
    /// <summary>
    /// ModernWaferRailControl(WPF)의 WinForms 래퍼 — 한 Lot 의 Wafer · Chip · Lamella 를 세로 레일 위 줄로 보이는
    /// 목록 — 기본은 **표시 전용**이다. 직접 대응하는 WinForms 컨트롤은 없다(2026-11-26, 장비랏 Lot Id 팝업이 처음 쓴다).
    ///
    /// 사용 흐름: 폼이 조회 결과에서 <see cref="WaferRailEntry"/>(번호 · 전체 Id · 둘째 줄 값 · 오른쪽 칸 · 노드 옆 칸 · 상태)를
    /// 채워 <see cref="SetEntries"/> 로 넘긴다(재조회 = 재할당). 상태는 폼이 정한다 — Target 은 채움, Running 은 노드 둘레를
    /// 도는 빛, Excluded 는 옅게. 서버 컬럼은 모른다.
    ///
    /// 체크 모드(<see cref="CheckOnClick"/>, 2026-11-28 — Job 확인 창): 줄 클릭 · Space 로 <see cref="WaferRailEntry.Checked"/> 를 바꾸고
    /// <see cref="CheckedChanged"/> 를 낸다. 이때는 State 대신 Checked 로 그린다(체크 = Target 모양, 미체크 = 옅게, 회전 없음).
    /// 폼은 넘긴 엔트리의 Checked 를 읽는다. 이름과 알림 횟수는 <c>ModernCheckedListBox</c> 와 같다.
    /// </summary>
    [ToolboxItem(true)]
    public class ModernWaferRail : WpfElementHostBase<ModernWaferRailControl>
    {
        // 디자인 타임 WPF 생성 실패 시에도 속성 그리드가 동작하는 폴백 저장소.
        private WaferRailShape fallbackNodeShape = WaferRailShape.Circle;
        private string fallbackEmptyText = "Nothing is listed.";
        private string fallbackTargetText = "In job";
        private string fallbackRunningText = "Running";
        private bool fallbackCheckOnClick;

        /// <summary>체크 모드에서 줄의 체크가 바뀔 때 발생한다 — 줄 클릭 · Space 는 한 번, CheckAll · UncheckAll 은 바뀐 줄이 있을 때 한 번.
        /// SetEntries 로는 발생하지 않는다.</summary>
        public event EventHandler CheckedChanged;

        /// <summary>적절한 기본 크기로 만든다.</summary>
        public ModernWaferRail()
        {
            this.Size = new Size(440, 360);

            if (this.Wpf != null)
            {
                this.Wpf.CheckedChanged += this.OnWpfCheckedChanged;
            }
        }

        /// <summary>체크 모드 — 켜면 줄 클릭 · Space 로 체크를 바꾸고 State 대신 Checked 로 그린다.</summary>
        [Category("Modern")]
        [Description("Click or Space toggles a row's check; rows are drawn by Checked instead of State")]
        [DefaultValue(false)]
        public bool CheckOnClick
        {
            get
            {
                return this.Wpf != null ? this.Wpf.CheckOnClick : this.fallbackCheckOnClick;
            }
            set
            {
                this.fallbackCheckOnClick = value;

                if (this.Wpf != null)
                {
                    this.Wpf.CheckOnClick = value;
                }

                this.InvalidateDesignTimePreview();
            }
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

        /// <summary>지금 보이는 줄 가운데 Checked 인 줄 수.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CheckedCount
        {
            get { return this.Wpf != null ? this.Wpf.CheckedCount : 0; }
        }

        /// <summary>줄 목록을 통째로 바꾼다. null 이면 비운다.</summary>
        public void SetEntries(IEnumerable<WaferRailEntry> entries)
        {
            if (this.Wpf != null)
            {
                this.Wpf.SetEntries(entries);
            }
        }

        /// <summary>모든 줄을 체크한다. 바뀐 줄이 있으면 CheckedChanged 는 한 번만 발생.</summary>
        public void CheckAll()
        {
            if (this.Wpf != null)
            {
                this.Wpf.CheckAll();
            }
        }

        /// <summary>모든 줄의 체크를 푼다. 바뀐 줄이 있으면 CheckedChanged 는 한 번만 발생.</summary>
        public void UncheckAll()
        {
            if (this.Wpf != null)
            {
                this.Wpf.UncheckAll();
            }
        }

        private void OnWpfCheckedChanged(object sender, EventArgs e)
        {
            EventHandler handler = this.CheckedChanged;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
