using Orchestra.Component.Filesystem;
using FsPath = global::Orchestra.Component.Filesystem.Path;
using FsException = global::Orchestra.Component.Filesystem.Exception;

namespace Orchestra.Tests.Component.Filesystem;


public sealed class FilesystemTests : IDisposable
{
    private readonly string _workspace;
    private readonly Orchestra.Component.Filesystem.Filesystem _fs = new();

    public FilesystemTests()
    {
        _workspace = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "orchestra-fs-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workspace);
    }

    public void Dispose()
    {
        if (Directory.Exists(_workspace))
        {
            _fs.Remove(_workspace);
        }
    }

    #region Path Tests

    [Theory]
    [InlineData("/var/www/vhosts/example.com", "/var/www/vhosts/example.com")]
    [InlineData(@"C:\Windows\System32\..\Temp\file.txt", "C:/Windows/Temp/file.txt")]
    [InlineData(@"\\server\share\dir\..\file.txt", "//server/share/file.txt")]
    [InlineData("vfs://root/sub/../file.php", "vfs://root/file.php")]
    [InlineData("/../../outside", "/outside")]
    [InlineData("../../outside/dir/..", "../../outside")]
    [InlineData("", "")]
    public void Path_Canonicalize_ResolvesSegmentsAndRoots(string input, string expected)
    {
        Assert.Equal(expected, FsPath.Canonicalize(input));
    }

    [Fact]
    public void Path_Canonicalize_ExpandsTildeToHomeDirectory()
    {
        var home = FsPath.GetHomeDirectory();
        Assert.Equal(home, FsPath.Canonicalize("~"));
        Assert.Equal(home + "/projects/orchestra", FsPath.Canonicalize("~/projects/../projects/orchestra"));
    }

    [Theory]
    [InlineData("/var/www/file.txt", "/var/www")]
    [InlineData("/file.txt", "/")]
    [InlineData("/", "/")]
    [InlineData("C:/foo/bar.txt", "C:/foo")]
    [InlineData("C:/bar.txt", "C:/")]
    [InlineData("C:/", "C:/")]
    [InlineData("file.txt", "")]
    [InlineData("", "")]
    public void Path_GetDirectory_ReturnsExpectedParent(string input, string expected)
    {
        Assert.Equal(expected, FsPath.GetDirectory(input));
    }

    [Theory]
    [InlineData("/var/www/file.txt", "/")]
    [InlineData(@"C:\Users\Admin", "C:/")]
    [InlineData(@"\\nas\media\movies", "//nas/media/")]
    [InlineData("vfs://bucket/item", "vfs://")]
    [InlineData("relative/path", "")]
    public void Path_GetRoot_ExtractsRootPrefix(string input, string expected)
    {
        Assert.Equal(expected, FsPath.GetRoot(input));
    }

    [Fact]
    public void Path_FilenameAndExtensionHelpers_BehaveLikeSymfony()
    {
        Assert.Equal("archive.tar.gz", FsPath.GetFilename("/var/tmp/archive.tar.gz"));
        Assert.Equal("archive.tar", FsPath.GetFilenameWithoutExtension("/var/tmp/archive.tar.gz"));
        Assert.Equal("archive", FsPath.GetFilenameWithoutExtension("/var/tmp/archive.tar.gz", ".tar.gz"));
        Assert.Equal("gz", FsPath.GetExtension("/var/tmp/archive.tar.gz"));
        Assert.Equal("jpg", FsPath.GetExtension("/var/tmp/PHOTO.JPG", forceLowerCase: true));
        Assert.True(FsPath.HasExtension("/var/tmp/PHOTO.JPG", "jpg", ignoreCase: true));
        Assert.False(FsPath.HasExtension("/var/tmp/PHOTO.JPG", "jpg", ignoreCase: false));
        Assert.True(FsPath.HasExtension("/var/tmp/doc.yaml", ["yml", "yaml"]));
        Assert.Equal("/var/tmp/archive.tar.zip", FsPath.ChangeExtension("/var/tmp/archive.tar.gz", "zip"));
        Assert.Equal("/var/tmp/archive.tar", FsPath.ChangeExtension("/var/tmp/archive.tar.gz", ""));
    }

    [Fact]
    public void Path_MakeAbsoluteAndMakeRelative_RoundTrip()
    {
        var abs = FsPath.MakeAbsolute("../config/services.yaml", "/var/www/app/src");
        Assert.Equal("/var/www/app/config/services.yaml", abs);

        var rel = FsPath.MakeRelative("/var/www/app/config/services.yaml", "/var/www/app/src/Controller");
        Assert.Equal("../../config/services.yaml", rel);

        Assert.Throws<FsException.InvalidArgumentException>(() => FsPath.MakeAbsolute("foo", "relative/base"));
        Assert.Throws<FsException.InvalidArgumentException>(() => FsPath.MakeRelative("C:/foo", "D:/bar"));
    }

