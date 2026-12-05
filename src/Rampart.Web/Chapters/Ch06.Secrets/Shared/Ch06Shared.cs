using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Web.Chapters.Ch06;

// Data and helpers shared by the two chapter 6 cases.
public sealed record SignedToken(string Payload, string Signature);

public static class Ch06Shared
{
    // Signs a text with a key (HMAC-SHA256): whoever knows the key can produce the same signature.
    public static string Sign(string payload, string key)
    {
        // STEP 1: key and text are turned into bytes.
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);

        // STEP 2: compute the signature of the text with the key.
        using HMACSHA256 hmac = new HMACSHA256(keyBytes);
        byte[] signatureBytes = hmac.ComputeHash(payloadBytes);

        // STEP 3: the signature is written in hexadecimal, so it can go in a token.
        string signature = Convert.ToHexString(signatureBytes);
        return signature;
    }

    // Builds a Data Protection system that saves the keys in the given folder.
    // Two instances pointing to the same folder share the keys; with different folders, they do not.
    public static IDataProtectionProvider BuildProtection(string keyFolder)
    {
        // STEP 1: configure Data Protection with the keys saved in the folder.
        ServiceCollection services = new ServiceCollection();
        IDataProtectionBuilder builder = services.AddDataProtection();
        DirectoryInfo folder = new DirectoryInfo(keyFolder);
        builder.PersistKeysToFileSystem(folder);
        builder.SetApplicationName("Rampart");

        // STEP 2: build the service and take its protection provider.
        ServiceProvider provider = services.BuildServiceProvider();
        IDataProtectionProvider protection = provider.GetRequiredService<IDataProtectionProvider>();
        return protection;
    }
}
