using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters;
using Moq;
using TravelGuide.Menu.Lists;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain.MinDistanceTimeModels;
using TravelGuideRepoInterfaces;
using Xunit;

namespace TravelGuide.Tests.Menu.Lists;

// The cruder reaches the repository through the public Cruder API: GetKeys, GetListMenu, ContainsRecordWithKey and
// ChangeRecordKey (which removes the old record and adds the new one). New records are named by console input, which
// the test host does not have.
[Collection(ConsoleCollection.Name)]
public sealed class MinDistanceTimeCruderTests
{
    // RemoveRecordWithKey gets only keys of existing records through the public API, and CreateNewItem runs only
    // after a console question: both are protected overrides, so the tests call them by reflection
#pragma warning disable S3011 // test-only access to the protected overrides, see the comment above
    private static readonly MethodInfo RemoveRecordWithKeyMethod =
        typeof(MinDistanceTimeCruder).GetMethod("RemoveRecordWithKey", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("RemoveRecordWithKey was not found");

    private static readonly MethodInfo CreateNewItemMethod =
        typeof(MinDistanceTimeCruder).GetMethod("CreateNewItem", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("CreateNewItem was not found");
#pragma warning restore S3011
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);
    private static readonly TimeSpan TwoHours = TimeSpan.FromHours(2);

    private readonly Mock<ITravelGuideRepository> _repository = new();
    private readonly MinDistanceTimeCruder _sut;

    public MinDistanceTimeCruderTests()
    {
        _sut = new MinDistanceTimeCruder(_repository.Object);
    }

    private void SetupTimes(params TimeSpan[] times)
    {
        _repository.Setup(r => r.GetMinDistanceTimes()).Returns([.. times]);
    }

    [Fact]
    public void Constructor_NamesTheRecords()
    {
        // Assert
        Assert.Equal("Min Distance Time", _sut.CrudName);
        Assert.Equal("Min Distance Times", _sut.CrudNamePlural);
    }

    [Theory]
    [InlineData(0, 0, "00:00")]
    [InlineData(1, 30, "01:30")]
    [InlineData(13, 5, "13:05")]
    public void GetKey_FormatsHoursAndMinutes(int hours, int minutes, string expected)
    {
        // Act
        string result = MinDistanceTimeCruder.GetKey(new TimeSpan(hours, minutes, 0));

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetKeys_ReturnsOneKeyPerTimeOfTheRepository()
    {
        // Arrange
        SetupTimes(TwoHours, OneHour, new TimeSpan(1, 0, 30));

        // Act
        List<string> result = _sut.GetKeys();

        // Assert
        Assert.Equal(["01:00", "02:00"], result);
    }

    [Fact]
    public void GetKeys_WhenTheRepositoryFails_ReturnsNoKeys()
    {
        // Arrange
        _repository.Setup(r => r.GetMinDistanceTimes()).Throws(new InvalidOperationException("no database"));

        // Act
        List<string> result = _sut.GetKeys();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void GetListMenu_ListsEveryTimeAfterTheNewRecordCommand()
    {
        // Arrange
        SetupTimes(OneHour, TwoHours);

        // Act
        CliMenuSet result = _sut.GetListMenu();

        // Assert
        Assert.NotNull(result.GetMenuItemWithName("New Min Distance Time"));
        Assert.NotNull(result.GetMenuItemWithName("01:00"));
        Assert.NotNull(result.GetMenuItemWithName("02:00"));
    }

    [Fact]
    public void ContainsRecordWithKey_WhenTheTimeExists_ReturnsTrue()
    {
        // Arrange
        SetupTimes(OneHour, TwoHours);

        // Act & Assert
        Assert.True(_sut.ContainsRecordWithKey("02:00"));
    }

    [Fact]
    public void ContainsRecordWithKey_WhenTheTimeIsMissing_ReturnsFalse()
    {
        // Arrange
        SetupTimes(OneHour);

        // Act & Assert
        Assert.False(_sut.ContainsRecordWithKey("02:00"));
    }

    [Fact]
    public async Task ChangeRecordKey_ReplacesTheTimeInTheRepository()
    {
        // Arrange
        var oldRecord = new MinDistanceTimeModel { MinDistanceTime = OneHour };
        SetupTimes(OneHour);
        _repository.Setup(r => r.GetMinDistanceTime(OneHour)).Returns(oldRecord);

        // Act
        bool result = await _sut.ChangeRecordKey("01:00", "02:00");

        // Assert
        Assert.True(result);
        _repository.Verify(r => r.DeleteMinDistanceTime(oldRecord), Times.Once);
        _repository.Verify(r => r.CreateMinDistanceTime(It.Is<MinDistanceTimeModel>(m => m.MinDistanceTime == TwoHours)),
            Times.Once);
        _repository.Verify(r => r.SaveChanges(), Times.Exactly(2));
    }

    [Fact]
    public async Task ChangeRecordKey_WhenTheRecordIsMissingInTheRepository_Throws()
    {
        // Arrange
        SetupTimes(OneHour);

        // Act
        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ChangeRecordKey("01:00", "02:00").AsTask());

        // Assert
        Assert.Equal("Min Distance Time 01:00 not found", exception.Message);
        _repository.Verify(r => r.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task ChangeRecordKey_WhenTheNewKeyIsNotATime_RemovesTheOldTimeOnly()
    {
        // Arrange
        var oldRecord = new MinDistanceTimeModel { MinDistanceTime = OneHour };
        SetupTimes(OneHour);
        _repository.Setup(r => r.GetMinDistanceTime(OneHour)).Returns(oldRecord);

        // Act
        await _sut.ChangeRecordKey("01:00", "later");

        // Assert
        _repository.Verify(r => r.DeleteMinDistanceTime(oldRecord), Times.Once);
        _repository.Verify(r => r.CreateMinDistanceTime(It.IsAny<MinDistanceTimeModel>()), Times.Never);
        _repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public void GetKeys_WhenTheRepositoryFails_ReportsTheError()
    {
        // Arrange
        _repository.Setup(r => r.GetMinDistanceTimes()).Throws(new InvalidOperationException("no database"));
        using var console = new ConsoleOutputCapture();

        // Act
        _sut.GetKeys();

        // Assert
        Assert.Contains("no database", console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChangeRecordKey_WhenTheNewKeyIsNotATime_ReportsTheInvalidKey()
    {
        // Arrange
        SetupTimes(OneHour);
        _repository.Setup(r => r.GetMinDistanceTime(OneHour)).Returns(new MinDistanceTimeModel());
        using var console = new ConsoleOutputCapture();

        // Act
        await _sut.ChangeRecordKey("01:00", "later");

        // Assert
        Assert.Contains("later is not valid Min Distance Time", console.Text, StringComparison.Ordinal);
    }

    // the key is the record name and the time is its only data: no sequence of fields to edit
    [Fact]
    public void GetItemMenu_OffersDeleteAndTheRecordNameButNoEditInSequence()
    {
        // Arrange
        SetupTimes(OneHour);

        // Act
        CliMenuSet result = _sut.GetItemMenu("01:00");

        // Assert
        Assert.NotNull(result.GetMenuItemWithName("Delete this record"));
        Assert.NotNull(result.GetMenuItemWithName("Record Name"));
        Assert.Null(result.GetMenuItemWithName("Edit All fields in sequence"));
    }

    [Fact]
    public async Task RemoveRecordWithKey_WhenTheKeyIsNotATime_ReportsItAndRemovesNothing()
    {
        // Arrange
        using var console = new ConsoleOutputCapture();

        // Act
        await (ValueTask)RemoveRecordWithKeyMethod.Invoke(_sut, ["later", CancellationToken.None])!;

        // Assert
        Assert.Contains("later is not valid Min Distance Time", console.Text, StringComparison.Ordinal);
        _repository.Verify(r => r.DeleteMinDistanceTime(It.IsAny<MinDistanceTimeModel>()), Times.Never);
        _repository.Verify(r => r.SaveChanges(), Times.Never);
    }

    [Fact]
    public void CreateNewItem_ReturnsAnEmptyTextItem()
    {
        // Act
        object? result = CreateNewItemMethod.Invoke(_sut, [null, null]);

        // Assert
        Assert.Null(Assert.IsType<TextItemData>(result).Text);
    }}
