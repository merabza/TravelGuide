using System;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using SystemTools.SharedKernel;
using TravelGuideDbPart.Db;

namespace TravelGuide.Tests.TestInfrastructure;

// In-memory SQLite database created from the real TravelGuideDbContext model (foreign keys and unique indexes
// included). The connection stays open while the object lives, so every context from NewContext() sees the same data.
public sealed class TravelGuideSqliteDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<TravelGuideDbContext> _options;

    public TravelGuideSqliteDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=True");
        _connection.Open();
        _options = new DbContextOptionsBuilder<TravelGuideDbContext>().UseSqlite(_connection).Options;

        using TravelGuideDbContext context = NewContext();
        context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    public TravelGuideDbContext NewContext()
    {
        return new TravelGuideDbContext(_options, Mock.Of<IDomainEventsDispatcher>());
    }
}
