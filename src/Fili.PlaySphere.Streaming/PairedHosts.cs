using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fili.PlaySphere.Streaming;

/// <summary>A host this client paired with: where it is, its name, and the certificate it pinned.</summary>
public sealed record PairedHost(string Address, string Name, string ServerCertificatePem)
{
    public X509Certificate2 ServerCertificate() => X509Certificate2.CreateFromPem(ServerCertificatePem);
}

/// <summary>
/// This client's identity and the hosts it paired with, kept in one folder: the identity's files
/// (<see cref="ClientIdentity"/>) and <c>hosts.json</c>. Losing the folder means pairing again.
/// </summary>
public sealed class PairedHosts(string folder)
{
    private string HostsFile => Path.Combine(folder, "hosts.json");

    /// <summary>This client's identity, made the first time it is asked for.</summary>
    public ClientIdentity Identity() => ClientIdentity.LoadOrCreate(folder);

    /// <summary>The hosts paired with; a missing or damaged file is none.</summary>
    public IReadOnlyList<PairedHost> All()
    {
        try
        {
            return File.Exists(HostsFile)
                ? JsonSerializer.Deserialize(File.ReadAllText(HostsFile), PairedHostsJson.Default.ListPairedHost) ?? new List<PairedHost>()
                : new List<PairedHost>();
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return new List<PairedHost>();
        }
    }

    /// <summary>The host at <paramref name="address"/>, when paired.</summary>
    public PairedHost? Find(string address) =>
        All().FirstOrDefault(h => string.Equals(h.Address, address, StringComparison.OrdinalIgnoreCase));

    /// <summary>Keeps <paramref name="host"/>, replacing an earlier pairing with the same address.</summary>
    public void Save(PairedHost host) => Write(All().Where(h => !Same(h, host.Address)).Append(host).ToList());

    /// <summary>Forgets the host at <paramref name="address"/>; it has to be paired again to be used.</summary>
    public void Forget(string address) => Write(All().Where(h => !Same(h, address)).ToList());

    private static bool Same(PairedHost host, string address) =>
        string.Equals(host.Address, address, StringComparison.OrdinalIgnoreCase);

    private void Write(List<PairedHost> hosts)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(HostsFile, JsonSerializer.Serialize(hosts, PairedHostsJson.Default.ListPairedHost));
    }
}

[JsonSerializable(typeof(List<PairedHost>))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal sealed partial class PairedHostsJson : JsonSerializerContext;
