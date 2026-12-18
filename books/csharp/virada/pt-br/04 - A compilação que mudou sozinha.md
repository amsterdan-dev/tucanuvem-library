# 4. A compilação que mudou sozinha

O teste de Bia passou ontem. Hoje a equipe reconstrói a mesma revisão e a restauração toma outra decisão. Antes de procurar um erro em `Agenda.cs`, liste tudo que o compilador precisa receber além do código que você escreveu. Quem escolhe cada uma dessas peças?

Vamos separar duas perguntas. Podemos explicar qual biblioteca entrou na compilação? Se pudermos, temos motivo para considerá-la adequada hoje? Uma biblioteca pode permanecer idêntica e passar a ter uma vulnerabilidade conhecida durante a madrugada.

## Um pedido e uma decisão

Volte ao `PackageReference` do capítulo 3. A declaração simples `10.0.4` é interpretada pelo NuGet como uma faixa com limite inferior inclusivo. O resolvedor normalmente escolhe a menor versão aplicável. Não precisamos supor que toda restauração instala automaticamente a versão mais nova para reconhecer um risco. Outra referência pode mudar o conjunto de restrições. Uma origem pode perder um pacote. O SDK também faz parte dessa decisão.

Imagine que A aceite a partir de 2 e B exija a partir de 3 da mesma dependência indireta. Quando B entra, satisfazer A com 2 deixa de resolver o conjunto. A aplicação pode mudar sem uma alteração na linha que menciona A. No Virada atual há um caso menor, conveniente para ler inteiro.

**Em `Virada/Virada.csproj`, substitua**

```xml
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
```

**Por**

```xml
    <Driver>10.0.4</Driver>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="$(Driver)" />
```

Extraímos a versão em uma propriedade do MSBuild para variar uma entrada sem editar o projeto entre tentativas. A configuração de lock pede que o NuGet registre o grafo resolvido. Gere a primeira proposta **uma vez** durante a construção do projeto. Se já recebeu o arquivo de um colega, comece pela comparação e pela restauração travada a seguir.

```bash
# Máquina A
docker compose run --rm -T dev dotnet restore Virada --use-lock-file
```

Compare o arquivo gerado com a referência abaixo. Conserve o arquivo gerado quando o conteúdo coincidir. Ele é produzido pelo NuGet sem quebra de linha final. No exercício de reconstrução, esta é a referência que acompanha o código.

