using System.Reflection;

namespace Cornflower.Starter.ViewModels;

/// <summary>The about page: the app's name and version, and where Cornflower lives.</summary>
public sealed class AboutViewModel
{
    public string Name => "Cornflower Starter";

    /// <summary>The version the app was built as, without the build's commit.</summary>
    public string Version { get; } =
        (typeof(AboutViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "")
        .Split('+')[0];

    public Uri Repository { get; } = new("https://github.com/wdcossey/Cornflower");
}
