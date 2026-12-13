using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using TravelGuideCore.Domain.MotorcycleModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositorySaveTests : RepositoryTestsBase
{
    private const string RolledBackMessage = "Failed to save changes within transaction. Transaction rolled back.";
    private const string FailedMessage = "Failed to execute SaveChangesWithTransaction.";

    private void VerifyErrorLogged()
    {
        Logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((state, _) =>
                Convert.ToString(state, CultureInfo.InvariantCulture) ==
                "Error occurred executing SaveChangesWithTransaction."),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public void NeedSaveChanges_WhenNothingWasCounted_ReturnsFalse()
    {
        // Act
        bool result = Sut.NeedSaveChanges();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void SaveChanges_PersistsTheTrackedChanges()
    {
        // Arrange
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "bmw" });

        // Act
        int result = Sut.SaveChanges();

        // Assert
        Assert.Equal(1, result);
        Assert.Single(NewContext().Motorcycles);
    }

    [Fact]
    public void SaveChangesWithTransaction_CommitsTheChanges()
    {
        // Arrange
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "bmw" });

        // Act
        int result = Sut.SaveChangesWithTransaction();

        // Assert
        Assert.Equal(1, result);
        Assert.Single(NewContext().Motorcycles);
        Assert.Null(Context.Database.CurrentTransaction);
    }

    [Fact]
    public void SaveChangesWithTransaction_WhenSavingFails_RollsBackAndThrows()
    {
        // Arrange
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "same" });
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "same" });

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => Sut.SaveChangesWithTransaction());

        // Assert
        Assert.Equal(FailedMessage, exception.Message);
        Assert.Equal(RolledBackMessage, exception.InnerException?.Message);
        Assert.Empty(NewContext().Motorcycles);
        VerifyErrorLogged();
    }

    [Fact]
    public void SaveChangesWithTransaction_WhenTheTransactionCannotStart_ThrowsWithTheOriginalError()
    {
        // Arrange
        using IDbContextTransaction openTransaction = Sut.GetTransaction();
        Sut.CreateMotorcycle(new MotorcycleModel { MotorcycleKey = "bmw" });

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => Sut.SaveChangesWithTransaction());

        // Assert
        Assert.Equal(FailedMessage, exception.Message);
        Assert.NotNull(exception.InnerException);
        Assert.NotEqual(RolledBackMessage, exception.InnerException.Message);
        VerifyErrorLogged();
    }

    [Fact]
    public void GetTransaction_StartsTheContextTransaction()
    {
        // Act
        using IDbContextTransaction transaction = Sut.GetTransaction();

        // Assert
        Assert.Same(transaction, Context.Database.CurrentTransaction);
    }
}
