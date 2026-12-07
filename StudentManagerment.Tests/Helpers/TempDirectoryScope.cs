namespace StudentManagerment.Tests.Helpers;

public sealed class TempDirectoryScope : IDisposable
{
    public string Path { get; }

    public TempDirectoryScope()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "StudentManagerment.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
