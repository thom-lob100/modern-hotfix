namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// 오류 알림(다이얼로그 · 토스트)의 아이콘 그림 — 종류(<see cref="ModernMessageKind"/> · <see cref="ToastKind"/>)가 오류일 때만 쓰인다.
    /// 색과 문구는 바꾸지 않고, 실패의 원인을 그림으로 가른다(2026-11-27). 그 밖의 종류에서는 무시된다.
    /// 그림 글자가 아이콘 글꼴에 없으면 기본 X 로, X 도 없으면 본문 글꼴의 × 로 그린다.
    /// </summary>
    public enum ModernMessageSymbol
    {
        /// <summary>기본 X — 서버 거절 · 화면 오류 · 그 밖의 실패.</summary>
        Default,

        /// <summary>네트워크 끊김 — 서버에 닿지 못했다.</summary>
        Disconnected,

        /// <summary>시계 — 응답이 시간 안에 오지 않았다(서버에서는 처리됐을 수 있다).</summary>
        NoReply
    }
}
