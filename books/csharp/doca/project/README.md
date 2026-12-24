# Doca

Lia já está na estrada quando o telefone toca. Outro caminhão recebeu a mesma hora para descarregar. O cais tem uma única vaga. Quem vai fazer a viagem em vão?

Você vai construir o **Doca**, o programa que recebe pedidos das transportadoras e acompanha a carga da marcação até a saída do caminhão. A equipe da portaria precisa saber quem pode entrar. A do pátio precisa reservar o guindaste. A do caixa quer cobrar pelo tempo certo, mesmo quando alguém aperta o botão duas vezes.

Começaremos com uma pergunta que cabe no telefone de Lia. Ao fim, você terá acompanhado um turno inteiro, provocado uma interrupção no envio de avisos e decidido quais partes vale a pena manter juntas. Esse conjunto de decisões sobre como as partes se relacionam e quanto custa mudá-las é o que vamos chamar de arquitetura de software.

## Comprovar a edição

Abra esta pasta no Bash com Docker e Compose. Dados sintéticos. Não publique os serviços. A imagem usa .NET SDK 10.0.405, Npgsql 10.0.4 e PostgreSQL 18.7. A rede do Compose, o volume de PostgreSQL e o usuário app isolam o estudo. Antes de iniciar, escolha um nome único para esta cópia e anote o valor.

```bash
sufixo=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="doca-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
```

Ao mudar de terminal ou retomar, volte à mesma pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. A API usa a porta local 5080. Execute uma de cada vez. Execute `docker compose build dev`. Confira `docker compose run --rm -T dev dotnet --version` e `./m dotnet --version`. Explore `./m shell`. Cada linha abaixo parte dos arquivos anteriores e inclui a fonte indicada. O ensaio cria um esquema novo, registra o sinal na saída e o remove. Com `set -o pipefail`, grave `docker compose run --rm -T dev bash montar validar 2>&1 | tee ../prova.log` fora da pasta de distribuição ou use `./m validar`. O serviço livro em compose.editorial.yaml repete essa sequência na revisão.

Para cada NN, preveja o efeito descrito na página, execute `./m aula NN`, isole `./m erro NN`, confirme a coluna de divergência e o código 42 e repita `./m aula NN`. Um erro de compilação, comunicação ou preparação invalida a prova. A última coluna descreve uma contraprova intencional. As medidas de tempo variam. Para observar o banco durável, abra `./m api` e em outro terminal `./m sql -c '\dt terminal.*'`. Pare o contêiner que iniciou com `docker stop "$COMPOSE_PROJECT_NAME-api"` e depois rode `./m down`. Os dados da API persistem no volume dessa bancada. Use `./m validar` quando tiver os 35 arquivos de aula e todos os incrementos completos. A recuperação de um teste não depende de excluir o volume. Os exercícios de transferência e as soluções estão na seção final de cada capítulo.

O histórico da API começa quando o gatilho da aula 11 é instalado. Uma carga criada em uma execução anterior sem esse gatilho não ganha registros retroativos. Use uma carga nova em uma hora livre para acompanhar a sequência inteira. A mesma limitação vale para os avisos de saída da aula 18.

| Aula | Previsão e decisão | Incremento | Controle e recuperação | Divergência |
| --- | --- | --- | --- | --- |
| 01 | A hora que ainda está livre | `aulas/01Painel.cs` | `livre` | `404` |
| 02 | Dois nomes no quadro | `aulas/02Reserva.cs` | `201,409` | `201,201` |
| 03 | Dezesseis atendentes | `aulas/03Disputa.cs` | `1 de 16` | `2 de 16` |
| 04 | Uma segunda porta de entrada | `aulas/04Faixa.cs` | `400,201` | `201,409` |
| 05 | O substituto que aceita demais | `aulas/05Contrato.cs` | `201,409` | `201,201` |
| 06 | O recibo se perdeu na estrada | `aulas/06Reenvio.cs` | `201,200,409` | `201,200,200` |
| 07 | A última fração de minuto | `aulas/07Guindaste.cs` | `1,0,1` | `1,1,0` |
| 08 | Um salto impossível | `aulas/08Passagem.cs` | `recusada` | `saiu` |
| 09 | O segundo clique da portaria | `aulas/09Portaria.cs` | `204,409` | `204,204` |
| 10 | A vaga presa pelo guindaste | `aulas/10Combo.cs` | `409,livre` | `409,ocupada` |
| 11 | O que aconteceu entre a entrada e a saída | `aulas/11Historico.cs` | `reservada>patio>saiu` | `reservada>patio` |
| 12 | O nome na prancheta | `aulas/12Credencial.cs` | `403,204` | `204,409` |
| 13 | Quantos caminhões estão lá dentro | `aulas/13Mapa.cs` | `0,1,0` | `0,1,1` |
| 14 | O minuto de doze reais e cinquenta | `aulas/14Politica.cs` | `0,1250,2500` | `0,0,1250` |
| 15 | A conta que só nasce depois da saída | `aulas/15Fatura.cs` | `409,201,200,1250` | `409,201,409,1250` |
| 16 | A balança fala em segundos | `aulas/16Traducao.cs` | `31` | `30` |
| 17 | Quem deve saber da saída | `aulas/17Aviso.cs` | `1,0` | `1,1` |
| 18 | O aviso que aguarda o próximo turno | `aulas/18Caixa.cs` | `1,1` | `0,0` |
| 19 | Uma língua comum para dois programas | `aulas/19Ponte.cs` | `aceito` | `incompatível` |
| 20 | Receber outra vez sem dobrar o efeito | `aulas/20Destino.cs` | `1,0` | `1,1` |
| 21 | A confirmação que nunca voltou | `aulas/21Entrega.cs` | `1,True` | `1,False` |
| 22 | Duas mãos na mesma fila | `aulas/22Disparador.cs` | `B` | `-` |
| 23 | A ficha que ninguém consegue ler | `aulas/23Quarentena.cs` | `3,0` | `2,1` |
| 24 | O preço atravessa uma fronteira | `aulas/24Servico.cs` | `1250` | `indisponível` |
| 25 | Um intervalo antes de bater outra vez | `aulas/25Disjuntor.cs` | `falha,falha,bloqueado,1250` | `falha,falha,falha,1250` |
| 26 | O preço volta para dentro | `aulas/26Retorno.cs` | `3 iguais` | `2 iguais` |
| 27 | Cancelar sem apagar a história | `aulas/27Compensacao.cs` | `cancelada,0` | `cancelada,1` |
| 28 | Quem segura o crachá | `aulas/28Papeis.cs` | `401,403,204` | `401,204,409` |
| 29 | Fechar as entradas antigas | `aulas/29Perimetro.cs` | `404,404,200` | `401,404,200` |
| 30 | O banco entrou na regra de preço | `aulas/30Dependencias.cs` | `0` | `1` |
| 31 | Costurar duas pontas de uma investigação | `aulas/31Rastreio.cs` | `ligada` | `solta` |
| 32 | O painel que parece rápido | `aulas/32Orcamento.cs` | `dentro` | `fora` |
| 33 | Uma coluna atravessa duas versões | `aulas/33Mudanca.cs` | `2,2` | `2,1` |
| 34 | O quadro desapareceu | `aulas/34Restauro.cs` | `0,0` | `1,1` |
| 35 | O turno das onze | `aulas/35Turno.cs` | `201,204,204,201,2500,1` | `201,204,204,201,2500,0` |
