# Esteira · caderno de engenharia

É possível fechar o catálogo da cooperativa antes da abertura sem interromper a consulta de preços? Um operador tem 512 MiB e duas CPUs lógicas para o programa. O banco tem orçamento separado. O fornecedor manda linhas numeradas a partir de um. Toda posição deve virar um preço ou uma rejeição explicável. O simulador usa centavos, não processa pagamentos.

O Radar já pôs lojas em concorrência. Aqui seguimos o tempo de vida de uma linha, da primeira leitura à confirmação durável, e investigamos o custo de cada decisão no runtime. O nome Esteira liga etapas a uma vazão mensurável. O nome alternativo Turbo sugeria que acelerar uma etapa bastaria. Para ler, é útil conhecer C#, coleções e SQL básico. Comece pelo [sumário](../pt-br/Sum%C3%A1rio.md).

## Mapa antes da escrita

Cada linha começa no estado anterior. A última coluna indica onde usar o mesmo julgamento.

| Aula | Pergunta e alteração | Prova e defeito | Transferência |
| --- | --- | --- | --- |
| 01 | Uma oferta com preço inválido desaparece? Criar o recibo | Três linhas, duas aceitas. Suprimir a rejeição | Fila de inscrições |
| 02 | Quanto dura uma referência? Reter a remessa em processo filho | Limite da heap e falta de memória contra leitura incremental | Galeria de fotos |
| 03 | Quanto custa separar campos? Trocar Split por fatias | Mesma soma com orçamento de bytes por linha | Leitura de logs |
| 04 | A chamada já acabou? Suspender uma validação | Portão aberto e fechado contra retorno prematuro | Tela de pagamento |
| 05 | Quem ficou com o trabalhador? Saturar um pool de ensaio | Sonda responde ou espera pela liberação | Atendimento |
| 06 | Até onde ler? Expor uma sequência assíncrona | Ler três e parar, contrastar materialização | Relatórios |
| 07 | Quando reaproveitar? Servir regras locais | Contar acessos ao caminho lento e validar ValueTask | Catálogo multilíngue |
| 08 | A desistência chegou ao leitor? Encaminhar token | Interromper depois de três registros e durante uma leitura | Exportação |
| 09 | Como dividir validação? Processar fatias da entrada | Igualdade com o cálculo serial, cauda ímpar | Imagens |
| 10 | De quem é o total? Coordenar atualizações | Forçar duas leituras do mesmo valor | Vagas |
| 11 | Quantos lotes admitir? Limitar permissões | Contar admissões e recuperar vaga após exceção | Clientes de banco |
| 12 | E se o destino atrasar? Impor um teto | Segunda publicação pendente contra perda silenciosa | Coleta de sensores |
| 13 | Quem acorda o produtor? Propagar falha | Encerrar os dois lados e preservar a causa | Conversão de vídeo |
| 14 | O que está gravado? Importar via COPY | Transação revertida contra confirmação indevida | Boletos |
| 15 | Onde retomar? Confirmar um marco junto do lote | Repetição e leitura por outra conexão | Notas fiscais |
| 16 | Como ligar as etapas? Usar lotes e pressão no fluxo real | Relatório comparado ao estado do banco | Migração de clientes |
| 17 | A API pode receber duas cópias? Disputar uma chave | Exclusão e status HTTP | Pedidos repetidos |
| 18 | Qual recurso esgotou? Coletar contadores, trace e dump | Distinguir retenção de atividade transitória | Incidente de memória |
| 19 | Como comparar? Produzir o mesmo arquivo e medir pulso | Leituras da fonte e latência enquanto a dependência atrasa | Fotos em lote |
| 20 | O fornecedor pode publicar? Interromper, retomar e conferir | Integridade linha a linha contra adulteração com mesma contagem | Decisão em outro domínio |

## Reconstrução com Docker

Use Bash e Compose v2 ou posterior. Não use um banco de terceiros. O modo de laboratório usa confiança dentro de uma rede interna e reinicializa apenas suas tabelas de treino. O projeto público contém todos os fontes necessários para estudar. Os diagramas Mermaid e a receita de integração ficam aqui na referência.

Na raiz deste projeto, execute o bloco em Bash. Ele sorteia um nome para separar o banco e os arquivos até de outra cópia da mesma aula. Ao sair, remove os volumes e a imagem local dessa bancada. Para estudar e manter o estado entre comandos, siga o sumário em uma pasta própria. Não rode duas aulas com gravação em paralelo no mesmo banco.

