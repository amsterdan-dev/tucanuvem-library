public sealed class Repeticao() : Etapa(3, "201,200,409,1", "201,200,201,2")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var l=Relogio.Marco("m3","R3",850,"balanca");
        var a=await mesa.Post("/leituras",l);
        Mesa.Exigir(await mesa.Post("/leituras",l with {Instante=l.Instante.AddTicks(1)})==400,
            "precisão que o banco não conserva");
        var semFuso=new { l.Id,l.Carga,l.Ponto,l.Decimos,instante="2026-12-20T14:10:00" };
        Mesa.Exigir(await mesa.Post("/leituras",semFuso)==400,"faltou o fuso");
        var b=await mesa.Post("/leituras",l with { Instante=l.Instante.ToOffset(TimeSpan.FromHours(-3)) });
        var c=await mesa.Post("/leituras",l with { Id=risco?"outro3":l.Id,Decimos=80 });
        return $"{a},{b},{c},{await mesa.Db.Ler("select count(*) from diario where carga='R3'")}";
    }
}
