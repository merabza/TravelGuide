using System.Net.Http;
using AppCliTools.CliMenu;
using DoTravelGuide.Models;
using Microsoft.Extensions.Logging;
using Moq;
using ParametersManagement.LibParameters;
using SystemTools.SystemToolsShared;
using TravelGuide.Menu.TravelGuideParametersEdit;
using Xunit;

namespace TravelGuide.Tests.Menu.TravelGuideParametersEdit;

public sealed class TravelGuideParametersEditorTests
{
    private static TravelGuideParametersEditor CreateEditor()
    {
        var parameters = new TravelGuideParameters();
        var parametersManager = new Mock<IParametersManager>();
        parametersManager.Setup(m => m.Parameters).Returns(parameters);
        return new TravelGuideParametersEditor(Mock.Of<IApplication>(), Mock.Of<ILogger>(),
            Mock.Of<IHttpClientFactory>(), parameters, parametersManager.Object);
    }

    [Fact]
    public void Constructor_NamesTheEditor()
    {
        // Act
        TravelGuideParametersEditor result = CreateEditor();

        // Assert
        Assert.Equal("Travel Guide Parameters Editor", result.Name);
    }

    [Theory]
    [InlineData("Log Folder")]
    [InlineData("Database Server Connections")]
    [InlineData("Database Parameters")]
    [InlineData("Smart Schemas")]
    [InlineData("Order Visits By")]
    public void GetParametersMainMenu_ContainsTheParameterEditors(string fieldName)
    {
        // Act
        CliMenuSet result = CreateEditor().GetParametersMainMenu();

        // Assert
        Assert.NotNull(result.GetMenuItemWithName(fieldName));
    }

    // the road time intervals moved from the parameters to the MinDistanceTimes table (Lists menu)
    [Fact]
    public void GetParametersMainMenu_HasNoMinDistanceTimesEditor()
    {
        // Act
        CliMenuSet result = CreateEditor().GetParametersMainMenu();

        // Assert
        Assert.Null(result.GetMenuItemWithName("Min Distance Times"));
    }

    // the visit photos are kept on the riga server and managed on the site only (TravelGuide#2, stage 4)
    [Fact]
    public void GetParametersMainMenu_HasNoImagesFolderEditor()
    {
        // Act
        CliMenuSet result = CreateEditor().GetParametersMainMenu();

        // Assert
        Assert.Null(result.GetMenuItemWithName("Images Folder Path"));
    }
}
