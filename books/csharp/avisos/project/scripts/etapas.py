"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import shlex
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = [
    '.gitattributes .gitignore Avisos.slnx compose.yaml dev/Dockerfile global.json m src/Provedor/Program.cs src/Provedor/Provedor.csproj tests/Checks/Checks.csproj tests/Checks/ProvedorTests.cs',
    'src/Fluxo/Fluxo.csproj src/Fluxo/Transporte.cs tests/Checks/TransporteTests.cs',
    'tests/Checks/ResilienciaTests.cs',
    'src/Fluxo/Caixa.cs tests/Checks/CaixaTests.cs',
    'src/Central/Central.csproj src/Central/Comandos.cs tests/Checks/PerdaTests.cs',
    'src/Fluxo/Banco.cs tests/Checks/Laboratorio.cs tests/Checks/SaidaTests.cs',
    'src/Fluxo/Fila.cs tests/Checks/Corretor.cs tests/Checks/FilaTests.cs',
    'src/Fluxo/Publicador.cs tests/Checks/PublicadorTests.cs',
    'src/Fluxo/Consumidor.cs src/Fluxo/Entrada.cs tests/Checks/EntradaTests.cs tests/Checks/Parceiro.cs',
    'src/Fluxo/Conciliar.cs tests/Checks/ConciliacaoTests.cs',
    'src/Fluxo/Contrato.cs tests/Checks/TriagemTests.cs',
    'src/Fluxo/Turno.cs tests/Checks/SinaisTests.cs',
    '.dockerignore Dockerfile compose.rede.yaml scripts/rede.sh tests/Checks/RoteiroTests.cs',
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
        expected = set(shlex.split(names))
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
    for folder in ['src','tests']:
        for source in (root / folder).rglob('*.cs'):
            name = source.relative_to(root)
            if not {'bin', 'obj'}.intersection(name.parts) and name.as_posix() not in stages['13']:
                raise ValueError('Fonte sem capítulo em ' + str(name))
    print(len(stages['13']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
