using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using TravelGuide.Tests.TestInfrastructure;
using TravelGuideCore.Domain.MinDistanceTimeModels;
using TravelGuideDbPart.Db;
using TravelGuideRepositories;
using Xunit;

namespace TravelGuide.Tests.Repositories;

// runs on the local SQL Server inside a transaction that Dispose rolls back
public sealed class TravelGuideRepositoryMinDistanceTimesSqlServerTests : IClassFixture<SqlServerDatabaseFixture>,
    IDisposable
{
    private readonly TravelGuideDbContext _context;
    private readonly TravelGuideRepository _sut;
    private readonly IDbContextTransaction _transaction;

    public TravelGuideRepositoryMinDistanceTimesSqlServerTests(SqlServerDatabaseFixture fixture)
    {
        _context = fixture.NewContext();
        _transaction = _context.Database.BeginTransaction();
        _sut = new TravelGuideRepository(_context, NullLogger<TravelGuideRepository>.Instance);
    }

    public void Dispose()
    {
        _transaction.Dispose();
        _context.Dispose();
    }

    [Fact]
    public void GetMinDistanceTimes_ReturnsTheTimesInAscendingOrder()
    {
        // Arrange
        _context.MinDistanceTimes.AddRange(new MinDistanceTimeModel { MinDistanceTime = TimeSpan.FromHours(3) },
            new MinDistanceTimeModel { MinDistanceTime = TimeSpan.FromHours(1) });
        _context.SaveChanges();
        TimeSpan[] expected = [TimeSpan.FromHours(1), TimeSpan.FromHours(3)];

        // Act
        List<TimeSpan> result = _sut.GetMinDistanceTimes();

        // Assert
        Assert.Equal(expected, result);
    }
}
