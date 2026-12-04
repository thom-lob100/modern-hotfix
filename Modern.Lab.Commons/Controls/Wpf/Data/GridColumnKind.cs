namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>ModernDataGridColumn의 셀 표시 종류.</summary>
    public enum GridColumnKind
    {
        /// <summary>일반 텍스트 셀 (기본).</summary>
        Text,

        /// <summary>
        /// 체크박스 셀 — bool 컬럼에 양방향 바인딩된다.
        /// 행 다중 선택(벌크 작업 대상 지정) 용도. 그리드가 읽기 전용이어도
        /// 체크박스는 클릭으로 즉시 토글되며 원본 행 값이 바로 갱신된다.
        /// </summary>
        CheckBox,

        /// <summary>
        /// 배지(레티클, 둥근 사각) 셀 — 값 텍스트를 BadgeColorMember 컬럼의
        /// 배경색으로 감싸 표시한다. 글자색은 배경색에서 자동 유도된다
        /// (칩/배지 공통 규칙).
        /// </summary>
        Badge,

        /// <summary>
        /// 버튼 셀 — ButtonText 캡션의 행 단위 액션 버튼. 클릭하면 그리드의
        /// CellButtonClick 이벤트가 발생한다. ButtonEnabledMember 컬럼 값으로
        /// 행별 활성/비활성을 제어할 수 있다.
        /// </summary>
        Button,

        /// <summary>
        /// 콤보 입력 셀 — ComboItems의 고정 선택지 중 하나를 고르면 원본 행
        /// 컬럼 값이 즉시 갱신된다 (양방향, 판정/등급 입력용). 그리드가 읽기
        /// 전용이어도 콤보는 동작한다. ComboEnabledMember 컬럼 값(bool/Y/N)으로
        /// 행별 입력 가능 여부를 제어한다 (비활성 행은 회색 잠금 표시).
        /// </summary>
        Combo,

        /// <summary>
        /// 스피너 셀 — 인디터미네이트 회전 원(작업 진행중 표시). SpinnerActiveMember
        /// 컬럼 값이 참인 행만 스피너가 돌고, 나머지는 빈 셀이다. 값이 아니라
        /// "무언가 돌고 있다"는 상태만 보여 준다(진행률 수치 없음).
        /// </summary>
        Spinner,

        /// <summary>
        /// 하이퍼링크 셀 — 값 텍스트를 액센트색 링크(호버 시 밑줄)로 표시한다.
        /// 클릭하면 그리드의 CellLinkClick 이벤트가 발생한다 — "Lot ID 클릭 →
        /// 이력 화면" 같은 셀 값 네비게이션 관례용. 값이 빈 행은 링크가 아닌
        /// 빈 셀이다. 정렬/필터/복사는 텍스트 셀과 동일하게 동작한다.
        /// </summary>
        Link,

        /// <summary>
        /// 분할 레일 셀 — 이웃 행이 같은 묶음인지를 세로선으로 잇는 좁은 그림 칸(2026-11-24). 값이 아니라 행 사이의 관계를 그린다:
        /// <c>RailKeyMembers</c> 의 묶음 키 칸마다 줄(lane) 하나, 맨 오른쪽에 행마다 점 하나가 서고, 화면에 보이는 순서에서 앞뒤 행과
        /// 키가 같으면 그 줄이 이어진다. 점은 <c>RailDotMembers</c> 의 칸에 값이 있으면 채운 점, 없으면 빈 점이다.
        /// 폭은 줄 수로 정해지고(끌어 바꾸지 못한다) 정렬 · 찾기 · 엑셀 · 복사에는 나가지 않는다. 칸 필터는 <c>AllowFilter = false</c> 로 끈다.
        /// 읽기 전용으로 <c>DataTable</c> · <c>DataView</c> 를 붙인 그리드 전용이다 — 객체 목록의 행에는 그리지 않고, 편집 그리드
        /// (<c>AddRow(values)</c> 의 값 순서에 이 칸이 끼고, 행 값을 제자리에서 바꿔도 다시 그리지 않는다)에는 쓰지 않는다.
        /// </summary>
        Rail,

        /// <summary>
        /// 조각 칸 — 값이 <see cref="GridCellParts"/> 인 칸(2026-12-02). 알약 · 상태 표식 · 굵은 글자 · 흐린 글자 · 막대를 한 칸에 놓고
        /// 줄을 나눌 수 있다. 이 칸이 있는 그리드는 줄 높이가 내용에 맞춰 늘어난다(최소는 기본 줄 높이). 복사 · 찾기는 값의 한 줄 글자
        /// (<c>ToString()</c>)를 쓰고, 머리글 정렬과 칸 필터는 없다. 값이 <see cref="GridCellParts"/> 가 아니면 그 글자를 그대로 보인다.
        /// </summary>
        Parts,

        /// <summary>
        /// 상태 칸 — 값의 글자를 줄의 상태 이름(<c>ToneMember</c> 칸의 값, <see cref="GridTones"/>)에 맞춰 보통 글자 · 굵은 글자 · 옅은 글자 ·
        /// 알약 · 분류 배지로 그린다(2026-12-04). 색 · 모양은 그리드가 상태 토큰(<c>Brush.Tone.*</c> · <c>Brush.List.*</c>)으로 정하고,
        /// <c>ToneTagMember</c> 칸에 글자가 있으면 값 뒤에 작은 표시를 붙인다. 복사 · 찾기 · 엑셀은 값의 글자 그대로다. 편집하지 않는 칸이다.
        /// </summary>
        Tone
    }
}
