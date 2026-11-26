namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// ModernWaferRail 의 노드 모양 — 목록이 무엇의 목록인지를 모양으로 보인다.
    /// 한 목록은 한 종류라 컨트롤 하나에 모양 하나다.
    /// </summary>
    public enum WaferRailShape
    {
        /// <summary>원 — Wafer.</summary>
        Circle = 0,

        /// <summary>둥근 사각 — Chip.</summary>
        Square = 1,

        /// <summary>세로 막대 — Lamella.</summary>
        Bar = 2
    }
}
