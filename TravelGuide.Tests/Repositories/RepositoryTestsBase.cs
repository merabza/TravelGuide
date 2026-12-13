using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Moq;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideCore.Domain.PlaceModels;
using TravelGuideCore.Domain.PlacesByLocations;
using TravelGuideCore.Domain.UrlModels;
using TravelGuideCore.Domain.VisitModels;
using TravelGuideDbPart.Db;
using TravelGuideRepositories;

namespace TravelGuide.Tests.Repositories;

// Every test gets its own in-memory database. Sut works on Context, which the Add* helpers also use for seeding;
// NewRepository() reads through a fresh context, so it sees only saved rows and loads navigations itself.
public abstract class RepositoryTestsBase : IDisposable
{
    private readonly List<TravelGuideDbContext> _extraContexts = [];

    protected RepositoryTestsBase()
    {
        Database = new TravelGuideSqliteDatabase();
        Context = Database.NewContext();
        Sut = new TravelGuideRepository(Context, Logger.Object);
    }

    protected TravelGuideSqliteDatabase Database { get; }
    protected TravelGuideDbContext Context { get; }
    protected Mock<ILogger<TravelGuideRepository>> Logger { get; } = new();
    protected TravelGuideRepository Sut { get; }

    public void Dispose()
    {
        foreach (TravelGuideDbContext context in _extraContexts)
        {
            context.Dispose();
        }

        Context.Dispose();
        Database.Dispose();
        GC.SuppressFinalize(this);
    }

    // a context that sees only what was saved; disposed with the test
    protected TravelGuideDbContext NewContext()
    {
        TravelGuideDbContext context = Database.NewContext();
        _extraContexts.Add(context);
        return context;
    }

    protected TravelGuideRepository NewRepository()
    {
        return new TravelGuideRepository(NewContext(), Logger.Object);
    }

    protected T Save<T>(T entity) where T : class
    {
        Context.Add(entity);
        Context.SaveChanges();
        return entity;
    }

    protected LocationModel AddLocation(double latitude, double longitude)
    {
        return Save(new LocationModel { Latitude = latitude, Longitude = longitude });
    }

    protected PlaceModel AddPlace(string? name, string? address = null, EState state = EState.New)
    {
        return Save(new PlaceModel
        {
            Name = name,
            UrlNavigation = address is null
                ? null
                : new UrlModel { Url = address, UrlHashCode = address.GetDeterministicHashCode(), State = state }
        });
    }

    protected PlaceByLocation Link(PlaceModel place, LocationModel location)
    {
        return Save(new PlaceByLocation { PlaceId = place.PlaceId, LocationId = location.LocationId });
    }

    protected MotorcycleModel AddMotorcycle(string key)
    {
        return Save(new MotorcycleModel { MotorcycleKey = key });
    }

    protected VisitModel AddVisit(LocationModel location, MotorcycleModel motorcycle, DateTime visitDate)
    {
        return Save(new VisitModel
        {
            LocationId = location.LocationId, MotorcycleId = motorcycle.MotorcycleId, VisitDate = visitDate
        });
    }

    protected static DateTime Day(int day)
    {
        return new DateTime(2026, 5, day, 0, 0, 0, DateTimeKind.Unspecified);
    }
}
