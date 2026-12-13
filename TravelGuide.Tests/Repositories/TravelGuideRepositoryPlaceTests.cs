using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.UrlModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryPlaceTests : RepositoryTestsBase
{
    // one place for every URL state that matters, plus a hand-entered place without URL, inserted in this order
    private void AddPlacesInEveryState()
    {
        AddPlace("new", "https://a.ge/new");
        AddPlace("analysed", "https://a.ge/analysed", EState.Analysed);
        AddPlace("notAttraction", "https://a.ge/not", EState.NotAttraction);
        AddPlace("downloadError", "https://a.ge/error", EState.DownloadError);
        AddPlace("duplicate", "https://a.ge/duplicate", EState.Duplicate);
        AddPlace("manual");
        AddPlace("opening", "https://a.ge/opening", EState.Opening);
    }

    private static List<int> Ids(IEnumerable<PlaceModel> places)
    {
        return [.. places.Select(s => s.PlaceId)];
    }

    [Fact]
    public void AddPlace_AddsThePlaceWithItsNewUrl()
    {
        // Act
        Sut.AddPlace(new PlaceModel
        {
            Name = "Gergeti",
            UrlNavigation = new UrlModel { Url = "https://a.ge/gergeti", UrlHashCode = 7, State = EState.New }
        });
        Sut.SaveChanges();

        // Assert
        PlaceModel place = Assert.Single(NewContext().Places.Include(i => i.UrlNavigation));
        Assert.Equal("Gergeti", place.Name);
        Assert.Equal("https://a.ge/gergeti", place.UrlNavigation?.Url);
    }

    [Theory]
    [InlineData(false, false, "new,opening")]
    [InlineData(true, false, "new,analysed,opening")]
    [InlineData(false, true, "new,downloadError,opening")]
    [InlineData(true, true, "new,analysed,downloadError,opening")]
    public void GetPlacesForAnalysis_ReturnsTheDownloadablePlacesInIdOrder(bool includeAnalysed,
        bool includeDownloadErrors, string expectedNames)
    {
        // Arrange
        AddPlacesInEveryState();

        // Act
        List<PlaceModel> result = NewRepository().GetPlacesForAnalysis(includeAnalysed, includeDownloadErrors);

        // Assert
        Assert.Equal(expectedNames.Split(','), result.Select(s => s.Name));
        Assert.All(result, place => Assert.NotNull(place.UrlNavigation));
    }

    [Fact]
    public void HasAnalysedPlaces_WhenAnUrlIsAnalysed_ReturnsTrue()
    {
        // Arrange
        AddPlace("new", "https://a.ge/new");
        AddPlace("analysed", "https://a.ge/analysed", EState.Analysed);

        // Act & Assert
        Assert.True(Sut.HasAnalysedPlaces());
    }

    [Fact]
    public void HasAnalysedPlaces_WhenNoUrlIsAnalysed_ReturnsFalse()
    {
        // Arrange
        AddPlace("new", "https://a.ge/new");
        AddPlace("error", "https://a.ge/error", EState.DownloadError);

        // Act & Assert
        Assert.False(Sut.HasAnalysedPlaces());
    }

    [Fact]
    public void HasDownloadErrorPlaces_WhenAnUrlFailedToDownload_ReturnsTrue()
    {
        // Arrange
        AddPlace("new", "https://a.ge/new");
        AddPlace("error", "https://a.ge/error", EState.DownloadError);

        // Act & Assert
        Assert.True(Sut.HasDownloadErrorPlaces());
    }

    [Fact]
    public void HasDownloadErrorPlaces_WhenNoUrlFailed_ReturnsFalse()
    {
        // Arrange
        AddPlace("new", "https://a.ge/new");
        AddPlace("analysed", "https://a.ge/analysed", EState.Analysed);

        // Act & Assert
        Assert.False(Sut.HasDownloadErrorPlaces());
    }

    [Fact]
    public void GetPlacesCount_CountsEveryPlace()
    {
        // Arrange
        AddPlacesInEveryState();

        // Act
        int result = Sut.GetPlacesCount();

        // Assert
        Assert.Equal(7, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void GetPlacesPortion_WithoutFilter_OrdersByNameOrUrl(string? filter)
    {
        // Arrange
        PlaceModel lastByName = AddPlace("z place");
        PlaceModel unnamed = AddPlace(null, "https://a.ge/unnamed");
        PlaceModel firstByName = AddPlace("B place");

        // Act
        List<PlaceModel> result = NewRepository().GetPlacesPortion(filter, 0, 10);

        // Assert
        Assert.Equal([firstByName.PlaceId, unnamed.PlaceId, lastByName.PlaceId], Ids(result));
        Assert.Equal("https://a.ge/unnamed", result[1].UrlNavigation?.Url);
    }

    [Fact]
    public void GetPlacesPortion_FilterMatchesNamesAndUrls()
    {
        // Arrange
        PlaceModel byName = AddPlace("Old fortress");
        PlaceModel byUrl = AddPlace(null, "https://site.ge/fortress-2");
        AddPlace("Lake", "https://site.ge/lake");
        AddPlace(null);

        // Act
        List<PlaceModel> result = Sut.GetPlacesPortion("fortress", 0, 10);

        // Assert
        Assert.Equal([byName.PlaceId, byUrl.PlaceId], Ids(result));
    }

    [Fact]
    public void GetPlacesPortion_FilterMatchesTheUrlOfANamedPlace()
    {
        // Arrange
        PlaceModel lake = AddPlace("Lake", "https://site.ge/blue-water");
        AddPlace("Blue fortress", "https://site.ge/fortress");

        // Act
        List<PlaceModel> result = Sut.GetPlacesPortion("site.ge/blue", 0, 10);

        // Assert
        Assert.Equal([lake.PlaceId], Ids(result));
    }

    [Fact]
    public void GetPlacesPortion_SkipAndTake_ReturnAPortion()
    {
        // Arrange
        AddPlace("a");
        PlaceModel b = AddPlace("b");
        PlaceModel c = AddPlace("c");
        AddPlace("d");

        // Act
        List<PlaceModel> result = Sut.GetPlacesPortion(null, 1, 2);

        // Assert
        Assert.Equal([b.PlaceId, c.PlaceId], Ids(result));
    }

    [Fact]
    public void GetPlacesPortion_EqualNames_AreOrderedByPlaceId()
    {
        // Arrange
        PlaceModel first = AddPlace("same");
        PlaceModel second = AddPlace("same");

        // Act
        List<PlaceModel> result = Sut.GetPlacesPortion(null, 0, 10);

        // Assert
        Assert.Equal([first.PlaceId, second.PlaceId], Ids(result));
    }

    [Fact]
    public void GetPlaceById_ReturnsThePlaceWithItsUrl()
    {
        // Arrange
        AddPlace("other", "https://a.ge/other");
        PlaceModel wanted = AddPlace("wanted", "https://a.ge/wanted");

        // Act
        PlaceModel? result = NewRepository().GetPlaceById(wanted.PlaceId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("wanted", result.Name);
        Assert.Equal("https://a.ge/wanted", result.UrlNavigation?.Url);
    }

    [Fact]
    public void GetPlaceById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        PlaceModel other = AddPlace("other");

        // Act
        PlaceModel? result = Sut.GetPlaceById(other.PlaceId + 1);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void UpdatePlace_SavesTheChanges()
    {
        // Arrange
        AddPlace("old");
        Context.ChangeTracker.Clear();
        PlaceModel place = NewContext().Places.AsNoTracking().Single();
        place.Name = "renamed";
        place.Description = "described";

        // Act
        Sut.UpdatePlace(place);
        Sut.SaveChanges();

        // Assert
        PlaceModel saved = Assert.Single(NewContext().Places);
        Assert.Equal("renamed", saved.Name);
        Assert.Equal("described", saved.Description);
    }

    [Fact]
    public void DeletePlace_RemovesThePlace()
    {
        // Arrange
        PlaceModel doomed = AddPlace("doomed");
        AddPlace("kept");

        // Act
        Sut.DeletePlace(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Places).Name);
    }
}
