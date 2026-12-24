# 2. Quem mexe no pedido além da tela

Joana procura a peça 41 e ouve que falta secar. Dois minutos depois ela consulta de novo e já pode entregá-la. Nesse intervalo, ninguém tocou na tela. Quem alterou a resposta?

Comece pelo desenho no seu caderno. Ponha uma seta do balcão para o programa e outra do programa para o banco. Marque cada seta como leitura ou escrita. Falta pelo menos uma seta. A consulta que recebemos só lê o campo `selo`. Para produzir uma mudança que sobreviva à próxima consulta, outra parte precisa escrever.

## Prove a hipótese sem alterar a tela

Compare o comando completo com o atalho `sql` que já está em `m`. Escolha um deles para ver os valores exatos. Os colchetes tornam visíveis os espaços que um terminal pode esconder.

```bash
docker compose exec -T db psql -U postgres -d encomendas -v ON_ERROR_STOP=1 -c "select id,'['||selo||']' from ficha order by id"
./m sql -c "select id,'['||selo||']' from ficha order by id"
```

`exec` entra no serviço do banco já ligado. `-c` passa uma instrução ao cliente SQL. Se a tabela não existir, rode a aula 01. No livro vamos recriar o início do expediente para repetir o incidente.

Na lavanderia, o programa do turno grava diretamente na tabela. Implemente essa tarefa em `aulas/02.cs` com outra conexão. Consulte antes e depois, mantendo o servidor ligado. Para simular uma otimização perigosa, devolva primeiro a resposta guardada na memória.

```csharp
static partial class Legado
{
    static async Task Turno(int id, string selo)
    {
        await using var direta = await Abrir();
        int n = await Alterar(direta,"update ficha set selo=$1 where id=$2",selo,id);
        Exigir(n == 1, "achar a ficha");
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var tela = await Cliente(app);
        var antes = await Ler(tela,41);
        await Turno(41,"P ");
        var depois = erro ? antes : await Ler(tela,41);
        Console.WriteLine($"{antes} -> {depois}");
        if (antes != new Resposta(200, "NAO") ||
            (erro && (depois != antes || await Ler(tela,41) != new Resposta(200, "SIM"))))
            throw new Exception("controle do turno");
        Exigir(depois == new Resposta(200, "SIM"), "enxergar a gravação do turno");
    }
}
```

Nas aulas seguintes, use um par de comandos por vez. As duas linhas com `montar` e as duas com `./m` fazem o mesmo exercício. A segunda de cada par deve sair com 42. Pare aí para investigar. Nesta aula, antes de chamar `validar`, confira a escrita da 41 com a consulta abaixo. Se quiser só a prova automática, use a última linha. Ela já roda o acerto, a falha e a recuperação.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
```

Logo após o erro, mantenha o mesmo terminal e consulte a ficha.

```bash
./m sql -c "select selo from ficha where id=41"
```

Terminou a investigação ou escolheu só a prova automática? Este comando recria as fichas.

```bash
docker compose run --rm -T dev bash validar 02
```

O primeiro resultado deve ir de `NAO` para `SIM`. No erro, o segundo `NAO` parece plausível. A consulta feita logo após a falha mostra o P. O defeito fica entre a escrita e a próxima exibição. Um aviso emitido apenas pela API jamais anunciaria uma atualização que não passou por ela.

![O turno grava na tabela que a API do balcão lê.](imagens/mapa.png)

O número e o selo seguem como parâmetros posicionais. A ordem dos argumentos é a ordem de `$1` e `$2`, explicada pelo [Npgsql](https://www.npgsql.org/doc/basic-usage.html). A contagem de linhas separa uma alteração de uma tentativa sobre um número inexistente.

## Investigue além do programa

Este turno é uma segunda conexão no mesmo processo. Em um serviço recebido, procure tarefas agendadas, permissões, locais que atualizam a tabela e relatórios que a leem. Compare essa lista com registros de execução autorizados e converse com quem fecha o turno. Se o arquivo da matriz chega só aos domingos, um dia útil de observação dificilmente o revelará. Registre o responsável e o último horário conhecido para cada seta. A próxima mudança precisa alcançar também o escritor menos visível.

---

[A ficha que o balcão ainda usa](01%20-%20A%20ficha%20que%20o%20balc%C3%A3o%20ainda%20usa.md) · [Sumário](Sum%C3%A1rio.md) · [O espaço que faz parte da resposta](03%20-%20O%20espa%C3%A7o%20que%20faz%20parte%20da%20resposta.md)
