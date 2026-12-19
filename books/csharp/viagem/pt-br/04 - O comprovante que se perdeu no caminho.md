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
        var chave = erro ? "V8" : "V7";
        using var repetida = await http.PutAsync("/quartos/" + chave, null);
        await using var db = await Abrir("hotel");
        long n = (long)(await Valor(db, "SELECT count(*) FROM mov"))!;
        Console.WriteLine($"perda={perdeu} visitas={visitas} reservas={n}");
        Exigir(perdeu && visitas == 2 && (int)repetida.StatusCode == 200 && n == 1,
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

## Tente enganar o teste

Retire a chamada que cria a reserva e deixe a primeira conexão cair antes da escrita. Se a segunda chamada criar um quarto pela primeira vez, qual observação mudará? A resposta será 201. A contagem final ainda será uma reserva. Conferir também a resposta da segunda tentativa distingue o experimento correto de uma coincidência.

Em uma API com datas, hóspedes e tarifa, o mesmo identificador acompanhado de outro conteúdo pede uma política explícita. Guarde a intenção normalizada junto com o resultado. Ao reconhecer a chave, compare os campos relevantes e recuse o conflito. Defina por quanto tempo a decisão poderá ser recuperada. Apagar a chave enquanto clientes antigos ainda repetem a solicitação pode recriar o problema.

Uma loja imprime uma etiqueta ao confirmar o pedido. A chave do pedido já evita duas linhas na tabela. Evita duas impressões? Só se a decisão de imprimir também for controlada. O efeito externo pode ocorrer entre registrar a intenção e registrar o resultado. O capítulo sobre filas vai retomar essa janela. Antes, falta descobrir o que a empresa de ônibus tem a dizer.

---

[A primeira porta para fora](03%20-%20A%20primeira%20porta%20para%20fora.md) · [Sumário](Sum%C3%A1rio.md) · [Uma poltrona por contrato](05%20-%20Uma%20poltrona%20por%20contrato.md)