```bash
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="esteira-${id:?}"
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose build dev
  docker compose up -d --wait db
  docker compose run --rm -T dev bash montar 01 aula
  codigo=0
  docker compose run --rm -T dev bash montar 01 erro || codigo=$?
  test "$codigo" = 42
  docker compose run --rm -T dev bash validar
)
```

O segundo modo termina com 42. Sem argumentos, `validar` exige as aulas de 01 a 20 antes de compilar a primeira. Para cada etapa cobra sucesso, falha específica e recuperação. No 19, a fonte deve ter entregue de um a quatro lotes na primeira confirmação. No modo com retenção, o contador mede as 24.576 linhas do arquivo original, mesmo que só parte da cópia tenha chegado ao banco. O pacote preserva `./m aula NN`, `./m erro NN`, `./m sql`, `./m shell` e `./m dotnet`. Na raiz do acervo execute `bash .github/validar-livro.sh esteira` para comparar manifesto, arquivos, blocos C# e exercícios de fronteira. A cópia do aluno não recebe os scripts de publicação.

Para regenerar o pacote na pasta deste projeto, use a lista positiva. Não empacote o diretório inteiro.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/esteira.tar.gz'
```

## Parecer de 19 de dezembro de 2026

- **Execução.** SDK 10.0.405, Npgsql 10.0.4, PostgreSQL 18.7, duas CPUs e 512 MiB para o serviço de estudo. Vinte etapas verdes, vinte falhas de motivo conhecido, vinte recuperações. A rotina pequena usa 12.293 linhas no final. Uma cópia com a comparação de preço relaxada no Markdown foi recusada pelo confronto do exemplo com o código. O pacote tem aviso MIT, sem credenciais ou dados reais.
- **Incidente de memória.** Conferidos contador, traço e despejo somente do filho sintético nos modos corretos e defeituosos. Os dois trabalhadores do caso 05 ficaram na mesma espera. O histórico de 18 reteve 128 instâncias contra uma transitória. A lista e o vetor aparecem em `gcroot`. As coletas são locais e descartáveis. Os capítulos 18 e 19 separam as observações de taxa, retenção e latência. As amostras não sustentam ganho inequívoco no percentil 95.
- **Escala fora da CI.** `docker compose run --rm -T dev bash montar 20 aula escala` produziu 5.120.000.000 bytes. Parou após 1.048.576 posições, retomou com nova conexão, levou 40,34 s no intervalo instrumentado e registrou pico de 76 MiB no processo. A confirmação SQL independente mostrou posições 1 a 10.000.000, 10.030 recusas e soma dos saldos 50.000.005. Zero divergências. Queda do host, pressão no banco compartilhado e tráfego independente de lojas ficam fora do ensaio.
- **Didática.** Apresentação pelo recibo e classificação manual antes da ferramenta. No capítulo 5 uma sonda mede o prazo antes da liberação. No 14 a diferença entre receber e confirmar exige outro observador. No 20 o erro sobrevive ao teste de quantidade. A transferência final exige escolher ordem por encomenda. Revisão editorial assistida por IA, sem avaliação humana individual ou teste com turma.
- **Leitura.** Na prévia, Chromium em Docker conferiu 21 páginas, seis recursos, 52 blocos, 120 destinos de navegação interna contados com repetições e a primeira cópia de cada capítulo em 360 px no claro e 1.280 px no escuro. A estante foi conferida em 1.250 e 369 px, por animal sem acento, mouse, foco, entrada pelo teclado, pausa, toque, redução de movimento e sem imagem. O salto separa a cauda da espuma sem ocupar a área do botão. Cor exclusiva de fundo #FDF0B5.

## Coordenação no .NET 10

A aula 10 delimita a seção síncrona com [System.Threading.Lock](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/lock). A prova exige 1.040 com as duas leituras intercaladas e recusa a soma baseada no valor antigo. A aula 12 usa [itemDropped](https://learn.microsoft.com/dotnet/api/system.threading.channels.channel.createbounded?view=net-10.0) e exige simultaneamente o valor perdido e a ordem da fila de duas vagas. Confundir os dois critérios de remoção deve falhar por `política de descarte`. O ensaio deliberadamente não mede vazão.
