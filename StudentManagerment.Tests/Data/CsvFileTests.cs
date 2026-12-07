using System.Text;
using StudentManagerment.Data;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Data;

public sealed class CsvFileTests
{
    [Fact]
    public void WriteAndRead_RoundTripsSpecialCharactersAndMultilineValues()
    {
        using var temp = new TempDirectoryScope();
        var path = Path.Combine(temp.Path, "sample.csv");
        string[] headers = ["Id", "Name", "Notes"];
        List<string[]> rows =
        [
            ["1", "Nguyen, \"Minh\" Anh", "Line 1\nLine 2"],
            ["2", string.Empty, "Plain value"]
        ];

        CsvFile.Write(path, headers, rows);
        var records = CsvFile.Read(path);

        Assert.Equal(3, records.Count);
        Assert.Equal(headers, records[0]);
        Assert.Equal(["1", "Nguyen, \"Minh\" Anh", "Line 1\nLine 2"], records[1]);
        Assert.Equal(["2", string.Empty, "Plain value"], records[2]);
    }

    [Fact]
    public void Read_SupportsUnquotedFieldsAndTrailingEmptyField()
    {
        using var temp = new TempDirectoryScope();
        var path = Path.Combine(temp.Path, "plain.csv");
        File.WriteAllText(path, "A,B,C\r\n1,hello,\r\n2,world,done", Encoding.UTF8);

        var records = CsvFile.Read(path);

        Assert.Equal(3, records.Count);
        Assert.Equal(["1", "hello", string.Empty], records[1]);
        Assert.Equal(["2", "world", "done"], records[2]);
    }

    [Theory]
    [InlineData("\"unterminated")]
    [InlineData("\"abc\"extra,1")]
    [InlineData("abc\"def,1")]
    public void Read_ThrowsInvalidDataException_WhenCsvIsMalformed(string content)
    {
        using var temp = new TempDirectoryScope();
        var path = Path.Combine(temp.Path, "malformed.csv");
        File.WriteAllText(path, content, Encoding.UTF8);

        Assert.Throws<InvalidDataException>(() => CsvFile.Read(path));
    }
}
