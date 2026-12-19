"""Triagem nominativa reproduzível. CSV oficial pela entrada padrão, sem dados dos titulares."""
import csv
import io
import re
import sys
import unicodedata
from collections import Counter

NOMES = 'PulaGalho Tatuvento Batuquati Gingaju Capilelê Tucanuvem Trembulê Capivapo Cutucaju'.split()
# Separadores, diacríticos e variações próximas da pronúncia. A lista não é exaustiva.
padrao = re.compile(r'pulagal[h]?o|tatuvent[ou]|batuqua?ti|batuc[au]ti|[gj]inga[jg]u|[kc]apilele|'
                    r't[uo][ck](?:a|an|ano|am|ao|ana)(?:na|da|em)?nuve(?:m|n|ns)|trembule|[ck]apivap[ou]|[ck]utu[ck]a[jg]u')
def chave(t):
    return re.sub('[^a-z0-9]', '', unicodedata.normalize('NFD', t.lower()))
nomes = {chave(nome): nome for nome in NOMES}
assert all(padrao.search(x) for x in nomes)
digital = Counter()
linhas = 0
entrada = csv.DictReader(io.TextIOWrapper(sys.stdin.buffer, encoding='utf-8-sig', newline=''))
assert {'elemento_nominativo', 'numero_inpi', 'descricao_situacao'} <= set(entrada.fieldnames or [])
saida = csv.writer(sys.stdout)
saida.writerow(['processo','nome','situação','correspondência'])
for registro in entrada:
    linhas += 1
    valor = registro['elemento_nominativo'] or ''
    normal = chave(valor)
    if padrao.search(normal) or any(s in normal for s in nomes):
        nome = nomes.get(normal)
        if nome:
            digital[nome] += 1
        saida.writerow([registro['numero_inpi'],valor,registro['descricao_situacao'],nome or 'parcial ou variante'])
if linhas < 6000000:
    sys.exit('Arquivo incompleto ou formato inesperado')
print('Registros lidos', linhas, file=sys.stderr)
for nome in NOMES:
    print(nome, 'exatas', digital[nome], file=sys.stderr)
