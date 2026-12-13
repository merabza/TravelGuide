using System;
using System.Net.Http;
using System.Threading.Tasks;
using AppCliTools.CliMenu;
using Moq;
using ParametersManagement.LibParameters;
using TravelGuide.Menu.Visits;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain.FromPointModels;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideRepoInterfaces;
using Xunit;

namespace TravelGuide.Tests.Menu.Visits;

// After a start point exists the command asks for it, the road time and the visits count on the console, which the
// test host does not have; the tests therefore cover the paths that end before the first question.
[Collection(ConsoleCollection.Name)]
public sealed class RecommendedVisitsCommandTests
{
    private readonly Mock<ITravelGuideRepositoryCreatorFactory> _factory = new();
    private readonly Mock<ITravelGuideRepository> _repository = new();
    private readonly RecommendedVisitsCommand _sut;

    public RecommendedVisitsCommandTests()
    {
        _factory.Setup(f => f.GetTravelGuideRepository()).Returns(_repository.Object);
        _sut = new RecommendedVisitsCommand(Mock.Of<IParametersManager>(), _factory.Object,
            Mock.Of<IHttpClientFactory>());
    }

    [Fact]
    public void Constructor_CreatesTheRecommendedVisitsCommand()
    {
        // Assert
        Assert.Equal("Recommended Visits", _sut.Name);
        Assert.Equal(EMenuAction.LoadSubMenu, _sut.MenuActionOnBodySuccess);
    }

    [Fact]
    public async Task Run_WhenThereIsNoFromPoint_FailsBeforeReadingTheRoadTimes()
    {
        // Arrange
        _repository.Setup(r => r.GetFromPointsList()).Returns([]);

        // Act
        await _sut.Run();

        // Assert
        Assert.Equal(_sut.MenuActionOnBodyFail, _sut.MenuAction);
        _repository.Verify(r => r.GetMinDistanceTimes(), Times.Never);
    }

    [Fact]
    public async Task Run_WhenNoFromPointHasALocation_FailsBeforeReadingTheRoadTimes()
    {
        // Arrange
        _repository.Setup(r => r.GetFromPointsList()).Returns([new FromPointModel { Name = "Tbilisi" }]);

        // Act
        await _sut.Run();

        // Assert
        Assert.Equal(_sut.MenuActionOnBodyFail, _sut.MenuAction);
        _repository.Verify(r => r.GetMinDistanceTimes(), Times.Never);
    }

    [Fact]
    public void GetSubMenu_WithoutAStartPoint_ContainsOnlyTheExit()
    {
        // Act
        CliMenuSet result = _sut.GetSubMenu();

        // Assert
        Assert.Equal("Recommended Visits", result.Caption);
        Assert.NotNull(result.GetMenuItemWithName("Exit to Visits menu"));
        _factory.Verify(f => f.GetTravelGuideRepository(), Times.Never);
    }

    [Fact]
    public async Task Run_WhenNoFromPointHasALocation_ReportsIt()
    {
        // Arrange
        _repository.Setup(r => r.GetFromPointsList()).Returns([new FromPointModel { Name = "Tbilisi" }]);
        using var console = new ConsoleOutputCapture();

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains("No FromPoints with Location found", console.Text, StringComparison.Ordinal);
    }

    // the question cannot be answered in the test host: the command stops there without failing its body
    [Fact]
    public async Task Run_WhenAFromPointHasALocation_AsksForTheStartPoint()
    {
        // Arrange
        _repository.Setup(r => r.GetFromPointsList()).Returns(
        [
            new FromPointModel
            {
                Name = "Tbilisi", LocationNavigation = new LocationModel { Latitude = 41.7, Longitude = 44.8 }
            }
        ]);
        using var console = new ConsoleOutputCapture();

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains("Select for Start Point [Tbilisi]", console.Text, StringComparison.Ordinal);
        Assert.Equal(EMenuAction.Nothing, _sut.MenuAction);
        _repository.Verify(r => r.GetMinDistanceTimes(), Times.Never);
    }

    [Fact]
    public void GetSubMenu_WithoutAStartPoint_ReportsIt()
    {
        // Arrange
        using var console = new ConsoleOutputCapture();

        // Act
        _sut.GetSubMenu();

        // Assert
        Assert.Contains("Start Point is not selected", console.Text, StringComparison.Ordinal);
    }}
