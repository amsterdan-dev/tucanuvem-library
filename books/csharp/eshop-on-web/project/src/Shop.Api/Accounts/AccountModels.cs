namespace Shop.Api.Accounts;

public sealed record EmailInput(string? Email);
public sealed record Credentials(string? Email, string? Password);
public sealed record EmailToken(string? Email, string? Token);
public sealed record ResetInput(string? Email, string? Token, string? Password);
public sealed record CodeInput(string? Code);
public sealed record PasswordInput(string? Password);
public sealed record CsrfToken(string Token);
public sealed record Message(string Detail);
public sealed record SessionView(bool SignedIn, string? Email, bool Admin, bool MfaEnabled, bool MfaVerified, bool SandboxPayments, Guid? AccountId);
public sealed record LoginView(bool RequiresTwoFactor);
public sealed record AuthenticatorView(string Key, string Uri);
public sealed record RecoveryCodes(IReadOnlyList<string> Codes);
