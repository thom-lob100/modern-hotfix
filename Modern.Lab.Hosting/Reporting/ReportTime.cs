using System;
using System.Data;
using System.Globalization;

namespace Modern.Lab.Hosting.Reporting
{
    /// <summary>
    /// 응답 칸의 일시 읽기 — 리포트 틀과 리포트 화면(Request Flow · Lab Front)이 같이 쓰는 한 곳이다(2026-12-07).
    /// 서버가 일시를 날짜 형식으로 주든 글자로 주든 같은 값으로 읽는다. 글자의 모양은 여기 한 곳에서만 정한다 —
    /// 화면마다 따로 읽으면 한쪽은 보이고 한쪽은 비는 일이 생긴다.
    /// </summary>
    public static class ReportTime
    {
        // 글자로 온 일시의 모양 — 숫자만 이어진 꼴(초 아래 자리가 붙어도 된다)과 구분 글자가 있는 꼴이다.
        // 여기에 없는 모양은 불변 문화권, PC 의 문화권, 한국어(오전 · 오후) 순으로 한 번 더 읽어 본다.
        // PC 의 문화권을 넣은 것은 그리드의 표시 서식 변환(GridAutoFitMeasurer.CoerceForFormat)이 그렇게 읽기 때문이다 —
        // 리포트 표에는 보이는 일시가 여기서는 안 읽히면 화면마다 보이고 안 보이고가 갈린다. 불변 문화권을 먼저 두어
        // 표준 꼴(`2026-12-03 09:00:00`)은 PC 가 달라도 같은 날짜가 된다.
        private static readonly string[] Shapes =
        {
            "yyyyMMddHHmmss.FFFFFFF", "yyyyMMddHHmmssfff", "yyyyMMddHHmm", "yyyyMMdd", "yyyyMMdd HHmmss.FFFFFFF",
            "yyyy-MM-dd HH:mm:ss.FFFFFFF", "yyyy/MM/dd HH:mm:ss.FFFFFFF", "yyyy.MM.dd HH:mm:ss.FFFFFFF"
        };

        private static readonly CultureInfo Korean = CultureInfo.GetCultureInfo("ko-KR");

        /// <summary>값 하나를 일시로 읽는다 — 날짜 형식이면 그 값이고, 글자면 읽히는 모양일 때만 참이다. 빈 값은 거짓이다.</summary>
        /// <param name="value">응답 칸의 값.</param>
        /// <param name="time">읽은 일시.</param>
        /// <returns>일시로 읽혔으면 참.</returns>
        public static bool TryRead(object value, out DateTime time)
        {
            time = default(DateTime);

            if (value == null || value == DBNull.Value)
            {
                return false;
            }

            if (value is DateTime)
            {
                time = (DateTime)value;
                return true;
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture).Trim();

            if (text.Length == 0)
            {
                return false;
            }

            return DateTime.TryParseExact(text, Shapes, CultureInfo.InvariantCulture, DateTimeStyles.None, out time)
                    || DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out time)
                    || DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out time)
                    || DateTime.TryParse(text, Korean, DateTimeStyles.None, out time);
        }

        /// <summary>그 줄 그 칸의 일시 — 칸이 없거나 비었거나 일시로 읽히지 않으면 없음이다.</summary>
        /// <param name="row">응답의 한 줄.</param>
        /// <param name="column">칸 이름.</param>
        /// <returns>읽은 일시 또는 없음.</returns>
        public static DateTime? Read(DataRow row, string column)
        {
            DateTime time;

            if (row == null || string.IsNullOrEmpty(column) || !row.Table.Columns.Contains(column))
            {
                return null;
            }

            return TryRead(row[column], out time) ? time : (DateTime?)null;
        }

        /// <summary>그 줄 그 칸에 값은 있는데 일시로 읽히지 않는지 — 화면이 조용히 비우지 않고 알릴 때 쓴다.</summary>
        /// <param name="row">응답의 한 줄.</param>
        /// <param name="column">칸 이름.</param>
        /// <returns>값이 있고 읽히지 않으면 참.</returns>
        public static bool IsUnread(DataRow row, string column)
        {
            DateTime time;

            if (row == null || string.IsNullOrEmpty(column) || !row.Table.Columns.Contains(column))
            {
                return false;
            }

            object value = row[column];

            if (value == null || value == DBNull.Value || Convert.ToString(value, CultureInfo.InvariantCulture).Trim().Length == 0)
            {
                return false;
            }

            return !TryRead(value, out time);
        }
    }
}
