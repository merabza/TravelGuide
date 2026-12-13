using System;
using TravelGuideCore.Domain.MinDistanceTimeModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

// GetMinDistanceTimes orders TimeSpan values, which SQLite cannot do: it is tested on SQL Server in
// TravelGuideRepositoryMinDistanceTimesSqlServerTests
public sealed class TravelGuideRepositoryMinDistanceTimeTests : RepositoryTestsBase
{
    private MinDistanceTimeModel AddMinDistanceTime(TimeSpan time)
    {
        return Save(new MinDistanceTimeModel { MinDistanceTime = time });
    }

    [Fact]
    public void GetMinDistanceTime_ReturnsTheRecordOfTheTime()
    {
        // Arrange
        AddMinDistanceTime(TimeSpan.FromHours(2));
        MinDistanceTimeModel wanted = AddMinDistanceTime(TimeSpan.FromHours(1));

        // Act
        MinDistanceTimeModel? result = Sut.GetMinDistanceTime(TimeSpan.FromHours(1));

        // Assert
        Assert.Equal(wanted.MinDistanceTimeId, result?.MinDistanceTimeId);
    }

    [Fact]
    public void GetMinDistanceTime_WhenTimeIsMissing_ReturnsNull()
    {
        // Arrange
        AddMinDistanceTime(TimeSpan.FromHours(2));

        // Act & Assert
        Assert.Null(Sut.GetMinDistanceTime(TimeSpan.FromHours(1)));
    }

    [Fact]
    public void CreateMinDistanceTime_AddsTheTime()
    {
        // Act
        Sut.CreateMinDistanceTime(new MinDistanceTimeModel { MinDistanceTime = TimeSpan.FromMinutes(90) });
        Sut.SaveChanges();

        // Assert
        Assert.Equal(TimeSpan.FromMinutes(90), Assert.Single(NewContext().MinDistanceTimes).MinDistanceTime);
    }

    [Fact]
    public void DeleteMinDistanceTime_RemovesTheTime()
    {
        // Arrange
        MinDistanceTimeModel doomed = AddMinDistanceTime(TimeSpan.FromHours(1));
        AddMinDistanceTime(TimeSpan.FromHours(2));

        // Act
        Sut.DeleteMinDistanceTime(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal(TimeSpan.FromHours(2), Assert.Single(NewContext().MinDistanceTimes).MinDistanceTime);
    }
}
