using System.Security.Cryptography;
using System.Text;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;

namespace FluentFlyoutWPF.Somnia.Sync;

// Windows DPAPI (CurrentUser kapsamı) ile yerel veri şifreleme uygulaması.
// Local data protection implementation backed by Windows DPAPI (CurrentUser scope).
public sealed class DpapiDataProtectionService : IDataProtectionService
{
    // Uygulamaya özgü ek entropi baytları. // Application-specific additional entropy bytes.
    private static readonly byte[] ApplicationEntropy =
        Encoding.UTF8.GetBytes("Somnia.Desktop.GoogleAuth.v1");

    public byte[] Protect(byte[] plainBytes)
    {
        ArgumentNullException.ThrowIfNull(plainBytes);
        return ProtectedData.Protect(plainBytes, ApplicationEntropy, DataProtectionScope.CurrentUser);
    }

    public byte[] Unprotect(byte[] protectedBytes)
    {
        ArgumentNullException.ThrowIfNull(protectedBytes);
        return ProtectedData.Unprotect(protectedBytes, ApplicationEntropy, DataProtectionScope.CurrentUser);
    }
}
