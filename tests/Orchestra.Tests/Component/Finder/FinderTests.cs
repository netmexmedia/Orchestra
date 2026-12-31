using Orchestra.Component.Finder;
using Orchestra.Component.Finder.Comparator;
using Xunit;
using DirectoryNotFoundException = Orchestra.Component.Finder.Exception.DirectoryNotFoundException;
using FileFinder = Orchestra.Component.Finder.Finder;

namespace Orchestra.Tests.Component.Finder;

public sealed class FinderTests : IDisposable
{
    private readonly string _tempRoot;

    public FinderTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "orchestra_finder_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private string CreateFile(string relativePath, string content = "hello", DateTime? lastWriteUtc = null)
    {
        var fullPath = Path.Combine(_tempRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        if (lastWriteUtc.HasValue)
        {
            File.SetLastWriteTimeUtc(fullPath, lastWriteUtc.Value);
        }

        return fullPath;
    }

    [Fact]
    public void In_ThrowsDirectoryNotFoundException_WhenDirectoryDoesNotExist()
    {
        var missing = Path.Combine(_tempRoot, "does_not_exist");
        Assert.Throws<DirectoryNotFoundException>(() => FileFinder.Create().In(missing));
    }

    [Fact]
    public void GetEnumerator_ThrowsInvalidOperationException_WhenNeitherInNorAppendCalled()
    {
        Assert.Throws<InvalidOperationException>(() => FileFinder.Create().ToList());
    }

    [Fact]
    public void FilesAndDirectories_FilterEntriesByMode()
    {
        CreateFile("a.txt");
        CreateFile("sub/b.txt");

        var all = FileFinder.Create().In(_tempRoot).SortByName().Select(f => f.RelativePathname).ToList();
        Assert.Equal(["a.txt", "sub", "sub/b.txt"], all);

        var files = FileFinder.Create().Files().In(_tempRoot).SortByName().Select(f => f.RelativePathname).ToList();
        Assert.Equal(["a.txt", "sub/b.txt"], files);

        var dirs = FileFinder.Create().Directories().In(_tempRoot).SortByName().Select(f => f.RelativePathname).ToList();
        Assert.Equal(["sub"], dirs);
    }

    [Fact]
    public void NameAndNotName_SupportGlobsBraceExpansionAndDelimitedRegex()
    {
        CreateFile("UserController.cs");
        CreateFile("OrderController.cs");
        CreateFile("UserService.cs");
        CreateFile("readme.md");
        CreateFile("app.yaml");

        var matched = FileFinder.Create()
            .Files()
            .Name("*.{cs,yaml}", "/\\.md$/i")
            .NotName("*Service*")
            .In(_tempRoot)
            .SortByName()
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["OrderController.cs", "UserController.cs", "app.yaml", "readme.md"], matched);
    }

    [Fact]
    public void PathAndNotPath_FilterByRelativePathname()
    {
        CreateFile("src/Controller/HomeController.cs");
        CreateFile("src/Service/MailService.cs");
        CreateFile("tests/Controller/HomeControllerTest.cs");

        var matched = FileFinder.Create()
            .Files()
            .Path("Controller")
            .NotPath("tests/")
            .In(_tempRoot)
            .Select(f => f.RelativePathname)
            .ToList();

        Assert.Equal(["src/Controller/HomeController.cs"], matched);
    }

    [Fact]
    public void Depth_SupportsComparatorsAndRanges()
    {
        CreateFile("root.txt");
        CreateFile("l1/one.txt");
        CreateFile("l1/l2/two.txt");
        CreateFile("l1/l2/l3/three.txt");

        var rootOnly = FileFinder.Create().Files().Depth("0").In(_tempRoot).Select(f => f.Name).ToList();
        Assert.Equal(["root.txt"], rootOnly);

        var range = FileFinder.Create().Files().Depth("1..2").In(_tempRoot).SortByName().Select(f => f.RelativePathname).ToList();
        Assert.Equal(["l1/l2/two.txt", "l1/one.txt"], range);
    }

