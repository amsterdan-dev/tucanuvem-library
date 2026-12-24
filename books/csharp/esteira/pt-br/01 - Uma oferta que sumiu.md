# 1. Uma oferta que sumiu

Um fornecedor escreveu três linhas no papel. A primeira promete seis pacotes de café a R$ 7,90 cada. A segunda traz um preço negativo. Na terceira, o último pacote já foi vendido. No fim da conferência ele ouve que a cooperativa aceitou duas ofertas. Pode ir embora?

Se você cuidasse do balcão, provavelmente apontaria o erro da segunda linha. A informação de que um item acabou também tem valor. Se descartarmos a terceira, alguém pode vender o que já saiu da prateleira. Nossa primeira decisão é aceitar saldo zero, recusar preço menor ou igual a zero e recusar saldo negativo. Precisamos prestar contas inclusive das recusas.

## Escreva o recibo no papel

| Posição | Centavos por unidade | Saldo | Destino |
| --- | ---: | ---: | --- |
| 1 | 790 | 6 | Aceita |
| 2 | -1 | 3 | Rejeitada |
| 3 | 250 | 0 | Aceita |

O programa receberá cada linha como três números inteiros separados por ponto e vírgula. A posição identifica uma linha dentro da remessa. Não é o código permanente de um produto. Os preços já chegam em centavos. Isso tira do nosso contrato a decisão sobre como arredondar uma fração de centavo.

Guarde duas perguntas para o fim. Todas as posições receberam um destino? Cada posição recebeu o destino correto? Somar aceitas e rejeitadas responde só a parte da primeira. Uma duplicata pode esconder uma ausência. Hoje usaremos o papel como conferência independente.

## Prepare a bancada

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Uma%20posi%C3%A7%C3%A3o%20para%20cada%20linha.md). Ao voltar, mantenha a pasta que criou e comece no bloco do `export`. O download e a extração a seguir são a alternativa pronta.

Salve o [material de Esteira](arquivos/esteira.tar.gz) com o nome `esteira.tar.gz`. Abra o Bash nessa pasta. Use contêineres Linux, com integração do WSL se estiver no Windows. Na primeira execução você precisa de internet para obter as imagens, o driver do banco e as ferramentas de investigação. Confira as versões e extraia com seu usuário.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/trabalho" -w /trabalho mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf esteira.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, escolha um nome exclusivo para o banco e os arquivos desta cópia. Rode o bloco abaixo uma vez e guarde a linha de `export` que ele imprimir. Ao abrir outro terminal, volte à mesma pasta e execute **só aquela linha** para reutilizar o nome. Sortear um novo nome aponta para outro banco. Duas cópias com o mesmo nome podem apagar os dados uma da outra quando uma aula reinicia as tabelas.

```bash
export COMPOSE_PROJECT_NAME
bancada=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
COMPOSE_PROJECT_NAME="esteira-${bancada:?}"
echo "export COMPOSE_PROJECT_NAME=$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

`-v` permite ao programa de extração escrever aqui. `-w` aponta para a pasta onde ele começa. `--network none` isola a extração, depois que a imagem estiver disponível. Mantenha o mesmo nome de projeto ao reabrir o terminal. Ele separa sua bancada de outra cópia, inclusive os discos virtuais chamados volumes.

Em `compose.yaml` há duas máquinas de trabalho simuladas por contêineres. `dev` usa o SDK 10.0.405 e enxerga a pasta em `/livro` somente para leitura. O banco PostgreSQL 18 tem disco próprio. `--wait` aguarda seu teste de saúde. Se a partida falhar, use `docker compose logs db`. A autenticação por confiança só cabe nesta rede interna descartável, sem portas publicadas e com dados inventados. Qualquer participante dessa rede consegue agir como administrador do banco.

## Construa antes de comparar

Se usou o pacote, extraia uma segunda cópia só para consulta, sem iniciar serviços ali. Na bancada, abra `aulas/01.cs`, guarde a assinatura de `Aula01` e apague o corpo do método. Se partiu da montagem manual, crie esse arquivo usando a assinatura do bloco C# a seguir. Escreva um laço que classifica cada linha da tabela. Comece com a situação em que o funcionário deixa de marcar as recusas. Use `erro` para ligar esse defeito. O que deve mudar no recibo quando o desligarmos?

`montar` copia para uma pasta temporária só as aulas até o número pedido. A classe `partial` permite reunir os trechos dos vários arquivos em um único tipo. `Entrada.txt` vira o ponto de partida `Program.cs`. Ele chama o método da vez. `Base.cs` oferece `Exigir`, que interrompe a prova com o motivo escolhido. O arquivo de dependências fixa as versões e a compilação usa Release. Cada execução começa limpa.

```csharp
static partial class Esteira
{
    internal readonly record struct Oferta(int Numero, int Centavos, int Saldo)
    {
        public bool Valida => Centavos > 0 && Saldo >= 0;
    }

