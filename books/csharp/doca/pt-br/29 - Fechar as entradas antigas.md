# 29. Fechar as entradas antigas

O treinamento acabou. Um coletor velho no portão continua enviando solicitações para o endereço anterior. A nova tela pede crachá. O coletor antigo continua conseguindo movimentar a carga?

Inventariar endereços é parte da migração. Remover um botão só altera o programa de quem usa o botão. A fronteira efetiva está no servidor. Queremos que as duas operações antigas deixem de executar e que o painel continue disponível.

![Siga os caminhos de movimentação. A rota de operação exige o papel antes de executar o comando.](imagens/aula29.png)

Siga os caminhos de movimentação. A rota de operação exige o papel antes de executar o comando.

Depois de selecionar a rota, o middleware examina o modelo escolhido pelo roteador. A decisão usa o destino reconhecido e dispensa tentar adivinhar variações da URL escrita pelo cliente. Uma rota antiga termina em 404 sem chamar a próxima etapa. Preservamos os arquivos históricos para que o aluno possa reproduzir as versões anteriores. Em um serviço mantido, remova os mapeamentos depois da migração.

### Arquivo `aulas/29Perimetro.cs`

```csharp
public sealed class Perimetro() : Etapa(29, "404,404,200", "401,404,200")
{
    public override int[] Substitui => [9,12];
    public override void Mapear(WebApplication app,Banco db)
    {
        // As rotas de entrada antigas saem de circulação.
        app.UseRouting();
        app.Use(async (ctx,next) =>
        {
            var modelo = (ctx.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
            if (modelo is "/mover" or "/entrada")
            {
                ctx.Response.StatusCode=404;
                return;
            }
            await next(ctx);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        Mesa.Exigir(await Reenvio.Reservar(mesa.Db,new Pedido(1,"X","Lua"))==201,"carga de controle");
        await mesa.Db.Mudar("insert into condutor values('X','Ana')");
        var a = await mesa.Post(risco ? "/operacao" : "/mover",new Movimento("X",1,"patio"));
        var b = await mesa.Post("/entrada",new Chegada("X","Ana"));
        Mesa.Exigir(await mesa.Db.Ler("select estado || versao from agenda where carga='X'")
            == "reservada1","rota antiga alterou a reserva");
        using var c = await mesa.Http.GetAsync("/agenda/1");
        return $"{a},{b},{(int)c.StatusCode}";
    }
}
```

## Antes de conferir

Antes de chamar a rota, reservamos uma carga real para Ana. Sem o bloqueio ela entraria, por isso também exigimos que a carga continue reservada na versão 1. Uma carga inexistente poderia produzir 404 por outro motivo. A prova verifica os dois endereços antigos e uma consulta ainda viva. A contraprova troca o primeiro pela rota nova sem crachá e observa 401. O ensaio final aposenta as provas 9 e 12 de acesso aberto. Elas permanecem no percurso incremental. Os demais comandos, como criar uma reserva e emitir uma fatura, continuam sendo experimentos locais abertos.

```bash
docker compose run --rm -T dev bash montar aula 29
docker compose run --rm -T dev bash montar erro 29
docker compose run --rm -T dev bash montar aula 29
```

```text
29 OK | 404,404,200 | alvo 404,404,200
29 DIVERGIU | 401,404,200 | alvo 404,404,200
29 OK | 404,404,200 | alvo 404,404,200
```

Com o atalho, rode `./m aula 29`, depois `./m erro 29` (saída 42) e novamente `./m aula 29`.

## Agora é com você

Que teste impediria introduzir amanhã uma terceira rota aberta com outro nome?

## Uma forma de conferir

Prefira autorização exigida por padrão no grupo de operações ou uma política global com exceções pequenas. Percorra os endpoints registrados e confirme os metadados de autorização. Complete com testes externos sem credencial e com papel errado. Uma lista de bloqueios conhecida não encontra sozinha o caminho que ainda não conhecemos.

[Filtros de endpoints no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0) · [Substituição gradual em sistemas existentes](https://learn.microsoft.com/pt-br/azure/architecture/patterns/strangler-fig)

---

[Quem segura o crachá](28%20-%20Quem%20segura%20o%20crach%C3%A1.md) · [Sumário](Sum%C3%A1rio.md) · [O banco entrou na regra de preço](30%20-%20O%20banco%20entrou%20na%20regra%20de%20pre%C3%A7o.md)
