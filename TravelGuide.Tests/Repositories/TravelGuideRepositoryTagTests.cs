using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.PlacesByTags;
using TravelGuideCore.Domain.TagModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryTagTests : RepositoryTestsBase
{
    private TagModel AddTag(string name)
    {
        return Save(new TagModel { Name = name });
    }

    [Fact]
    public void GetTagsList_ReturnsTheTagsByNameUntracked()
    {
        // Arrange
        AddTag("view");
        AddTag("hiking");
        Context.ChangeTracker.Clear();

        // Act
        List<TagModel> result = Sut.GetTagsList();

        // Assert
        Assert.Equal(["hiking", "view"], result.Select(s => s.Name));
        Assert.All(result, tag => Assert.Equal(EntityState.Detached, Context.Entry(tag).State));
    }

    [Fact]
    public void GetTagByName_ReturnsTheNamedTag()
    {
        // Arrange
        AddTag("view");
        TagModel wanted = AddTag("hiking");

        // Act
        TagModel? result = Sut.GetTagByName("hiking");

        // Assert
        Assert.Equal(wanted.TagId, result?.TagId);
    }

    [Fact]
    public void GetTagByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddTag("view");

        // Act & Assert
        Assert.Null(Sut.GetTagByName("hiking"));
    }

    [Fact]
    public void GetTagById_ReturnsTheTag()
    {
        // Arrange
        AddTag("view");
        TagModel wanted = AddTag("hiking");

        // Act
        TagModel? result = Sut.GetTagById(wanted.TagId);

        // Assert
        Assert.Equal("hiking", result?.Name);
    }

    [Fact]
    public void GetTagById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        TagModel other = AddTag("view");

        // Act & Assert
        Assert.Null(Sut.GetTagById(other.TagId + 1));
    }

    [Fact]
    public void UpdateTag_SavesTheNewName()
    {
        // Arrange
        AddTag("old");
        Context.ChangeTracker.Clear();
        TagModel tag = NewContext().Tags.AsNoTracking().Single();
        tag.Name = "renamed";

        // Act
        Sut.UpdateTag(tag);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("renamed", Assert.Single(NewContext().Tags).Name);
    }

    [Fact]
    public void DeleteTag_RemovesTheTag()
    {
        // Arrange
        TagModel doomed = AddTag("doomed");
        AddTag("kept");

        // Act
        Sut.DeleteTag(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Tags).Name);
    }

    [Fact]
    public void GetPlacesCountByTagId_CountsThePlacesLinkedToTheTag()
    {
        // Arrange
        TagModel counted = AddTag("counted");
        TagModel other = AddTag("other");
        PlaceModel first = AddPlace("a");
        PlaceModel second = AddPlace("b");
        Save(new PlaceByTag { PlaceId = first.PlaceId, TagId = counted.TagId });
        Save(new PlaceByTag { PlaceId = second.PlaceId, TagId = counted.TagId });
        Save(new PlaceByTag { PlaceId = first.PlaceId, TagId = other.TagId });

        // Act
        int result = Sut.GetPlacesCountByTagId(counted.TagId);

        // Assert
        Assert.Equal(2, result);
    }
}
