// ============================================================================
// LastSessionEndPolicy.cs
// 프로필 「마지막 접속」 값의 규칙 모음 — 시각을 글자로 바꾸고, 비교하고, 화면용으로 바꾼다.
// (2026-12-23 신설 — 값을 저장하는 코드가 없어 항상 「-」로 나오던 버그 수정)
//
// [초급자용 설명 — UTC 와 현지 시각]
//   저장은 항상 UTC(세계 공통 시각)로 하고, 화면에 보여 줄 때만 폰의 현지 시각으로 바꾼다.
//   현지 시각으로 저장하면 다른 시간대에서 열었을 때 어긋나고, 앞뒤 비교도 틀릴 수 있다.
//
// 저장소(PlayerPrefs · Cloud Save)는 여기서 다루지 않는다 → LastSessionEndService · PlayerProfileService.
// Application 레이어 — 순수 C#.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hexiege.Application
{
    /// <summary>「마지막 접속」 시각의 형식 · 비교 규칙(판정만 하는 함수 모음).</summary>
    public static class LastSessionEndPolicy
    {
        /// <summary>한 기기에 시각을 남겨 두는 계정 수의 상한. 넘으면 가장 오래된 것부터 지운다.</summary>
        public const int MaxAccounts = 8;

        /// <summary>
        /// 기기에 적힌 시각이 지금 시계보다 이만큼 넘게 뒤(미래)면 믿지 않는다.
        /// 시계를 잘못 맞춰 둔 동안 적힌 값이다. 짧은 시계 보정은 허용하려고 여유를 둔다.
        /// </summary>
        private static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(10);

        /// <summary>
        /// 저장용 글자로 바꾼다. 예: "2026-12-23 10:30:00Z" (끝의 Z 는 UTC 라는 뜻).
        ///
        /// 가운데에 「T」가 아니라 빈칸을 쓰는 이유: JSON 라이브러리(Newtonsoft)는 "…T…" 꼴의 글자를
        /// 저절로 날짜로 바꿔 읽을 수 있어, 서버에서 받은 값의 모양이 달라질 수 있다. 빈칸이면 글자 그대로 남는다.
        /// </summary>
        /// <param name="utc">UTC 시각. 초 아래는 버려진다.</param>
        public static string Format(DateTime utc) => utc.ToString("u", CultureInfo.InvariantCulture);

        /// <summary>저장된 글자를 UTC 시각으로 되돌린다. 비었거나 날짜가 아니면 false.</summary>
        /// <param name="text">저장된 글자. 시간대 표시가 없으면 UTC 로 본다.</param>
        /// <param name="utc">되돌린 UTC 시각.</param>
        public static bool TryParse(string text, out DateTime utc)
        {
            return DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc);
        }

        /// <summary>
        /// 화면에 보여 줄 글자(폰의 현지 시각, "yyyy-MM-dd HH:mm"). 값이 없거나 날짜가 아니면 "-".
        /// 로비 프로필과 경기 중 프로필이 같은 결과를 내도록 이 함수 하나를 함께 쓴다.
        /// </summary>
        /// <param name="text">PlayerProfileData.LastSessionEndAt.</param>
        public static string ToDisplayText(string text)
        {
            return TryParse(text, out DateTime utc)
                ? utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "-";
        }

        /// <summary>기기에 적힌 시각이 지금보다 너무 뒤(미래)라서 믿을 수 없으면 true.</summary>
        /// <param name="endUtc">기기에 적힌 시각.</param>
        /// <param name="nowUtc">지금 시각.</param>
        public static bool IsInFuture(DateTime endUtc, DateTime nowUtc) => endUtc > nowUtc + FutureTolerance;

        /// <summary>
        /// 기기 기록에 이 계정의 시각을 적는다. 이미 더 늦은 시각이 있으면(시계가 뒤로 감) 바꾸지 않는다.
        /// 계정 수가 상한을 넘으면 가장 오래된 다른 계정부터 지운다.
        /// </summary>
        /// <param name="records">계정 표시 → 시각.</param>
        /// <param name="ownerKey">계정 표시(해시).</param>
        /// <param name="endUtc">적을 시각.</param>
        /// <returns>적었으면 true.</returns>
        public static bool TryRecord(Dictionary<string, DateTime> records, string ownerKey, DateTime endUtc)
        {
            if (records.TryGetValue(ownerKey, out DateTime existing) && existing >= endUtc) return false;
            records[ownerKey] = endUtc;

            while (records.Count > MaxAccounts)
            {
                string oldest = null;
                foreach (KeyValuePair<string, DateTime> pair in records)
                {
                    if (pair.Key == ownerKey) continue;
                    if (oldest == null || pair.Value < records[oldest]) oldest = pair.Key;
                }
                records.Remove(oldest);
            }
            return true;
        }

        /// <summary>기기 기록을 저장용 글자로 만든다. 한 줄에 한 계정, "계정표시|시각".</summary>
        public static string Encode(Dictionary<string, DateTime> records)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, DateTime> pair in records)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(pair.Key).Append('|').Append(Format(pair.Value));
            }
            return sb.ToString();
        }

        /// <summary>저장된 글자를 기기 기록으로 되돌린다. 깨진 줄은 건너뛴다.</summary>
        public static Dictionary<string, DateTime> Decode(string encoded)
        {
            var records = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(encoded)) return records;
            foreach (string line in encoded.Split('\n'))
            {
                string[] parts = line.Split('|');
                if (parts.Length != 2 || parts[0].Length == 0) continue;
                if (TryParse(parts[1], out DateTime utc)) records[parts[0]] = utc;
            }
            return records;
        }
    }
}
