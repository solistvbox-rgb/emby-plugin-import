using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Services;

namespace PluginImport.Api
{
    [Authenticated(Roles = "Admin")]
    [Route("/PluginImport/Upload", "POST", Summary = "Stores an uploaded plugin DLL in Emby's plugins folder")]
    public class UploadRequest : IReturn<UploadResult>
    {
        public string FileName { get; set; }

        public string ContentBase64 { get; set; }
    }

    public class UploadResult
    {
        public bool Success { get; set; }
        public bool Replaced { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }

    [Authenticated(Roles = "Admin")]
    [Route("/PluginImport/Files", "GET", Summary = "Lists the DLL files in Emby's plugins folder")]
    public class FilesRequest : IReturn<List<PluginFileInfo>>
    {
    }

    public class PluginFileInfo
    {
        public string FileName { get; set; }
        public string Version { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastModifiedUtc { get; set; }
    }

    public class PluginImportService : IService
    {
        private readonly IApplicationPaths _paths;
        private readonly ILogger _logger;

        public PluginImportService(IApplicationPaths paths, ILogManager logManager)
        {
            _paths = paths;
            _logger = logManager.GetLogger("PluginImport");
        }

        public UploadResult Post(UploadRequest request)
        {
            var nameError = PluginFolder.ValidateFileName(request.FileName);
            if (nameError != null)
            {
                return new UploadResult { Success = false, ErrorMessage = nameError };
            }

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(request.ContentBase64 ?? string.Empty);
            }
            catch (FormatException)
            {
                return new UploadResult { Success = false, ErrorMessage = "Could not read the file content." };
            }

            if (bytes.Length == 0)
            {
                return new UploadResult { Success = false, ErrorMessage = "File is empty." };
            }

            try
            {
                lock (PluginFolder.Sync)
                {
                    var target = PluginFolder.ResolveInside(_paths.PluginsPath, request.FileName);
                    var replaced = File.Exists(target);
                    PluginFolder.WriteAllBytesAtomic(target, bytes);
                    return new UploadResult { Success = true, Replaced = replaced };
                }
            }
            catch (Exception ex)
            {
                _logger.ErrorException("Could not save {0}.", ex, request.FileName);
                return new UploadResult { Success = false, ErrorMessage = "Could not save the file: " + ex.Message };
            }
        }

        public List<PluginFileInfo> Get(FilesRequest request)
        {
            var folder = new DirectoryInfo(_paths.PluginsPath);
            if (!folder.Exists)
            {
                return new List<PluginFileInfo>();
            }

            return folder.GetFiles("*.dll")
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(f => new PluginFileInfo
                {
                    FileName = f.Name,
                    Version = ReadVersion(f.FullName),
                    SizeBytes = f.Length,
                    LastModifiedUtc = f.LastWriteTimeUtc
                })
                .ToList();
        }

        private static string ReadVersion(string path)
        {
            try
            {
                return AssemblyName.GetAssemblyName(path).Version?.ToString();
            }
            catch
            {
                return null;
            }
        }
    }
}