**Arquivo `Virada/packages.lock.json`**

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      }
    }
  }
}
```

Leia a linha `requested` como “a partir de 10.0.4”. `resolved` mostra a escolha concreta no alvo `net10.0` e `contentHash` registra o resumo do conteúdo desse pacote. Uma mudança de hash merece investigação, mesmo quando o nome permanece igual. Nunca copie o novo valor só para silenciar a ferramenta. Confirme a origem, o histórico da alteração e o conteúdo que pretende aceitar.

O arquivo registra um único pacote direto nesta combinação. O runtime compartilhado continua entrando pela imagem. Travar o grafo do NuGet não fixa as camadas Linux nem a plataforma do processador. Guarde o arquivo junto do projeto e revise os dois no mesmo pedido de mudança.

## A regra da integração

```bash
# Máquina A
docker compose run --rm -T dev dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
docker compose run --rm -T dev dotnet package list --project Virada --vulnerable --include-transitive --no-restore
```

`--locked-mode` exige coerência com o arquivo existente. `NuGetAuditMode=all` inclui dependências transitivas na consulta de alertas. Adotamos `-warnaserror` na restauração para tratar avisos como erros, inclusive problemas de acesso às fontes de auditoria. Esse critério é deliberadamente rigoroso. Uma indisponibilidade da fonte pode impedir a entrega de uma correção urgente. Para abrir exceção seriam necessários justificativa, responsável e prazo de revisão.

O segundo comando é um relatório para leitura. Não use o simples fato de ele ter terminado como uma decisão de aprovação. Neste ensaio, a fonte consultada não indicou pacotes vulneráveis. Isso descreve a resposta recebida naquele momento, com aquelas fontes. Bibliotecas sem alertas ainda podem conter defeitos. Revise os [limites da auditoria do NuGet](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) e a [resolução e o arquivo de lock](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files).

## Quebre apenas uma premissa

Antes de executar, olhe de novo a faixa. A versão travada 10.0.4 também caberia em uma faixa que começa em 10.0.3. Você espera que o NuGet aceite a mudança do pedido?

```bash
# Máquina A
docker compose run --rm -T dev dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror -p:Driver=10.0.3
echo "$?"
```

```text
error NU1004: The package reference Npgsql version has changed from [10.0.4, ) to [10.0.3, ).
1
```

O diagnóstico acima é um recorte. O pedido registrado mudou. O resultado travado até poderia atender ao intervalo, mas não foi revisado sob a nova declaração. A propriedade passada na linha de comando vale para essa invocação. Abra o arquivo para confirmar que a versão gravada continua intacta.

Se o erro mencionar DNS, certificado ou acesso à origem, você ainda não demonstrou a divergência. Corrija a conectividade e rode a tentativa válida antes de repetir. Apagar o lock nesse ponto removeria a própria evidência cuja presença queríamos testar.

## Volte a uma base conhecida

```bash
# Máquina A
docker compose run --rm -T dev dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
docker compose run --rm -T dev dotnet build Virada -c Release --no-restore -warnaserror
docker compose run --rm -T dev dotnet Virada/bin/Release/net10.0/Virada.dll provar
```

Mantenha o banco do capítulo anterior em execução. Se o tiver parado, rode `docker compose up -d --wait --wait-timeout 60 db` antes da prova. A [restauração explícita](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-restore) seguida de `--no-restore` separa as responsabilidades. Executar diretamente a DLL recém-compilada evita uma nova compilação implícita no meio da verificação.

Espere zero em cada etapa, `pronta=200`, uma reserva criada, um conflito e `repetir=200 alterar=409 inválido=400`. O grafo compatível permitiu compilar. Só o ensaio observou o contrato que Bia precisa. Para conferir o recibo fora da aplicação, localize o identificador impresso na saída de `./m sql -c 'SELECT oficina, cliente, horario FROM agenda ORDER BY oficina;'`.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | dotnet | shell | down" ;;
  restaurar) dev dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror "$@" ;;
  auditar) dev dotnet package list --project Virada --vulnerable --include-transitive --no-restore ;;
```

```bash
# Máquina A
./m restaurar -p:Driver=10.0.3
echo "$?"
./m restaurar
./m auditar
./m dotnet build Virada -c Release --no-restore -warnaserror
./m dotnet Virada/bin/Release/net10.0/Virada.dll provar
```

`./m restaurar` permite parâmetros adicionais para estudo. A futura rotina de integração controlará seus próprios argumentos. Um desenvolvedor pode experimentar opções sem transformá-las silenciosamente na política da equipe.

## Sua vez

Saiu uma correção importante do driver. Uma colega propõe que toda execução da integração regenere o lock e o aceite se os testes passarem. Escreva uma alternativa em quatro passos e diga em qual ponto bloquearia a atualização mesmo com todos os testes verdes.

### Depois da tentativa

Eu abriria uma alteração isolada da propriedade, resolveria o grafo fora do modo travado, examinaria o diff de referências e hashes e só então rodaria restauração travada, auditoria e prova de escrita em ambiente limpo. Uma nova origem inesperada ou uma dependência sem explicação justificaria interromper a promoção. Automatizar a proposta de atualização é útil. A decisão de aceitar o novo conjunto precisa continuar visível na revisão.

Bia depende ainda de outra escolha. A DLL que acabamos de conferir está em uma pasta que outro processo pode substituir. Como transportar exatamente o conjunto que vamos testar?

[Voltar ao sumário](Sum%C3%A1rio.md)
