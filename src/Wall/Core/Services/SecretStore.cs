using System.Security.Cryptography;
using System.Text;

namespace Wall.Core.Services;

public static class SecretStore
{
    public static string Protect(string? plain)
    {
        if (string.IsNullOrWhiteSpace(plain))
            return "";

        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), optionalEntropy: null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }

    public static string Unprotect(string? protectedValue)
    {
        if (string.IsNullOrWhiteSpace(protectedValue))
            return "";

        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(protectedValue), optionalEntropy: null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return "";
        }
    }
}
