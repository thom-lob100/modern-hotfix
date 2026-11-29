namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// ModernWaferRail 의 한 줄. 화면(폼)이 조회 결과에서 값을 골라 채운다 — 컨트롤은 서버 컬럼을 모른다.
    /// 빈 값은 그 자리를 그리지 않는다(예: Code 가 비면 둘째 줄 앞 칸이 없다).
    /// </summary>
    public class WaferRailEntry
    {
        /// <summary>빈 줄을 만든다.</summary>
        public WaferRailEntry()
        {
            this.Number = string.Empty;
            this.Title = string.Empty;
            this.Code = string.Empty;
            this.Text = string.Empty;
            this.Tag = string.Empty;
            this.SideTop = string.Empty;
            this.SideBottom = string.Empty;
            this.ToolTip = string.Empty;
            this.StateText = string.Empty;
            this.State = WaferRailState.Plain;
        }

        /// <summary>노드 안의 번호(예: 슬롯 번호 "3").</summary>
        public string Number { get; set; }

        /// <summary>첫째 줄의 큰 글자 — 전체 Id(예: "AB11101ED.01-C001-L001"). 좁은 굵은 글씨로 한 줄에 쓴다.</summary>
        public string Title { get; set; }

        /// <summary>둘째 줄 앞의 같은 폭 칸 값(예: Sample "E1").</summary>
        public string Code { get; set; }

        /// <summary>둘째 줄 칸 뒤의 글자(예: Recipe "XXXX_123X") — 고정폭 글꼴.</summary>
        public string Text { get; set; }

        /// <summary>오른쪽의 두 줄 높이 칸 값(예: "PR" · "RE1").</summary>
        public string Tag { get; set; }

        /// <summary>노드 옆 칸의 위 글자(예: Finger "A"). SideTop · SideBottom 이 모두 비면 그 칸이 없다.</summary>
        public string SideTop { get; set; }

        /// <summary>노드 옆 칸의 아래 글자(예: Finger 위치 "Left").</summary>
        public string SideBottom { get; set; }

        /// <summary>줄에 마우스를 올렸을 때의 풍선 글자(선택). 비우면 풍선이 없다.</summary>
        public string ToolTip { get; set; }

        /// <summary>이 줄의 상태 글자(예: 의뢰 번호 "222222-333"). 값이 있으면 상태 글자 자리에 공통 문구(TargetText · RunningText) 대신
        /// 이 값을, 줄의 상태 · 체크와 무관하게 같은 색 · 크기로 그린다(옅은 줄에서는 다른 글자처럼 옅게). 비우면(기본) 켜진 줄에만
        /// 공통 문구가 나온다.</summary>
        public string StateText { get; set; }

        /// <summary>표시 상태 — 화면이 정한다. 체크 모드(CheckOnClick)에서는 쓰지 않고 Checked 로 그린다.</summary>
        public WaferRailState State { get; set; }

        /// <summary>체크 모드에서의 체크 — 화면이 처음 값을 넣고, 줄 클릭 · Space · CheckAll · UncheckAll 이 이 값을 바꾼다.
        /// 체크 = Target 모양, 미체크 = Excluded 모양. 체크 모드가 아니면 그리기에 쓰지 않는다.</summary>
        public bool Checked { get; set; }
    }
}
