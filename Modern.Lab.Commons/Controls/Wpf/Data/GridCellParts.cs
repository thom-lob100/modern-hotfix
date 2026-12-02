using System;
using System.Collections.Generic;
using System.Text;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Theming;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 조각 칸(<see cref="GridColumnKind.Parts"/>)의 값 · 줄 펼침 계보(<see cref="GridRowDetail"/>)의 글자 묶음(2026-12-02) — 알약 ·
    /// 상태 표식 · 굵은 글자 · 글자 · 흐린 글자 · 막대를 적은 순서대로 한 줄에 놓고, <see cref="NewLine"/> 에서 다음 줄로 내린다.
    /// **표시 전용이다** — 글자 · 색 · 크기는 그리드가 테마 토큰으로 정하고, 업무 뜻(무엇이 실패인지 등)은 값을 만든 화면이 정한다.
    /// 복사 · 찾기는 <see cref="ToString"/> 의 한 줄 글자를 쓴다 — 줄 바꿈 자리는 " · " 로 잇고, 표식 · 막대는 글자가 없다.
    /// </summary>
    public sealed class GridCellParts
    {
        internal const string LineJoint = " · ";

        private readonly List<Part> parts = new List<Part>();

        /// <summary>둥근 알약 — 의미색(<see cref="SemanticKind"/>)의 바탕과 글자색으로 그린다.</summary>
        public GridCellParts Tag(string text, SemanticKind kind)
        {
            return this.Add(new Part(PartKind.Tag, text, kind, ModernStepState.Pending, 0d));
        }

        /// <summary>
        /// 상태 표식 — <c>Completed</c> 는 ✓, <c>Failed</c> 는 빨간 ✕, <c>Current</c> 는 강조색으로 채운 점, <c>Pending</c> 은 흐린 빈 원이다.
        /// 글자가 없어 복사 · 찾기에는 나가지 않는다 — 같은 뜻을 글자로도 적는다.
        /// </summary>
        public GridCellParts Mark(ModernStepState state)
        {
            return this.Add(new Part(PartKind.Mark, string.Empty, SemanticKind.None, state, 0d));
        }

        /// <summary>굵은 글자.</summary>
        public GridCellParts Strong(string text)
        {
            return this.Add(new Part(PartKind.Strong, text, SemanticKind.None, ModernStepState.Pending, 0d));
        }

        /// <summary>보통 글자.</summary>
        public GridCellParts Text(string text)
        {
            return this.Add(new Part(PartKind.Text, text, SemanticKind.None, ModernStepState.Pending, 0d));
        }

        /// <summary>의미색 글자 — 의미색의 글자색으로 칠한다(<c>None</c> 이면 보통 글자).</summary>
        public GridCellParts Text(string text, SemanticKind kind)
        {
            return this.Add(new Part(PartKind.Text, text, kind, ModernStepState.Pending, 0d));
        }

        /// <summary>흐린 글자.</summary>
        public GridCellParts Note(string text)
        {
            return this.Add(new Part(PartKind.Note, text, SemanticKind.None, ModernStepState.Pending, 0d));
        }

        /// <summary>가로 막대 — 0~1 의 비율만큼 채운 회색 막대(범위 밖 값은 0 · 1 로 자른다). 글자가 없다.</summary>
        public GridCellParts Bar(double value)
        {
            double ratio = double.IsNaN(value) ? 0d : Math.Max(0d, Math.Min(1d, value));
            return this.Add(new Part(PartKind.Bar, string.Empty, SemanticKind.None, ModernStepState.Pending, ratio));
        }

        /// <summary>다음 줄로 내린다 — 줄이 둘 이상인 칸을 둔 그리드는 줄 높이가 내용에 맞춰 늘어난다.</summary>
        public GridCellParts NewLine()
        {
            return this.Add(new Part(PartKind.NewLine, string.Empty, SemanticKind.None, ModernStepState.Pending, 0d));
        }

        /// <summary>
        /// 복사 · 찾기용 한 줄 글자 — 글자가 있는 조각만 적은 순서대로 공백 하나로 잇고, 줄 바꿈 자리는 " · " 로 잇는다(빈 줄은 건너뛴다).
        /// 글자 안의 탭 · 줄바꿈 같은 제어 문자는 공백으로 바꾼다 — 행 복사가 탭과 줄바꿈으로 칸과 행을 나누기 때문이다.
        /// </summary>
        public override string ToString()
        {
            StringBuilder text = new StringBuilder();

            foreach (IList<Part> line in this.Lines())
            {
                StringBuilder lineText = new StringBuilder();

                foreach (Part part in line)
                {
                    if (string.IsNullOrEmpty(part.Text))
                    {
                        continue;
                    }

                    if (lineText.Length > 0)
                    {
                        lineText.Append(' ');
                    }

                    lineText.Append(Plain(part.Text));
                }

                if (lineText.Length == 0)
                {
                    continue;
                }

                if (text.Length > 0)
                {
                    text.Append(LineJoint);
                }

                text.Append(lineText);
            }

            return text.ToString();
        }

        internal bool IsEmpty
        {
            get { return this.parts.Count == 0; }
        }

        /// <summary>줄마다 그 줄의 조각 — 배치 · 폭 측정이 쓴다. 줄 바꿈 조각 자체는 들어가지 않는다.</summary>
        internal IList<IList<Part>> Lines()
        {
            List<IList<Part>> lines = new List<IList<Part>>();
            List<Part> current = new List<Part>();

            foreach (Part part in this.parts)
            {
                if (part.Kind == PartKind.NewLine)
                {
                    lines.Add(current);
                    current = new List<Part>();
                    continue;
                }

                current.Add(part);
            }

            lines.Add(current);
            return lines;
        }

        private static string Plain(string text)
        {
            StringBuilder plain = new StringBuilder(text.Length);

            foreach (char letter in text)
            {
                plain.Append(char.IsControl(letter) ? ' ' : letter);
            }

            return plain.ToString();
        }

        private GridCellParts Add(Part part)
        {
            this.parts.Add(part);
            return this;
        }

        internal enum PartKind
        {
            Tag,
            Mark,
            Strong,
            Text,
            Note,
            Bar,
            NewLine
        }

        internal sealed class Part
        {
            internal Part(PartKind kind, string text, SemanticKind semantic, ModernStepState state, double ratio)
            {
                this.Kind = kind;
                this.Text = text ?? string.Empty;
                this.Semantic = semantic;
                this.State = state;
                this.Ratio = ratio;
            }

            internal PartKind Kind { get; private set; }

            internal string Text { get; private set; }

            internal SemanticKind Semantic { get; private set; }

            internal ModernStepState State { get; private set; }

            internal double Ratio { get; private set; }
        }
    }
}
