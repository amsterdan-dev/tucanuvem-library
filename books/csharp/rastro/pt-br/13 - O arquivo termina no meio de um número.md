# 13. O arquivo termina no meio de um número

O caminhão enviou duas medições e o servidor parou. Ao abrir o arquivo, o operador encontra um número de sequência no fim e nenhum valor depois dele. É possível recuperar alguma coisa?

Um diário de escrita antecipada registra mudanças antes de tratá-las como duráveis no estado principal. No PostgreSQL, o WAL participa da recuperação de páginas e transações. Nosso arquivo didático contém apenas uma sequência de operações individuais de tamanho fixo. O objetivo é reconhecer um prefixo completo de mudanças.

![O leitor exige o par completo antes de avançar a posição de recuperação.](imagens/aula13.png)

O leitor exige o par completo antes de avançar a posição de recuperação.

O escritor binário grava inteiros de quatro bytes. Cada operação exige oito. A experiência grava uma operação inteira e sempre começa a segunda. A variante interrompida deixa doze bytes. O leitor só avança quando restam pelo menos oito. Um salto na sequência de um registro completo provoca recusa explícita.

### Arquivo `aulas/13Registro.cs`

```csharp
public sealed class Registro() : Etapa(13, "2,90", "1,45")
{
    public static string Recuperar(string caminho)
    {
        using var f=File.OpenRead(caminho);
        using var r=new BinaryReader(f);
        int ultimo=0,soma=0;
        while(f.Length-f.Position>=8)
        {
            var seq=r.ReadInt32();
            if(seq!=ultimo+1) throw new InvalidDataException("lacuna");
            soma+=r.ReadInt32();
            ultimo=seq;
        }
        return $"{ultimo},{soma}";
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var caminho=Path.GetTempFileName();
        try
        {
            using(var f=new FileStream(caminho,FileMode.Create,FileAccess.Write))
            {
                using var w=new BinaryWriter(f);
                w.Write(1); w.Write(45);
                w.Write(2);
                if(!risco) w.Write(45);
                w.Flush();
                f.Flush(true);
            }
            return Task.FromResult(Recuperar(caminho));
        }
        finally { File.Delete(caminho); }
    }
}
```

## Antes de conferir

As duas operações somam 90. Uma cauda parcial permite recuperar apenas a primeira, com valor 45. `Flush(true)` solicita a descarga do arquivo para o dispositivo. Não desligamos fisicamente o servidor. Um registro de oito bytes com dados corrompidos pode parecer válido. O comprimento sozinho é insuficiente.

```bash
docker compose run --rm -T dev bash montar aula 13
docker compose run --rm -T dev bash montar erro 13
docker compose run --rm -T dev bash montar aula 13
```

```text
13 OK | 2,90 | alvo 2,90
13 DIVERGIU | 1,45 | alvo 2,90
13 OK | 2,90 | alvo 2,90
```

Com o atalho, rode `./m aula 13`, depois `./m erro 13` (saída 42) e novamente `./m aula 13`.

## Agora é com você

E se a sequência 2 estivesse completa e o programa tivesse prometido ao cliente que a gravação 3 também estava salva?

## Uma forma de conferir

O arquivo não justificaria essa promessa. A confirmação precisa vir depois da garantia de durabilidade adotada, com tratamento de erros e proteção contra registros inválidos. A recuperação de produção também precisa de uma política para transações com várias operações e uma fonte alternativa diante de perda física.

[A ordem de escrita do WAL](https://www.postgresql.org/docs/18/wal-intro.html)

---

[O valor apagado que volta](12%20-%20O%20valor%20apagado%20que%20volta.md) · [Sumário](Sum%C3%A1rio.md) · [O recomeço que conta duas vezes](14%20-%20O%20recome%C3%A7o%20que%20conta%20duas%20vezes.md)
