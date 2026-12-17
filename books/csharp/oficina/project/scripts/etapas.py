"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = [
    '.gitattributes .gitignore Oficina.slnx compose.yaml dev/Dockerfile global.json m src/Execucao/Execucao.csproj src/Execucao/Politica.cs tests/Checks/Checks.csproj tests/Checks/LinguagemTests.cs',
    'src/Orcamentos/Escopo.cs src/Orcamentos/Orcamentos.csproj tests/Checks/EscopoTests.cs',
    'src/Orcamentos/Proposta.cs tests/Checks/PropostaTests.cs',
    'src/Execucao/Ordem.cs tests/Checks/OrdemTests.cs',
    'src/Aplicacao/Aplicacao.csproj src/Aplicacao/Fronteira.cs tests/Checks/TraducaoTests.cs',
    'src/Aplicacao/Atendimento.cs tests/Checks/RevisaoTests.cs',
    'src/Aplicacao/Estado.cs tests/Checks/RetomadaTests.cs',
    'src/Aplicacao/Recepcao.cs tests/Checks/Memoria.cs tests/Checks/RecepcaoTests.cs',
    'src/Dados/Arquivo.cs src/Dados/Banco.cs src/Dados/Dados.csproj tests/Checks/ArquivoTests.cs tests/Checks/Laboratorio.cs',
    'tests/Checks/ConcorrenciaTests.cs',
    'src/Dados/Painel.cs tests/Checks/PainelTests.cs',
    'src/Api/Api.csproj src/Api/Program.cs tests/Checks/ApiTests.cs',
    '.dockerignore Dockerfile compose.rede.yaml scripts/rede.sh tests/Checks/MapaTests.cs',
]
files = re.compile(r'^\*\*Arquivo `([^`]+)`\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)
patches = re.compile(r'^\*\*Em `([^`]+)`, substitua\*\*\n\n```\w+\n(.+?)^```\n\n'
                     r'\*\*Por\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)


def reconstruct():
    current = {}
    for i, names in enumerate(allowed, 1):
        key = f'{i:02}'
        page, = book.glob(key + ' - *.md')
        text = page.read_text(encoding='utf-8')
        expected = set(names.split())
        blocks = files.findall(text)
        if len(blocks) != len(expected) or set(dict(blocks)) != expected:
            raise ValueError(f'Arquivos inesperados no capítulo {key}')
        current.update(blocks)
        edits = patches.findall(text)
        if len(edits) != text.count('`, substitua**'):
            raise ValueError(f'Confira as substituições do capítulo {key}')
        for name, old, new in edits:
            if name not in current or current[name].count(old) != 1:
                raise ValueError(f'Trecho ausente ou ambíguo em {key} / {name}')
            current[name] = current[name].replace(old, new)
        yield key, current.copy()


def write(path, data):
    path.mkdir(parents=True, exist_ok=False)
    for name, body in data.items():
        dest = path / name
        dest.parent.mkdir(exist_ok=True, parents=True)
        dest.write_text(body, encoding='utf-8')
        if name == 'm':
            dest.chmod(0o755)


if __name__ == '__main__':
    stages = dict(reconstruct())
    for name, data in stages['13'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src/Execucao', 'src/Orcamentos', 'src/Aplicacao', 'src/Dados', 'src/Api', 'tests/Checks']:
        for source in (root / folder).glob('*.cs'):
            if folder + '/' + source.name not in stages['13']:
                raise ValueError('Fonte sem capítulo em ' + source.name)
    print(len(stages['13']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
