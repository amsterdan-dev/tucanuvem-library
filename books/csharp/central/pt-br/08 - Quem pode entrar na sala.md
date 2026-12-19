# 8. Quem pode entrar na sala

Bia percebe que o nome da sua sala é azul. Por curiosidade, troca o parâmetro da chamada para verde. A tela nunca ofereceu essa opção. Mesmo assim a chamada chega ao servidor. Quem decide se ela pode entrar?

Agrupar conexões facilita mandar uma atualização a várias pessoas. Uma lista de destinos não responde se cada pessoa continua tendo direito de ler os dados. A [documentação de grupos do SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/groups?view=aspnetcore-10.0) chama atenção para essa diferença.

## Faça a escolha do lado que guarda os dados

O cadastro da bancada emite dois valores aleatórios no início. O de Bia dá acesso somente à sala azul enquanto o vínculo está ativo. O de Ivo permite entrar na verde. O cliente .NET envia o identificador de sessão em um cabeçalho, sem colocar o nome da pessoa como prova da identidade.

O exemplo usa uma credencial de teste em memória, restrita a conexões locais. Uma implantação real deve integrar os [mecanismos de autenticação e autorização do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/signalr/authn-and-authz?view=aspnetcore-10.0) e políticas por recurso. Clientes de navegador têm restrições diferentes para cabeçalhos de WebSocket. Observe as [orientações de segurança do SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/security?view=aspnetcore-10.0) sobre transporte protegido, credenciais e registros de requisições. Não escreva os identificadores nos logs.

## Tente entrar e depois perder o direito

Em `aulas/08.cs` comece pela permissão de Bia na sala correta. Tente a vizinha e em seguida remova o vínculo de Bia com a própria sala. A conexão permanece aberta. A última chamada pergunta novamente se o acesso vale agora.

```csharp
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Portaria(bool falha = false)
    {
        public readonly string Bia = Guid.NewGuid().ToString("N");
        public readonly string Ivo = Guid.NewGuid().ToString("N");
        public volatile bool Ativa = true;
        public bool Pode(string? chave, string sala) =>
            (chave == Bia && Ativa && (sala == "azul" || falha)) ||
            (chave == Ivo && sala == "verde");
    }

    public class Atendente(Portaria entrada) : Hub
    {
        protected void Autorizar(string sala)
        {
            var chave = Context.GetHttpContext()?.Request.Headers["X-Sessao"].ToString();
            if (!entrada.Pode(chave, sala)) throw new HubException("sem permissão");
        }

        public async Task Entrar(string sala)
        {
            Autorizar(sala);
            await Groups.AddToGroupAsync(Context.ConnectionId, sala);
        }

        public string Testar(string sala)
        {
            Autorizar(sala);
            return sala;
        }
    }

    static HubConnection Conectar(Uri url, string chave) =>
        new HubConnectionBuilder().WithUrl(new Uri(url, "/sala"),
            o => o.Headers.Add("X-Sessao", chave)).Build();

    static async Task<bool> Negada(Func<Task> tarefa)
    {
        try { await tarefa(); return false; }
        catch (HubException e) when (e.Message.Contains("sem permissão")) { return true; }
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        var entrada = new Portaria(erro);
        await using var app = AbrirHub(s => s.AddSingleton(entrada));
        app.MapHub<Atendente>("/sala");
        using var http = await Cliente(app);
        await using var c = Conectar(http.BaseAddress!, entrada.Bia);
        await c.StartAsync();
        await c.InvokeAsync("Entrar", "azul");
        bool outra = await Negada(() => c.InvokeAsync("Entrar", "verde"));
        entrada.Ativa = false;
        bool revogada = await Negada(() => c.InvokeAsync<string>("Testar", "azul"));
        Console.WriteLine($"vizinha barrada={outra} revogação respeitada={revogada}");
        Exigir(outra && revogada, "sala indevida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

As duas negativas devem ser verdadeiras. Na contraprova Bia consegue ingressar na sala verde. Se o teste apenas escondesse a opção na interface, nunca faria a chamada proibida. Se negasse todas as chamadas, a entrada inicial falharia. É importante manter as duas pontas da prova.

## O que acontece com um grupo antigo?

Mudar o campo `Ativa` não expulsa automaticamente uma conexão que já foi incluída. Um envio para o grupo ainda pode alcançá-la. Por isso o desenho deste livro usa o grupo para dizer apenas “houve mudança”. A leitura do texto passa por uma nova decisão de acesso. Mesmo a existência de atividade pode ser informação restrita. Em um atendimento real, remova as inscrições ao revogar o vínculo, encerre as conexões afetadas quando necessário e propague a decisão às réplicas.

Se a associação mudar no meio de uma consulta demorada, defina qual instante controla a autorização e como lidar com resultados pendentes. Um teste que lê logo depois de revogar cobre a decisão nova, não a interrupção de toda leitura já iniciada.

Uma supervisora pode participar de três salas. Seu identificador de conexão muda quando troca de aparelho. Qual chave usar para guardar a permissão? O vínculo da pessoa com a sala. Cada aparelho terá sua conexão, que precisará identificar a pessoa novamente e restabelecer apenas as inscrições que ela ainda pode fazer.

---

[A conversa ganha métodos](07%20-%20A%20conversa%20ganha%20m%C3%A9todos.md) · [Sumário](Sum%C3%A1rio.md) · [O histórico que sobrevive à conexão](09%20-%20O%20hist%C3%B3rico%20que%20sobrevive%20%C3%A0%20conex%C3%A3o.md)
