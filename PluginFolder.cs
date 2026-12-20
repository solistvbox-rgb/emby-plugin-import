using System;
using System.IO;

namespace PluginImport
{
    internal static class PluginFolder
    {
        public static readonly object Sync = new object();

        public static string ValidateFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return "No file name given.";
            }

            if (!string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal)
                || fileName.Contains("/") || fileName.Contains("\\") || fileName.Contains(".."))
            {
                return "Invalid file name (folders are not allowed).";
            }

            if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return "Invalid file name (illegal characters).";
            }

            if (!fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                return "Only .dll files are allowed.";
            }

            return null;
        }

        public static string ResolveInside(string folder, string fileName)
        {
            var fullFolder = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(fullFolder, fileName));
            if (!string.Equals(Path.GetDirectoryName(fullPath), fullFolder, StringComparison.Ordinal))
            {
                throw new ArgumentException($"'{fileName}' resolves outside of {fullFolder}.");
            }

            return fullPath;
        }

        public static void WriteAllBytesAtomic(string path, byte[] content)
        {
            var tempPath = path + ".pluginimport.tmp";
            File.WriteAllBytes(tempPath, content);

            try
            {
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tempPath, path, null);
                        return;
                    }
                    catch (IOException)
                    {
                    }
                    catch (PlatformNotSupportedException)
                    {
                    }

                    File.Copy(tempPath, path, true);
                    return;
                }

                File.Move(tempPath, path);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
