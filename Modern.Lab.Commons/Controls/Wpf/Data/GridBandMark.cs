namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 묶음 띠의 상태 네모 하나(<see cref="GridRowBand.Marks"/>, 2026-12-04) — 묶음에 든 줄 하나의 상태를 작은 네모의 색으로 보인다.
    /// 무엇이 어느 상태인지는 띠를 만든 화면이 정하고, 색은 그리드가 상태 토큰(<c>Brush.Tone.Square*</c>)으로 정한다.
    /// </summary>
    public enum GridBandMark
    {
        /// <summary>시작 전 — 테두리만 있는 빈 네모.</summary>
        NotStarted,

        /// <summary>대기 중.</summary>
        Waiting,

        /// <summary>진행 중.</summary>
        Running,

        /// <summary>오래 머묾.</summary>
        Over,

        /// <summary>실패.</summary>
        Failed,

        /// <summary>결과 없이 끝남.</summary>
        NoResult,

        /// <summary>끝남.</summary>
        Done,

        /// <summary>폐기까지 끝남.</summary>
        Scrapped
    }
}
