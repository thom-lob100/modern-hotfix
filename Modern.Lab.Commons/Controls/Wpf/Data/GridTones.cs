namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 상태 칸(<see cref="GridColumnKind.Tone"/>)이 아는 상태 이름(2026-12-04) — 화면은 줄마다 이 이름을 상태 칸(<c>ToneMember</c>)에
    /// 넣고, 색 · 모양은 그리드가 상태 토큰(<c>Brush.Tone.*</c> · <c>Brush.List.*</c>)으로 정한다. 모르는 이름과 빈 값은 보통 글자다.
    /// </summary>
    public static class GridTones
    {
        /// <summary>굵은 글자(예: 묶음의 번호).</summary>
        public const string Strong = "strong";

        /// <summary>끝난 값의 글자 — 보통 글자보다 한 단계 옅다.</summary>
        public const string Done = "done";

        /// <summary>건너뛴 값 · 빈 값의 표시(예: —) — 흐린 글자.</summary>
        public const string Skip = "skip";

        /// <summary>실패 알약.</summary>
        public const string Fail = "fail";

        /// <summary>진행 · 대기 알약.</summary>
        public const string Run = "run";

        /// <summary>오래 머문 알약.</summary>
        public const string Over = "over";

        /// <summary>결과 없음 알약.</summary>
        public const string None = "none";

        /// <summary>분류 배지(예: 회차) — 모서리만 둥근 회색 배지.</summary>
        public const string Tag = "tag";

        /// <summary>분류 배지의 둘째 색(2026-12-05) — 모양은 <see cref="Tag"/> 와 같고 바탕 · 글자색만 다르다(옅은 보라).</summary>
        public const string Tag2 = "tag2";

        /// <summary>분류 배지의 셋째 색(2026-12-05) — 모양은 <see cref="Tag"/> 와 같고 바탕 · 글자색만 다르다(옅은 청록).</summary>
        public const string Tag3 = "tag3";
    }
}
