using System;
using System.Collections.Generic;
using Modern.Lab.Controls.Wpf.Display;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 줄 펼침의 내용 하나(2026-12-02) — 그리드의 <c>RowDetails</c> 에 넣으면, 행 키(<c>RowKeyMember</c>)가 같은 줄을 눌렀을 때 그 줄
    /// 바로 아래에 펼쳐진다. 내용은 가지 트리다: 머리(<see cref="Header"/>) · 열 머리(<see cref="Column"/>) · 묶음(<see cref="Group"/>) ·
    /// 카드(<see cref="Card"/>)를 적은 순서대로 쌓는다. **표시 전용이고 데이터와 무관하다** — 글자와 상태는 화면이 정해 넣고, 그리드는
    /// 배치 · 테두리 · 연결선 · 토큰 색만 정한다.
    /// 키 값은 행 키 칸의 순서대로 적고, 값마다 글자(<c>ToString()</c>, 빈 값은 빈 글자)로 줄과 맞춘다 — 값의 개수가 행 키 칸 수와
    /// 다르면 어느 줄과도 맞지 않는다.
    /// </summary>
    public sealed class GridRowDetail
    {
        internal const string KeySeparator = "\u001F";

        private readonly string key;
        private readonly List<GridCellParts> columns = new List<GridCellParts>();
        private readonly List<DetailGroup> groups = new List<DetailGroup>();
        private GridCellParts headerLeft;
        private GridCellParts headerRight;

        /// <summary>행 키 칸의 값으로 펼침 내용을 만든다(칸 순서대로).</summary>
        public GridRowDetail(params object[] keyValues)
        {
            object[] values = keyValues ?? new object[0];
            string[] texts = new string[values.Length];

            for (int index = 0; index < values.Length; index++)
            {
                texts[index] = KeyText(values[index]);
            }

            this.key = string.Join(KeySeparator, texts);
        }

        /// <summary>펼침 맨 위 한 줄 — 왼쪽 글자와, 보이는 폭의 오른쪽 끝에 붙는 글자(둘 다 비워도 된다).</summary>
        public GridRowDetail Header(GridCellParts left, GridCellParts right)
        {
            this.headerLeft = left;
            this.headerRight = right;
            return this;
        }

        /// <summary>
        /// 열 머리 하나 — 적은 순서대로 열 0, 1, 2 … 가 된다. 열 0 은 묶음 이름 칸이고, 카드는 열 1 부터 놓인다.
        /// </summary>
        public GridRowDetail Column(GridCellParts header)
        {
            this.columns.Add(header ?? new GridCellParts());
            return this;
        }

        /// <summary>묶음 하나를 시작한다 — 이름은 열 0 에 그 묶음 높이로 서고, 묶음 사이에는 옅은 가로줄이 선다.</summary>
        public GridRowDetail Group(GridCellParts label)
        {
            this.groups.Add(new DetailGroup(label ?? new GridCellParts()));
            return this;
        }

        /// <summary>
        /// 카드 하나 — 열(1 부터)과 테두리 모양, 내용을 적는다. 부모는 같은 묶음에서 바로 앞에 적은 한 열 앞 카드이고, 그 사이를
        /// 선으로 잇는다(부모가 없으면 선이 없다). 테두리는 <c>Failed</c> 면 빨간 테두리, <c>Pending</c> 이면 점선 테두리이고 그 카드로
        /// 들어가는 선의 마지막 가로 토막도 점선이다. 그 밖은 보통 테두리다. 선 색은 상태와 무관하게 늘 같다.
        /// </summary>
        public GridRowDetail Card(int column, ModernStepState frame, GridCellParts content)
        {
            if (this.groups.Count == 0)
            {
                this.groups.Add(new DetailGroup(new GridCellParts()));
            }

            DetailGroup group = this.groups[this.groups.Count - 1];
            int place = Math.Max(1, column);
            DetailCard parent = null;

            for (int index = group.Cards.Count - 1; index >= 0; index--)
            {
                if (group.Cards[index].Column == place - 1)
                {
                    parent = group.Cards[index];
                    break;
                }
            }

            DetailCard card = new DetailCard(place, frame, content ?? new GridCellParts(), parent);

            if (parent != null)
            {
                parent.Children.Add(card);
            }

            group.Cards.Add(card);
            return this;
        }

        internal string Key
        {
            get { return this.key; }
        }

        internal GridCellParts HeaderLeft
        {
            get { return this.headerLeft; }
        }

        internal GridCellParts HeaderRight
        {
            get { return this.headerRight; }
        }

        internal IList<GridCellParts> Columns
        {
            get { return this.columns; }
        }

        internal IList<DetailGroup> Groups
        {
            get { return this.groups; }
        }

        internal static string KeyText(object value)
        {
            return value == null || value == DBNull.Value ? string.Empty : value.ToString();
        }

        internal sealed class DetailGroup
        {
            internal DetailGroup(GridCellParts label)
            {
                this.Label = label;
                this.Cards = new List<DetailCard>();
            }

            internal GridCellParts Label { get; private set; }

            internal List<DetailCard> Cards { get; private set; }
        }

        internal sealed class DetailCard
        {
            internal DetailCard(int column, ModernStepState frame, GridCellParts content, DetailCard parent)
            {
                this.Column = column;
                this.Frame = frame;
                this.Content = content;
                this.Parent = parent;
                this.Children = new List<DetailCard>();
            }

            internal int Column { get; private set; }

            internal ModernStepState Frame { get; private set; }

            internal GridCellParts Content { get; private set; }

            internal DetailCard Parent { get; private set; }

            internal List<DetailCard> Children { get; private set; }
        }
    }
}
