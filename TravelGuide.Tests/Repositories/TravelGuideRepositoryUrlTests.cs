using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Domain.UrlGraphNodes;
using TravelGuideCore.Domain.UrlModels;
using Xunit;

namespace TravelGuide.Tests.Repositories;

public sealed class TravelGuideRepositoryUrlTests : RepositoryTestsBase
{
    private UrlModel AddUrl(string address, int hashCode = 1)
    {
        return Save(new UrlModel { Url = address, UrlHashCode = hashCode, State = EState.New });
    }

    private UrlGraphNode AddEdge(UrlModel from, UrlModel got)
    {
        return Save(new UrlGraphNode { FromUrlId = from.UrlId, GotUrlId = got.UrlId });
    }

    [Fact]
    public void GetUrlIdsByUrlHashCode_ReturnsTheUrlsWithThatHashCode()
    {
        // Arrange
        UrlModel first = AddUrl("https://a.ge/1", 5);
        UrlModel second = AddUrl("https://a.ge/2", 5);
        AddUrl("https://a.ge/3", 7);

        // Act
        Dictionary<string, int> result = Sut.GetUrlIdsByUrlHashCode(5);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(first.UrlId, result["https://a.ge/1"]);
        Assert.Equal(second.UrlId, result["https://a.ge/2"]);
    }

    [Fact]
    public void DeleteUrl_RemovesTheUrl()
    {
        // Arrange
        UrlModel doomed = AddUrl("https://a.ge/doomed");
        AddUrl("https://a.ge/kept");

        // Act
        Sut.DeleteUrl(doomed);
        Sut.SaveChanges();

        // Assert
        Assert.Equal("https://a.ge/kept", Assert.Single(NewContext().Urls).Url);
    }

    [Fact]
    public void AddUrlGraphNode_AddsTheEdge()
    {
        // Arrange
        UrlModel from = AddUrl("https://a.ge/from");
        UrlModel got = AddUrl("https://a.ge/got");

        // Act
        Sut.AddUrlGraphNode(new UrlGraphNode { FromUrlId = from.UrlId, GotUrlId = got.UrlId });
        Sut.SaveChanges();

        // Assert
        UrlGraphNode edge = Assert.Single(NewContext().UrlGraphNodes);
        Assert.Equal(from.UrlId, edge.FromUrlId);
        Assert.Equal(got.UrlId, edge.GotUrlId);
    }

    [Fact]
    public void GetAllUrlGraphNodes_ReturnsEveryEdgeUntracked()
    {
        // Arrange
        UrlModel first = AddUrl("https://a.ge/1");
        UrlModel second = AddUrl("https://a.ge/2");
        AddEdge(first, second);
        AddEdge(second, first);
        Context.ChangeTracker.Clear();

        // Act
        List<UrlGraphNode> result = Sut.GetAllUrlGraphNodes();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, edge => Assert.Equal(EntityState.Detached, Context.Entry(edge).State));
    }

    [Fact]
    public void DeleteUrlGraphNodesByUrlId_RemovesTheEdgesInBothDirections()
    {
        // Arrange
        UrlModel first = AddUrl("https://a.ge/1");
        UrlModel second = AddUrl("https://a.ge/2");
        UrlModel third = AddUrl("https://a.ge/3");
        AddEdge(first, second);
        AddEdge(third, first);
        UrlGraphNode kept = AddEdge(second, third);

        // Act
        Sut.DeleteUrlGraphNodesByUrlId(first.UrlId);
        Sut.SaveChanges();

        // Assert
        Assert.Equal(kept.UgnId, Assert.Single(NewContext().UrlGraphNodes).UgnId);
    }

    [Fact]
    public void DeleteUrlGraphNodesByUrlId_KeepsTheOtherEdges()
    {
        // Arrange
        UrlModel first = AddUrl("https://a.ge/1");
        UrlModel second = AddUrl("https://a.ge/2");
        UrlModel third = AddUrl("https://a.ge/3");
        AddEdge(second, third);
        AddEdge(third, second);

        // Act
        Sut.DeleteUrlGraphNodesByUrlId(first.UrlId);
        Sut.SaveChanges();

        // Assert
        Assert.Equal(2, NewContext().UrlGraphNodes.Count());
    }
}