    [Fact]
    public void Size_FiltersWithSiAndIecUnits()
    {
        CreateFile("tiny.bin", new string('x', 500));
        CreateFile("medium.bin", new string('x', 2_048));
        CreateFile("large.bin", new string('x', 10_000));

        var matched = FileFinder.Create()
            .Files()
            .Size(">= 2Ki", "< 10K")
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["medium.bin"], matched);
    }

    [Fact]
    public void Date_FiltersWithIsoDatesAndRelativeExpressions()
    {
        var now = DateTime.UtcNow;
        CreateFile("old.txt", "a", now.AddDays(-10));
        CreateFile("recent.txt", "b", now.AddHours(-2));

        var recent = FileFinder.Create()
            .Files()
            .Date("since yesterday")
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["recent.txt"], recent);
    }

    [Fact]
    public void ContainsAndNotContains_InspectFileContents()
    {
        CreateFile("a.cs", "namespace App;\npublic class Alpha {}");
        CreateFile("b.cs", "namespace App;\n// TODO: refactor\npublic class Beta {}");

        var clean = FileFinder.Create()
            .Files()
            .Contains("public class")
            .NotContains("/TODO:/")
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["a.cs"], clean);
    }

    [Fact]
    public void IgnoreDotFilesAndVcsAndExclude_WorkAsExpected()
    {
        CreateFile(".env", "SECRET=1");
        CreateFile(".git/config", "[core]");
        CreateFile("vendor/pkg/lib.cs", "class Lib {}");
        CreateFile("src/app.cs", "class App {}");

        var defaultResults = FileFinder.Create()
            .Files()
            .Exclude("vendor")
            .In(_tempRoot)
            .Select(f => f.RelativePathname)
            .ToList();

        Assert.Equal(["src/app.cs"], defaultResults);

        var withDotFiles = FileFinder.Create()
            .Files()
            .IgnoreDotFiles(false)
            .Exclude("vendor")
            .In(_tempRoot)
            .SortByName()
            .Select(f => f.RelativePathname)
            .ToList();

        Assert.Equal([".env", "src/app.cs"], withDotFiles);
    }

    [Fact]
    public void IgnoreVCSIgnored_RespectsCascadingGitignoreAndNegation()
    {
        CreateFile(".gitignore", "*.log\nbuild/\n!important.log\n");
        CreateFile("debug.log", "log");
        CreateFile("important.log", "keep");
        CreateFile("build/output.dll", "bin");
        CreateFile("src/main.cs", "code");
        CreateFile("src/.gitignore", "*.tmp\n");
        CreateFile("src/cache.tmp", "tmp");

        var results = FileFinder.Create()
            .Files()
            .IgnoreVCSIgnored(true)
            .In(_tempRoot)
            .SortByName()
            .Select(f => f.RelativePathname)
            .ToList();

        Assert.Equal(["important.log", "src/main.cs"], results);
    }

    [Fact]
    public void Sorting_SupportsNaturalSortExtensionSizeTypeModifiedTimeAndReverse()
    {
        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        CreateFile("file2.txt", "12345", baseTime.AddMinutes(2));
        CreateFile("file10.txt", "1", baseTime.AddMinutes(1));
        CreateFile("file1.md", "123", baseTime.AddMinutes(3));
        CreateFile("adir/nested.txt", "x", baseTime);

        var natural = FileFinder.Create()
            .Files()
            .Depth("0")
            .SortByName(useNaturalSort: true)
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["file1.md", "file2.txt", "file10.txt"], natural);

        var bySizeDesc = FileFinder.Create()
            .Files()
            .Depth("0")
            .SortBySize()
            .ReverseSorting()
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["file2.txt", "file1.md", "file10.txt"], bySizeDesc);

        var byExt = FileFinder.Create()
            .Files()
            .Depth("0")
            .SortByExtension()
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["file1.md", "file10.txt", "file2.txt"], byExt);

        var byType = FileFinder.Create()
            .Depth("0")
            .SortByType()
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["adir", "file1.md", "file10.txt", "file2.txt"], byType);

        var byModified = FileFinder.Create()
            .Files()
            .Depth("0")
            .SortByModifiedTime()
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["file10.txt", "file2.txt", "file1.md"], byModified);
    }

    [Fact]
    public void Filter_AppliesCustomPredicate()
    {
        CreateFile("keep_me.txt", "ok");
        CreateFile("skip_me.txt", "ok");

        var filtered = FileFinder.Create()
            .Files()
            .Filter(f => f.FilenameWithoutExtension.StartsWith("keep", StringComparison.Ordinal))
            .In(_tempRoot)
            .Select(f => f.Name)
            .ToList();

        Assert.Equal(["keep_me.txt"], filtered);
    }

    [Fact]
    public void AppendAndHasResultsAndCount_CombineMultipleSources()
    {
        var fileA = CreateFile("dir1/a.txt", "a");
        CreateFile("dir2/b.txt", "b");

        var finder = FileFinder.Create()
            .Files()
            .In(Path.Combine(_tempRoot, "dir2"))
            .Append([new SplFileInfo(fileA, "", "a.txt")]);

        Assert.True(finder.HasResults());
        Assert.Equal(2, finder.Count());
    }

    [Fact]
    public void Glob_RespectsStrictLeadingDotAndWildcardSlash()
    {
        var strict = Glob.ToRegex("*.txt", strictLeadingDot: true, strictWildcardSlash: true);
        Assert.Matches(strict, "notes.txt");
        Assert.DoesNotMatch(strict, ".hidden.txt");
        Assert.DoesNotMatch(strict, "sub/notes.txt");

        var permissive = Glob.ToRegex("*.txt", strictLeadingDot: false, strictWildcardSlash: false);
        Assert.Matches(permissive, ".hidden.txt");
        Assert.Matches(permissive, "sub/notes.txt");
    }

    [Fact]
    public void Comparators_HandleInvalidExpressionsAndBoundaryOperators()
    {
        var num = new NumberComparator("== 1.5M");
        Assert.True(num.Test(1_500_000L));
        Assert.False(num.Test(1_500_001L));
        Assert.Throws<ArgumentException>(() => new NumberComparator("invalid"));

        var reference = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
        var date = new DateComparator("before 2026-06-15", reference);
        Assert.True(date.Test(reference.AddSeconds(-1)));
        Assert.False(date.Test(reference));
        Assert.Throws<ArgumentException>(() => new DateComparator("not-a-date", reference));
    }
}