    [Fact]
    public void Path_IsBasePath_EnforcesDirectoryBoundaries()
    {
        Assert.True(FsPath.IsBasePath("/var/www", "/var/www"));
        Assert.True(FsPath.IsBasePath("/var/www", "/var/www/public/index.php"));
        Assert.False(FsPath.IsBasePath("/var/www", "/var/www-evil/index.php"));
    }

    [Fact]
    public void Path_JoinAndLongestCommonBasePath_WorkAcrossRoots()
    {
        Assert.Equal("/var/www/app/config.yaml", FsPath.Join("/var/www/", "app", "sub/../config.yaml"));
        Assert.Equal("vfs://root/file.txt", FsPath.Join("vfs://", "root", "file.txt"));

        Assert.Equal(
            "/var/www/project",
            FsPath.GetLongestCommonBasePath("/var/www/project/src", "/var/www/project/tests/Unit", "/var/www/project/composer.json"));

        Assert.Null(FsPath.GetLongestCommonBasePath("C:/foo", "D:/foo"));
    }

    #endregion

    #region Filesystem Tests

    [Fact]
    public void DumpFile_And_ReadFile_PerformAtomicWriteAndRead()
    {
        var file = System.IO.Path.Combine(_workspace, "nested", "dir", "config.txt");

        _fs.DumpFile(file, "hello orchestra");
        Assert.True(_fs.Exists(file));
        Assert.Equal("hello orchestra", _fs.ReadFile(file));

        // Overwrite atomically
        _fs.DumpFile(file, "updated content");
        Assert.Equal("updated content", _fs.ReadFile(file));

        // Ensure no stray temp files remain
        var files = Directory.GetFiles(System.IO.Path.GetDirectoryName(file)!);
        Assert.Single(files);
    }

    [Fact]
    public async Task DumpFileAsync_And_ReadFileAsync_WorkCorrectly()
    {
        var file = System.IO.Path.Combine(_workspace, "async", "data.bin");
        var payload = new byte[] { 1, 2, 3, 4, 255 };

        await _fs.DumpFileAsync(file, payload);
        var readBack = await _fs.ReadFileBytesAsync(file);

        Assert.Equal(payload, readBack);
    }

    [Fact]
    public void Copy_RespectsOverwriteNewerFilesFlag()
    {
        var src = System.IO.Path.Combine(_workspace, "src.txt");
        var dst = System.IO.Path.Combine(_workspace, "dst.txt");

        _fs.DumpFile(src, "v1");
        _fs.DumpFile(dst, "v2-newer");

        var now = DateTimeOffset.UtcNow;
        _fs.Touch(src, now.AddMinutes(-10));
        _fs.Touch(dst, now);

        // Should NOT overwrite newer destination by default
        _fs.Copy(src, dst, overwriteNewerFiles: false);
        Assert.Equal("v2-newer", _fs.ReadFile(dst));

        // Should overwrite when forced
        _fs.Copy(src, dst, overwriteNewerFiles: true);
        Assert.Equal("v1", _fs.ReadFile(dst));
    }

    [Fact]
    public void Copy_ThrowsFileNotFoundException_WhenOriginMissing()
    {
        var missing = System.IO.Path.Combine(_workspace, "does-not-exist.txt");
        var target = System.IO.Path.Combine(_workspace, "target.txt");

        Assert.Throws<FsException.FileNotFoundException>(() => _fs.Copy(missing, target));
    }

    [Fact]
    public void Rename_MovesFileAndEnforcesOverwriteFlag()
    {
        var fileA = System.IO.Path.Combine(_workspace, "a.txt");
        var fileB = System.IO.Path.Combine(_workspace, "b.txt");

        _fs.DumpFile(fileA, "alpha");
        _fs.DumpFile(fileB, "beta");

        Assert.Throws<FsException.IOException>(() => _fs.Rename(fileA, fileB, overwrite: false));

        _fs.Rename(fileA, fileB, overwrite: true);
        Assert.False(_fs.Exists(fileA));
        Assert.Equal("alpha", _fs.ReadFile(fileB));
    }

    [Fact]
    public void AppendToFile_CreatesAndAppends()
    {
        var logFile = System.IO.Path.Combine(_workspace, "logs", "app.log");

        _fs.AppendToFile(logFile, "line1\n", lockFile: true);
        _fs.AppendToFile(logFile, "line2\n", lockFile: true);

        Assert.Equal("line1\nline2\n", _fs.ReadFile(logFile));
    }

