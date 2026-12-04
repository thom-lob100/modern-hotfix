namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 그리드의 모양(2026-12-04) — <see cref="ModernDataGridControl.Look"/> 가 고른다. 기본값은 <see cref="Default"/> 이고, 켜지 않은
    /// 그리드는 아무것도 달라지지 않는다. 데이터 · 선택 · 필터 · 찾기 · 복사 · 엑셀의 동작은 모양과 무관하다.
    /// </summary>
    public enum GridLook
    {
        /// <summary>기본 모양 — 지금까지의 그리드 그대로.</summary>
        Default,

        /// <summary>
        /// 목록 모양 — 묶음 띠(<c>RowBandMembers</c>) 아래에 줄이 서는 읽기용 목록. 줄 높이 · 글자 크기 · 머리글 · 줄 사이 선 · 띠가
        /// 목록 토큰(<c>Size.List.*</c> · <c>Brush.List.*</c>)을 따르고, 머리글 캡션은 왼쪽 정렬이다. 병합 키(<c>MergeKeyMember</c>)가
        /// 있으면 병합 칸이 없어도 고른 줄과 키가 같은 줄 전부가 옅은 선택색 하나로 칠해지고 왼쪽에 막대가 선다(한 줄짜리 묶음도 같다) —
        /// 고른 줄만 진하게 칠하거나 글자색을 바꾸지 않는다. 마우스를 올린 줄 · 머리글의 색 바뀜과 현재 칸 밑줄은 없다.
        /// </summary>
        List
    }
}
