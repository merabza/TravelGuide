using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.TaskModels;
using TravelGuideCore.Domain.TaskStartPoints;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryTaskTests : RepositoryTestsBase
{
    private TaskModel AddTask(string name, params string[] startPoints)
    {
        var task = new TaskModel { TaskName = name };
        foreach (string startPoint in startPoints)
        {
            task.StartPoints.Add(new TaskStartPoint { StartPoint = startPoint });
        }

        return Save(task);
    }

    [Fact]
    public void GetTasksList_ReturnsEveryTaskWithItsStartPoints()
    {
        // Arrange
        AddTask("first", "https://a.ge/1", "https://a.ge/2");
        AddTask("second");

        // Act
        List<TaskModel> result = NewRepository().GetTasksList();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(2, result.Single(s => s.TaskName == "first").StartPoints.Count);
        Assert.Empty(result.Single(s => s.TaskName == "second").StartPoints);
    }

    [Fact]
    public void GetTaskByName_ReturnsTheNamedTaskWithItsStartPoints()
    {
        // Arrange
        AddTask("other", "https://b.ge");
        AddTask("wanted", "https://a.ge");

        // Act
        TaskModel? result = NewRepository().GetTaskByName("wanted");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("wanted", result.TaskName);
        Assert.Equal("https://a.ge", Assert.Single(result.StartPoints).StartPoint);
    }

    [Fact]
    public void GetTaskByName_WhenNameIsUnknown_ReturnsNull()
    {
        // Arrange
        AddTask("other");

        // Act
        TaskModel? result = Sut.GetTaskByName("unknown");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void CreateTask_AddsTheTask()
    {
        // Act
        Sut.CreateTask(new TaskModel { TaskName = "new" });
        Sut.SaveChanges();

        // Assert
        Assert.Equal("new", Assert.Single(NewContext().Tasks).TaskName);
    }

    [Fact]
    public void UpdateTask_SavesTheChangedName()
    {
        // Arrange
        AddTask("old");
        Context.ChangeTracker.Clear();
        TaskModel task = NewContext().Tasks.AsNoTracking().Single();
        task.TaskName = "renamed";

        // Act
        Sut.UpdateTask(task);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("renamed", Assert.Single(NewContext().Tasks).TaskName);
    }

    [Fact]
    public void DeleteTask_RemovesTheTask()
    {
        // Arrange
        TaskModel task = AddTask("doomed");
        AddTask("kept");

        // Act
        Sut.DeleteTask(task);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("kept", Assert.Single(NewContext().Tasks).TaskName);
    }

    [Fact]
    public void AddStartPoint_AddsAStartPointToTheTask()
    {
        // Arrange
        TaskModel task = AddTask("task");

        // Act
        Sut.AddStartPoint(task.TaskId, "https://a.ge");
        Sut.SaveChanges();

        // Assert
        TaskStartPoint startPoint = Assert.Single(NewContext().TaskStartPoints);
        Assert.Equal(task.TaskId, startPoint.TaskId);
        Assert.Equal("https://a.ge", startPoint.StartPoint);
    }

    [Fact]
    public void GetStartPoint_FindsTheStartPointOfTheTask()
    {
        // Arrange
        TaskModel first = AddTask("first", "https://a.ge", "https://b.ge");
        AddTask("second", "https://a.ge");

        // Act
        TaskStartPoint? result = Sut.GetStartPoint(first.TaskId, "https://b.ge");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(first.TaskId, result.TaskId);
        Assert.Equal("https://b.ge", result.StartPoint);
    }

    [Fact]
    public void GetStartPoint_WhenTheTaskHasNoSuchStartPoint_ReturnsNull()
    {
        // Arrange
        AddTask("first", "https://a.ge");
        TaskModel second = AddTask("second", "https://b.ge");

        // Act
        TaskStartPoint? result = Sut.GetStartPoint(second.TaskId, "https://a.ge");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void UpdateStartPoint_SavesTheChangedStartPoint()
    {
        // Arrange
        AddTask("task", "https://old.ge");
        TaskStartPoint startPoint = NewContext().TaskStartPoints.AsNoTracking().Single();
        startPoint.StartPoint = "https://new.ge";
        Context.ChangeTracker.Clear();

        // Act
        Sut.UpdateStartPoint(startPoint);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("https://new.ge", Assert.Single(NewContext().TaskStartPoints).StartPoint);
    }

    [Fact]
    public void DeleteStartPoint_RemovesTheStartPoint()
    {
        // Arrange
        TaskModel task = AddTask("task", "https://a.ge", "https://b.ge");
        TaskStartPoint doomed = task.StartPoints.Single(s => s.StartPoint == "https://a.ge");

        // Act
        Sut.DeleteStartPoint(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("https://b.ge", Assert.Single(NewContext().TaskStartPoints).StartPoint);
    }
}
