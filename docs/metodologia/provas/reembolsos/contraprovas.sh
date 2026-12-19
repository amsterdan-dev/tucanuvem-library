#!/usr/bin/env bash
# Apenas dentro do serviço dev. Reproduz a auditoria da revisão 256f067.
set -euo pipefail
cd "$(mktemp -d)"
cp -R /work/{src,tests,global.json,Reembolsos.slnx} .
find src tests -type d \( -name bin -o -name obj \) -prune -exec rm -rf -- {} +
for caso in controle pessoa recibo precoce dupla retorno; do
    echo "Ensaio $caso"
    cp /work/src/Infra/{Pagamentos,Registro}.cs src/Infra/
    cp /work/src/Importacao/Importar.cs src/Importacao/
    cp /work/src/Aplicacao/Solicitacoes/Solicitar.cs src/Aplicacao/Solicitacoes/
    rm -f tests/Checks/Perguntas.cs
    falha=
    case "$caso" in
        pessoa)
            falha=TitularDiferente
            sed -i 's/"$pessoa", operador/"$pessoa", "lia"/' src/Infra/Registro.cs ;;
        recibo)
            falha=DoisValores
            sed -i 's/SELECT p.centavos FROM pagamentos p/SELECT (SELECT MIN(q.centavos) FROM pagamentos q JOIN despesas e ON e.codigo=q.codigo WHERE e.titular=d.titular) FROM pagamentos p/' src/Infra/Pagamentos.cs ;;
        precoce)
            falha=SoUmaLinha
            sed -i 's/public IEnumerable<Retorno> Executar(TextReader arquivo, string operador)/public IEnumerable<Retorno> Executar(TextReader arquivo, string operador) => LerTudo(arquivo, operador).ToArray();\n    private IEnumerable<Retorno> LerTudo(TextReader arquivo, string operador)/' src/Importacao/Importar.cs ;;
        dupla)
            falha=GanhadorAssociado
            sed -i 's/if (item is null || !registro.TentarGravar(item, operador, canal))/if (item is null || (!registro.TentarGravar(item, operador, canal) \&\& canal == Canal.Interno))/' src/Aplicacao/Solicitacoes/Solicitar.cs ;;
    esac
    dotnet test --project tests/Checks --minimum-expected-tests 63 | tee originais
    grep -Fxq '  succeeded: 63' originais
    cp /provas/Perguntas.cs tests/Checks/
    rc=0
    dotnet test --project tests/Checks --filter-class Perguntas --minimum-expected-tests 4 > extras 2>&1 || rc=$?
    if [[ -z $falha ]]; then
        [[ $rc == 0 ]] && grep -Fxq '  succeeded: 4' extras || { cat extras; exit 1; }
    else
        [[ $rc == 2 ]] && grep -Fq "failed Perguntas.$falha " extras &&
            grep -Fq 'Assert.' extras && grep -Fxq '  succeeded: 3' extras || { cat extras; exit 1; }
    fi
    echo "Conferido $caso · 63 originais · ${falha:-4 novas provas aprovadas}"
done
