using Microsoft.AspNetCore.Authentication.JwtBearer;

public static class Tokens
{
    public const string Issuer = "https://issuer:8443/realms/arquivo";

    public static void AddAccessTokens(this IServiceCollection services)
    {
        services.AddAuthentication().AddJwtBearer(options =>
        {
            options.Authority = Issuer;
            options.Audience = "arquivo-api";
            options.IncludeErrorDetails = false;
            options.MapInboundClaims = false;
            var rules = options.TokenValidationParameters;
            rules.AuthenticationType = "Arquivo.Access";
            rules.ValidateIssuer = true;
            rules.ValidIssuer = Issuer;
            rules.ValidateAudience = true;
            rules.ValidateLifetime = true;
            rules.RequireSignedTokens = true;
            rules.ValidateIssuerSigningKey = true;
            rules.ValidAlgorithms = ["RS256"];
            rules.ClockSkew = TimeSpan.FromSeconds(20);
        });
        services.AddAuthorization(options =>
        {
            foreach (var (policy, scope) in new[] { ("reader", "arquivo.ler"), ("writer", "arquivo.editar") })
                options.AddPolicy(policy, rule => rule
                    .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .RequireClaim("typ", "Bearer")
                    .RequireAssertion(ctx => ctx.User.FindAll("scope")
                        .Any(c => c.Value.Split(' ').Contains(scope, StringComparer.Ordinal))));
        });
    }
}
