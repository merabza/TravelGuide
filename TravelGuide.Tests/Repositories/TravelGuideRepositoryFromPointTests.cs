using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.DistancesByPlaces;
using TravelGuideCore.Domain.FromPointModels;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.PlaceModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryFromPointTests : RepositoryTestsBase
{
    private FromPointModel AddFromPoint(string name, LocationModel? location = null)
    {
        return Save(new FromPointModel { Name = name, LocationId = location?.LocationId });
    }

    [Fact]
    public void GetFromPointsList_ReturnsTheFromPointsByNameWithTheirLocations()
    {
        // Arrange
        AddFromPoint("Telavi");
        AddFromPoint("Batumi", AddLocation(41.6, 41.6));
        Context.ChangeTracker.Clear();

        // Act
        List<FromPointModel> result = Sut.GetFromPointsList();

        // Assert
        Assert.Equal(["Batumi", "Telavi"], result.Select(s => s.Name));
        Assert.Equal(41.6, result[0].LocationNavigation?.Latitude);
        Assert.Null(result[1].LocationNavigation);
        Assert.All(result, fromPoint => Assert.Equal(EntityState.Detached, Context.Entry(fromPoint).State));
    }

    [Fact]
    public void GetFromPointByName_ReturnsTheNamedFromPoint()
    {
        // Arrange
        AddFromPoint("Telavi");
        FromPointModel wanted = AddFromPoint("Batumi");

        // Act
        FromPointModel? result = Sut.GetFromPointByName("Batumi");

        // Assert
        Assert.Equal(wanted.FromPointId, result?.FromPointId);
    }

    [Fact]
    public void GetFromPointByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddFromPoint("Telavi");

        // Act & Assert
        Assert.Null(Sut.GetFromPointByName("Batumi"));
    }

    [Fact]
    public void GetFromPointById_ReturnsTheFromPoint()
    {
        // Arrange
        AddFromPoint("Telavi");
        FromPointModel wanted = AddFromPoint("Batumi");

        // Act
        FromPointModel? result = Sut.GetFromPointById(wanted.FromPointId);

        // Assert
        Assert.Equal("Batumi", result?.Name);
    }

    [Fact]
    public void GetFromPointById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        FromPointModel other = AddFromPoint("Telavi");

        // Act & Assert
        Assert.Null(Sut.GetFromPointById(other.FromPointId + 1));
    }

    [Fact]
    public void UpdateFromPoint_SavesTheChanges()
    {
        // Arrange
        AddFromPoint("old");
        LocationModel location = AddLocation(41.7, 44.8);
        Context.ChangeTracker.Clear();
        FromPointModel fromPoint = NewContext().FromPoints.AsNoTracking().Single();
        fromPoint.Name = "renamed";
        fromPoint.LocationId = location.LocationId;

        // Act
        Sut.UpdateFromPoint(fromPoint);
        Sut.SaveChanges();

        // Assert
        FromPointModel saved = Assert.Single(NewContext().FromPoints);
        Assert.Equal("renamed", saved.Name);
        Assert.Equal(location.LocationId, saved.LocationId);
    }

    [Fact]
    public void DeleteFromPoint_RemovesTheFromPoint()
    {
        // Arrange
        FromPointModel doomed = AddFromPoint("doomed");
        AddFromPoint("kept");

        // Act
        Sut.DeleteFromPoint(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().FromPoints).Name);
    }

    [Fact]
    public void GetPlacesCountByFromPointId_CountsTheDistancesFromTheFromPoint()
    {
        // Arrange
        FromPointModel counted = AddFromPoint("counted");
        FromPointModel other = AddFromPoint("other");
        PlaceModel first = AddPlace("a");
        PlaceModel second = AddPlace("b");
        Save(new DistanceByPlace { PlaceId = first.PlaceId, FromPointId = counted.FromPointId, Distance = 10 });
        Save(new DistanceByPlace { PlaceId = second.PlaceId, FromPointId = counted.FromPointId, Distance = 20 });
        Save(new DistanceByPlace { PlaceId = first.PlaceId, FromPointId = other.FromPointId, Distance = 30 });

        // Act
        int result = Sut.GetPlacesCountByFromPointId(counted.FromPointId);

        // Assert
        Assert.Equal(2, result);
    }
}
