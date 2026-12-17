"""Reconstrói somente arquivos e alterações declarados. Não interpreta blocos de terminal."""
import argparse
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT.parent / "pt-br"
API = "src/Pauta.Api/"
STEPS = {
    "01": "dev/Dockerfile compose.yaml global.json .gitignore .gitattributes Pauta.Api.csproj Program.cs m",
    "02": "Program.cs",
    "03": "Program.cs TicketStore.cs",
    "04": "Ticket.cs TicketStore.cs Routes.cs Program.cs",
    "05": "Rules.cs Ticket.cs Actions.cs Routes.cs",
    "06": "",
    "07": "Access.cs",
    "08": "TicketsController.cs",
    "09": "TraceFilters.cs laboratorio/Filtro.cs",
    "10": "scripts/http.sh scripts/cliente.py scripts/contrato.sh",
    "11": "Page.cs",
    "12": "Versioning.cs TicketStore.cs",
    "13": "",
    "14": "Work.cs",
    "15": "Contract.cs Routes.cs TicketsController.cs",
    "16": "sql/001.sql ITickets.cs PgTickets.cs Actions.cs TicketsController.cs "
          ".dockerignore Dockerfile compose.pg.yaml scripts/dupla.sh",
}
BLOCK = re.compile(r"^\*\*Arquivo `([^`]+)`\*\*\n\n^```\w+\n(.*?)^```$", re.M | re.S)
PATCH = re.compile(r"^\*\*Em `([^`]+)`, substitua\*\*\n\n```\w+\n(.*?)^```\n\n"
                   r"\*\*Por\*\*\n\n```\w+\n(.*?)^```$", re.M | re.S)


def insert(code, at, content):
    if code.count(at) != 1:
        raise ValueError(f"Ponto ambíguo em m — {at!r}")
    return code.replace(at, content + at)


def stages():
    files = {}
    for key, allowed in STEPS.items():
        page, = BOOK.glob(f"{key} - *.md")
        text = page.read_text(encoding="utf-8")
        wanted = {API + s if "/" not in s and s.endswith((".cs", ".csproj")) else s
                  for s in allowed.split()}
        blocks = BLOCK.findall(text)
        if len(blocks) != len(wanted) or set(dict(blocks)) != wanted:
            raise ValueError(f"Confira os arquivos da etapa {key}")
        files.update(blocks)
        patches = PATCH.findall(text)
        if len(patches) != text.count("`, substitua**"):
            raise ValueError(f"Substituição incompleta na etapa {key}")
        for name, before, after in patches:
            if name not in files or files[name].count(before) != 1:
                raise ValueError(f"Trecho ausente ou ambíguo em {name} na etapa {key}")
            files[name] = files[name].replace(before, after)
        if key in ("02", "08", "10"):
            branch, = re.findall(r"^\*\*Acrescente em `m`\*\*\n\n```sh\n(.*?)^```$", text, re.S | re.M)
            help_line, = re.findall(r"^\*\*Ajuda de `m`\*\*\n\n```text\n(.*?)^```$", text, re.S | re.M)
            code = insert(files["m"], "    help|-h|--help)", branch)
            files["m"] = insert(code, "HELP\n", help_line)
        yield key, files.copy()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capitulo", nargs="?", choices=STEPS)
    parser.add_argument("destino", nargs="?", type=Path)
    args = parser.parse_args()
    if bool(args.capitulo) != bool(args.destino):
        parser.error("Informe a etapa e um diretório novo.")
    snapshots = dict(stages())
    final = snapshots["16"]
    for name, data in final.items():
        if (ROOT / name).read_text(encoding="utf-8") != data:
            raise ValueError(f"Livro e referência divergem em {name}")
    for source in (ROOT / API).glob("*.cs"):
        if API + source.name not in final:
            raise ValueError(f"Fonte sem capítulo — {source.name}")
    if not (ROOT / "m").stat().st_mode & 0o111:
        raise ValueError("Confira a permissão de execução de m")
    print(f"{len(final)} arquivos conferidos com a referência.")
    if args.capitulo:
        args.destino.mkdir(parents=True, exist_ok=False)
        for name, data in snapshots[args.capitulo].items():
            path = args.destino / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(data, encoding="utf-8")
            if name == "m" or name.endswith(".sh"):
                path.chmod(0o755)


if __name__ == "__main__":
    main()
