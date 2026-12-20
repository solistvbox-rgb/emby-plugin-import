using System;
using System.Collections.Generic;
using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace PluginImport
{
    public class Plugin : BasePlugin<BasePluginConfiguration>, IHasWebPages, IHasThumbImage
    {
        public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
            : base(applicationPaths, xmlSerializer)
        {
        }

        public override string Name => "Plugin Import";

        public override string Description => "Import plugin DLLs into the Emby plugins folder via the dashboard.";

        public override Guid Id => new Guid("8f4aa86c-9a6f-47b8-a66f-3cd7e7ef6e44");

        public Stream GetThumbImage() =>
            GetType().Assembly.GetManifestResourceStream(GetType().Namespace + ".thumb.png");

        public ImageFormat ThumbImageFormat => ImageFormat.Png;

        public override void OnUninstalling()
        {
            base.OnUninstalling();

            try
            {
                if (File.Exists(ConfigurationFilePath))
                {
                    File.Delete(ConfigurationFilePath);
                }
            }
            catch
            {
            }
        }

        public IEnumerable<PluginPageInfo> GetPages()
        {
            yield return new PluginPageInfo
            {
                Name = "PluginImport",
                EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.html",
                EnableInMainMenu = true,
                MenuIcon = "extension",
                IsMainConfigPage = true
            };

            yield return new PluginPageInfo
            {
                Name = "pluginimportconfig",
                EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.js"
            };
        }
    }
}
