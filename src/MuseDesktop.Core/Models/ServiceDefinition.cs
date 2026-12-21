namespace MuseDesktop.Core.Models;

public enum ServiceId
{
    Muse
}

public sealed record ServiceDefinition(
    ServiceId Id,
    string DisplayName,
    string HomeUrl,
    string ProfileFolderName,
    IReadOnlyList<string> AllowedAuthHosts);

public static class ServiceCatalog
{
    public static ServiceDefinition Muse { get; } = new(
        ServiceId.Muse,
        "Muse",
        "https://muse.ai",
        "muse",
        ["muse.ai", "accounts.google.com"]);

    public static IReadOnlyList<ServiceDefinition> All { get; } = [Muse];

    public static ServiceDefinition Get(ServiceId id) => Muse;

    public static bool IsAllowedAuthHost(ServiceId id, Uri? uri)
    {
        if (uri is null || !uri.IsAbsoluteUri)
            return false;

        var host = uri.Host;
        foreach (var allowed in Get(id).AllowedAuthHosts)
        {
            if (host.Equals(allowed, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith("." + allowed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
