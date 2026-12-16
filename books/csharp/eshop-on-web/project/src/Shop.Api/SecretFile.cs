namespace Shop.Api;

internal static class SecretFile
{
    public static string? Read(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var value = File.ReadAllText(path).TrimEnd('\r', '\n');
        return value.Length > 0 ? value : throw new InvalidOperationException("A configured secret file is empty.");
    }
}
