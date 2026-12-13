using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MotorcycleModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryMotorcycleTests : RepositoryTestsBase
{
    [Fact]
    public void GetMotorcyclesList_ReturnsEveryMotorcycle()
    {
        // Arrange
        AddMotorcycle("bmw");
        AddMotorcycle("honda");

        // Act
        List<MotorcycleModel> result = NewRepository().GetMotorcyclesList();

        // Assert
        Assert.Equal(["bmw", "honda"], result.Select(s => s.MotorcycleKey).Order());
    }

    [Fact]
    public void GetMotorcycleByKey_ReturnsTheMotorcycle()
    {
        // Arrange
        AddMotorcycle("bmw");
        MotorcycleModel wanted = AddMotorcycle("honda");

        // Act
        MotorcycleModel? result = Sut.GetMotorcycleByKey("honda");

        // Assert
        Assert.Equal(wanted.MotorcycleId, result?.MotorcycleId);
    }

    [Fact]
    public void GetMotorcycleByKey_WhenKeyIsUnknown_ReturnsNull()
    {
        // Arrange
        AddMotorcycle("bmw");

        // Act & Assert
        Assert.Null(Sut.GetMotorcycleByKey("honda"));
    }

    [Fact]
    public void GetMotorcycleById_ReturnsTheMotorcycle()
    {
        // Arrange
        AddMotorcycle("bmw");
        MotorcycleModel wanted = AddMotorcycle("honda");

        // Act
        MotorcycleModel? result = Sut.GetMotorcycleById(wanted.MotorcycleId);

        // Assert
        Assert.Equal("honda", result?.MotorcycleKey);
    }

    [Fact]
    public void GetMotorcycleById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        MotorcycleModel other = AddMotorcycle("bmw");

        // Act & Assert
        Assert.Null(Sut.GetMotorcycleById(other.MotorcycleId + 1));
    }

    [Fact]
    public void CreateMotorcycle_AddsTheMotorcycle()
    {
        // Act
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "bmw", Manufacturer = "BMW", ReleaseYear = 2020 });
        Sut.SaveChanges();

        // Assert
        MotorcycleModel saved = Assert.Single(NewContext().Motorcycles);
        Assert.Equal("bmw", saved.MotorcycleKey);
        Assert.Equal("BMW", saved.Manufacturer);
        Assert.Equal(2020, saved.ReleaseYear);
    }

    [Fact]
    public void UpdateMotorcycle_SavesTheChanges()
    {
        // Arrange
        AddMotorcycle("bmw");
        Context.ChangeTracker.Clear();
        MotorcycleModel motorcycle = NewContext().Motorcycles.AsNoTracking().Single();
        motorcycle.Model = "R 1250 GS";

        // Act
        Sut.UpdateMotorcycle(motorcycle);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("R 1250 GS", Assert.Single(NewContext().Motorcycles).Model);
    }

    [Fact]
    public void DeleteMotorcycle_RemovesTheMotorcycle()
    {
        // Arrange
        MotorcycleModel doomed = AddMotorcycle("doomed");
        AddMotorcycle("kept");

        // Act
        Sut.DeleteMotorcycle(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Motorcycles).MotorcycleKey);
    }

    [Fact]
    public void GetVisitsCountByMotorcycleId_CountsTheVisitsOfTheMotorcycle()
    {
        // Arrange
        MotorcycleModel counted = AddMotorcycle("counted");
        MotorcycleModel other = AddMotorcycle("other");
        LocationModel location = AddLocation(41.1, 44.1);
        AddVisit(location, counted, Day(1));
        AddVisit(location, counted, Day(2));
        AddVisit(location, other, Day(3));

        // Act
        int result = Sut.GetVisitsCountByMotorcycleId(counted.MotorcycleId);

        // Assert
        Assert.Equal(2, result);
    }
}
