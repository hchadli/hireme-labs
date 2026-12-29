using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

// Everything about making and checking certificates. No tool and no account needed: .NET does it all.
public static class Certificates
{
    // The authority signs its own certificate: nobody stands above it. This is called a ROOT certificate.
    public static X509Certificate2 CreateAuthority(string name)
    {
        using RSA key = RSA.Create(2048);
        var request = NewRequest(name, key);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(
            certificateAuthority: true, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));

        return Usable(request.CreateSelfSigned(Yesterday, InOneYear));
    }

    // Step 1, done by the API: make a pair of keys, and write a request that contains only the PUBLIC key.
    public static byte[] AskForCertificate(string name, RSA key) => NewRequest(name, key).CreateSigningRequest();

    // Step 2, done by the authority: read the request and sign it. It never sees the API's private key.
    public static X509Certificate2 Sign(byte[] signingRequest, X509Certificate2 authority)
    {
        var request = CertificateRequest.LoadSigningRequest(
            signingRequest, HashAlgorithmName.SHA256, signerSignaturePadding: RSASignaturePadding.Pkcs1);

        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");                       // the address where this API answers
        request.CertificateExtensions.Add(names.Build());

        return request.Create(authority, Yesterday, InOneMonth, RandomNumberGenerator.GetBytes(16));
    }

    // Step 3, done by the API: put the signed certificate and its own private key together.
    public static X509Certificate2 Join(X509Certificate2 certificate, RSA key) => Usable(certificate.CopyWithPrivateKey(key));

    // The three steps together.
    public static X509Certificate2 Create(string name, X509Certificate2 authority)
    {
        using RSA key = RSA.Create(2048);
        return Join(Sign(AskForCertificate(name, key), authority), key);
    }

    // Without any authority: the API signs its own certificate.
    public static X509Certificate2 CreateSelfSigned(string name)
    {
        using RSA key = RSA.Create(2048);
        return Usable(NewRequest(name, key).CreateSelfSigned(Yesterday, InOneMonth));
    }

    // The rule used by BOTH APIs: "I accept a certificate if it is THIS one, or if THIS one signed it."
    public static X509ChainPolicy TrustOnly(X509Certificate2 trusted) => new()
    {
        TrustMode = X509ChainTrustMode.CustomRootTrust,
        CustomTrustStore = { trusted },
        RevocationMode = X509RevocationMode.NoCheck          // a real system also asks: "was it cancelled since?"
    };

    public static X509Certificate2 PublicPart(X509Certificate2 certificate) =>
        X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));

    private static DateTimeOffset Yesterday => DateTimeOffset.UtcNow.AddDays(-1);
    private static DateTimeOffset InOneMonth => DateTimeOffset.UtcNow.AddDays(30);
    private static DateTimeOffset InOneYear => DateTimeOffset.UtcNow.AddDays(365);

    private static CertificateRequest NewRequest(string name, RSA key) =>
        new($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    // Windows refuses to use a private key that exists only in memory for TLS. Saving and reloading solves that.
    private static X509Certificate2 Usable(X509Certificate2 certificate) =>
        X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), password: null);
}
