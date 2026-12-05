using System;
using System.Collections.Generic;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Theming;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 묶음 띠 하나의 내용(2026-12-02 처음 · 2026-12-03 표시 전용으로 다시) — 그리드의 <c>RowBandMembers</c> 가 정한 묶음(예: 랏)의
    /// 첫 줄 위에 서는 전폭 띠다. **표시 전용이다** — 데이터 줄은 그대로이고 선택 · 복사 · 엑셀 · 칸 필터 · 찾기는 띠를 모르며,
    /// 띠를 왼쪽 버튼으로 한 번 누르면 띠가 선 줄(묶음의 첫 줄)이 선택된다(2026-12-05) — 우클릭 · 더블클릭은 줄 처리가 되지 않는다. 접기는 없다.
    /// 키 값은 묶음 칸의 값을 바깥 묶음부터 적는다 — 값 하나는 첫 단계 묶음의 띠, 둘은 그 안 묶음의 띠다. 줄과는 값의 글자
    /// (<c>ToString()</c>, 빈 값은 빈 글자)로 맞춘다. 내용은 적은 순서대로 왼쪽부터 놓이고, <see cref="Spacer"/> 뒤의 내용은
    /// 띠의 오른쪽 끝(보이는 폭의 끝)에 붙는다. 글자 · 색 · 크기는 그리드가 테마 토큰으로 정한다.
    /// </summary>
    public sealed class GridRowBand
    {
        internal const string KeySeparator = "\u001F";

        private readonly List<Part> parts = new List<Part>();
        private readonly string key;
        private readonly int level;

        /// <summary>묶음 칸의 값(바깥 묶음부터)으로 띠를 만든다 — 값의 개수가 띠의 단계다(하나 = 첫 단계).</summary>
        public GridRowBand(params object[] keyValues)
        {
            object[] values = keyValues ?? new object[0];
            string[] texts = new string[values.Length];

            for (int index = 0; index < values.Length; index++)
            {
                texts[index] = KeyText(values[index]);
            }

            this.key = string.Join(KeySeparator, texts);
            this.level = Math.Max(0, values.Length - 1);
        }

        /// <summary>흐린 띠 — 끝난 묶음처럼 덜 볼 묶음을 흐리게 그린다(글자 · 알약 · 막대 모두). 기본 false.</summary>
        public bool Dimmed { get; set; }

        internal string Key
        {
            get { return this.key; }
        }

        internal int Level
        {
            get { return this.level; }
        }

        internal IList<Part> Parts
        {
            get { return this.parts; }
        }

        /// <summary>띠의 이름 — 한 단계 큰 굵은 글자(예: Lot Id).</summary>
        public GridRowBand Title(string text)
        {
            return this.Add(new Part(PartKind.Title, text, SemanticKind.None, null));
        }

        /// <summary>본문 글자.</summary>
        public GridRowBand Text(string text)
        {
            return this.Add(new Part(PartKind.Text, text, SemanticKind.None, null));
        }

        /// <summary>
        /// 의미색 본문 글자(2026-12-04) — 굵게, 의미색의 글자색으로 적는다(실패 수는 <see cref="SemanticKind.Error"/>, 지금 단계는
        /// <see cref="SemanticKind.Info"/>, 오래 머문 단계는 <see cref="SemanticKind.Warning"/>). <c>None</c> 이면 보통 글자다.
        /// </summary>
        public GridRowBand Text(string text, SemanticKind kind)
        {
            return this.Add(new Part(PartKind.Text, text, kind, null));
        }

        /// <summary>굵은 본문 글자(예: 수).</summary>
        public GridRowBand Strong(string text)
        {
            return this.Add(new Part(PartKind.Strong, text, SemanticKind.None, null));
        }

        /// <summary>흐린 보조 글자(예: 단위 · 설명).</summary>
        public GridRowBand Note(string text)
        {
            return this.Add(new Part(PartKind.Note, text, SemanticKind.None, null));
        }

        /// <summary>의미색 알약(예: 실패 수는 <see cref="SemanticKind.Error"/>). 글자가 비면 놓지 않는다.</summary>
        public GridRowBand Tag(string text, SemanticKind kind)
        {
            return this.Add(new Part(PartKind.Tag, text, kind, null));
        }

        /// <summary>상태 막대 — 칸마다 짧은 칸 하나(완료 회색 · 현재 강조색 · 실패 빨강 · 대기 옅은 칸).</summary>
        public GridRowBand Steps(params ModernStepState[] states)
        {
            return this.Add(new Part(PartKind.Steps, string.Empty, SemanticKind.None, states ?? new ModernStepState[0]));
        }

        /// <summary>
        /// 상태 네모 줄(2026-12-04) — 묶음에 든 줄마다 작은 네모 하나를 상태 색으로 놓는다(<see cref="GridBandMark"/>).
        /// <see cref="Steps"/> 보다 상태가 많다 — 대기 · 오래 머묾 · 결과 없음 · 폐기를 따로 보인다.
        /// </summary>
        public GridRowBand Marks(params GridBandMark[] marks)
        {
            Part part = new Part(PartKind.Marks, string.Empty, SemanticKind.None, null);
            part.Marks = marks ?? new GridBandMark[0];
            return this.Add(part);
        }

        /// <summary>여기부터의 내용을 띠의 오른쪽 끝에 붙인다.</summary>
        public GridRowBand Spacer()
        {
            return this.Add(new Part(PartKind.Spacer, string.Empty, SemanticKind.None, null));
        }

        // 줄 값의 글자 — 칸 필터의 값 키와 같은 규칙(원래 값의 ToString(), 빈 값 · DBNull 은 빈 글자)이다.
        internal static string KeyText(object value)
        {
            return value == null || value == DBNull.Value ? string.Empty : value.ToString();
        }

        // 상태 막대(Steps)의 상태를 네모 상태로 옮긴다 — 목록 모양의 띠가 Steps 도 네모 줄로 그린다.
        internal static GridBandMark MarkOf(ModernStepState state)
        {
            return state == ModernStepState.Completed ? GridBandMark.Done
                    : state == ModernStepState.Current ? GridBandMark.Running
                    : state == ModernStepState.Failed ? GridBandMark.Failed
                    : GridBandMark.NotStarted;
        }

        private GridRowBand Add(Part part)
        {
            this.parts.Add(part);
            return this;
        }

        internal enum PartKind
        {
            Title,
            Text,
            Strong,
            Note,
            Tag,
            Steps,
            Marks,
            Spacer
        }

        internal sealed class Part
        {
            internal Part(PartKind kind, string text, SemanticKind semantic, ModernStepState[] states)
            {
                this.Kind = kind;
                this.Text = text ?? string.Empty;
                this.Semantic = semantic;
                this.States = states ?? new ModernStepState[0];
                this.Marks = new GridBandMark[0];
            }

            internal PartKind Kind { get; private set; }

            internal string Text { get; private set; }

            internal SemanticKind Semantic { get; private set; }

            internal ModernStepState[] States { get; private set; }

            internal GridBandMark[] Marks { get; set; }
        }
    }
}
