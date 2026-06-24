using System;
using System.Collections.Generic;
using LegacyTaskApp.Domain.Services;
using Xunit;

namespace LegacyTaskApp.Tests
{
    /// <summary>
    /// Property-based tests for DateHelper using xUnit [Theory] + [MemberData].
    ///
    /// Validates: Requirements 13.2
    /// </summary>
    public class DateHelperTests
    {
        // ─────────────────────────────────────────────────────────────────────
        // Property 7: DateHelper.IsOverdue is consistent with past/future
        //   For any date in the past: IsOverdue returns true
        //   For null or any future date: IsOverdue returns false
        // Validates: Requirements 13.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> PastDateData()
        {
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddSeconds(-1) };        // 1 second ago
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddMinutes(-1) };        // 1 minute ago
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(-1) };          // 1 hour ago
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(-1) };           // yesterday
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(-7) };           // last week
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddYears(-1) };          // last year
            yield return new object[] { (DateTime?)new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc) }; // year 2000
        }

        [Theory]
        [MemberData(nameof(PastDateData))]
        public void IsOverdue_WithPastDate_ReturnsTrue(DateTime? dueDate)
        {
            // Property 7a: ∀ dueDate where dueDate < UtcNow → IsOverdue returns true
            var result = DateHelper.IsOverdue(dueDate);
            Assert.True(result, $"Expected IsOverdue to return true for past date: {dueDate?.ToString("O")}");
        }

        public static IEnumerable<object[]> NullOrFutureDateData()
        {
            yield return new object[] { null };                                              // null → not overdue
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddSeconds(5) };         // 5 seconds from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddMinutes(1) };         // 1 minute from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(1) };           // 1 hour from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(1) };            // tomorrow
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(30) };           // 30 days from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddYears(1) };           // next year
        }

        [Theory]
        [MemberData(nameof(NullOrFutureDateData))]
        public void IsOverdue_WithNullOrFutureDate_ReturnsFalse(DateTime? dueDate)
        {
            // Property 7b: ∀ dueDate where dueDate == null || dueDate >= UtcNow → IsOverdue returns false
            var result = DateHelper.IsOverdue(dueDate);
            Assert.False(result, $"Expected IsOverdue to return false for date: {dueDate?.ToString("O") ?? "null"}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 8: DateHelper.IsDueSoon window boundary
        //   For date within the next 3 days: IsDueSoon returns true
        //   For null, past dates, or dates beyond 3 days: IsDueSoon returns false
        // Validates: Requirements 13.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> DueSoonDateData()
        {
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddSeconds(5) };         // just now — within window
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(1) };           // 1 hour from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(12) };          // half a day from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(1) };            // 1 day from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(2) };            // 2 days from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(2).AddHours(23) }; // just under 3 days
        }

        [Theory]
        [MemberData(nameof(DueSoonDateData))]
        public void IsDueSoon_WithDateWithinThreeDays_ReturnsTrue(DateTime? dueDate)
        {
            // Property 8a: ∀ dueDate where UtcNow ≤ dueDate ≤ UtcNow+3d → IsDueSoon returns true
            var result = DateHelper.IsDueSoon(dueDate);
            Assert.True(result, $"Expected IsDueSoon to return true for date: {dueDate?.ToString("O")}");
        }

        public static IEnumerable<object[]> NotDueSoonDateData()
        {
            yield return new object[] { null };                                              // null → not due soon
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddSeconds(-1) };        // 1 second ago — overdue, not due soon
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(-1) };          // 1 hour ago
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(-1) };           // yesterday
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(3).AddMinutes(5) };  // just beyond 3 days
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(4) };            // 4 days from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(30) };           // 30 days from now
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddYears(1) };           // far future
        }

        [Theory]
        [MemberData(nameof(NotDueSoonDateData))]
        public void IsDueSoon_WithNullPastOrBeyondThreeDays_ReturnsFalse(DateTime? dueDate)
        {
            // Property 8b: ∀ dueDate where null || dueDate < UtcNow || dueDate > UtcNow+3d → IsDueSoon returns false
            var result = DateHelper.IsDueSoon(dueDate);
            Assert.False(result, $"Expected IsDueSoon to return false for date: {dueDate?.ToString("O") ?? "null"}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Named [Fact] tests covering specific, named scenarios
        // ─────────────────────────────────────────────────────────────────────

        [Fact]
        public void IsOverdue_WithNullDueDate_ReturnsFalse()
        {
            // A task with no due date is never considered overdue
            Assert.False(DateHelper.IsOverdue(null));
        }

        [Fact]
        public void IsOverdue_WithYesterdayDate_ReturnsTrue()
        {
            var yesterday = DateTime.UtcNow.AddDays(-1);
            Assert.True(DateHelper.IsOverdue(yesterday));
        }

        [Fact]
        public void IsDueSoon_WithNullDueDate_ReturnsFalse()
        {
            // A task with no due date is never considered due soon
            Assert.False(DateHelper.IsDueSoon(null));
        }

        [Fact]
        public void IsDueSoon_WithDateExactlyAtWindowBoundary_ReturnsTrue()
        {
            // A date exactly 3 days from now (minus a small buffer) should be within the window
            var almostThreeDays = DateTime.UtcNow.AddDays(3).AddSeconds(-5);
            Assert.True(DateHelper.IsDueSoon(almostThreeDays));
        }

        [Fact]
        public void IsDueSoon_WithOverdueDate_ReturnsFalse()
        {
            // Past dates are overdue, not due soon — the two states are mutually exclusive
            var overdue = DateTime.UtcNow.AddDays(-1);
            Assert.False(DateHelper.IsDueSoon(overdue));
        }

        [Fact]
        public void IsOverdue_AndIsDueSoon_AreMutuallyExclusive()
        {
            // For any non-null date, IsOverdue and IsDueSoon cannot both be true simultaneously
            var dates = new[]
            {
                DateTime.UtcNow.AddDays(-2),   // past
                DateTime.UtcNow.AddDays(1),    // near future
                DateTime.UtcNow.AddDays(10),   // far future
            };

            foreach (var date in dates)
            {
                var overdue = DateHelper.IsOverdue(date);
                var dueSoon = DateHelper.IsDueSoon(date);
                Assert.False(overdue && dueSoon,
                    $"IsOverdue and IsDueSoon should not both be true for date: {date:O}");
            }
        }
    }
}
