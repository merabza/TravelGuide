using Xunit;

namespace TravelGuide.Tests.TestInfrastructure;

// Tests that capture the console output: Console.Out is global, so they must not run in parallel with other tests
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCollection
{
    public const string Name = "Console";
}
