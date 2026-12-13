using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliParameters;
using Microsoft.Extensions.Logging;
using Moq;
using TravelGuide.Menu.Visits;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideCore.Domain.VisitImages;
using TravelGuideCore.Domain.VisitModels;
using TravelGuideDbPart.Db;
using TravelGuideRepositories;
using Xunit;

namespace TravelGuide.Tests.Menu.Visits;

// The cruder runs on the real repository over an in-memory SQLite database built from the real model. Rows are seeded
// and checked through contexts of their own; the cruder's context starts empty, like the app's shared one.
public sealed class VisitImageCruderTests : IDisposable
{
    // AddRecordWithKey runs only after an image file was picked on the console (CreateNewRecord) and is protected, so
    // the test calls it by reflection
#pragma warning disable S3011 // test-only access to the protected member, see the comment above
    private static readonly MethodInfo AddRecordWithKeyMethod =
        typeof(VisitImageCruder).GetMethod("AddRecordWithKey", BindingFlags.Instance | BindingFlags.NonPublic) ??
        throw new InvalidOperationException("AddRecordWithKey was not found");
#pragma warning restore S3011

    private readonly TravelGuideDbContext _context;
    private readonly TravelGuideSqliteDatabase _database = new();

    public VisitImageCruderTests()
    {
        _context = _database.NewContext();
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

    // the repository's AddVisitImage saves at once, so the cruder no longer calls SaveChanges itself
    [Fact]
    public async Task AddRecordWithKey_SavesTheImageOfTheVisit()
    {
        // Arrange
        MotorcycleModel motorcycle = Save(new MotorcycleModel { MotorcycleKey = "bmw" });
        LocationModel location = Save(new LocationModel { Latitude = 41.7, Longitude = 44.8 });
        VisitModel visit = Save(new VisitModel
        {
            LocationId = location.LocationId,
            MotorcycleId = motorcycle.MotorcycleId,
            VisitDate = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Unspecified)
        });
        var sut = new VisitImageCruder(new TravelGuideRepository(_context, Mock.Of<ILogger<TravelGuideRepository>>()),
            visit.VisitId, null);

        // Act
        await (ValueTask)AddRecordWithKeyMethod.Invoke(sut, ["photo.jpg", new TextItemData(), CancellationToken.None])!;

        // Assert
        using TravelGuideDbContext context = _database.NewContext();
        VisitImage saved = Assert.Single(context.VisitImages);
        Assert.Equal(visit.VisitId, saved.VisitId);
        Assert.Equal("photo.jpg", saved.FileName);
    }
}
