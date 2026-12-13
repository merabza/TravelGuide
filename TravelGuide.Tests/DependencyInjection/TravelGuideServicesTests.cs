using System.Collections.Generic;
using System.Linq;
using AppCliTools.CliTools.Services.MenuBuilder;
using DoTravelGuide.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ParametersManagement.LibDatabaseParameters;
using ParametersManagement.LibParameters;
using SystemTools.SharedKernel;
using SystemTools.SystemToolsShared;
using TravelGuide.DependencyInjection;
using TravelGuideCore.Application.Abstractions;
using TravelGuideDbPart.Db;
using TravelGuideRepoInterfaces;
using TravelGuideRepositories;
using Xunit;

namespace TravelGuide.Tests.DependencyInjection;

// The contexts are only created, never opened: no database is needed
public sealed class TravelGuideServicesTests
{
    private const string ConnectionName = "Main";

    private static TravelGuideParameters ParametersWithSqlServer()
    {
        return new TravelGuideParameters
        {
            DatabaseParameters = new DatabaseParameters
            {
                DbConnectionName = ConnectionName, DatabaseName = "TravelGuideTest", CommandTimeOut = 120
            },
            DatabaseServerConnections = new Dictionary<string, DatabaseServerConnectionData>
            {
                [ConnectionName] = new()
                {
                    DatabaseServerProvider = EDatabaseProvider.SqlServer,
                    ServerAddress = "(local)",
                    WindowsNtIntegratedSecurity = true,
                    TrustServerCertificate = true
                }
            }
        };
    }

    private static ServiceCollection AddServices(TravelGuideParameters parameters)
    {
        var services = new ServiceCollection();
        services.AddServices("TravelGuideTests", parameters, "TravelGuideTests.json");
        return services;
    }

    private static bool IsRegistered<TService, TImplementation>(IServiceCollection services,
        ServiceLifetime lifetime)
    {
        return services.Any(d =>
            d.ServiceType == typeof(TService) && d.ImplementationType == typeof(TImplementation) &&
            d.Lifetime == lifetime);
    }

    [Fact]
    public void AddServices_ReturnsTheSameServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        IServiceCollection result = services.AddServices("TravelGuideTests", new TravelGuideParameters(), "x.json");

        // Assert
        Assert.Same(services, result);
    }

    [Fact]
    public void AddServices_RegistersTheRepositoryAndTheMenu()
    {
        // Act
        ServiceCollection services = AddServices(new TravelGuideParameters());

        // Assert
        Assert.True(IsRegistered<ITravelGuideRepository, TravelGuideRepository>(services, ServiceLifetime.Scoped));
        Assert.True(IsRegistered<ITravelGuideRepositoryCreatorFactory, TravelGuideRepositoryCreatorFactory>(services,
            ServiceLifetime.Singleton));
        Assert.True(IsRegistered<IMenuBuilder, TravelGuideMenuBuilder>(services, ServiceLifetime.Singleton));
    }

    [Fact]
    public void AddServices_WithSqlServerDatabase_RegistersTheDomainEventsDispatcher()
    {
        // Act
        ServiceCollection services = AddServices(ParametersWithSqlServer());

        // Assert
        Assert.True(IsRegistered<IDomainEventsDispatcher, DomainEventsDispatcher>(services, ServiceLifetime.Scoped));
    }

    [Fact]
    public void AddServices_WithSqlServerDatabase_ResolvesOneContextForBothServiceTypes()
    {
        // Arrange
        using ServiceProvider provider = AddServices(ParametersWithSqlServer()).BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        // Act
        var context = scope.ServiceProvider.GetRequiredService<TravelGuideDbContext>();
        var applicationContext = scope.ServiceProvider.GetRequiredService<ITravelGuideApplicationDbContext>();

        // Assert
        Assert.Same(context, applicationContext);
        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
    }

    [Fact]
    public void AddServices_WithSqlServerDatabase_UsesTheCommandTimeoutOfTheParameters()
    {
        // Arrange
        using ServiceProvider provider = AddServices(ParametersWithSqlServer()).BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        // Act
        var context = scope.ServiceProvider.GetRequiredService<TravelGuideDbContext>();

        // Assert
        Assert.Equal(120, context.Database.GetCommandTimeout());
    }

    [Fact]
    public void AddServices_WithoutDatabaseParameters_RegistersNoDatabase()
    {
        // Act
        ServiceCollection services = AddServices(new TravelGuideParameters());

        // Assert
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(TravelGuideDbContext));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(ITravelGuideApplicationDbContext));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IDomainEventsDispatcher));
    }

    [Fact]
    public void AddServices_NamesTheApplication()
    {
        // Arrange
        using ServiceProvider provider = AddServices(new TravelGuideParameters()).BuildServiceProvider();

        // Act
        var application = provider.GetRequiredService<IApplication>();

        // Assert
        Assert.Equal("TravelGuideTests", application.AppName);
    }

    [Fact]
    public void AddServices_GivesTheParametersManagerTheParametersAndTheirFile()
    {
        // Arrange
        var parameters = new TravelGuideParameters();
        using ServiceProvider provider = AddServices(parameters).BuildServiceProvider();

        // Act
        var parametersManager = provider.GetRequiredService<IParametersManager>();

        // Assert
        Assert.Same(parameters, parametersManager.Parameters);
        Assert.Equal("TravelGuideTests.json", parametersManager.ParametersFileName);
    }}
