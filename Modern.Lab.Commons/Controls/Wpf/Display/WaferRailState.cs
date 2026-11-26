namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// ModernWaferRail 한 줄의 표시 상태. 상태를 정하는 것은 화면(폼)이다 — 컨트롤은 받은 상태대로만 그린다.
    /// </summary>
    public enum WaferRailState
    {
        /// <summary>작업과 무관한 보통 줄 — 노드는 테두리만, 줄은 보통 글자색.</summary>
        Plain = 0,

        /// <summary>작업 대상 — 노드를 채우고 줄 바탕을 칠하며 오른쪽에 TargetText 를 붙인다.</summary>
        Target = 1,

        /// <summary>작업 대상이고 진행 중 — Target 표시에 더해 노드 테두리를 따라 빛이 돌고 RunningText 를 붙인다.</summary>
        Running = 2,

        /// <summary>작업이 있는 Lot 에서 대상이 아닌 줄 — 줄 전체를 옅게 보인다.</summary>
        Excluded = 3
    }
}
