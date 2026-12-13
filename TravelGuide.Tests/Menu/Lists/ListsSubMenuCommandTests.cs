using System;
using System.Net.Http;
using AppCliTools.CliMenu;
using Moq;
using TravelGuide.Menu.Lists;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideRepoInterfaces;
using Xunit;

namespace TravelGuide.Tests.Menu.Lists;

[Collection(ConsoleCollection.Name)]
public sealed class ListsSubMenuCommandTests
{
    private readonly Mock<ITravelGuideRepositoryCreatorFactory> _factory = new();
    private readonly ListsSubMenuCommand _sut;

    public ListsSubMenuCommandTests()
    {
        _sut = new ListsSubMenuCommand(_factory.Object, Mock.Of<IHttpClientFactory>());
    }

    [Fact]
    public void Constructor_CreatesTheListsSubMenuCommand()
    {
        // Assert
        Assert.Equal("Lists", _sut.Name);
        Assert.Equal(EMenuAction.LoadSubMenu, _sut.MenuActionOnBodySuccess);
    }

    [Theory]
    [InlineData("Motorcycles")]
    [InlineData("Places")]
    [InlineData("Regions")]
    [InlineData("Municipalities")]
    [InlineData("Categories")]
    [InlineData("Tags")]
    [InlineData("FromPoints")]
    [InlineData("Min Distance Times")]
    [InlineData("Exit to Main menu")]
    public void GetSubMenu_ContainsEveryListEditor(string itemName)
    {
        // Arrange
        _factory.Setup(f => f.GetTravelGuideRepository()).Returns(Mock.Of<ITravelGuideRepository>());

        // Act
        CliMenuSet result = _sut.GetSubMenu();

        // Assert
        Assert.Equal("Lists", result.Caption);
        Assert.NotNull(result.GetMenuItemWithName(itemName));
    }

    [Fact]
    public void GetSubMenu_WhenTheRepositoryIsUnavailable_ContainsOnlyTheExit()
    {
        // Arrange
        _factory.Setup(f => f.GetTravelGuideRepository()).Throws(new InvalidOperationException("no database"));

        // Act
        CliMenuSet result = _sut.GetSubMenu();

        // Assert
        Assert.NotNull(result.GetMenuItemWithName("Exit to Main menu"));
        Assert.Null(result.GetMenuItemWithName("Motorcycles"));
        Assert.Null(result.GetMenuItemWithName("Min Distance Times"));
    }

    [Fact]
    public void GetSubMenu_WhenTheRepositoryIsUnavailable_ReportsTheError()
    {
        // Arrange
        _factory.Setup(f => f.GetTravelGuideRepository()).Throws(new InvalidOperationException("no database"));
        using var console = new ConsoleOutputCapture();

        // Act
        _sut.GetSubMenu();

        // Assert
        Assert.Contains("no database", console.Text, StringComparison.Ordinal);
    }}
