using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.VisitImages;
using TravelGuideCore.Domain.VisitListItems;
using TravelGuideCore.Domain.VisitModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryVisitTests : RepositoryTestsBase
{
    private VisitImage AddImage(VisitModel visit, string fileName)
    {
        return Save(new VisitImage { VisitId = visit.VisitId, FileName = fileName });
    }

    [Fact]
    public void CreateVisit_AddsTheVisit()
    {
        // Arrange
        LocationModel location = AddLocation(41.1, 44.1);
        MotorcycleModel motorcycle = AddMotorcycle("bmw");

        // Act
        Sut.CreateVisit(new VisitModel
        {
            LocationId = location.LocationId,
            MotorcycleId = motorcycle.MotorcycleId,
            VisitDate = Day(7),
            Comment = "sunny"
        });
        Sut.SaveChanges();

        // Assert
        VisitModel saved = Assert.Single(NewContext().Visits);
        Assert.Equal(location.LocationId, saved.LocationId);
        Assert.Equal(motorcycle.MotorcycleId, saved.MotorcycleId);
        Assert.Equal(Day(7), saved.VisitDate);
        Assert.Equal("sunny", saved.Comment);
    }

    // newest first; equal dates by the newer visit; the place of a shared location is the one with the smallest id,
    // an unnamed place is shown by its url and a location without place has no name
    [Fact]
    public void GetLastVisits_ReturnsTheNewestVisitsWithPlaceLocationAndMotorcycle()
    {
        // Arrange
        MotorcycleModel bmw = AddMotorcycle("bmw");
        MotorcycleModel honda = AddMotorcycle("honda");
        LocationModel shared = AddLocation(41.1, 44.1);
        LocationModel unnamed = AddLocation(41.2, 44.2);
        LocationModel withoutPlace = AddLocation(41.3, 44.3);
        Link(AddPlace("Alpha"), shared);
        Link(AddPlace("Beta"), shared);
        Link(AddPlace(null, "https://a.ge/unnamed"), unnamed);
        AddVisit(shared, bmw, Day(1));
        AddVisit(unnamed, honda, Day(3));
        AddVisit(withoutPlace, bmw, Day(2));
        AddVisit(shared, honda, Day(3));

        // Act
        List<VisitListItem> result = NewRepository().GetLastVisits(3);

        // Assert
        Assert.Equal(["Alpha", "https://a.ge/unnamed", null], result.Select(s => s.PlaceName));
        Assert.Equal([Day(3), Day(3), Day(2)], result.Select(s => s.VisitDate));
        Assert.Equal(["honda", "honda", "bmw"], result.Select(s => s.MotorcycleKey));
        Assert.Equal([41.1, 41.2, 41.3], result.Select(s => s.Latitude));
        Assert.Equal([44.1, 44.2, 44.3], result.Select(s => s.Longitude));
    }

    [Fact]
    public void GetVisitsByLocationId_ReturnsTheVisitsOfTheLocationNewestFirstWithImages()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        LocationModel other = AddLocation(41.2, 44.2);
        VisitModel oldest = AddVisit(location, motorcycle, Day(1));
        VisitModel newer = AddVisit(location, motorcycle, Day(3));
        VisitModel newest = AddVisit(location, motorcycle, Day(3));
        AddVisit(other, motorcycle, Day(4));
        AddImage(newer, "a.jpg");
        AddImage(newer, "b.jpg");

        // Act
        List<VisitModel> result = NewRepository().GetVisitsByLocationId(location.LocationId);

        // Assert
        Assert.Equal([newest.VisitId, newer.VisitId, oldest.VisitId], result.Select(s => s.VisitId));
        Assert.Equal(2, result[1].Images.Count);
    }

    [Fact]
    public void GetVisitCountsByLocationIds_CountsTheVisitsOfTheLocations()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel twice = AddLocation(41.1, 44.1);
        LocationModel once = AddLocation(41.2, 44.2);
        AddVisit(twice, motorcycle, Day(1));
        AddVisit(twice, motorcycle, Day(2));
        AddVisit(once, motorcycle, Day(3));

        // Act
        Dictionary<int, int> result = Sut.GetVisitCountsByLocationIds([twice.LocationId, once.LocationId]);

        // Assert
        Assert.Equal(2, result[twice.LocationId]);
        Assert.Equal(1, result[once.LocationId]);
    }

    [Fact]
    public void GetVisitById_ReturnsTheVisit()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        AddVisit(location, motorcycle, Day(1));
        VisitModel wanted = AddVisit(location, motorcycle, Day(2));

        // Act
        VisitModel? result = Sut.GetVisitById(wanted.VisitId);

        // Assert
        Assert.Equal(Day(2), result?.VisitDate);
    }

    [Fact]
    public void GetVisitById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        VisitModel other = AddVisit(AddLocation(41.1, 44.1), AddMotorcycle("bmw"), Day(1));

        // Act & Assert
        Assert.Null(Sut.GetVisitById(other.VisitId + 1));
    }

    [Fact]
    public void UpdateVisit_SavesTheChanges()
    {
        // Arrange
        AddVisit(AddLocation(41.1, 44.1), AddMotorcycle("bmw"), Day(1));
        Context.ChangeTracker.Clear();
        VisitModel visit = NewContext().Visits.AsNoTracking().Single();
        visit.Comment = "rainy";
        visit.VisitDate = Day(9);

        // Act
        Sut.UpdateVisit(visit);
        Sut.SaveChanges();

        // Assert
        VisitModel saved = Assert.Single(NewContext().Visits);
        Assert.Equal("rainy", saved.Comment);
        Assert.Equal(Day(9), saved.VisitDate);
    }

    [Fact]
    public void DeleteVisit_RemovesTheVisit()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        VisitModel doomed = AddVisit(location, motorcycle, Day(1));
        VisitModel kept = AddVisit(location, motorcycle, Day(2));

        // Act
        Sut.DeleteVisit(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal(kept.VisitId, Assert.Single(NewContext().Visits).VisitId);
    }

    [Fact]
    public void GetVisitImages_ReturnsTheImagesOfTheVisitByFileName()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        VisitModel visit = AddVisit(location, motorcycle, Day(1));
        VisitModel other = AddVisit(location, motorcycle, Day(2));
        AddImage(visit, "b.jpg");
        AddImage(visit, "a.jpg");
        AddImage(other, "c.jpg");

        // Act
        List<VisitImage> result = Sut.GetVisitImages(visit.VisitId);

        // Assert
        Assert.Equal(["a.jpg", "b.jpg"], result.Select(s => s.FileName));
    }

    [Fact]
    public void GetVisitImage_FindsTheImageOfTheVisit()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        VisitModel first = AddVisit(location, motorcycle, Day(1));
        VisitModel second = AddVisit(location, motorcycle, Day(2));
        AddImage(first, "a.jpg");
        AddImage(first, "b.jpg");
        VisitImage wanted = AddImage(second, "a.jpg");

        // Act
        VisitImage? result = Sut.GetVisitImage(second.VisitId, "a.jpg");

        // Assert
        Assert.Equal(wanted.VisitImageId, result?.VisitImageId);
    }

    [Fact]
    public void GetVisitImage_WhenTheVisitHasNoSuchImage_ReturnsNull()
    {
        // Arrange
        MotorcycleModel motorcycle = AddMotorcycle("bmw");
        LocationModel location = AddLocation(41.1, 44.1);
        VisitModel first = AddVisit(location, motorcycle, Day(1));
        VisitModel second = AddVisit(location, motorcycle, Day(2));
        AddImage(first, "b.jpg");
        AddImage(second, "a.jpg");

        // Act & Assert
        Assert.Null(Sut.GetVisitImage(second.VisitId, "b.jpg"));
    }

    [Fact]
    public void AddVisitImage_AddsTheImage()
    {
        // Arrange
        VisitModel visit = AddVisit(AddLocation(41.1, 44.1), AddMotorcycle("bmw"), Day(1));

        // Act
        Sut.AddVisitImage(visit.VisitId, "photo.jpg");
        Sut.SaveChanges();

        // Assert
        VisitImage image = Assert.Single(NewContext().VisitImages);
        Assert.Equal(visit.VisitId, image.VisitId);
        Assert.Equal("photo.jpg", image.FileName);
    }

    [Fact]
    public void DeleteVisitImage_RemovesTheImage()
    {
        // Arrange
        VisitModel visit = AddVisit(AddLocation(41.1, 44.1), AddMotorcycle("bmw"), Day(1));
        VisitImage doomed = AddImage(visit, "doomed.jpg");
        AddImage(visit, "kept.jpg");

        // Act
        Sut.DeleteVisitImage(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept.jpg", Assert.Single(NewContext().VisitImages).FileName);
    }

    [Fact]
    public void GetLastVisits_WhenThereAreFewerVisits_ReturnsAllOfThem()
    {
        // Arrange
        PlaceModel place = AddPlace("Alpha");
        LocationModel location = AddLocation(41.1, 44.1);
        Link(place, location);
        AddVisit(location, AddMotorcycle("bmw"), Day(1));

        // Act
        List<VisitListItem> result = Sut.GetLastVisits(5);

        // Assert
        Assert.Equal("Alpha", Assert.Single(result).PlaceName);
    }
}
