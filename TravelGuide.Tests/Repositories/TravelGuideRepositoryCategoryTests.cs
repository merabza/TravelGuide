using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.CategoryModels;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.PlacesByCategories;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryCategoryTests : RepositoryTestsBase
{
    private CategoryModel AddCategory(string name)
    {
        return Save(new CategoryModel { Name = name });
    }

    [Fact]
    public void GetCategoriesList_ReturnsTheCategoriesByNameUntracked()
    {
        // Arrange
        AddCategory("lake");
        AddCategory("castle");
        Context.ChangeTracker.Clear();

        // Act
        List<CategoryModel> result = Sut.GetCategoriesList();

        // Assert
        Assert.Equal(["castle", "lake"], result.Select(s => s.Name));
        Assert.All(result, category => Assert.Equal(EntityState.Detached, Context.Entry(category).State));
    }

    [Fact]
    public void GetCategoryByName_ReturnsTheNamedCategory()
    {
        // Arrange
        AddCategory("lake");
        CategoryModel wanted = AddCategory("castle");

        // Act
        CategoryModel? result = Sut.GetCategoryByName("castle");

        // Assert
        Assert.Equal(wanted.CategoryId, result?.CategoryId);
    }

    [Fact]
    public void GetCategoryByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddCategory("lake");

        // Act & Assert
        Assert.Null(Sut.GetCategoryByName("castle"));
    }

    [Fact]
    public void GetCategoryById_ReturnsTheCategory()
    {
        // Arrange
        AddCategory("lake");
        CategoryModel wanted = AddCategory("castle");

        // Act
        CategoryModel? result = Sut.GetCategoryById(wanted.CategoryId);

        // Assert
        Assert.Equal("castle", result?.Name);
    }

    [Fact]
    public void GetCategoryById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        CategoryModel other = AddCategory("lake");

        // Act & Assert
        Assert.Null(Sut.GetCategoryById(other.CategoryId + 1));
    }

    [Fact]
    public void UpdateCategory_SavesTheNewName()
    {
        // Arrange
        AddCategory("old");
        Context.ChangeTracker.Clear();
        CategoryModel category = NewContext().Categories.AsNoTracking().Single();
        category.Name = "renamed";

        // Act
        Sut.UpdateCategory(category);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("renamed", Assert.Single(NewContext().Categories).Name);
    }

    [Fact]
    public void DeleteCategory_RemovesTheCategory()
    {
        // Arrange
        CategoryModel doomed = AddCategory("doomed");
        AddCategory("kept");

        // Act
        Sut.DeleteCategory(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Categories).Name);
    }

    [Fact]
    public void GetPlacesCountByCategoryId_CountsThePlacesLinkedToTheCategory()
    {
        // Arrange
        CategoryModel counted = AddCategory("counted");
        CategoryModel other = AddCategory("other");
        PlaceModel first = AddPlace("a");
        PlaceModel second = AddPlace("b");
        Save(new PlaceByCategory { PlaceId = first.PlaceId, CategoryId = counted.CategoryId });
        Save(new PlaceByCategory { PlaceId = second.PlaceId, CategoryId = counted.CategoryId });
        Save(new PlaceByCategory { PlaceId = first.PlaceId, CategoryId = other.CategoryId });

        // Act
        int result = Sut.GetPlacesCountByCategoryId(counted.CategoryId);

        // Assert
        Assert.Equal(2, result);
    }
}