    static Oferta Separar(string linha)
    {
        var campos = linha.Split(';');
        if (campos.Length != 3) throw new FormatException("três campos");
        return new(int.Parse(campos[0]), int.Parse(campos[1]), int.Parse(campos[2]));
    }

    public static Task Aula01(bool erro, string[] args)
    {
        string[] lista = ["1;790;6", "2;-1;3", "3;250;0"];
        if (Separar("1;0;6").Valida) throw new Exception("preço zero");
        if (Separar("1;790;-1").Valida) throw new Exception("saldo negativo");
        if (!Separar("1;1;0").Valida) throw new Exception("um centavo sem estoque");
        int aceitas = 0, rejeitadas = 0;
        foreach (var linha in lista)
        {
            if (Separar(linha).Valida) aceitas++;
            else if (!erro) rejeitadas++;
        }
        Console.WriteLine($"lidas={lista.Length} aceitas={aceitas} rejeitadas={rejeitadas}");
        Exigir(aceitas == 2 && rejeitadas == 1, "recibo incompleto");
        return Task.CompletedTask;
    }
}
```

`Oferta` reúne três valores e sabe dizer se passam pela regra. `Split` corta a linha e `Parse` converte cada campo. Uma linha incompleta ou com letras onde deveria haver um número interrompe o processamento. Esse defeito é diferente de receber três números e recusar uma oferta. Mais adiante vamos decidir de onde retomar depois de uma interrupção. `Task.CompletedTask` diz ao chamador que esta etapa terminou. Voltaremos a essa escolha com uma tarefa que demora.

O que significa zero em cada coluna? Preço zero invalida a oferta. Saldo zero informa que ela está esgotada e ainda permite atualizar a loja. Antes de contar as três linhas do recibo, o programa confere três exemplos isolados. Com um centavo e saldo zero a oferta passa. Teste trocar só uma das duas comparações e veja qual exemplo denuncia a mudança.

## Provoque a falha

```bash
docker compose run --rm -T dev bash montar 01 erro
echo "$?"
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

A primeira chamada deve imprimir `lidas=3 aceitas=2 rejeitadas=0` e `FALHA 01 recibo incompleto`. Consulte o código de saída imediatamente. O 42 marca uma falha prevista. Se aparecer erro de compilação, corrija o código antes de interpretar a prova. O modo `aula` precisa devolver a rejeição e mostrar `OK  01`. Já `validar` compila uma vez, testa o caminho corrigido, exige a falha pelo motivo exato e repete o corrigido. Procure `RECUPERADA 01`.

## Monte um comando curto

Em `run`, o Compose cria um contêiner para a chamada. `--rm` remove esse contêiner depois. `-T` dispensa um terminal interativo. Trocar o final da linha é o suficiente para abrir o compilador, o ensaio ou a versão defeituosa. O arquivo `m` que você já montou ou extraiu encurta esses comandos. Compare a sua cópia com o bloco abaixo e encontre a linha que atende ao pedido `./m erro 01`.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
modo=${1:-help}
if (($#)); then shift;fi
dev(){ docker compose run --rm -T dev "$@"; }
case "$modo" in
  aula|erro) dev bash montar "${1:?informe o capítulo com dois dígitos}" "$modo" "${@:2}" ;;
  dotnet) dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d feira -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
  *) echo 'Use ./m help' >&2;exit 2;;
esac
```

`shift` retira o nome da ação. As aspas ao redor de `"$@"` preservam os limites dos argumentos, até quando um deles contém espaços. O atalho de `dotnet` deixa as escolhas da ferramenta nas suas mãos. Por exemplo, experimente primeiro a forma longa e depois a curta.

```bash
chmod +x m
docker compose run --rm -T dev dotnet --list-sdks
./m dotnet --list-sdks
./m up
./m erro 01
./m aula 01
docker compose run --rm dev bash
```

Dentro desse terminal, rode `DESTINO=/tmp/minha bash montar 01 preparar`, depois `cd /tmp/minha` e `dotnet run --no-build -c Release -- aula`. Experimente `dotnet build --help`. Saia com `exit`. Para entrar de novo use `./m shell`. Alterações em `/tmp` desaparecem ao sair. Faça as permanentes no editor, na pasta original. Se quiser parar agora, `docker compose down` ou `./m down` preserva os volumes. Evite acrescentar `-v` se deseja conservar os dados.

## Troque o erro

Imagine uma fila de inscrições. O sistema registra três decisões, mas duas dizem respeito à mesma pessoa. Escreva um teste que perceba o problema mesmo que a conta feche.

**Conferência.** Compare a lista de identificadores esperados com os que receberam decisão, incluindo quantas vezes cada um aparece. Aqui ainda guardamos só os totais. Na última manhã da feira, a prova vai ter de chegar até cada posição. Antes disso precisamos descobrir se a lista inteira cabe no programa.

---

[Sumário](Sum%C3%A1rio.md) · [Uma remessa maior que a memória](02%20-%20Uma%20remessa%20maior%20que%20a%20mem%C3%B3ria.md)
