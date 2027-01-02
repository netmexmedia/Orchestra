using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.Filesystem.Exception;
using IOException = Orchestra.Component.Filesystem.Exception.IOException;

namespace Orchestra.Component.Filesystem;

public partial class Filesystem
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public virtual void Copy(string originFile, string targetFile, bool overwriteNewerFiles = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(originFile);
        ArgumentException.ThrowIfNullOrEmpty(targetFile);

        if (IsRemoteStream(originFile) && !File.Exists(originFile))
        {
            throw new Exception.FileNotFoundException($"Failed to copy \"{originFile}\" to \"{targetFile}\" because source file does not exist.", path: originFile);
        }

        var originInfo = new FileInfo(originFile);
        if (!originInfo.Exists)
        {
            if (Directory.Exists(originFile))
            {
                throw new IOException($"Failed to copy \"{originFile}\" to \"{targetFile}\" because source is a directory.", path: originFile);
            }

            throw new Exception.FileNotFoundException($"Failed to copy \"{originFile}\" to \"{targetFile}\" because source file does not exist.", path: originFile);
        }

        var targetDir = System.IO.Path.GetDirectoryName(targetFile);
        if (!string.IsNullOrEmpty(targetDir))
        {
            Mkdir(targetDir);
        }

        var doCopy = true;
        var targetInfo = new FileInfo(targetFile);
        if (!overwriteNewerFiles && targetInfo.LinkTarget is null && targetInfo.Exists)
        {
            // Symfony: copy if origin modification time >= target modification time
            doCopy = originInfo.LastWriteTimeUtc >= targetInfo.LastWriteTimeUtc;
        }

        if (!doCopy)
        {
            return;
        }

        try
        {
            if (targetInfo.LinkTarget is not null)
            {
                File.Delete(targetFile);
            }

            File.Copy(originFile, targetFile, overwrite: true);
            File.SetLastWriteTimeUtc(targetFile, originInfo.LastWriteTimeUtc);
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to copy \"{originFile}\" to \"{targetFile}\": {ex.Message}", ex.HResult, ex, originFile);
        }
    }

    public virtual void Mkdir(string dir)
    {
        ArgumentException.ThrowIfNullOrEmpty(dir);

        if (Directory.Exists(dir))
        {
            return;
        }

        if (File.Exists(dir))
        {
            throw new IOException($"Failed to create \"{dir}\" because a file with the same name already exists.", path: dir);
        }

        try
        {
            Directory.CreateDirectory(dir);
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            if (Directory.Exists(dir))
            {
                return;
            }

            throw new IOException($"Failed to create \"{dir}\": {ex.Message}", ex.HResult, ex, dir);
        }
    }

    public virtual void Mkdir(IEnumerable<string> dirs)
    {
        ArgumentNullException.ThrowIfNull(dirs);

        foreach (var dir in dirs)
        {
            Mkdir(dir);
        }
    }

    public virtual bool Exists(string file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length == 0)
        {
            return false;
        }

        if (File.Exists(file) || Directory.Exists(file))
        {
            return true;
        }

        // Check for dangling symlinks
        try
        {
            var info = new FileInfo(file);
            return info.LinkTarget is not null;
        }
        catch
        {
            return false;
        }
    }

    public virtual bool Exists(IEnumerable<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        foreach (var file in files)
        {
            if (!Exists(file))
            {
                return false;
            }
        }

        return true;
    }

    public virtual void Touch(string file, DateTimeOffset? time = null, DateTimeOffset? accessTime = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);

        var writeUtc = (time ?? DateTimeOffset.UtcNow).UtcDateTime;
        var accessUtc = (accessTime ?? time ?? DateTimeOffset.UtcNow).UtcDateTime;

        try
        {
            var parentDir = System.IO.Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Mkdir(parentDir);
            }

            if (!Exists(file))
            {
                using var _ = new FileStream(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
            }

            if (Directory.Exists(file))
            {
                Directory.SetLastWriteTimeUtc(file, writeUtc);
                Directory.SetLastAccessTimeUtc(file, accessUtc);
            }
            else
            {
                File.SetLastWriteTimeUtc(file, writeUtc);
                File.SetLastAccessTimeUtc(file, accessUtc);
            }
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to touch \"{file}\": {ex.Message}", ex.HResult, ex, file);
        }
    }

    public virtual void Touch(IEnumerable<string> files, DateTimeOffset? time = null, DateTimeOffset? accessTime = null)
    {
        ArgumentNullException.ThrowIfNull(files);

        foreach (var file in files)
        {
            Touch(file, time, accessTime);
        }
    }

    public virtual void Remove(string file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length == 0 || !Exists(file))
        {
            return;
        }

        try
        {
            var fileInfo = new FileInfo(file);
            var isReparsePoint = (fileInfo.Attributes & FileAttributes.ReparsePoint) != 0;

            if (isReparsePoint)
            {
                // Delete the symlink/junction itself without traversing into its target
                if (Directory.Exists(file))
                {
                    Directory.Delete(file, recursive: false);
                }
                else
                {
                    File.Delete(file);
                }

                return;
            }

            if (Directory.Exists(file))
            {
                RemoveDirectoryRecursive(new DirectoryInfo(file));
                return;
            }

            if ((fileInfo.Attributes & FileAttributes.ReadOnly) != 0)
            {
                fileInfo.Attributes &= ~FileAttributes.ReadOnly;
            }

            fileInfo.Delete();
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to remove \"{file}\": {ex.Message}", ex.HResult, ex, file);
        }
    }

    public virtual void Remove(IEnumerable<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        // Materialize in reverse-like or safe order so callers passing LINQ enumerables never fail mid-iteration
        foreach (var file in files.ToList())
        {
            Remove(file);
        }
    }

    public virtual void Chmod(string file, UnixFileMode mode, UnixFileMode umask = UnixFileMode.None, bool recursive = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);

        if (!Exists(file))
        {
            throw new Exception.FileNotFoundException($"Failed to chmod \"{file}\" because file does not exist.", path: file);
        }

        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var effectiveMode = mode & ~umask;

        try
        {
            File.SetUnixFileMode(file, effectiveMode);

            if (recursive && Directory.Exists(file) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0)
            {
                foreach (var entry in Directory.EnumerateFileSystemEntries(file, "*", SearchOption.AllDirectories))
                {
                    if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) == 0)
                    {
                        File.SetUnixFileMode(entry, effectiveMode);
                    }
                }
            }
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to chmod file \"{file}\": {ex.Message}", ex.HResult, ex, file);
        }
    }

    public virtual void Chmod(IEnumerable<string> files, UnixFileMode mode, UnixFileMode umask = UnixFileMode.None, bool recursive = false)
    {
        ArgumentNullException.ThrowIfNull(files);

        foreach (var file in files)
        {
            Chmod(file, mode, umask, recursive);
        }
    }

    public virtual void Rename(string origin, string target, bool overwrite = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(origin);
        ArgumentException.ThrowIfNullOrEmpty(target);

        if (!Exists(origin))
        {
            throw new Exception.FileNotFoundException($"Cannot rename \"{origin}\" to \"{target}\" because origin does not exist.", path: origin);
        }

        if (!overwrite && Exists(target))
        {
            throw new IOException($"Cannot rename \"{origin}\" to \"{target}\" because target already exists.", path: target);
        }

        var targetParent = System.IO.Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(targetParent))
        {
            Mkdir(targetParent);
        }

        try
        {
            if (Directory.Exists(origin) && (File.GetAttributes(origin) & FileAttributes.ReparsePoint) == 0)
            {
                if (overwrite && Exists(target))
                {
                    Remove(target);
                }

                Directory.Move(origin, target);
            }
            else
            {
                File.Move(origin, target, overwrite);
            }
        }
        catch (System.IO.IOException)
        {
            // Cross-volume move fallback (mirrors Symfony's copy + remove fallback on EXDEV)
            try
            {
                if (Directory.Exists(origin) && (File.GetAttributes(origin) & FileAttributes.ReparsePoint) == 0)
                {
                    Mirror(origin, target, new MirrorOptions { Override = true, Delete = true });
                    Remove(origin);
                }
                else
                {
                    Copy(origin, target, overwriteNewerFiles: true);
                    Remove(origin);
                }
            }
            catch (System.Exception fallbackEx) when (fallbackEx is not IException)
            {
                throw new IOException($"Cannot rename \"{origin}\" to \"{target}\": {fallbackEx.Message}", fallbackEx.HResult, fallbackEx, origin);
            }
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Cannot rename \"{origin}\" to \"{target}\": {ex.Message}", ex.HResult, ex, origin);
        }
    }

    public virtual void Symlink(string originDir, string targetDir, bool copyOnWindows = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(originDir);
        ArgumentException.ThrowIfNullOrEmpty(targetDir);

        if (OperatingSystem.IsWindows() && copyOnWindows)
        {
            if (Directory.Exists(originDir))
            {
                Mirror(originDir, targetDir);
            }
            else
            {
                Copy(originDir, targetDir);
            }

            return;
        }

        var parentDir = System.IO.Path.GetDirectoryName(targetDir);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Mkdir(parentDir);
        }

        // Remove existing link if target already exists as a symlink pointing elsewhere
        if (Exists(targetDir))
        {
            var existingTarget = Readlink(targetDir);
            if (existingTarget == originDir)
            {
                return;
            }

            Remove(targetDir);
        }

        try
        {
            var resolvedOrigin = Path.IsAbsolute(originDir)
                ? originDir
                : System.IO.Path.GetFullPath(System.IO.Path.Combine(parentDir ?? Directory.GetCurrentDirectory(), originDir));

            if (Directory.Exists(resolvedOrigin))
            {
                Directory.CreateSymbolicLink(targetDir, originDir);
            }
            else
            {
                File.CreateSymbolicLink(targetDir, originDir);
            }
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to create symbolic link from \"{originDir}\" to \"{targetDir}\": {ex.Message}", ex.HResult, ex, targetDir);
        }
    }

    public virtual void Hardlink(string originFile, string targetFile)
    {
        ArgumentException.ThrowIfNullOrEmpty(originFile);
        ArgumentException.ThrowIfNullOrEmpty(targetFile);

        if (!File.Exists(originFile))
        {
            throw new Exception.FileNotFoundException($"Failed to create hardlink from \"{originFile}\" because origin file does not exist.", path: originFile);
        }

        if (Directory.Exists(originFile))
        {
            throw new IOException($"Failed to create hardlink from \"{originFile}\" because origin is a directory.", path: originFile);
        }

        var parentDir = System.IO.Path.GetDirectoryName(targetFile);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Mkdir(parentDir);
        }

        if (Exists(targetFile))
        {
            if (AreSameFile(originFile, targetFile))
            {
                return;
            }

            Remove(targetFile);
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                if (!CreateHardLinkWindows(targetFile, originFile, IntPtr.Zero))
                {
                    var err = Marshal.GetLastWin32Error();
                    throw new IOException($"Failed to create hardlink from \"{originFile}\" to \"{targetFile}\" (Win32 error {err}).", err, path: targetFile);
                }
            }
            else
            {
                var rc = LinkUnix(originFile, targetFile);
                if (rc != 0)
                {
                    var err = Marshal.GetLastPInvokeError();
                    throw new IOException($"Failed to create hardlink from \"{originFile}\" to \"{targetFile}\" (errno {err}).", err, path: targetFile);
                }
            }
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to create hardlink from \"{originFile}\" to \"{targetFile}\": {ex.Message}", ex.HResult, ex, targetFile);
        }
    }

    public virtual void Hardlink(string originFile, IEnumerable<string> targetFiles)
    {
        ArgumentNullException.ThrowIfNull(targetFiles);

        foreach (var targetFile in targetFiles)
        {
            Hardlink(originFile, targetFile);
        }
    }

    public virtual string? Readlink(string path, bool canonicalize = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        if (!canonicalize)
        {
            try
            {
                var info = new FileInfo(path);
                return info.LinkTarget;
            }
            catch
            {
                return null;
            }
        }

        try
        {
            var info = new FileInfo(path);
            if (!info.Exists && !Directory.Exists(path) && info.LinkTarget is null)
            {
                return null;
            }

            if (info.LinkTarget is null && !Directory.Exists(path))
            {
                return Path.Canonicalize(System.IO.Path.GetFullPath(path));
            }

            FileSystemInfo? resolved = Directory.Exists(path)
                ? Directory.ResolveLinkTarget(path, returnFinalTarget: true)
                : File.ResolveLinkTarget(path, returnFinalTarget: true);

            if (resolved is null)
            {
                // Not a symlink, verify target exists and return canonical full path
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    return null;
                }

                return Path.Canonicalize(System.IO.Path.GetFullPath(path));
            }

            if (!resolved.Exists)
            {
                return null;
            }

            return Path.Canonicalize(resolved.FullName);
        }
        catch
        {
            return null;
        }
    }

    public virtual string MakePathRelative(string endPath, string startPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(endPath);
        ArgumentException.ThrowIfNullOrEmpty(startPath);

        var relative = Path.MakeRelative(endPath, startPath);
        if (relative.Length == 0)
        {
            return "./";
        }

        return relative.EndsWith('/') ? relative : relative + "/";
    }

    public virtual void Mirror(string originDir, string targetDir, MirrorOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(originDir);
        ArgumentException.ThrowIfNullOrEmpty(targetDir);

        if (!Directory.Exists(originDir))
        {
            throw new Exception.FileNotFoundException($"Failed to mirror \"{originDir}\" because origin directory does not exist.", path: originDir);
        }

        options ??= new MirrorOptions();

        var canonicalOrigin = Path.Canonicalize(System.IO.Path.GetFullPath(originDir));
        var canonicalTarget = Path.Canonicalize(System.IO.Path.GetFullPath(targetDir));

        if (Path.IsBasePath(canonicalOrigin, canonicalTarget) && !string.Equals(canonicalOrigin, canonicalTarget, StringComparison.Ordinal))
        {
            throw new InvalidArgumentException($"Cannot mirror \"{originDir}\" into its own subdirectory \"{targetDir}\".", nameof(targetDir));
        }

        Mkdir(targetDir);

        // 1. Delete extraneous entries in targetDir if requested
        if (options.Delete && Directory.Exists(targetDir))
        {
            var originEntries = new HashSet<string>(
                Directory.EnumerateFileSystemEntries(originDir, "*", SearchOption.AllDirectories)
                    .Select(e => Path.MakeRelative(System.IO.Path.GetFullPath(e), System.IO.Path.GetFullPath(originDir))),
                OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

            var targetEntries = Directory.EnumerateFileSystemEntries(targetDir, "*", SearchOption.AllDirectories)
                .OrderByDescending(e => e.Length)
                .ToList();

            foreach (var targetEntry in targetEntries)
            {
                var rel = Path.MakeRelative(System.IO.Path.GetFullPath(targetEntry), System.IO.Path.GetFullPath(targetDir));
                if (!originEntries.Contains(rel))
                {
                    Remove(targetEntry);
                }
            }
        }

        // 2. Mirror directories, symlinks, and files from originDir to targetDir
        foreach (var entry in Directory.EnumerateFileSystemEntries(originDir, "*", SearchOption.AllDirectories))
        {
            var rel = System.IO.Path.GetRelativePath(originDir, entry);
            var target = System.IO.Path.Combine(targetDir, rel);
            var info = new FileInfo(entry);

            if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.LinkTarget is not null)
            {
                Symlink(info.LinkTarget, target, options.CopyOnWindows);
            }
            else if (Directory.Exists(entry))
            {
                Mkdir(target);
            }
            else
            {
                Copy(entry, target, options.Override);
            }
        }
    }

    public virtual bool IsAbsolutePath(string path) => Path.IsAbsolute(path);

    public virtual string Tempnam(string dir, string prefix, string suffix = "")
    {
        ArgumentException.ThrowIfNullOrEmpty(dir);
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentNullException.ThrowIfNull(suffix);

        Mkdir(dir);

        var trailing = dir.EndsWith('/') || dir.EndsWith('\\')
            ? dir
            : dir + System.IO.Path.DirectorySeparatorChar;

        for (var attempt = 0; attempt < 16; attempt++)
        {
            var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
            var candidate = $"{trailing}{prefix}{token}{suffix}";

            try
            {
                using var fs = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                return candidate;
            }
            catch (System.IO.IOException)
            {
                // Collision: retry with a new random token
            }
        }

        throw new IOException($"Failed to create a unique temporary file in \"{dir}\".", path: dir);
    }

    public virtual void DumpFile(string filename, string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        DumpFile(filename, Utf8NoBom.GetBytes(content));
    }

    public virtual void DumpFile(string filename, ReadOnlySpan<byte> content)
    {
        ArgumentException.ThrowIfNullOrEmpty(filename);

        var dir = System.IO.Path.GetDirectoryName(filename);
        if (string.IsNullOrEmpty(dir))
        {
            dir = Directory.GetCurrentDirectory();
        }

        Mkdir(dir);

        var existingMode = !OperatingSystem.IsWindows() && File.Exists(filename)
            ? File.GetUnixFileMode(filename)
            : (UnixFileMode?)null;

        var tmpFile = Tempnam(dir, System.IO.Path.GetFileName(filename) + ".");
        try
        {
            using (var fs = new FileStream(tmpFile, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                fs.Write(content);
                fs.Flush(flushToDisk: true);
            }

            if (existingMode.HasValue)
            {
                File.SetUnixFileMode(tmpFile, existingMode.Value);
            }

            Rename(tmpFile, filename, overwrite: true);
        }
        catch (System.Exception ex)
        {
            try
            {
                Remove(tmpFile);
            }
            catch
            {
                // Ignore cleanup failure
            }

            if (ex is IException)
            {
                throw;
            }

            throw new IOException($"Failed to write file \"{filename}\": {ex.Message}", ex.HResult, ex, filename);
        }
    }

    public virtual async Task DumpFileAsync(string filename, string content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        await DumpFileAsync(filename, Utf8NoBom.GetBytes(content), cancellationToken).ConfigureAwait(false);
    }

    public virtual async Task DumpFileAsync(string filename, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(filename);

        var dir = System.IO.Path.GetDirectoryName(filename);
        if (string.IsNullOrEmpty(dir))
        {
            dir = Directory.GetCurrentDirectory();
        }

        Mkdir(dir);

        var existingMode = !OperatingSystem.IsWindows() && File.Exists(filename)
            ? File.GetUnixFileMode(filename)
            : (UnixFileMode?)null;

        var tmpFile = Tempnam(dir, System.IO.Path.GetFileName(filename) + ".");
        try
        {
            await using (var fs = new FileStream(tmpFile, FileMode.Open, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await fs.WriteAsync(content, cancellationToken).ConfigureAwait(false);
                await fs.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            if (existingMode.HasValue)
            {
                File.SetUnixFileMode(tmpFile, existingMode.Value);
            }

            Rename(tmpFile, filename, overwrite: true);
        }
        catch (System.Exception ex)
        {
            try
            {
                Remove(tmpFile);
            }
            catch
            {
                // Ignore cleanup failure
            }

            if (ex is IException)
            {
                throw;
            }

            throw new IOException($"Failed to write file \"{filename}\": {ex.Message}", ex.HResult, ex, filename);
        }
    }

    public virtual void AppendToFile(string filename, string content, bool lockFile = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        AppendToFile(filename, Utf8NoBom.GetBytes(content), lockFile);
    }

    public virtual void AppendToFile(string filename, ReadOnlySpan<byte> content, bool lockFile = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(filename);

        var dir = System.IO.Path.GetDirectoryName(filename);
        if (!string.IsNullOrEmpty(dir))
        {
            Mkdir(dir);
        }

        try
        {
            var share = lockFile ? FileShare.None : FileShare.ReadWrite;
            using var fs = new FileStream(filename, FileMode.Append, FileAccess.Write, share);
            fs.Write(content);
            fs.Flush();
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Unable to write to the \"{filename}\" file: {ex.Message}", ex.HResult, ex, filename);
        }
    }

    public virtual string ReadFile(string filename)
    {
        var bytes = ReadFileBytes(filename);
        return Utf8NoBom.GetString(bytes);
    }

    public virtual byte[] ReadFileBytes(string filename)
    {
        ArgumentException.ThrowIfNullOrEmpty(filename);

        if (Directory.Exists(filename))
        {
            throw new IOException($"Failed to read file \"{filename}\" because it is a directory.", path: filename);
        }

        if (!File.Exists(filename))
        {
            throw new Exception.FileNotFoundException($"Failed to read file \"{filename}\" because it does not exist.", path: filename);
        }

        try
        {
            return File.ReadAllBytes(filename);
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to read file \"{filename}\": {ex.Message}", ex.HResult, ex, filename);
        }
    }

    public virtual async Task<string> ReadFileAsync(string filename, CancellationToken cancellationToken = default)
    {
        var bytes = await ReadFileBytesAsync(filename, cancellationToken).ConfigureAwait(false);
        return Utf8NoBom.GetString(bytes);
    }

    public virtual async Task<byte[]> ReadFileBytesAsync(string filename, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(filename);

        if (Directory.Exists(filename))
        {
            throw new IOException($"Failed to read file \"{filename}\" because it is a directory.", path: filename);
        }

        if (!File.Exists(filename))
        {
            throw new Exception.FileNotFoundException($"Failed to read file \"{filename}\" because it does not exist.", path: filename);
        }

        try
        {
            return await File.ReadAllBytesAsync(filename, cancellationToken).ConfigureAwait(false);
        }
        catch (System.Exception ex) when (ex is not IException)
        {
            throw new IOException($"Failed to read file \"{filename}\": {ex.Message}", ex.HResult, ex, filename);
        }
    }

    private static void RemoveDirectoryRecursive(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            var isReparsePoint = (entry.Attributes & FileAttributes.ReparsePoint) != 0;

            if (isReparsePoint)
            {
                entry.Delete();
            }
            else if (entry is DirectoryInfo subDir)
            {
                RemoveDirectoryRecursive(subDir);
            }
            else
            {
                if ((entry.Attributes & FileAttributes.ReadOnly) != 0)
                {
                    entry.Attributes &= ~FileAttributes.ReadOnly;
                }

                entry.Delete();
            }
        }

        if ((directory.Attributes & FileAttributes.ReadOnly) != 0)
        {
            directory.Attributes &= ~FileAttributes.ReadOnly;
        }

        directory.Delete(recursive: false);
    }

    private static bool IsRemoteStream(string path)
        => path.Contains("://", StringComparison.Ordinal);

    private static bool AreSameFile(string pathA, string pathB)
        => string.Equals(
            Path.Canonicalize(System.IO.Path.GetFullPath(pathA)),
            Path.Canonicalize(System.IO.Path.GetFullPath(pathB)),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkWindows(string lpFileName, string lpExistingFileName, IntPtr lpSecurityAttributes);

    [DllImport("libc", EntryPoint = "link", SetLastError = true, CharSet = CharSet.Ansi)]
    private static extern int LinkUnix(string oldpath, string newpath);
}
