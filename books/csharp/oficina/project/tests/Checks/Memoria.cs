using Aplicacao;
using Execucao;

public sealed class Memoria : IAtendimentos
{
    private readonly Dictionary<Guid, Leitura> dados = [];
    public List<ReparoLiberado> Fatos { get; } = [];

    public void Incluir(Estado inicial)
    {
        Leitura.ConferirAbertura(inicial);
        dados.Add(inicial.Id, new Leitura(inicial, 0));
    }
    public Leitura Obter(Guid id) => dados[id];

    public void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato)
    {
        anterior.ConferirMudanca(atual, fato);
        if (Obter(atual.Id) != anterior) throw new ConflitoDeGravacao();
        dados[atual.Id] = new Leitura(atual, anterior.Controle + 1);
        if (fato is not null) Fatos.Add(fato);
    }
}
