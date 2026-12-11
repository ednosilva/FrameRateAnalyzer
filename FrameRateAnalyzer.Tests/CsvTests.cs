using System.Globalization;
using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Tests;

public class CsvTests
{
    [Theory]
    [InlineData("RTX 4070", "RTX 4070")]
    [InlineData("Ultra; RT", "\"Ultra; RT\"")]
    [InlineData("Say \"hi\"", "\"Say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    [InlineData("1,5", "1,5")] // vírgula decimal não precisa de aspas com ";" como delimitador
    [InlineData(null, "")]
    public void Escape_QuotesOnlyWhenNeeded(string? field, string expected)
    {
        Assert.Equal(expected, CsvWriter.Escape(field, ";"));
    }

    [Fact]
    public void Write_JoinsFieldsAndEndsEachLineWithCrLf()
    {
        string csv = CsvWriter.Write([["a", "b;c"], ["1", "2"]], ";");

        Assert.Equal("a;\"b;c\"\r\n1;2\r\n", csv);
    }

    [Fact]
    public void CaptureCsvExporter_HasHeaderAndOneRowPerCapture()
    {
        var capture = new FrameRateCapture("Ryzen 7 7800X3D", "RTX 4070", "32GB", "Cyberpunk 2077", "Ultra 1440p", "",
            [TestData.Run(60, 2000), TestData.Run(61.2, 2000)], new DateTime(2026, 12, 1, 10, 30, 0));

        IList<IReadOnlyList<string>> rows = CaptureCsvExporter.CreateRows([capture], new CultureInfo("pt-BR"));

        Assert.Equal(CaptureCsvExporter.Header, rows[0]);
        Assert.Equal(
            ["Cyberpunk 2077", "Ultra 1440p", "", "Ryzen 7 7800X3D", "RTX 4070", "32GB", "2", "2,0",
             "60,6", "60,6", "60,6", "60,6", "20", "2", "2026-12-01 10:30"],
            rows[1]);
    }

    [Fact]
    public void CaptureCsvExporter_LeavesMissingLowEmpty()
    {
        var capture = new FrameRateCapture("cpu", "gpu", "mem", "game", "details", "", [TestData.Run(60, 400)], DateTime.Now);

        IReadOnlyList<string> row = CaptureCsvExporter.CreateRows([capture], CultureInfo.InvariantCulture)[1];

        Assert.Equal("", row[CaptureCsvExporter.Header.ToList().IndexOf("0.1% Low FPS")]);
    }
}
