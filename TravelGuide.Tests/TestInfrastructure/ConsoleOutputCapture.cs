using System;
using System.Globalization;
using System.IO;

namespace TravelGuide.Tests.TestInfrastructure;

// Redirects Console.Out while it lives; use it only in tests of the ConsoleCollection
public sealed class ConsoleOutputCapture : IDisposable
{
    private readonly TextWriter _originalOut;
    private readonly StringWriter _writer = new(CultureInfo.InvariantCulture);

    public ConsoleOutputCapture()
    {
        _originalOut = Console.Out;
        Console.SetOut(_writer);
    }

    public string Text => _writer.ToString();

    public void Dispose()
    {
        Console.SetOut(_originalOut);
        _writer.Dispose();
    }
}
