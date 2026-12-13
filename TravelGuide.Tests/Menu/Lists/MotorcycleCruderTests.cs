using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliMenu;
using Microsoft.Extensions.Logging;
using Moq;
using TravelGuide.Menu.Lists;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideCore.Domain.VisitImages;
using TravelGuideCore.Domain.VisitModels;
using TravelGuideDbPart.Db;
using TravelGuideRepositories;
using Xunit;

namespace TravelGuide.Tests.Menu.Lists;

// The cruder runs on the real repository over an in-memory SQLite database built from the real model, so deletes meet
// the real foreign keys: until the VisitsNoCascadeDelete migration Visits.MotorcycleId was ON DELETE CASCADE and
// removing a Motorcycles row silently took the motorcycle's visits and their image rows with it; since then the
// database rejects such a delete. Rows are seeded and checked through contexts of their own; the cruder's context
// starts empty, like the app's shared one.
[Collection(ConsoleCollection.Name)]
public sealed class MotorcycleCruderTests : IDisposable
{
    // Under fieldKeyFromItem the framework passes a random Guid as the record key of a new record
    private const string NewRecordKey = "0f8fad5b-d9cb-469f-a165-70867728950e";

    // The record menu's field editors edit the record that GetItemByName returns, RemoveRecordWithKey runs only after
    // a console confirmation (DeleteRecord) and AddRecordWithKey only after console input (CreateNewRecord): all three
    // are protected, so the tests call them by reflection
#pragma warning disable S3011 // test-only access to the protected members, see the comment above
    private static readonly MethodInfo GetItemByNameMethod =
        typeof(MotorcycleCruder).GetMethod("GetItemByName", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("GetItemByName was not found");

    private static readonly MethodInfo RemoveRecordWithKeyMethod =
        typeof(MotorcycleCruder).GetMethod("RemoveRecordWithKey", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("RemoveRecordWithKey was not found");

    private static readonly MethodInfo AddRecordWithKeyMethod =
        typeof(MotorcycleCruder).GetMethod("AddRecordWithKey", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("AddRecordWithKey was not found");
#pragma warning restore S3011

    private readonly TravelGuideDbContext _context;
    private readonly TravelGuideSqliteDatabase _database = new();
    private readonly MotorcycleCruder _sut;

    public MotorcycleCruderTests()
    {
        _context = _database.NewContext();
        _sut = new MotorcycleCruder(new TravelGuideRepository(_context, Mock.Of<ILogger<TravelGuideRepository>>()));
    }

    public void Dispose()
    {
        _context.Dispose();
        _database.Dispose();
    }

    private T Save<T>(T entity) where T : class
    {
        using TravelGuideDbContext context = _database.NewContext();
        context.Add(entity);
        context.SaveChanges();
        return entity;
    }

    // a motorcycle with two visits, the first of them with a photo
    private MotorcycleModel AddMotorcycleWithVisits(string key)
    {
        MotorcycleModel motorcycle = Save(new MotorcycleModel { MotorcycleKey = key, Manufacturer = "BMW" });
        LocationModel location = Save(new LocationModel { Latitude = 41.7, Longitude = 44.8 });
        VisitModel visit = Save(new VisitModel
        {
            LocationId = location.LocationId,
            MotorcycleId = motorcycle.MotorcycleId,
            VisitDate = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Unspecified)
        });
        Save(new VisitModel
        {
            LocationId = location.LocationId,
            MotorcycleId = motorcycle.MotorcycleId,
            VisitDate = new DateTime(2026, 5, 2, 0, 0, 0, DateTimeKind.Unspecified)
        });
        Save(new VisitImage { VisitId = visit.VisitId, FileName = "photo.jpg" });
        return motorcycle;
    }

    // the two visits and the photo are still there, and so is the motorcycle under its id
    private void AssertMotorcycleAndVisitsKept(MotorcycleModel motorcycle)
    {
        using TravelGuideDbContext context = _database.NewContext();
        Assert.Equal(2, context.Visits.Count());
        Assert.Single(context.VisitImages);
        Assert.Equal(motorcycle.MotorcycleId, Assert.Single(context.Motorcycles).MotorcycleId);
    }

    private MotorcycleItem GetRecord(string key)
    {
        return Assert.IsType<MotorcycleItem>(GetItemByNameMethod.Invoke(_sut, [key, true]));
    }

    private async Task AddRecord(MotorcycleItem record)
    {
        await (ValueTask)AddRecordWithKeyMethod.Invoke(_sut, [NewRecordKey, record, CancellationToken.None])!;
    }

    private string[] GetSavedKeys()
    {
        using TravelGuideDbContext context = _database.NewContext();
        return [.. context.Motorcycles.OrderBy(o => o.MotorcycleKey).Select(s => s.MotorcycleKey)];
    }

    // the key is a field of the record: the editor renames through it in place, and the Record Name item, whose rename
    // removes the record and adds a new one, is not offered
    [Fact]
    public void GetItemMenu_OffersTheKeyAsAFieldInsteadOfTheRecordName()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "bmw" });

        // Act
        CliMenuSet result = _sut.GetItemMenu("bmw");

