"""Avisos dos projetos de referência. Preserva os dois avisos de código no mesmo arquivo."""
import gzip
import json
import io
import os
from pathlib import Path
import sys
import tarfile
import tempfile

NOME = 'AVISO-MIT.txt'
REFERENCIAS = {
    'eshop-on-web': ('eShopOnWeb', 'MicrosoftLearning/eShopOnWeb',
                     '4306a451e8e376ab4c11bb68ceb894f55b3947f8', '.NET Foundation and Contributors'),
    'mymeetings': ('Modular Monolith with DDD', 'kgrzybek/modular-monolith-with-ddd',
                   '91c8ef24b4cb6ef558c95d8267fa07d68c7059f8', '2019 Kamil Grzybek'),
}


def aviso(livro, origem):
    nome, repo, revisao, titular = REFERENCIAS[livro]
    texto = (origem / 'project/LICENSE').read_text().strip()
    if ('Copyright (c) ' + titular not in texto or 'Permission is hereby granted' not in texto
            or 'The above copyright notice' not in texto or 'WITHOUT WARRANTY' not in texto):
        raise ValueError(f'Confira a licença de {nome}')
    return (f'Tucanuvem · Material de estudo independente\n\nProjeto de referência: {nome}\n'
            f'https://github.com/{repo}/tree/{revisao}\n\n'
            'Mantenha este aviso junto às cópias do material de origem e das partes derivadas.\n'
            'O primeiro aviso acompanha o projeto de referência. O segundo cobre o código\n'
            'próprio da edição. As dependências preservam suas licenças.\n\n' + texto +
            '\n\n' + (origem / 'project/LICENSE-CODE.txt').read_text()).encode()


def conferir(pacote, esperado, nome=NOME):
    with tarfile.open(pacote, 'r:gz') as tar:
        itens = [m for m in tar if Path(m.name).name == nome]
        if nome == NOME and any(Path(m.name) != Path(nome) for m in itens):
            raise ValueError(f'{pacote.name} deve ter {nome} na raiz')
        if (len(itens) != 1 or not itens[0].isfile() or itens[0].linkname
                or (nome == NOME and itens[0].mode != 0o644) or itens[0].size != len(esperado)
                or tar.extractfile(itens[0]).read() != esperado):
            raise ValueError(f'{pacote.name} deve conter um único {nome} atualizado')


def incluir(pacote, dados):
    with tempfile.TemporaryDirectory(dir=pacote.parent) as pasta:
        destino = Path(pasta) / pacote.name
        with tarfile.open(pacote, 'r:gz') as origem, destino.open('wb') as arq, \
                gzip.GzipFile(fileobj=arq, filename='', mode='wb', mtime=0) as gz, \
                tarfile.open(fileobj=gz, mode='w') as saida:
            nomes = set()
            for item in origem:
                caminho = Path(item.name)
                if (caminho.is_absolute() or '..' in caminho.parts or caminho in nomes
                        or item.linkname or not (item.isfile() or item.isdir())):
                    raise ValueError(f'Entrada inválida em {pacote.name}')
                nomes.add(caminho)
                if caminho != Path(NOME):
                    saida.addfile(item, origem.extractfile(item) if item.isfile() else None)
            info = tarfile.TarInfo(NOME)
            info.size = len(dados)
            info.mode = 0o644
            saida.addfile(info, io.BytesIO(dados))
        conferir(destino, dados)
        if destino.read_bytes() != pacote.read_bytes():
            os.replace(destino, pacote)


if __name__ == '__main__':
    if sys.argv[1:] not in ([], ['--incluir']):
        sys.exit('Use sem argumento para conferir ou --incluir em uma cópia de revisão.')
    filtro = json.loads(os.environ.get('TUCANUVEM_LIVROS', 'null'))

    def selecionado(base):
        if filtro is None:
            return True
        return (f'csharp/{base.name}' in filtro and base.is_dir() and
                json.loads((base / 'book.json').read_text())['access'] == 'public')

    for livro in REFERENCIAS:
        raiz = Path('books/csharp') / livro
        if not selecionado(raiz):
            continue
        dados = aviso(livro, raiz)
        pacotes = sorted((raiz / 'pt-br/arquivos').glob('*.tar.gz'))
        if not pacotes:
            raise ValueError('Anexos ausentes em ' + livro)
        for pacote in pacotes:
            if '--incluir' in sys.argv:
                incluir(pacote, dados)
            conferir(pacote, dados)
        print(livro, len(pacotes), 'pacotes com aviso conferido')
    proprios = 0
    for pacote in sorted(Path('books/csharp').glob('*/pt-br/arquivos/*.tar.gz')):
        raiz = pacote.parents[2]
        if raiz.name not in REFERENCIAS and selecionado(raiz):
            conferir(pacote, (raiz / 'project/LICENSE-CODE.txt').read_bytes(), 'LICENSE-CODE.txt')
            proprios += 1
    print(proprios, 'pacotes próprios com licença conferida')
