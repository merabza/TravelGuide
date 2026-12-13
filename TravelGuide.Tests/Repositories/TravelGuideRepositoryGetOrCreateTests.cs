using System.Collections.Generic;
using System.Linq;
using TravelGuideCore.Domain.CategoryModels;
using TravelGuideCore.Domain.FromPointModels;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MonthModels;
using TravelGuideCore.Domain.MunicipalityModels;
using TravelGuideCore.Domain.RegionModels;
using TravelGuideCore.Domain.TagModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

// Every GetOrCreate* method looks at the not yet saved entities first, then at the database, and adds a new
// entity only when neither has one
public sealed class TravelGuideRepositoryGetOrCreateTests : RepositoryTestsBase
{
    [Fact]
    public void GetMonths_ReturnsTheMonthsInIdOrder()
    {
        // Arrange
        Save(new MonthModel { MonthId = 2, Name = "February" });
        Save(new MonthModel { MonthId = 1, Name = "January" });

        // Act
        List<MonthModel> result = NewRepository().GetMonths();

        // Assert
        Assert.Equal(["January", "February"], result.Select(s => s.Name));
    }

    [Fact]
    public void AddMonth_AddsTheMonth()
    {
        // Act
        Sut.AddMonth(new MonthModel { MonthId = 5, Name = "May" });
        Sut.SaveChanges();

        // Assert
        MonthModel month = Assert.Single(NewContext().Months);
        Assert.Equal(5, month.MonthId);
        Assert.Equal("May", month.Name);
    }

