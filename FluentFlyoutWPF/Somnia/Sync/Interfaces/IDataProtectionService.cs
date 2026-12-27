namespace FluentFlyoutWPF.Somnia.Sync.Interfaces;

// Hassas verileri işletim sistemi düzeyinde şifrelemek için sözleşme (DPAPI).
// Contract for OS-level sensitive data protection (Windows DPAPI).
public interface IDataProtectionService
{
    byte[] Protect(byte[] plainBytes);

    byte[] Unprotect(byte[] protectedBytes);
}
