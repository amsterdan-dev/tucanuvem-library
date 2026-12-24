# Condomínio · caderno de engenharia

Ipê e Maré trabalham em oficinas diferentes. Ambas têm a ficha 7. Depois que uma atendente publica uma troca errada na primeira oficina, a operadora precisa restaurar os dados do início do dia. A outra oficina continuará registrando serviços. No fim, os dois lados abrem suas fichas pela API. O nome descreve serviços comuns e responsabilidades separadas. Cadastro não tornava visível o conflito.

O leitor conhece rotas do ASP.NET Core, C# assíncrono e transações simples. Cofre discute identidade. Almoxarifado apresenta filtros e consultas. Aqui acompanhamos o mesmo identificador local até fora da requisição e voltamos de uma recuperação sem trocar as fronteiras. Dados fictícios e identidade controlada no teste. Nenhuma integração real com pagamento, provedor de identidade ou correio.

## Mapa antes da escrita

Os pontos de partida são cumulativos. A coluna de prova especifica a contraprova e o resultado que libera a continuação. Cada transferência pede aplicar a decisão fora das duas oficinas.

| Etapa | Decisão | Observação e recuperação | Transferência |
| --- | --- | --- | --- |
| 01 | Usar identidade composta na ficha | Mesmo 7 para ambas, conteúdo diferente | Turmas |
| 02 | Resolver identidade, domínio e rota em conjunto | Recusar três combinações inconsistentes | Franquias |
| 03 | Autorizar a ação dentro do vínculo | Gerência de uma equipe não vale na outra | Hospitais |
| 04 | Separar consultas do EF Core | Remover filtro faz surgir a segunda ficha | Agenda |
| 05 | Proteger a tabela com RLS | Conferir SQL direto e escrita recusada | Importação |
| 06 | Limitar o contexto à transação | Reusar conexão e testar sessão sem contexto | Consultas em lote |
| 07 | Distribuir fichas por dois bancos reais | Resolver o destino pelo catálogo e comparar os dois | Residência |
| 08 | Particionar leituras quentes | Aquecer com Ipê e ler Maré | Relatórios |
| 09 | Resolver endereço de arquivo | Mesmo nome, dois conteúdos e chaves independentes | Fotos |
| 10 | Revalidar trabalhos pendentes | Um vínculo é revogado depois de agendar | Lembretes |
| 11 | Combinar plano, assinatura e cota | Disputar uma vaga e simular suspensão | Licenças |
| 12 | Provisionar e evoluir o esquema | Interromper, repetir e só disponibilizar após migração | Lojas novas |
| 13 | Exportar uma versão coerente | Rejeitar vizinha e conferir os bytes do anexo | Portabilidade |
| 14 | Restaurar por empresa | Falha parcial precisa reverter a troca inteira | Recuperação |
| 15 | Excluir apenas o escopo autorizado | Conservar dados de Maré e impedir trabalho antigo | Desligamento |
| 16 | Operar durante recuperação | Consultas HTTP com escrita paralela e conferência das duas empresas | Laboratórios |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. O PostgreSQL usa confiança em rede interna sem porta publicada, dados fictícios, identidade simulada e rotinas de preparação que recriam o estado da bancada. Nunca conecte a um banco real. Uma conexão administrativa cria o cenário e faz a contraprova. O fluxo de negócio na recuperação utiliza a conta com RLS. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="condominio-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh condominio`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/condominio.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Isolamento.** SDK 10.0.405, EF Core 10.0.16, provedor Npgsql 10.0.4 e PostgreSQL 18.7. Consulta sem contexto zerada, com Ipê uma ficha, escrita da Maré recusada com 42501. Retirar o filtro sem RLS mostrou duas. Duas transações na mesma sessão distinguiram zero e uma linha herdada. Dois bancos independentes no mesmo servidor permitiram provar a seleção do destino errado. A conta compartilhada pode definir a configuração de sessão. RLS aqui limita omissões acidentais.
- **Trabalho concorrente.** Uma vaga, duas candidaturas da Ipê e uma assinatura suspensa da Maré. Três usos finais com escrita condicional e quatro na contraprova. A interrupção do cadastro manteve Sol indisponível. Na restauração incorreta a linha desapareceu. Reverter manteve Engano. Na recuperação com Kestrel, a Maré leu Revisão, recebeu 204 e leu Entregue antes de liberar a restauração da Ipê. Tanto HTTP quanto psql e a leitura dos dois anexos confirmaram Pintura e Entregue. A tarefa, o cache local, os arquivos, o provisionamento e as assinaturas têm ensaios próprios. Identidade real, faturamento, restauração externa, limpeza durável, réplicas e metas de disponibilidade ficam fora do laboratório.
- **Didática.** A cena distingue organização de pessoa antes de apresentar SaaS. A causa dos vazamentos muda de consulta para duração, endereço ou autoridade. As quatro figuras foram inspecionadas e as atividades de transferência usam decisões e respostas comentadas. A comparação dos exemplos detectou a perda de um delimitador duplo de SQL no capítulo 4. Trecho corrigido antes da publicação. Revisão assistida por IA, sem leitor-piloto humano.
- **Reconstrução e navegador.** Em volume novo a CI local conferiu o pacote, comparou os 16 blocos C# linha a linha e confirmou as 16 falhas específicas seguidas de recuperação. O Chromium do Docker visitou 17 páginas com seis recursos, 39 blocos, 96 links internos com repetições e cópia via teclado nos 16 capítulos em 360 px claro e 1.280 px escuro. O castor em fundo #FD6D0E foi verificado na busca, mouse, foco, Enter, pausa, movimento reduzido, toque, sem JavaScript e sem imagem. Leitor com 32 testes aprovados.

## Restauração e propriedade dos dados

Na aula 13, `Coletar` monta a representação em memória. Só `Exportar` grava a cópia. A aula 14 usa a coleta para inspecionar o banco sem sobrescrever o arquivo. Após a interrupção o programa relê os bytes e exige Pintura e Polimento. O modo de erro confirma a exclusão, mas deixa a cópia original na pasta de estudo. A validação de recuperação começa outra vez pela criação da bancada.

Na aula 14, altere um byte e substitua a ficha 8 no pacote do chamador durante a pausa. Uma [cópia superficial de um registro](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) ainda expõe o vetor. A prova exige o recibo original da 7 e o serviço original da 8, a recusa prévia de pacote parcial e a preservação da Maré. As remoções das aulas 14 e 15 usam o destino no predicado além da política de linha. O teste não autentica a origem e pressupõe dados estáveis durante a cópia inicial.
