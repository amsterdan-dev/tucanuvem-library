# 4. O comprovante que se perdeu no caminho

O atendente aperta Reservar. A tela fica em branco. Na pousada, o recepcionista já anotou o nome de Nina. A agência pode tentar de novo sem correr o risco de pagar por dois quartos?

Marque numa linha os três instantes mais importantes. A pousada recebe o pedido. O banco confirma a reserva. A agência recebe o comprovante. A falha vai acontecer entre o segundo e o terceiro. Do lado da agência, a tela pode parecer igual à de um pedido que nunca chegou.

![A primeira tentativa de reservar V7 é gravada e a conexão cai. A segunda tentativa com V7 recupera o estado da reserva existente.](imagens/perda.png)

## Decida o que se repete

Duas tentativas de transporte usam duas requisições. A intenção comercial continua sendo uma reserva para V7. Uma operação idempotente mantém o efeito pretendido quando o mesmo pedido é repetido. O status pode mudar de 201 para 200. O que precisa permanecer único é o compromisso da pousada.

Em `aulas/04.cs` injete a interrupção com `Abort` exatamente depois da escrita. O contador é incrementado de forma atômica para que apenas a primeira visita derrube a conexão. Observe que a exceção capturada diz respeito ao transporte. As demais verificações precisam demonstrar que o caso construído foi realmente aquele.

```csharp
static partial class Viagem
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await Preparar();
        int visitas = 0;
        await using var app = Hotel(depois: c =>
        {
            if (Interlocked.Increment(ref visitas) == 1) c.Abort();
        });
        using var http = await Cliente(app);
        bool perdeu = false;
        try { using var r = await http.PutAsync("/quartos/V7", null); }
        catch (HttpRequestException) { perdeu = true; }
        var antes = await Estado("hotel","V7");
        Console.WriteLine($"antes da repetição={antes}");
        var chave = erro ? "V8" : "V7";
        using var repetida = await http.PutAsync("/quartos/" + chave, null);
        await using var db = await Abrir("hotel");
        long n = (long)(await Valor(db, "SELECT count(*) FROM mov"))!;
        Console.WriteLine($"perda={perdeu} visitas={visitas} reservas={n}");
        if (!perdeu || visitas != 2 || await Estado("hotel","V7") != "reservado" ||
            (erro && (antes != "reservado" || (int)repetida.StatusCode != 201 || n != 2 || await Estado("hotel","V8") != "reservado")))
            throw new Exception("controle da repetição");
        Exigir(antes == "reservado" && (int)repetida.StatusCode == 200 && n == 1,
               "reserva repetida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

Compare `perda=True visitas=2 reservas=1` com a versão que cria V8. O banco rejeita duplicatas de V7 por meio da chave primária. Para o banco, V8 representa uma viagem genuinamente diferente. Por isso uma chave aleatória nova a cada passagem pelo mecanismo de repetição destrói a garantia que buscávamos.

Antes de repetir a chamada, a bancada consulta o hotel por outra conexão. Procure `antes da repetição=reservado`. Agora sabemos quando a pousada anotou V7, mesmo que alguém devolva um código de sucesso indevido na segunda tentativa.

## Tente enganar o teste

Guarde uma cópia de `03.cs` e `04.cs` fora da pasta `aulas`. Faça as mudanças nos arquivos da bancada atual, sem abrir outra instalação. Em `Hotel`, no arquivo `aulas/03.cs`, crie `int tentativa = 0;` logo depois de `var app = Servidor();`. Na linha que define `novo`, substitua `bool novo = await Iniciar` por `bool novo = Interlocked.Increment(ref tentativa) > 1 && await Iniciar`. A primeira visita pula a gravação e a segunda ainda pode gravar. Mantenha a chamada de `depois` no lugar. A interrupção da conexão sozinha não impediria o servidor de continuar o trabalho.

Em `aulas/04.cs`, antes de imprimir `perda`, acrescente `Console.WriteLine($"segunda={(int)repetida.StatusCode}");`. Rode `./m aula 04`. Espere `antes da repetição=ausente`, `segunda=201`, uma única reserva e `FALHA 04 reserva repetida`. A contagem final seria a mesma se o primeiro pedido tivesse criado a reserva. Que diferença o 200 da segunda visita mostrava? Restaure os dois arquivos e rode `docker compose run --rm -T dev bash validar 04`.

Em uma API com datas, hóspedes e tarifa, o mesmo identificador acompanhado de outro conteúdo pede uma política explícita. Guarde a intenção normalizada junto com o resultado. Ao reconhecer a chave, compare os campos relevantes e recuse o conflito. Defina por quanto tempo a decisão poderá ser recuperada. Apagar a chave enquanto clientes antigos ainda repetem a solicitação pode recriar o problema.

Uma loja imprime uma etiqueta ao confirmar o pedido. A chave do pedido já evita duas linhas na tabela. Evita duas impressões? Só se a decisão de imprimir também for controlada. O efeito externo pode ocorrer entre registrar a intenção e registrar o resultado. O capítulo sobre filas vai retomar essa janela. Antes, falta descobrir o que a empresa de ônibus tem a dizer.

---

[A primeira porta para fora](03%20-%20A%20primeira%20porta%20para%20fora.md) · [Sumário](Sum%C3%A1rio.md) · [Uma poltrona por contrato](05%20-%20Uma%20poltrona%20por%20contrato.md)
