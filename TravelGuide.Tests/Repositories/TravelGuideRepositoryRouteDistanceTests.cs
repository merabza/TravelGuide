using System;
using System.Collections.Generic;
using System.Linq;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.RouteDistanceModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryRouteDistanceTests : RepositoryTestsBase
{
    private void AddRoute(LocationModel start, LocationModel end, double roadDistance)
    {
        Save(new RouteDistanceModel
        {
            StartLocationId = start.LocationId,
            EndLocationId = end.LocationId,
            AirDistance = roadDistance / 2,
            RoadDistance = roadDistance,
            RoadTime = TimeSpan.FromMinutes(roadDistance)
        });
    }

    [Fact]
    public void AddRouteDistance_AddsTheRoute()
    {
        // Arrange
        LocationModel start = AddLocation(41.1, 44.1);
        LocationModel end = AddLocation(41.2, 44.2);

        // Act
        Sut.AddRouteDistance(new RouteDistanceModel
        {
            StartLocationId = start.LocationId,
            EndLocationId = end.LocationId,
            AirDistance = 12.5,
            RoadDistance = 20.25,
            RoadTime = TimeSpan.FromMinutes(25)
        });
        Sut.SaveChanges();

        // Assert
        RouteDistanceModel saved = Assert.Single(NewContext().RouteDistances);
        Assert.Equal(start.LocationId, saved.StartLocationId);
        Assert.Equal(end.LocationId, saved.EndLocationId);
        Assert.Equal(12.5, saved.AirDistance);
        Assert.Equal(20.25, saved.RoadDistance);
        Assert.Equal(TimeSpan.FromMinutes(25), saved.RoadTime);
    }

    [Fact]
    public void GetRouteDistance_FindsTheRouteOfTheStartAndTheEnd()
    {
        // Arrange
        // the decoys come first in id and in index order: each shares one end with the wanted route
        LocationModel start = AddLocation(41.1, 44.1);
        LocationModel otherStart = AddLocation(41.2, 44.2);
        LocationModel otherEnd = AddLocation(41.3, 44.3);
        LocationModel end = AddLocation(41.4, 44.4);
        AddRoute(start, otherEnd, 10);
        AddRoute(otherStart, end, 20);
        AddRoute(start, end, 30);

        // Act
        RouteDistanceModel? result = Sut.GetRouteDistance(start.LocationId, end.LocationId);

        // Assert
        Assert.Equal(30, result?.RoadDistance);
    }

    [Fact]
    public void GetRouteDistance_WhenTheRouteIsMissing_ReturnsNull()
    {
        // Arrange
        LocationModel origin = AddLocation(41.1, 44.1);
        LocationModel destination = AddLocation(41.2, 44.2);
        AddRoute(destination, origin, 10);

        // Act & Assert
        Assert.Null(Sut.GetRouteDistance(origin.LocationId, destination.LocationId));
    }

    [Fact]
    public void GetRouteDistancesByStartLocationId_ReturnsTheRoutesFromTheStart()
    {
        // Arrange
        LocationModel start = AddLocation(41.1, 44.1);
        LocationModel otherStart = AddLocation(41.2, 44.2);
        LocationModel end = AddLocation(41.3, 44.3);
        LocationModel otherEnd = AddLocation(41.4, 44.4);
        AddRoute(start, end, 10);
        AddRoute(otherStart, end, 20);
        AddRoute(start, otherEnd, 30);

        // Act
        List<RouteDistanceModel> result = Sut.GetRouteDistancesByStartLocationId(start.LocationId);

        // Assert
        Assert.Equal([10.0, 30.0], result.Select(s => s.RoadDistance).Order());
    }
}
