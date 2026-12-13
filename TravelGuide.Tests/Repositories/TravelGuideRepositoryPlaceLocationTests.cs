using System;
using System.Collections.Generic;
using System.Linq;
using TravelGuideCore.Domain;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.PlacesByLocations;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryPlaceLocationTests : RepositoryTestsBase
{
    [Fact]
    public void GetPlaceLinkedLocations_ReturnsEveryLinkedLocationOnceInIdOrder()
    {
        // Arrange
        PlaceModel first = AddPlace("first");
        PlaceModel second = AddPlace("second");
        LocationModel shared = AddLocation(41.1, 44.1);
        AddLocation(41.2, 44.2);
        LocationModel linkedOnce = AddLocation(41.3, 44.3);
        Link(first, shared);
        Link(second, shared);
        Link(first, linkedOnce);

        // Act
        List<LocationModel> result = Sut.GetPlaceLinkedLocations();

        // Assert
        Assert.Equal([shared.LocationId, linkedOnce.LocationId], result.Select(s => s.LocationId));
    }

    [Fact]
    public void GetPlaceLocations_ReturnsTheLinksOfThePlaceInLocationOrder()
    {
        // Arrange
        PlaceModel place = AddPlace("place");
        PlaceModel other = AddPlace("other");
        LocationModel firstLocation = AddLocation(41.1, 44.1);
        LocationModel secondLocation = AddLocation(41.2, 44.2);
        LocationModel otherLocation = AddLocation(41.3, 44.3);
        Link(place, secondLocation);
        Link(place, firstLocation);
        Link(other, otherLocation);

        // Act
        List<PlaceByLocation> result = NewRepository().GetPlaceLocations(place.PlaceId);

        // Assert
        Assert.Equal([firstLocation.LocationId, secondLocation.LocationId], result.Select(s => s.LocationId));
        Assert.Equal(41.1, result[0].LocationNavigation.Latitude);
        Assert.Equal(44.2, result[1].LocationNavigation.Longitude);
    }

    [Fact]
    public void GetPlaceLocation_FindsTheLinkOfThePlaceAndTheLocation()
    {
        // Arrange
        PlaceModel place = AddPlace("place");
        PlaceModel other = AddPlace("other");
        LocationModel firstLocation = AddLocation(41.1, 44.1);
        LocationModel secondLocation = AddLocation(41.2, 44.2);
        Link(place, firstLocation);
        Link(other, secondLocation);
        Link(place, secondLocation);

        // Act
        PlaceByLocation? result = Sut.GetPlaceLocation(place.PlaceId, secondLocation.LocationId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(place.PlaceId, result.PlaceId);
        Assert.Equal(secondLocation.LocationId, result.LocationId);
    }

    [Fact]
    public void GetPlaceLocation_WhenThePlaceIsNotLinkedToTheLocation_ReturnsNull()
    {
        // Arrange
        PlaceModel place = AddPlace("place");
        PlaceModel other = AddPlace("other");
        LocationModel location = AddLocation(41.1, 44.1);
        Link(other, location);

        // Act
        PlaceByLocation? result = Sut.GetPlaceLocation(place.PlaceId, location.LocationId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void AddPlaceLocation_LinksANotYetSavedLocation()
    {
        // Arrange
        PlaceModel place = AddPlace("place");
        LocationModel location = Sut.GetOrCreateLocation(41.5, 44.5);

        // Act
        Sut.AddPlaceLocation(place.PlaceId, location);
        Sut.SaveChanges();

        // Assert
        PlaceByLocation link = Assert.Single(NewContext().PlacesByLocations);
        Assert.Equal(place.PlaceId, link.PlaceId);
        Assert.Equal(location.LocationId, link.LocationId);
        Assert.Single(NewContext().Locations);
    }

    [Fact]
    public void DeletePlaceLocation_RemovesOnlyTheLink()
    {
        // Arrange
        PlaceModel place = AddPlace("place");
        LocationModel location = AddLocation(41.1, 44.1);
        PlaceByLocation link = Link(place, location);

        // Act
        Sut.DeletePlaceLocation(link);
        Sut.SaveChanges();

        // Assert
        Assert.Empty(NewContext().PlacesByLocations);
        Assert.Single(NewContext().Locations);
    }

    [Fact]
    public void GetNearestPlaces_ReturnsTheLinksOrderedByAirDistance()
    {
        // Arrange
        LocationModel start = AddLocation(41.5, 44.5);
        LocationModel far = AddLocation(42.5, 44.5);
        LocationModel near = AddLocation(41.6, 44.5);
        PlaceModel place = AddPlace("place");
        Link(place, far);
        Link(place, near);

        // Act
        List<PlaceByLocation> result = Sut.GetNearestPlaces(start, 0, 10, TimeSpan.Zero, TimeSpan.MaxValue, 10,
            EOrderVisitsBy.AirDistance);

        // Assert
        Assert.Equal([near.LocationId, far.LocationId], result.Select(s => s.LocationId));
    }
}
