using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.MunicipalityModels;
using TravelGuideCore.Domain.PlaceModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryMunicipalityTests : RepositoryTestsBase
{
    private MunicipalityModel AddMunicipality(string name)
    {
        return Save(new MunicipalityModel { Name = name });
    }

    [Fact]
    public void GetMunicipalitiesList_ReturnsTheMunicipalitiesByNameUntracked()
    {
        // Arrange
        AddMunicipality("Telavi");
        AddMunicipality("Mestia");
        Context.ChangeTracker.Clear();

        // Act
        List<MunicipalityModel> result = Sut.GetMunicipalitiesList();

        // Assert
        Assert.Equal(["Mestia", "Telavi"], result.Select(s => s.Name));
        Assert.All(result, municipality => Assert.Equal(EntityState.Detached, Context.Entry(municipality).State));
    }

    [Fact]
    public void GetMunicipalityByName_ReturnsTheNamedMunicipality()
    {
        // Arrange
        AddMunicipality("Telavi");
        MunicipalityModel wanted = AddMunicipality("Mestia");

        // Act
        MunicipalityModel? result = Sut.GetMunicipalityByName("Mestia");

        // Assert
        Assert.Equal(wanted.MunicipalityId, result?.MunicipalityId);
    }

    [Fact]
    public void GetMunicipalityByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddMunicipality("Telavi");

        // Act & Assert
        Assert.Null(Sut.GetMunicipalityByName("Mestia"));
    }

    [Fact]
    public void GetMunicipalityById_ReturnsTheMunicipality()
    {
        // Arrange
        AddMunicipality("Telavi");
        MunicipalityModel wanted = AddMunicipality("Mestia");

        // Act
        MunicipalityModel? result = Sut.GetMunicipalityById(wanted.MunicipalityId);

        // Assert
        Assert.Equal("Mestia", result?.Name);
    }

    [Fact]
    public void GetMunicipalityById_WhenIdIsUnknown_ReturnsNull()
    {
        // Arrange
        MunicipalityModel other = AddMunicipality("Telavi");

        // Act & Assert
        Assert.Null(Sut.GetMunicipalityById(other.MunicipalityId + 1));
    }

    [Fact]
    public void UpdateMunicipality_SavesTheNewName()
    {
        // Arrange
        AddMunicipality("old");
        Context.ChangeTracker.Clear();
        MunicipalityModel municipality = NewContext().Municipalities.AsNoTracking().Single();
        municipality.Name = "renamed";

        // Act
        Sut.UpdateMunicipality(municipality);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("renamed", Assert.Single(NewContext().Municipalities).Name);
    }

    [Fact]
    public void DeleteMunicipality_RemovesTheMunicipality()
    {
        // Arrange
        MunicipalityModel doomed = AddMunicipality("doomed");
        AddMunicipality("kept");

        // Act
        Sut.DeleteMunicipality(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Municipalities).Name);
    }

    [Fact]
    public void GetPlacesCountByMunicipalityId_CountsThePlacesOfTheMunicipality()
    {
        // Arrange
        MunicipalityModel counted = AddMunicipality("counted");
        MunicipalityModel other = AddMunicipality("other");
        Save(new PlaceModel { Name = "a", MunicipalityId = counted.MunicipalityId });
        Save(new PlaceModel { Name = "b", MunicipalityId = counted.MunicipalityId });
        Save(new PlaceModel { Name = "c", MunicipalityId = other.MunicipalityId });

        // Act
        int result = Sut.GetPlacesCountByMunicipalityId(counted.MunicipalityId);

        // Assert
        Assert.Equal(2, result);
    }
}
