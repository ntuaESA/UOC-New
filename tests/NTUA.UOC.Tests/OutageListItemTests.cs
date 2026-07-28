using NTUA.UOC.Application.Outages;
using Xunit;

namespace NTUA.UOC.Tests;

public sealed class OutageListItemTests
{
    [Fact]
    public void IncidentDateTimeCombinesEventDateAndLegacyStartTime()
    {
        var item = new OutageListItem(1, new DateTime(2026, 7, 22), new TimeSpan(16, 45, 0),
            "Dilkon", "Klagtoh", null, null, "Weather", "Lightning/Rain", "NTUA\\tester", "Test");

        Assert.Equal(new DateTime(2026, 7, 22, 16, 45, 0), item.IncidentDateTime);
    }
}
