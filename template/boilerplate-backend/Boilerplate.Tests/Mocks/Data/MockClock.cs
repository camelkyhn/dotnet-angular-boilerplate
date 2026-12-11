using System;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockClock
    {
        public static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        public static DateTime DaysAgo(int days) => Now.AddDays(-days);
    }
}
