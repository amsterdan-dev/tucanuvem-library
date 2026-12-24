# 9. Os dois anexos chamados recibo

Dois recibos chegam com o nome `recibo.txt`. Um acompanha a pintura, outro a revisão. O primeiro abre normalmente. Minutos depois, o arquivo continua no lugar e o texto mudou. Se o número de arquivos existentes fosse a única coisa conferida, em que momento alguém notaria a troca?

## Nome de exibição e endereço de guarda

No balcão, o nome ajuda a reconhecer o documento. No armazenamento, precisamos saber qual objeto ler e quem tem autoridade para lê-lo. Uma pasta por empresa resolve parte do problema. Nesta experiência existe uma ficha de teste por oficina e um recibo por ficha. A segunda versão do recibo da mesma oficina substitui a primeira deliberadamente.

O [guia de recebimento de arquivos no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0) orienta tratar o nome vindo do cliente como dado não confiável. Aqui o nome físico é constante, o diretório deriva de uma lista fechada e o processo é dono do volume. O leitor nunca fornece um caminho. Se um nome arbitrário pudesse indicar outro diretório, juntar os segmentos com `Path.Combine` seria insuficiente.

## Guarde os dois antes de abrir o primeiro

Em `aulas/09.cs` produza bytes diferentes e previsíveis. O separador entre os campos serve à comparação visual. Em seguida calcule uma impressão digital dos bytes. Ela é uma maneira compacta de comparar conteúdo com um valor conhecido. Alguém que pudesse trocar tanto o conteúdo quanto a impressão não seria detectado por esse mecanismo sozinho.

```csharp
using System.Security.Cryptography;

static partial class Condominio
{
    static string Pasta(string empresa)
    {
        if (!Bases.ContainsKey(empresa)) throw new ArgumentException("oficina");
        return Path.Combine("/home/app/dados", empresa);
    }

    static byte[] Recibo(Ficha f) => Encoding.UTF8.GetBytes($"{f.Empresa}|{f.Numero}|{f.Servico}");

    static string Impressao(byte[] dados) => Convert.ToHexString(SHA256.HashData(dados));

    static async Task<string> Guardar(Ficha f, bool falha = false)
    {
        var pasta = Pasta(falha ? "ipe" : f.Empresa);
        Directory.CreateDirectory(pasta);
        var arquivo = Path.Combine(pasta, "recibo.txt");
        await File.WriteAllBytesAsync(arquivo, Recibo(f));
        return arquivo;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        var a = await Guardar(Iniciais[0], erro);
        var b = await Guardar(Iniciais[1], erro);
        string ia = Impressao(await File.ReadAllBytesAsync(a));
        string ib = Impressao(await File.ReadAllBytesAsync(b));
        Console.WriteLine($"dois caminhos={a != b} conteúdos distintos={ia != ib}");
        if (erro && (a != b || ia != ib || ib != Impressao(Recibo(Iniciais[1]))))
            throw new Exception("controle do caminho");
        Exigir(a != b && ia == Impressao(Recibo(Iniciais[0])) &&
               ib == Impressao(Recibo(Iniciais[1])), "anexo trocado");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

Na sequência correta, a escrita da Maré não muda os bytes que a Ipê lê depois. No defeito, os dois endereços são iguais e a segunda gravação substitui o primeiro recibo. Confira essa hipótese na sua bancada de estudo. Inverta apenas as linhas de `var a` e `var b`. Rode `./m erro 09`. A mensagem “controle do caminho” indica uma exceção diferente de 42. Agora a Ipê escreve por último e o controle ainda esperava os bytes da Maré. Confira o arquivo no volume.

```bash
docker compose run --rm -T dev cat /home/app/dados/ipe/recibo.txt
```

Espere `ipe|7|Pintura`. Restaure a ordem. Imediatamente depois de `var a`, insira `Console.WriteLine("primeira=" + await File.ReadAllTextAsync(a));`. Rode `./m erro 09` e consulte o arquivo de novo. A primeira leitura mostra `ipe|7|Pintura`. Depois da segunda gravação, o arquivo contém `mare|7|Revisão` e o exercício voltou a falhar com 42. Retire a impressão e valide a aula. Entende por que testar uma oficina por vez pode ocultar a troca?

Veja os bytes no volume da bancada. O mesmo volume acompanha os contêineres temporários até uma remoção explícita.

```bash
docker compose run --rm -T dev bash -c 'cat /home/app/dados/ipe/recibo.txt; echo'
./m shell -c 'cat /home/app/dados/ipe/recibo.txt; echo'
```

Depois da recuperação espere `ipe|7|Pintura`. O atalho interativo exige um terminal. Para uma rotina automática mantenha a primeira forma.

## Quando uma pasta deixa de bastar

Uma assistência técnica permite muitas fotos por ordem. Usar o nome `frente.jpg` até dentro de uma pasta privativa ainda permite sobreposição entre duas ordens. Guarde um identificador interno por objeto e mantenha no cadastro a relação entre oficina, ordem e objeto. Na leitura, parta da ordem autorizada para encontrar o identificador. Um endereço recebido de volta do navegador continua sendo uma indicação a conferir.

Há ainda uma janela entre gravar o arquivo e confirmar o cadastro. Uma falha ali deixa um arquivo sem dono ou um registro sem imagem. Para nossos recibos pequenos vamos experimentar guardar os bytes junto com a linha no banco. Para fotos grandes, compare essa escolha com objetos imutáveis, referências versionadas e descarte posterior dos que ficaram órfãos.

---

[A ficha que ficou na memória](08%20-%20A%20ficha%20que%20ficou%20na%20mem%C3%B3ria.md) · [Sumário](Sum%C3%A1rio.md) · [Um trabalho para depois do expediente](10%20-%20Um%20trabalho%20para%20depois%20do%20expediente.md)