    [Fact]
    public void Touch_CreatesEmptyFileAndUpdatesTimestamps()
    {
        var file = System.IO.Path.Combine(_workspace, "touched.txt");
        var customTime = new DateTimeOffset(2025, 6, 15, 12, 30, 0, TimeSpan.Zero);

        _fs.Touch(file, customTime);

        Assert.True(_fs.Exists(file));
        Assert.Equal(customTime.UtcDateTime, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void Remove_DeletesReadOnlyFilesAndDirectoriesRecursively()
    {
        var dir = System.IO.Path.Combine(_workspace, "to-delete");
        var subFile = System.IO.Path.Combine(dir, "sub", "readonly.txt");

        _fs.DumpFile(subFile, "locked");
        File.SetAttributes(subFile, File.GetAttributes(subFile) | FileAttributes.ReadOnly);

        _fs.Remove(dir);

        Assert.False(_fs.Exists(dir));
    }

    [Fact]
    public void Hardlink_SharesInodeContentBetweenFiles()
    {
        var origin = System.IO.Path.Combine(_workspace, "origin.txt");
        var link = System.IO.Path.Combine(_workspace, "sub", "hardlink.txt");

        _fs.DumpFile(origin, "shared data");
        _fs.Hardlink(origin, link);

        Assert.True(_fs.Exists(link));
        Assert.Equal("shared data", _fs.ReadFile(link));

        // Modifying via origin is immediately visible through hardlink
        File.WriteAllText(origin, "mutated via origin");
        Assert.Equal("mutated via origin", _fs.ReadFile(link));
    }

    [Fact]
    public void Mirror_CopiesNewFilesAndDeletesExtraneousWhenDeleteOptionEnabled()
    {
        var origin = System.IO.Path.Combine(_workspace, "origin");
        var target = System.IO.Path.Combine(_workspace, "target");

        _fs.DumpFile(System.IO.Path.Combine(origin, "keep.txt"), "keep");
        _fs.DumpFile(System.IO.Path.Combine(origin, "sub", "nested.txt"), "nested");

        _fs.DumpFile(System.IO.Path.Combine(target, "stale.txt"), "stale");
        _fs.DumpFile(System.IO.Path.Combine(target, "stale-dir", "old.txt"), "old");

        _fs.Mirror(origin, target, new MirrorOptions { Override = true, Delete = true });

        Assert.Equal("keep", _fs.ReadFile(System.IO.Path.Combine(target, "keep.txt")));
        Assert.Equal("nested", _fs.ReadFile(System.IO.Path.Combine(target, "sub", "nested.txt")));
        Assert.False(_fs.Exists(System.IO.Path.Combine(target, "stale.txt")));
        Assert.False(_fs.Exists(System.IO.Path.Combine(target, "stale-dir")));
    }

    [Fact]
    public void Mirror_ThrowsWhenTargetIsSubdirectoryOfOrigin()
    {
        var origin = System.IO.Path.Combine(_workspace, "origin");
        var nestedTarget = System.IO.Path.Combine(origin, "nested");
        _fs.Mkdir(origin);

        Assert.Throws<FsException.InvalidArgumentException>(() => _fs.Mirror(origin, nestedTarget));
    }

    [Fact]
    public void Tempnam_CreatesUniqueEmptyFilesWithPrefixAndSuffix()
    {
        var tmp1 = _fs.Tempnam(_workspace, "orch_", ".tmp");
        var tmp2 = _fs.Tempnam(_workspace, "orch_", ".tmp");

        Assert.NotEqual(tmp1, tmp2);
        Assert.True(_fs.Exists(tmp1));
        Assert.True(_fs.Exists(tmp2));
        Assert.EndsWith(".tmp", tmp1);
    }

    [Fact]
    public void MakePathRelative_AppendsTrailingSlashLikeSymfony()
    {
        Assert.Equal("../bar/", _fs.MakePathRelative("/var/www/bar", "/var/www/foo"));
        Assert.Equal("./", _fs.MakePathRelative("/var/www/foo", "/var/www/foo"));
    }

    [Fact]
    public void Symlink_And_Readlink_WorkOrFallbackOnWindows()
    {
        var origin = System.IO.Path.Combine(_workspace, "real.txt");
        var link = System.IO.Path.Combine(_workspace, "sym.txt");
        _fs.DumpFile(origin, "target content");

        try
        {
            _fs.Symlink(origin, link, copyOnWindows: false);
            Assert.True(_fs.Exists(link));
            Assert.Equal(origin, _fs.Readlink(link, canonicalize: false));
            Assert.Equal(FsPath.Canonicalize(origin), _fs.Readlink(link, canonicalize: true));

            // Removing symlink must NOT delete the origin file
            _fs.Remove(link);
            Assert.False(_fs.Exists(link));
            Assert.True(_fs.Exists(origin));
        }
        catch (FsException.IOException) when (OperatingSystem.IsWindows())
        {
            // Fallback when Windows Developer Mode / SeCreateSymbolicLinkPrivilege is disabled
            _fs.Symlink(origin, link, copyOnWindows: true);
            Assert.Equal("target content", _fs.ReadFile(link));
        }
    }

    #endregion
}
