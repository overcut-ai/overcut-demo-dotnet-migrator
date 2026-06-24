using System;
using System.Collections.Generic;
using LegacyTaskApp.Domain.Services;
using Xunit;

namespace LegacyTaskApp.Tests
{
    /// <summary>
    /// Property-based tests for TaskValidator using xUnit [Theory] + [MemberData].
    ///
    /// Validates: Requirements 13.1, 22.2
    /// </summary>
    public class TaskValidatorTests
    {
        // ─────────────────────────────────────────────────────────────────────
        // Property 1: ValidateTitle accepts any valid title
        //   (non-empty, length ≤ 200)
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> ValidTitleData()
        {
            yield return new object[] { "A" };                              // minimum length
            yield return new object[] { "Hello, World!" };                  // typical title
            yield return new object[] { new string('x', 200) };             // exactly 200 chars
            yield return new object[] { "Task with numbers 123" };          // alphanumeric
            yield return new object[] { "Título con acentos" };             // unicode chars
            yield return new object[] { "  leading and trailing spaces  " }; // surrounding spaces (non-whitespace content)
            yield return new object[] { new string('z', 100) };             // mid-length
        }

        [Theory]
        [MemberData(nameof(ValidTitleData))]
        public void ValidateTitle_WithValidTitle_ReturnsTrue(string title)
        {
            // Property 1: ∀ title where !IsNullOrWhiteSpace(title) && title.Length ≤ 200 → true
            var result = TaskValidator.ValidateTitle(title);
            Assert.True(result, $"Expected ValidateTitle to return true for title of length {title?.Length}: '{title}'");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 2: ValidateTitle rejects invalid titles
        //   (null, empty, whitespace-only, length > 200)
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> InvalidTitleData()
        {
            yield return new object[] { null };                             // null
            yield return new object[] { "" };                               // empty string
            yield return new object[] { " " };                              // single space
            yield return new object[] { "\t" };                             // tab only
            yield return new object[] { "   " };                            // multiple spaces
            yield return new object[] { new string('x', 201) };            // 201 chars — one over limit
            yield return new object[] { new string('y', 500) };            // far over limit
        }

        [Theory]
        [MemberData(nameof(InvalidTitleData))]
        public void ValidateTitle_WithInvalidTitle_ReturnsFalse(string title)
        {
            // Property 2: ∀ title where IsNullOrWhiteSpace(title) || title.Length > 200 → false
            var result = TaskValidator.ValidateTitle(title);
            Assert.False(result, $"Expected ValidateTitle to return false for title: '{title}'");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 3: ValidateDueDate accepts null and future dates
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> ValidDueDateData()
        {
            yield return new object[] { null };                                              // no due date → always valid
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddSeconds(5) };         // just in the future (with small buffer)
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddMinutes(1) };         // 1 minute ahead
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(1) };           // 1 hour ahead
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(1) };            // tomorrow
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddYears(1) };           // far future
        }

        [Theory]
        [MemberData(nameof(ValidDueDateData))]
        public void ValidateDueDate_WithNullOrFutureDate_ReturnsTrue(DateTime? dueDate)
        {
            // Property 3: ∀ dueDate where dueDate == null || dueDate > UtcNow-1min → true
            var result = TaskValidator.ValidateDueDate(dueDate);
            Assert.True(result, $"Expected ValidateDueDate to return true for date: {dueDate?.ToString("O") ?? "null"}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 4: ValidateDueDate rejects past dates
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> PastDueDateData()
        {
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddMinutes(-2) };        // 2 minutes ago (past the -1min buffer)
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddHours(-1) };          // 1 hour ago
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddDays(-1) };           // yesterday
            yield return new object[] { (DateTime?)DateTime.UtcNow.AddYears(-1) };          // last year
            yield return new object[] { (DateTime?)new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc) }; // year 2000
        }

        [Theory]
        [MemberData(nameof(PastDueDateData))]
        public void ValidateDueDate_WithPastDate_ReturnsFalse(DateTime? dueDate)
        {
            // Property 4: ∀ dueDate where dueDate < UtcNow-1min → false
            var result = TaskValidator.ValidateDueDate(dueDate);
            Assert.False(result, $"Expected ValidateDueDate to return false for past date: {dueDate?.ToString("O")}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 5: ValidatePriority accepts only valid enum values (0, 1, 2)
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> ValidPriorityData()
        {
            yield return new object[] { 0 };   // Low
            yield return new object[] { 1 };   // Medium
            yield return new object[] { 2 };   // High
        }

        [Theory]
        [MemberData(nameof(ValidPriorityData))]
        public void ValidatePriority_WithDefinedEnumValue_ReturnsTrue(int priority)
        {
            // Property 5a: ∀ priority ∈ {0,1,2} → true
            var result = TaskValidator.ValidatePriority(priority);
            Assert.True(result, $"Expected ValidatePriority to return true for value {priority}");
        }

        public static IEnumerable<object[]> InvalidPriorityData()
        {
            yield return new object[] { -1 };
            yield return new object[] { 3 };
            yield return new object[] { 100 };
            yield return new object[] { int.MinValue };
            yield return new object[] { int.MaxValue };
        }

        [Theory]
        [MemberData(nameof(InvalidPriorityData))]
        public void ValidatePriority_WithUndefinedEnumValue_ReturnsFalse(int priority)
        {
            // Property 5b: ∀ priority ∉ {0,1,2} → false
            var result = TaskValidator.ValidatePriority(priority);
            Assert.False(result, $"Expected ValidatePriority to return false for value {priority}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Property 6: ValidateDescription length invariant
        //   length ≤ 2000 → true, length > 2000 → false
        // Validates: Requirements 13.1, 22.2
        // ─────────────────────────────────────────────────────────────────────

        public static IEnumerable<object[]> ValidDescriptionData()
        {
            yield return new object[] { null };                              // null is always valid
            yield return new object[] { "" };                               // empty string
            yield return new object[] { "Short description." };             // typical
            yield return new object[] { new string('a', 1000) };           // mid-length
            yield return new object[] { new string('a', 2000) };           // exactly at limit
        }

        [Theory]
        [MemberData(nameof(ValidDescriptionData))]
        public void ValidateDescription_WithLengthAtOrBelowLimit_ReturnsTrue(string description)
        {
            // Property 6a: ∀ description where description == null || description.Length ≤ 2000 → true
            var result = TaskValidator.ValidateDescription(description);
            Assert.True(result, $"Expected ValidateDescription to return true for description of length {description?.Length ?? 0}");
        }

        public static IEnumerable<object[]> InvalidDescriptionData()
        {
            yield return new object[] { new string('a', 2001) };           // one over limit
            yield return new object[] { new string('b', 5000) };           // well over limit
            yield return new object[] { new string('c', 10000) };          // far over limit
        }

        [Theory]
        [MemberData(nameof(InvalidDescriptionData))]
        public void ValidateDescription_WithLengthAboveLimit_ReturnsFalse(string description)
        {
            // Property 6b: ∀ description where description.Length > 2000 → false
            var result = TaskValidator.ValidateDescription(description);
            Assert.False(result, $"Expected ValidateDescription to return false for description of length {description.Length}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Named [Fact] tests covering specific, named scenarios
        // ─────────────────────────────────────────────────────────────────────

        [Fact]
        public void ValidateTitle_WithExactly200CharTitle_ReturnsTrue()
        {
            var title = new string('a', 200);
            Assert.True(TaskValidator.ValidateTitle(title));
        }

        [Fact]
        public void ValidateTitle_WithExactly201CharTitle_ReturnsFalse()
        {
            var title = new string('a', 201);
            Assert.False(TaskValidator.ValidateTitle(title));
        }

        [Fact]
        public void ValidateDueDate_WithNullDueDate_ReturnsTrue()
        {
            Assert.True(TaskValidator.ValidateDueDate(null));
        }

        [Fact]
        public void ValidatePriority_WithAllThreeDefinedValues_AllReturnTrue()
        {
            Assert.True(TaskValidator.ValidatePriority(0));   // Low
            Assert.True(TaskValidator.ValidatePriority(1));   // Medium
            Assert.True(TaskValidator.ValidatePriority(2));   // High
        }

        [Fact]
        public void ValidateDescription_WithExactly2000CharDescription_ReturnsTrue()
        {
            var description = new string('x', 2000);
            Assert.True(TaskValidator.ValidateDescription(description));
        }

        [Fact]
        public void ValidateDescription_WithExactly2001CharDescription_ReturnsFalse()
        {
            var description = new string('x', 2001);
            Assert.False(TaskValidator.ValidateDescription(description));
        }

        [Fact]
        public void ValidateTitle_WithWhitespaceOnlyTitle_ReturnsFalse()
        {
            Assert.False(TaskValidator.ValidateTitle("   \t\n   "));
        }
    }
}