        // Assert
        Assert.NotNull(result.GetMenuItemWithName("Motorcycle Key"));
        Assert.Null(result.GetMenuItemWithName("Record Name"));
    }

    // the Motorcycle Key field editor, like Edit All fields in sequence, changes the key on the record it got from the
    // cruder and hands the record to UpdateRecordWithKey
    [Fact]
    public async Task UpdateRecordWithKey_WithANewKey_RenamesTheMotorcycleInPlace()
    {
        // Arrange
        MotorcycleModel bmw = AddMotorcycleWithVisits("bmw");
        MotorcycleItem record = GetRecord("bmw");
        record.MotorcycleKey = "honda";

        // Act
        await _sut.UpdateRecordWithKey("bmw", record);

        // Assert
        AssertMotorcycleAndVisitsKept(bmw);
        using TravelGuideDbContext context = _database.NewContext();
        MotorcycleModel saved = Assert.Single(context.Motorcycles);
        Assert.Equal("honda", saved.MotorcycleKey);
        Assert.Equal("BMW", saved.Manufacturer);
    }

    // a changed key sends the field editor back to the list, which is rebuilt: the record menu of the old key is stale
    [Fact]
    public void CheckRecordKeyChanged_AfterTheKeyWasEdited_ReturnsTrue()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "bmw" });
        MotorcycleItem record = GetRecord("bmw");
        record.MotorcycleKey = "honda";

        // Act & Assert
        Assert.True(_sut.CheckRecordKeyChanged("bmw", record));
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenTheKeyIsTaken_ReportsItAndChangesNothing()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "bmw" });
        Save(new MotorcycleModel { MotorcycleKey = "honda" });
        MotorcycleItem record = GetRecord("bmw");
        record.MotorcycleKey = "honda";
        using var console = new ConsoleOutputCapture();

        // Act
        await _sut.UpdateRecordWithKey("bmw", record);

        // Assert
        Assert.Contains("Motorcycle with key honda already exists", console.Text, StringComparison.Ordinal);
        Assert.Equal(["bmw", "honda"], GetSavedKeys());
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenTheKeyIsEmpty_ReportsItAndChangesNothing()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "bmw" });
        MotorcycleItem record = GetRecord("bmw");
        record.MotorcycleKey = string.Empty;
        using var console = new ConsoleOutputCapture();

        // Act
        await _sut.UpdateRecordWithKey("bmw", record);

        // Assert
        Assert.Contains("Motorcycle key is required", console.Text, StringComparison.Ordinal);
        Assert.Equal(["bmw"], GetSavedKeys());
    }

    [Fact]
    public async Task AddRecordWithKey_SavesTheMotorcycleUnderTheKeyOfTheRecord()
    {
        // Act
        await AddRecord(new MotorcycleItem { MotorcycleKey = "bmw", Manufacturer = "BMW", ReleaseYear = 2020 });

        // Assert
        using TravelGuideDbContext context = _database.NewContext();
        MotorcycleModel saved = Assert.Single(context.Motorcycles);
        Assert.Equal("bmw", saved.MotorcycleKey);
        Assert.Equal("BMW", saved.Manufacturer);
        Assert.Equal(2020, saved.ReleaseYear);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenTheKeyIsTaken_ReportsItAndAddsNothing()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "bmw" });
        using var console = new ConsoleOutputCapture();

        // Act
        await AddRecord(new MotorcycleItem { MotorcycleKey = "bmw" });

        // Assert
        Assert.Contains("Motorcycle with key bmw already exists", console.Text, StringComparison.Ordinal);
        Assert.Equal(["bmw"], GetSavedKeys());
    }

    // ChangeRecordKey is the framework's remove + add rename behind the Record Name item, which the editor offered
    // until the key became a field; its removal cascaded to every visit of the motorcycle
    [Fact]
    public async Task ChangeRecordKey_WhenTheMotorcycleHasVisits_KeepsTheMotorcycleAndItsVisits()
    {
        // Arrange
        MotorcycleModel bmw = AddMotorcycleWithVisits("bmw");

        // Act
        await _sut.ChangeRecordKey("bmw", "honda");

        // Assert
        AssertMotorcycleAndVisitsKept(bmw);
    }

    [Fact]
    public async Task RemoveRecordWithKey_WhenTheMotorcycleHasVisits_ReportsItAndDeletesNothing()
    {
        // Arrange
        MotorcycleModel bmw = AddMotorcycleWithVisits("bmw");
        using var console = new ConsoleOutputCapture();

        // Act
        await (ValueTask)RemoveRecordWithKeyMethod.Invoke(_sut, ["bmw", CancellationToken.None])!;

        // Assert
        AssertMotorcycleAndVisitsKept(bmw);
        Assert.Contains("Motorcycle bmw is used by 2 visits and cannot be deleted", console.Text,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveRecordWithKey_WhenTheMotorcycleHasNoVisits_DeletesIt()
    {
        // Arrange
        Save(new MotorcycleModel { MotorcycleKey = "doomed" });
        Save(new MotorcycleModel { MotorcycleKey = "kept" });

        // Act
        await (ValueTask)RemoveRecordWithKeyMethod.Invoke(_sut, ["doomed", CancellationToken.None])!;

        // Assert
        using TravelGuideDbContext context = _database.NewContext();
        Assert.Equal("kept", Assert.Single(context.Motorcycles).MotorcycleKey);
    }
}
