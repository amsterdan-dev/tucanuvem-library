using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Shop.Api.Ordering;

namespace Shop.Api.Accounts;

internal static class AccountsEndpoints
{
    public static void MapAccounts(this RouteGroupBuilder api)
    {
        var accounts = api.MapGroup("/account").WithTags("Conta");
        accounts.MapGet("/csrf", (HttpContext ctx, IAntiforgery csrf) =>
            new CsrfToken(csrf.GetAndStoreTokens(ctx).RequestToken!)).WithName("getCsrf");
        accounts.MapGet("/session", Session).WithName("getSession");
        accounts.MapPost("/register", Register).WithName("register").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/confirm", Confirm).WithName("confirmEmail").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/resend-confirmation", Resend).WithName("resendConfirmation").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/forgot-password", Forgot).WithName("forgotPassword").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/reset-password", Reset).WithName("resetPassword").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/login", Login).WithName("login").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/mfa/login", LoginMfa).WithName("loginMfa").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/mfa/recover", Recover).WithName("recoverMfa").RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/mfa/setup", Setup).WithName("setupMfa").RequireAuthorization().RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/mfa/enable", Enable).WithName("enableMfa").RequireAuthorization().RequireRateLimiting("account").ShopProblems();
        accounts.MapPost("/logout", async (SignInManager<IdentityUser<Guid>> manager) =>
        {
            await manager.SignOutAsync();
            return new Message("Sessão encerrada.");
        }).WithName("logout").RequireAuthorization().ShopProblems();
    }

    private static async Task<SessionView> Session(HttpContext ctx, UserManager<IdentityUser<Guid>> users, IConfiguration settings)
    {
        var user = await users.GetUserAsync(ctx.User);
        return new(user is not null, user?.Email, ctx.User.IsInRole("CatalogAdmin"),
            user?.TwoFactorEnabled ?? false, ctx.User.HasClaim("amr", "mfa"),
            settings.GetValue<bool>("Shop:SandboxPayments"), user?.Id);
    }

    private static async Task<Message> Register(Credentials input, UserManager<IdentityUser<Guid>> users,
        AccountMailer mail, CancellationToken ct)
    {
        var email = Email(input.Email);
        var password = Password(input.Password);
        var account = new IdentityUser<Guid> { Id = Guid.NewGuid(), Email = email, UserName = email };
        var result = await users.CreateAsync(account, password);
        if (result.Succeeded) await Confirmation(account, users, mail, ct);
        else if (result.Errors.Any(x => x.Code is not ("DuplicateEmail" or "DuplicateUserName"))) Check(result);
        return new("Se o cadastro estiver disponível, você receberá um e-mail de confirmação.");
    }

    private static async Task<Message> Confirm(EmailToken input, UserManager<IdentityUser<Guid>> users)
    {
        var user = await users.FindByEmailAsync(Email(input.Email)) ?? throw InvalidToken();
        Check(await users.ConfirmEmailAsync(user, Decode(input.Token)));
        return new("E-mail confirmado. Você já pode entrar.");
    }

    private static async Task<Message> Resend(EmailInput input, UserManager<IdentityUser<Guid>> users, AccountMailer mail,
        CancellationToken ct)
    {
        if (await users.FindByEmailAsync(Email(input.Email)) is { EmailConfirmed: false } user)
            await Confirmation(user, users, mail, ct);
        return new("Se houver uma conta a confirmar, enviaremos um novo link.");
    }

    private static async Task<Message> Forgot(EmailInput input, UserManager<IdentityUser<Guid>> users, AccountMailer mail,
        CancellationToken ct)
    {
        if (await users.FindByEmailAsync(Email(input.Email)) is { EmailConfirmed: true } user)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            await mail.Send(user.Email!, "Redefina sua senha — eShop", Link("reset", user.Email!, token), ct);
        }
        return new("Se o endereço estiver cadastrado, enviaremos um link para recuperar a senha.");
    }

    private static async Task<Message> Reset(ResetInput input, UserManager<IdentityUser<Guid>> users)
    {
        var user = await users.FindByEmailAsync(Email(input.Email)) ?? throw InvalidToken();
        Check(await users.ResetPasswordAsync(user, Decode(input.Token), Password(input.Password)));
        return new("Senha atualizada. Entre novamente.");
    }

    private static async Task<LoginView> Login(Credentials input, HttpContext ctx, UserManager<IdentityUser<Guid>> users,
        SignInManager<IdentityUser<Guid>> signIn, Shopping shop, CancellationToken ct)
    {
        var email = Email(input.Email);
        if (input.Password is not { Length: > 0 and <= 128 }) throw InvalidLogin();
        // Use a fixed dummy hash to keep the password verification cost for unknown accounts.
        if (await users.FindByEmailAsync(email) is not { } user)
        {
            _ = signIn.UserManager.PasswordHasher.VerifyHashedPassword(new(), DummyPasswordHash, input.Password);
            throw InvalidLogin();
        }
        var result = await signIn.PasswordSignInAsync(user, input.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.RequiresTwoFactor) return new(true);
        if (!result.Succeeded) throw InvalidLogin();
        await MergeCart(ctx, shop, user.Id, ct);
        return new(false);
    }

    private static async Task<LoginView> LoginMfa(CodeInput input, HttpContext ctx, SignInManager<IdentityUser<Guid>> signIn,
        Shopping shop, CancellationToken ct)
    {
        var user = await signIn.GetTwoFactorAuthenticationUserAsync() ?? throw InvalidLogin();
        var result = await signIn.TwoFactorAuthenticatorSignInAsync(Code(input), isPersistent: false, rememberClient: false);
        if (!result.Succeeded) throw InvalidLogin();
        await MergeCart(ctx, shop, user.Id, ct);
        return new(false);
    }

    private static async Task<LoginView> Recover(CodeInput input, HttpContext ctx, SignInManager<IdentityUser<Guid>> signIn,
        Shopping shop, CancellationToken ct)
    {
        var user = await signIn.GetTwoFactorAuthenticationUserAsync() ?? throw InvalidLogin();
        var result = await signIn.TwoFactorRecoveryCodeSignInAsync(input.Code?.Trim() ?? "");
        if (!result.Succeeded) throw InvalidLogin();
        await MergeCart(ctx, shop, user.Id, ct);
        return new(false);
    }

    private static async Task<AuthenticatorView> Setup(PasswordInput input, ClaimsPrincipal principal,
        UserManager<IdentityUser<Guid>> users, SignInManager<IdentityUser<Guid>> signIn)
    {
        var user = await users.GetUserAsync(principal) ?? throw InvalidLogin();
        if (user.TwoFactorEnabled) throw HttpErrors.Conflict("A verificação em duas etapas já está ativa.");
        if (!await users.CheckPasswordAsync(user, input.Password ?? "")) throw InvalidLogin();
        if (await users.GetAuthenticatorKeyAsync(user) is not { Length: > 0 })
        {
            Check(await users.ResetAuthenticatorKeyAsync(user));
            await signIn.RefreshSignInAsync(user);
        }
        var key = (await users.GetAuthenticatorKeyAsync(user))!;
        var label = Uri.EscapeDataString($"eShop:{user.Email}");
        return new(key, $"otpauth://totp/{label}?secret={key}&issuer=eShop&digits=6");
    }

    private static async Task<RecoveryCodes> Enable(CodeInput input, ClaimsPrincipal principal,
        UserManager<IdentityUser<Guid>> users, SignInManager<IdentityUser<Guid>> signIn)
    {
        var user = await users.GetUserAsync(principal) ?? throw InvalidLogin();
        if (user.TwoFactorEnabled) throw HttpErrors.Conflict("A verificação em duas etapas já está ativa.");
        if (!await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, Code(input)))
            throw HttpErrors.Invalid("Código do autenticador inválido.");
        Check(await users.SetTwoFactorEnabledAsync(user, true));
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await signIn.RefreshSignInAsync(user);
        return new(codes?.ToArray() ?? throw new InvalidOperationException("Recovery codes were not created."));
    }

    private static async Task MergeCart(HttpContext ctx, Shopping shop, Guid buyer, CancellationToken ct)
    {
        if (ShoppingSession.Guest(ctx) is not { } owner) return;
        await shop.MergeGuest(buyer, owner, ct);
        ShoppingSession.ClearGuest(ctx);
    }

    private static async Task Confirmation(IdentityUser<Guid> user, UserManager<IdentityUser<Guid>> users,
        AccountMailer mail, CancellationToken ct) =>
        await mail.Send(user.Email!, "Confirme seu e-mail — eShop",
            Link("confirm", user.Email!, await users.GenerateEmailConfirmationTokenAsync(user)), ct);

    private static string Link(string action, string email, string token) =>
        QueryHelpers.AddQueryString("/conta", new Dictionary<string, string?>
        {
            ["action"] = action, ["email"] = email, ["token"] = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
        });

    private static string Decode(string? token)
    {
        try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token ?? "")); }
        catch (FormatException) { throw InvalidToken(); }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw HttpErrors.Invalid(string.Join(" ", result.Errors.Select(x => x.Description)));
    }

    private static string Email(string? email) => email?.Trim() is { Length: <= 254 } value && new EmailAddressAttribute().IsValid(value)
        ? value : throw HttpErrors.Invalid("Informe um e-mail válido.");

    private static string Password(string? password) => password is { Length: >= 12 and <= 128 }
        ? password : throw HttpErrors.Invalid("Use uma senha de 12 a 128 caracteres.");

    private static string Code(CodeInput input) => (input.Code ?? "").Replace(" ", "").Replace("-", "");
    private static ShopException InvalidLogin() => new(401, "Credenciais inválidas ou conta indisponível.");
    private static ShopException InvalidToken() => HttpErrors.Invalid("Link inválido ou expirado.");

    private static readonly string DummyPasswordHash = new PasswordHasher<IdentityUser<Guid>>()
        .HashPassword(new(), Guid.NewGuid().ToString());
}
