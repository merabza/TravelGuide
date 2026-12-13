using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.RegionModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryRegionTests : RepositoryTestsBase
{
    private RegionModel AddRegion(string name)
    {
        return Save(new RegionModel { Name = name });
    }

    [Fact]
    public void GetRegionsList_ReturnsTheRegionsByNameUntracked()
    {
        // Arrange
        AddRegion("Svaneti");
        AddRegion("Kakheti");
        Context.ChangeTracker.Clear();

        // Act
        List<RegionModel> result = Sut.GetRegionsList();

        // Assert
        Assert.Equal(["Kakheti", "Svaneti"], result.Select(s => s.Name));
        Assert.All(result, region => Assert.Equal(EntityState.Detached, Context.Entry(region).State));
    }

    [Fact]
    public void GetRegionByName_ReturnsTheNamedRegion()
    {
        // Arrange
        AddRegion("Svaneti");
        RegionModel wanted = AddRegion("Kakheti");

        // Act
        RegionModel? result = Sut.GetRegionByName("Kakheti");

        // Assert
        Assert.Equal(wanted.RegionId, result?.RegionId);
    }

    [Fact]
    public void GetRegionByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddRegion("Svaneti");

        // Act & Assert
        Assert.Null(Sut.GetRegionByName("Kakheti"));
    }

    [Fact]
    public void GetRegionById_ReturnsTheRegion()
    {
        // Arrange
        AddRegion("Svaneti");
        RegionModel wanted = AddRegion("Kakheti");

        // Act
        RegionModel? result = Sut.GetRegionById(wanted.RegionId);

        // Assert
        Assert.Equal("Kakheti", result?.Name);
    }

    [Fact]
    public void GetRegionById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        RegionModel other = AddRegion("Svaneti");

        // Act & Assert
        Assert.Null(Sut.GetRegionById(other.RegionId + 1));
    }

    [Fact]
    public void UpdateRegion_SavesTheNewName()
    {
        // Arrange
        AddRegion("old");
        Context.ChangeTracker.Clear();
        RegionModel region = NewContext().Regions.AsNoTracking().Single();
        region.Name = "renamed";

        // Act
        Sut.UpdateRegion(region);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("renamed", Assert.Single(NewContext().Regions).Name);
    }

    [Fact]
    public void DeleteRegion_RemovesTheRegion()
    {
        // Arrange
        RegionModel doomed = AddRegion("doomed");
        AddRegion("kept");

        // Act
        Sut.DeleteRegion(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Regions).Name);
    }

    [Fact]
    public void GetPlacesCountByRegionId_CountsThePlacesOfTheRegion()
    {
        // Arrange
        RegionModel counted = AddRegion("counted");
        RegionModel other = AddRegion("other");
        Save(new PlaceModel { Name = "a", RegionId = counted.RegionId });
        Save(new PlaceModel { Name = "b", RegionId = counted.RegionId });
        Save(new PlaceModel { Name = "c", RegionId = other.RegionId });

        // Act
        int result = Sut.GetPlacesCountByRegionId(counted.RegionId);

        // Assert
        Assert.Equal(2, result);
    }
}
