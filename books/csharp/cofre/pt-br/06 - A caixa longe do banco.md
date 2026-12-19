# 6. A caixa longe do banco

No fim do turno, alguém mostra uma linha do banco com título e identificador. “O recibo está salvo.” Ana pede que leiam a última palavra. A equipe descobre que o texto não está naquela linha. Em qual serviço procurar? E quem precisa da chave para devolver a palavra certa?

## O preço de separar

Para conteúdos com até 1.024 bytes, eu começaria guardando texto e metadados na mesma transação do PostgreSQL se pudesse escolher o sistema do zero. Uma leitura seria mais simples, o backup teria uma fronteira e o recibo inteiro poderia aparecer de uma vez. A cooperativa desta história já tem um serviço de armazenamento com um ciclo próprio de retenção. Vamos manter a separação para descobrir quanto ela cobra da aplicação.

`aulas/06/Objetos.cs` apresenta uma interface de armazenamento de objetos. Imagine um balcão que recebe o nome de um recipiente, uma chave e uma sequência de bytes. O nome do recipiente, ou bucket, separa os ensaios. A chave nasce do GUID do documento. O título jamais vira caminho. A palavra “chave” aqui significa localização. A chave criptográfica tem outro papel e fica em outro lugar.

No `compose.yaml` o serviço `s3` executa o [Moto em modo servidor](https://docs.getmoto.org/en/latest/docs/server_mode.html). O cliente de C# usa a API do SDK do S3 por HTTP dentro da rede isolada. `ForcePathStyle` faz o nome do recipiente ir no caminho, evitando depender de um nome DNS novo a cada execução. As duas cadeias na configuração do cliente são marcadores aceitos pelo simulador. Não correspondem a contas. Não conecte o laboratório a um serviço externo. O ensaio não testa permissões IAM, retenção real, TLS até o depósito, versionamento ou durabilidade.

Ao chegar ao método `Identificadores`, acompanhe o caminho de volta. Se a aplicação gravou um nome que representa o número do documento, conseguimos transformar aquele nome no mesmo número? Guardaremos os números em um conjunto. A ordem em que as caixas aparecem pode mudar sem que tenhamos perdido uma delas. No plantão do capítulo 10 vamos comparar esse conjunto com a lista do banco.

## Feche o envelope no lugar certo

Em `Objetos.cs`, siga o recorte que cria a proteção específica.

```csharp
IDataProtector Protecao(Guid id) =>
    provedor.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
```

O provedor é o serviço de Data Protection da aplicação. O primeiro nome delimita a finalidade do conteúdo e a versão desse contrato. O segundo liga o envelope ao documento. Ao ler, a operação precisa reconstruir a mesma combinação. Isso ajuda a impedir que um envelope seja aceito em outro contexto. Os nomes são públicos. O material secreto está no anel de chaves.

Em `Gravar`, `Protect` recebe o texto antes do envio. A resposta normal de `Ler` exige a operação inversa, `Unprotect`. Já a senha do capítulo 2 só precisava ser conferida. Uma função de derivação de senha não devolveria a última palavra que Ana pediu. Escolha o mecanismo pela operação que precisa continuar possível.

A [configuração de Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0) tem uma consequência importante. Ao apontar explicitamente para uma pasta, precisamos planejar proteção das chaves em repouso. A bancada guarda o anel num volume isolado, sem proteção adicional por certificado. A API consegue ler tanto o anel quanto o objeto. Um comprometimento desse processo quebra nossa premissa. Para arquivo de longo prazo, compare criptografia de envelope gerida por serviço de chaves, política de retenção, recuperação e segregação de funções antes de adotar este desenho.

## Abra três janelas de observação

No `Program.cs` novo, acompanhe `Gravar`, `Bruto` e `Ler`. Responda antes de rodar. Se o texto literal estiver ausente no objeto bruto, isso já demonstra proteção criptográfica?

```bash
docker compose run --rm -T dev bash montar 06 aula
```

Pelo atalho, `./m aula 06` executa a mesma prova. Procure `OK 06 · objeto protegido e finalidade isolada` e saída zero.

O teste confirma um objeto, ausência do trecho literal na representação gravada, leitura pela finalidade correta e rejeição por uma finalidade diferente. O último controle espera uma `CryptographicException`. A ausência do trecho sozinha passaria até numa conversão de representação reversível por qualquer pessoa. A alegação de proteção depende do mecanismo documentado e da guarda das chaves.

`./m erro 06` pede que a leitura recupere o lote 32 quando guardamos o 31. A asserção `regra objeto recuperado` falha mesmo com uma gravação bem-sucedida. Restaure com `./m aula 06`. Se ocorrer falha antes de gravar, confira `docker compose ps`. Um serviço indisponível não é uma demonstração de rejeição criptográfica.

## Oficina de finalidade

Mantenha o propósito de negócio e troque só o documento. Depois do bloco que verifica a finalidade incorreta na aula 06, acrescente este segundo bloco.

```csharp
var outraVia = provedor.CreateProtector("Cofre.Recibo.v1", Guid.NewGuid().ToString("N"));
try
{
    outraVia.Unprotect(bruto);
    Exigir(false, "documento diferente");
}
catch (System.Security.Cryptography.CryptographicException) { }
```

É tentador capturar qualquer exceção para anunciar que a operação falhou. Isso engoliria inclusive o erro da própria asserção. O `catch` limitado permite que um sucesso indevido faça a aula terminar com 42.

## O arquivo que voltou do backup

O depósito foi recuperado de uma cópia de ontem. O banco voltou de uma cópia de hoje. Quais duas listas você compararia antes de reabrir a leitura? Pense em um terceiro recurso que também precisa voltar.

**Comentário.** Compare os identificadores confirmados no banco com as chaves existentes no depósito, nos dois sentidos. Verifique ainda se as versões correspondem. Um nome igual pode apontar para uma geração anterior. Recupere o material de proteção necessário e prove leitura em ambiente autorizado com dados de ensaio. Um inventário com a mesma contagem dos dois lados pode esconder uma troca. Agora vamos decidir quem pode solicitar essa abertura.

---

[O apóstrofo e a segunda chave](05%20-%20O%20ap%C3%B3strofo%20e%20a%20segunda%20chave.md) · [Sumário](Sum%C3%A1rio.md) · [Duas pessoas e um endereço](07%20-%20Duas%20pessoas%20e%20um%20endere%C3%A7o.md)
