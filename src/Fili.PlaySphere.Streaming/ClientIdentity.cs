using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Fili.PlaySphere.Streaming;

/// <summary>
/// Who this client is to a host: an RSA key, a self-signed certificate the host pins when it pairs,
/// and a unique id. Created once and kept, since a new one is a new, unpaired client.
/// </summary>
public sealed class ClientIdentity
{
    private const string CertificateFile = "client.pem";
    private const string KeyFile = "client.key";
    private const string IdFile = "client.id";

    private ClientIdentity(X509Certificate2 certificate, RSA key, string uniqueId)
    {
        Key = key;
        UniqueId = uniqueId;
        // TLS on Windows needs a key it can reach by handle, not an ephemeral one.
        Certificate = X509CertificateLoader.LoadPkcs12(certificate.CopyWithPrivateKey(key).Export(X509ContentType.Pkcs12), null);
        CertificatePem = certificate.ExportCertificatePem();
    }

    public X509Certificate2 Certificate { get; }

    /// <summary>The certificate as PEM text, which is what a host is sent while pairing.</summary>
    public string CertificatePem { get; }

    public RSA Key { get; }

    /// <summary>Sixteen hex digits, sent as <c>uniqueid</c> with every request.</summary>
    public string UniqueId { get; }

    /// <summary>Loads the identity kept in <paramref name="directory"/>, creating one the first time.</summary>
    public static ClientIdentity LoadOrCreate(string directory)
    {
        var certPath = Path.Combine(directory, CertificateFile);
        var keyPath = Path.Combine(directory, KeyFile);
        var idPath = Path.Combine(directory, IdFile);
        if (File.Exists(certPath) && File.Exists(keyPath) && File.Exists(idPath))
        {
            var key = RSA.Create();
            key.ImportFromPem(File.ReadAllText(keyPath));
            var cert = X509Certificate2.CreateFromPem(File.ReadAllText(certPath));
            return new ClientIdentity(cert, key, File.ReadAllText(idPath).Trim());
        }

        var identity = Create();
        Directory.CreateDirectory(directory);
        File.WriteAllText(certPath, identity.CertificatePem);
        File.WriteAllText(keyPath, identity.Key.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(idPath, identity.UniqueId);
        return identity;
    }

    public static ClientIdentity Create()
    {
        var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Fili.PlaySphere", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = DateTimeOffset.UtcNow;
        using var cert = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(20));
        var unique = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        return new ClientIdentity(X509CertificateLoader.LoadCertificate(cert.RawData), key, unique);
    }

    /// <summary>
    /// The signature value of an X.509 certificate (the BIT STRING after the signature
    /// algorithm), which pairing mixes into its hashes on both sides.
    /// </summary>
    public static byte[] SignatureOf(X509Certificate2 certificate)
    {
        var reader = new AsnReader(certificate.RawData, AsnEncodingRules.DER);
        var sequence = reader.ReadSequence();
        sequence.ReadEncodedValue(); // tbsCertificate
        sequence.ReadEncodedValue(); // signatureAlgorithm
        return sequence.ReadBitString(out _);
    }
}
