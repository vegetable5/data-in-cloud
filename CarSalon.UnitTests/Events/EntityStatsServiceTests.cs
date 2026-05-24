using CarSalon.Messaging.Stats;
using CarSalon.Model.Events;
using FluentAssertions;

namespace CarSalon.UnitTests.Events;

public class EntityStatsServiceTests
{
    [Fact]
    public void GetSnapshot_WhenNothingRecorded_ReturnsEmpty()
    {
        var sut = new EntityStatsService();

        sut.GetSnapshot().Should().BeEmpty();
    }

    [Fact]
    public void Record_Created_IncrementsCreatedCounter()
    {
        var sut = new EntityStatsService();

        sut.Record("car", EventOperation.Created);
        sut.Record("car", EventOperation.Created);

        var snapshot = sut.GetSnapshot();
        snapshot.Should().ContainKey("car");
        snapshot["car"].Created.Should().Be(2);
        snapshot["car"].Updated.Should().Be(0);
    }

    [Fact]
    public void Record_Updated_IncrementsUpdatedCounter()
    {
        var sut = new EntityStatsService();

        sut.Record("customer", EventOperation.Updated);
        sut.Record("customer", EventOperation.Updated);
        sut.Record("customer", EventOperation.Updated);

        var snapshot = sut.GetSnapshot();
        snapshot["customer"].Created.Should().Be(0);
        snapshot["customer"].Updated.Should().Be(3);
    }

    [Fact]
    public void Record_MixedEntities_TracksIndependently()
    {
        var sut = new EntityStatsService();

        sut.Record("car", EventOperation.Created);
        sut.Record("customer", EventOperation.Created);
        sut.Record("purchase", EventOperation.Updated);
        sut.Record("car", EventOperation.Updated);

        var snapshot = sut.GetSnapshot();
        snapshot["car"].Created.Should().Be(1);
        snapshot["car"].Updated.Should().Be(1);
        snapshot["customer"].Created.Should().Be(1);
        snapshot["purchase"].Updated.Should().Be(1);
    }

    [Fact]
    public void Record_ManyCalls_AccumulatesCounts()
    {
        var sut = new EntityStatsService();
        const int iterations = 100;

        for (var i = 0; i < iterations; i++)
        {
            sut.Record("car", EventOperation.Created);
        }
        for (var i = 0; i < iterations; i++)
        {
            sut.Record("car", EventOperation.Updated);
        }

        var snapshot = sut.GetSnapshot();
        snapshot["car"].Created.Should().Be(iterations);
        snapshot["car"].Updated.Should().Be(iterations);
    }

    [Fact]
    public void GetSnapshot_ReturnsIsolatedCopy()
    {
        var sut = new EntityStatsService();
        sut.Record("car", EventOperation.Created);

        var snapshot1 = sut.GetSnapshot();
        sut.Record("car", EventOperation.Created);
        var snapshot2 = sut.GetSnapshot();

        snapshot1["car"].Created.Should().Be(1);
        snapshot2["car"].Created.Should().Be(2);
    }
}
