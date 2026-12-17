using StackExchange.Redis;

public static class Compartilhar
{
    public static void UsarRedis(this IServiceCollection servicos)
    {
        servicos.AddStackExchangeRedisCache(o =>
        {
            o.ConfigurationOptions = new ConfigurationOptions
            {
                EndPoints = { "redis:6379" },
                Password = Environment.GetEnvironmentVariable("REDIS_CHAVE"),
                ConnectTimeout = 3000, ConnectRetry = 1, AsyncTimeout = 3000
            };
            o.InstanceName = "vitrine:";
        });
    }
}
