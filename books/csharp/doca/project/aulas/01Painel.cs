public sealed class Painel() : Etapa(1, "livre", "404")
{
    public override string Sql => """
        create table if not exists agenda(
            hora int primary key check(hora between 0 and 23),
            carga text unique not null,
            empresa text not null,
            estado text not null default 'reservada',
            versao int not null default 1)
        """;

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/agenda/{hora:int:range(0,23)}", async (int hora) =>
            await db.Ler("select case when exists(select from agenda where hora=$1) then 'ocupada' else 'livre' end", hora));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        using var r = await mesa.Http.GetAsync(risco ? "/agenda/24" : "/agenda/14");
        return r.IsSuccessStatusCode ? await r.Content.ReadAsStringAsync() : ((int)r.StatusCode).ToString();
    }
}