    [Fact]
    public void GetOrCreateCategory_WhenSaved_ReturnsTheSavedCategory()
    {
        // Arrange
        Save(new CategoryModel { Name = "other" });
        CategoryModel saved = Save(new CategoryModel { Name = "castle" });
        Context.ChangeTracker.Clear();

        // Act
        CategoryModel result = Sut.GetOrCreateCategory("castle");

        // Assert
        Assert.Equal(saved.CategoryId, result.CategoryId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateCategory_WhenAddedButNotSaved_ReturnsTheSameCategory()
    {
        // Arrange
        Sut.GetOrCreateCategory("other");
        CategoryModel added = Sut.GetOrCreateCategory("castle");

        // Act
        CategoryModel result = Sut.GetOrCreateCategory("castle");

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateCategory_WhenMissing_AddsANewCategory()
    {
        // Arrange
        Save(new CategoryModel { Name = "other" });

        // Act
        CategoryModel result = Sut.GetOrCreateCategory("castle");
        Sut.SaveChanges();

        // Assert
        Assert.Equal("castle", result.Name);
        Assert.Equal(["castle", "other"], NewContext().Categories.Select(s => s.Name).OrderBy(o => o));
    }

    [Fact]
    public void GetOrCreateTag_WhenSaved_ReturnsTheSavedTag()
    {
        // Arrange
        Save(new TagModel { Name = "other" });
        TagModel saved = Save(new TagModel { Name = "lake" });
        Context.ChangeTracker.Clear();

        // Act
        TagModel result = Sut.GetOrCreateTag("lake");

        // Assert
        Assert.Equal(saved.TagId, result.TagId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateTag_WhenAddedButNotSaved_ReturnsTheSameTag()
    {
        // Arrange
        Sut.GetOrCreateTag("other");
        TagModel added = Sut.GetOrCreateTag("lake");

        // Act
        TagModel result = Sut.GetOrCreateTag("lake");

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateTag_WhenMissing_AddsANewTag()
    {
        // Arrange
        Save(new TagModel { Name = "other" });

        // Act
        TagModel result = Sut.GetOrCreateTag("lake");
        Sut.SaveChanges();

        // Assert
        Assert.Equal("lake", result.Name);
        Assert.Equal(["lake", "other"], NewContext().Tags.Select(s => s.Name).OrderBy(o => o));
    }

    [Fact]
    public void GetOrCreateFromPoint_WhenSaved_ReturnsTheSavedFromPoint()
    {
        // Arrange
        Save(new FromPointModel { Name = "other" });
        FromPointModel saved = Save(new FromPointModel { Name = "Tbilisi" });
        Context.ChangeTracker.Clear();

        // Act
        FromPointModel result = Sut.GetOrCreateFromPoint("Tbilisi");

        // Assert
        Assert.Equal(saved.FromPointId, result.FromPointId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateFromPoint_WhenAddedButNotSaved_ReturnsTheSameFromPoint()
    {
        // Arrange
        Sut.GetOrCreateFromPoint("other");
        FromPointModel added = Sut.GetOrCreateFromPoint("Tbilisi");

        // Act
        FromPointModel result = Sut.GetOrCreateFromPoint("Tbilisi");

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateFromPoint_WhenMissing_AddsANewFromPoint()
    {
        // Arrange
        Save(new FromPointModel { Name = "other" });

        // Act
        FromPointModel result = Sut.GetOrCreateFromPoint("Tbilisi");
        Sut.SaveChanges();

        // Assert
        Assert.Equal("Tbilisi", result.Name);
        Assert.Equal(["Tbilisi", "other"], NewContext().FromPoints.Select(s => s.Name).OrderBy(o => o));
    }

    [Fact]
    public void GetOrCreateLocation_WhenSaved_ReturnsTheSavedLocation()
    {
        // Arrange
        AddLocation(41.5, 44.6);
        LocationModel saved = AddLocation(41.5, 44.5);
        Context.ChangeTracker.Clear();

        // Act
        LocationModel result = Sut.GetOrCreateLocation(41.5, 44.5);

        // Assert
        Assert.Equal(saved.LocationId, result.LocationId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateLocation_WhenAddedButNotSaved_ReturnsTheSameLocation()
    {
        // Arrange
        Sut.GetOrCreateLocation(41.5, 44.6);
        LocationModel added = Sut.GetOrCreateLocation(41.5, 44.5);

        // Act
        LocationModel result = Sut.GetOrCreateLocation(41.5, 44.5);

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateLocation_WhenOnlyOneCoordinateMatches_AddsANewLocation()
    {
        // Arrange
        AddLocation(41.5, 44.6);
        AddLocation(41.6, 44.5);
        Context.ChangeTracker.Clear();

        // Act
        LocationModel result = Sut.GetOrCreateLocation(41.5, 44.5);
        Sut.SaveChanges();

        // Assert
        Assert.Equal(41.5, result.Latitude);
        Assert.Equal(44.5, result.Longitude);
        Assert.Equal(3, NewContext().Locations.Count());
    }

    [Fact]
    public void GetOrCreateLocation_WhenOnlyOneCoordinateMatchesAnUnsavedLocation_AddsANewLocation()
    {
        // Arrange
        LocationModel sameLatitude = Sut.GetOrCreateLocation(41.5, 44.6);
        LocationModel sameLongitude = Sut.GetOrCreateLocation(41.6, 44.5);

        // Act
        LocationModel result = Sut.GetOrCreateLocation(41.5, 44.5);

        // Assert
        Assert.NotSame(sameLatitude, result);
        Assert.NotSame(sameLongitude, result);
        Assert.Equal(3, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateRegion_WhenSaved_ReturnsTheSavedRegion()
    {
        // Arrange
        Save(new RegionModel { Name = "other" });
        RegionModel saved = Save(new RegionModel { Name = "Kakheti" });
        Context.ChangeTracker.Clear();

        // Act
        RegionModel result = Sut.GetOrCreateRegion("Kakheti");

        // Assert
        Assert.Equal(saved.RegionId, result.RegionId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateRegion_WhenAddedButNotSaved_ReturnsTheSameRegion()
    {
        // Arrange
        Sut.GetOrCreateRegion("other");
        RegionModel added = Sut.GetOrCreateRegion("Kakheti");

        // Act
        RegionModel result = Sut.GetOrCreateRegion("Kakheti");

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateRegion_WhenMissing_AddsANewRegion()
    {
        // Arrange
        Save(new RegionModel { Name = "other" });

        // Act
        RegionModel result = Sut.GetOrCreateRegion("Kakheti");
        Sut.SaveChanges();

        // Assert
        Assert.Equal("Kakheti", result.Name);
        Assert.Equal(["Kakheti", "other"], NewContext().Regions.Select(s => s.Name).OrderBy(o => o));
    }

    [Fact]
    public void GetOrCreateMunicipality_WhenSaved_ReturnsTheSavedMunicipality()
    {
        // Arrange
        Save(new MunicipalityModel { Name = "other" });
        MunicipalityModel saved = Save(new MunicipalityModel { Name = "Telavi" });
        Context.ChangeTracker.Clear();

        // Act
        MunicipalityModel result = Sut.GetOrCreateMunicipality("Telavi");

        // Assert
        Assert.Equal(saved.MunicipalityId, result.MunicipalityId);
        Assert.Equal(0, Sut.SaveChanges());
    }

    [Fact]
    public void GetOrCreateMunicipality_WhenAddedButNotSaved_ReturnsTheSameMunicipality()
    {
        // Arrange
        Sut.GetOrCreateMunicipality("other");
        MunicipalityModel added = Sut.GetOrCreateMunicipality("Telavi");

        // Act
        MunicipalityModel result = Sut.GetOrCreateMunicipality("Telavi");

        // Assert
        Assert.Same(added, result);
    }

    [Fact]
    public void GetOrCreateMunicipality_WhenMissing_AddsANewMunicipality()
    {
        // Arrange
        Save(new MunicipalityModel { Name = "other" });

        // Act
        MunicipalityModel result = Sut.GetOrCreateMunicipality("Telavi");
        Sut.SaveChanges();

        // Assert
        Assert.Equal("Telavi", result.Name);
        Assert.Equal(["Telavi", "other"], NewContext().Municipalities.Select(s => s.Name).OrderBy(o => o));
    }

    // an unsaved entity wins over a saved one of the same name: Local is looked at first
    [Fact]
    public void GetOrCreateCategory_PrefersTheUnsavedCategoryToTheSavedOne()
    {
        // Arrange
        Save(new CategoryModel { Name = "castle" });
        Context.ChangeTracker.Clear();
        var unsaved = new CategoryModel { Name = "castle" };
        Context.Categories.Add(unsaved);

        // Act
        CategoryModel result = Sut.GetOrCreateCategory("castle");

        // Assert
        Assert.Same(unsaved, result);
    }

    [Fact]
    public void GetOrCreateTag_PrefersTheUnsavedTagToTheSavedOne()
    {
        // Arrange
        Save(new TagModel { Name = "lake" });
        Context.ChangeTracker.Clear();
        var unsaved = new TagModel { Name = "lake" };
        Context.Tags.Add(unsaved);

        // Act
        TagModel result = Sut.GetOrCreateTag("lake");

        // Assert
        Assert.Same(unsaved, result);
    }

    [Fact]
    public void GetOrCreateFromPoint_PrefersTheUnsavedFromPointToTheSavedOne()
    {
        // Arrange
        Save(new FromPointModel { Name = "Tbilisi" });
        Context.ChangeTracker.Clear();
        var unsaved = new FromPointModel { Name = "Tbilisi" };
        Context.FromPoints.Add(unsaved);

        // Act
        FromPointModel result = Sut.GetOrCreateFromPoint("Tbilisi");

        // Assert
        Assert.Same(unsaved, result);
    }

    [Fact]
    public void GetOrCreateLocation_PrefersTheUnsavedLocationToTheSavedOne()
    {
        // Arrange
        AddLocation(41.5, 44.5);
        Context.ChangeTracker.Clear();
        var unsaved = new LocationModel { Latitude = 41.5, Longitude = 44.5 };
        Context.Locations.Add(unsaved);

        // Act
        LocationModel result = Sut.GetOrCreateLocation(41.5, 44.5);

        // Assert
        Assert.Same(unsaved, result);
    }

    [Fact]
    public void GetOrCreateRegion_PrefersTheUnsavedRegionToTheSavedOne()
    {
        // Arrange
        Save(new RegionModel { Name = "Kakheti" });
        Context.ChangeTracker.Clear();
        var unsaved = new RegionModel { Name = "Kakheti" };
        Context.Regions.Add(unsaved);

        // Act
        RegionModel result = Sut.GetOrCreateRegion("Kakheti");

        // Assert
        Assert.Same(unsaved, result);
    }

    [Fact]
    public void GetOrCreateMunicipality_PrefersTheUnsavedMunicipalityToTheSavedOne()
    {
        // Arrange
        Save(new MunicipalityModel { Name = "Telavi" });
        Context.ChangeTracker.Clear();
        var unsaved = new MunicipalityModel { Name = "Telavi" };
        Context.Municipalities.Add(unsaved);

        // Act
        MunicipalityModel result = Sut.GetOrCreateMunicipality("Telavi");

        // Assert
        Assert.Same(unsaved, result);
    }
}
