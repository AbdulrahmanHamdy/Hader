using System.Security.Cryptography;
using System.Text;
using Hader.Infrastructure.Security;

namespace Hader.UnitTests;

public sealed class SignatureVerifierTests
{
    [Fact]
    public void VerifyEcdsaP256Sha256_ValidDerSignature_ReturnsTrue()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var spki = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        const string nonce = "test-challenge-nonce-12345";
        var sig = Convert.ToBase64String(
            ecdsa.SignData(Encoding.UTF8.GetBytes(nonce), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

        var verifier = new EcdsaSignatureVerifier();
        Assert.True(verifier.VerifyEcdsaP256Sha256(spki, nonce, sig));
    }

    [Fact]
    public void VerifyEcdsaP256Sha256_TamperedNonce_ReturnsFalse()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var spki = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        var sig = Convert.ToBase64String(
            ecdsa.SignData(Encoding.UTF8.GetBytes("original-nonce"), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

        var verifier = new EcdsaSignatureVerifier();
        Assert.False(verifier.VerifyEcdsaP256Sha256(spki, "tampered-nonce", sig));
    }

    [Fact]
    public void VerifyEcdsaP256Sha256_WrongCurveP384_ReturnsFalse()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var spki = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        const string nonce = "nonce-value";
        var sig = Convert.ToBase64String(
            ecdsa.SignData(Encoding.UTF8.GetBytes(nonce), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

        var verifier = new EcdsaSignatureVerifier();
        Assert.False(verifier.VerifyEcdsaP256Sha256(spki, nonce, sig));
    }
}
