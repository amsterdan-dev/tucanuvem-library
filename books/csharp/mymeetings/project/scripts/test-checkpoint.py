import json
import re
import secrets
import os
import subprocess
import time
from pathlib import Path
from html import unescape
from http.cookiejar import CookieJar
from urllib.error import HTTPError
from urllib.parse import urlsplit
from urllib.request import HTTPCookieProcessor, Request, build_opener

root = Path(__file__).resolve().parent.parent
compose = ["docker", "compose"]
base = os.environ.get('MYMEETINGS_BASE_URL', 'http://localhost:5000').rstrip('/')
session = '/api/userAccess/session'
prefix = '/userAccess/UserRegistrations'
proposal_route = '/api/meetings/MeetingGroupProposals'
administration_route = '/api/administration/meetingGroupProposals'
stamp = secrets.token_hex(6)
member = f'margem-{stamp}@example.test'
password = 'Lab-7' + secrets.token_hex(14)
group_name = f'Encontros de arquitetura {stamp}'
wrong_password = 'Wrong-7' + secrets.token_hex(14)
mail_marker = secrets.token_hex(12)

class Client:
    def __init__(self):
        self.cookies = CookieJar()
        self.opener = build_opener(HTTPCookieProcessor(self.cookies))

    def request(self, method, endpoint, data=None, csrf=True):
        headers = {'Accept': 'application/json'}
        if method not in ('GET', 'HEAD') and csrf:
            response = self.expect('GET', session + '/csrf')
            headers['X-CSRF'] = json.loads(response)['token']
        if data is not None:
            headers['Content-Type'] = 'application/json'
            data = json.dumps(data).encode()
        request = Request(base + endpoint, data=data, method=method, headers=headers)
        try:
            with self.opener.open(request, timeout=12) as response:
                return response.status, response.read()
        except HTTPError as exc:
            return exc.code, exc.read()

    def expect(self, method, endpoint, status=200, **kwargs):
        observed, payload = self.request(method, endpoint, **kwargs)
        assert observed == status, f'{method} {endpoint} returned {observed}, expected {status}'
        return payload

    def login(self, login, credential, status=204):
        self.expect('POST', session + '/login', status=status, data={'login': login, 'password': credential})

    def cookie(self, name):
        return next((cookie for cookie in self.cookies if cookie.name == name), None)


def poll(label, effect, seconds=55):
    started = time.monotonic()
    while time.monotonic() - started < seconds:
        result = effect()
        if result:
            return result, round(time.monotonic() - started, 2)
        time.sleep(0.5)
    raise TimeoutError(label)

def sql(query):
    result = subprocess.check_output([
        *compose, 'exec', '-T', 'mymeetingsdb', 'sh', '-ec',
        'exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" '
        '-At -c "$1"',
        'psql', query,
    ], text=True, stderr=subprocess.DEVNULL)
    return result.strip()

def note(label, **fields):
    result = {'etapa': label, **fields}
    print(json.dumps(result, ensure_ascii=False), flush=True)

def mail_id():
    content = sql(f"""SELECT content FROM app.emails WHERE "to" = '{member}' ORDER BY date DESC LIMIT 1;""")
    for href in re.findall(r'href="([^"]+)"', content):
        url = urlsplit(unescape(href))
        match = re.fullmatch(r'/confirmar/([0-9a-fA-F-]{36})', url.path)
        if match:
            return match.group(1)
        match = re.fullmatch(re.escape(prefix + '/' + mail_marker + '/') + r'([0-9a-fA-F-]{36})', url.path)
        if match:
            return match.group(1)
    return None

def lookup(endpoint, client, condition):
    items = json.loads(client.expect('GET', endpoint))
    return next((item for item in items if condition(item)), None)

def seed():
    if sql("SELECT COUNT(*) FROM users.Users WHERE Login = 'testAdmin@mail.com';") == '1':
        return
    seed_path = root / 'src/Database/CompanyName.MyMeetings.Database/Scripts/SeedDatabase.sql'
    subprocess.run([
        *compose, 'exec', '-T', 'mymeetingsdb', 'sh', '-ec',
        'exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" '
        '-f -',
    ], input=seed_path.read_text(encoding='utf-8-sig'), text=True, check=True, stdout=subprocess.DEVNULL)

os.chdir(root)
anon = Client()
buyer = Client()
admin = Client()
anon.expect('GET', '/swagger/v1/swagger.json')
anon.expect('GET', '/connect/token', status=404)
assert sql("SHOW server_version_num;").startswith('18')
applied_migrations = set(sql("SELECT scriptname FROM app.migrationsjournal;").splitlines())
assert {
    '0001_create_schema.sql',
    '0002_create_views.sql',
    '0003_seed_reference_data.sql',
    '0004_key_payment_projection_checkpoints.sql',
    '0005_fix_meetings_views_and_defaults.sql',
    '0006_restore_comment_like_count_in_view.sql',
    '0007_trace_context.sql',
}.issubset(applied_migrations)
seed()
anon.expect('GET', '/api/userAccess/emails', status=404)
buyer.expect('POST', session + '/login', status=400, data={'login': member, 'password': password}, csrf=False)
buyer.expect('POST', prefix, data={
    'login': member, 'password': password, 'email': member, 'firstName': 'Teste', 'lastName': 'Margem',
    'confirmLink': base + prefix + '/' + mail_marker + '/',
})
note('cadastro', http=200)
buyer.login(member, password, status=401)
assert buyer.cookie('mymeetings.session') is None
registration_id, duration = poll('e-mail simulado com o ID do cadastro', mail_id)
note('e-mail simulado na tabela app.Emails', espera_s=duration)
assert sql(f"SELECT StatusCode FROM registrations.UserRegistrations WHERE Id = '{registration_id}';") != 'Confirmed'
buyer.expect('PATCH', f'{prefix}/{registration_id}/confirm')
assert sql(f"SELECT StatusCode FROM registrations.UserRegistrations WHERE Id = '{registration_id}';") == 'Confirmed'
poll('membro propagado ao módulo Meetings', lambda: sql(
    f"SELECT COUNT(*) FROM meetings.Members WHERE Id = '{registration_id}';") == '1')
_, duration = poll('payer de Payments projetado do event store', lambda: sql(
    f"SELECT COUNT(*) FROM payments.payers WHERE id = '{registration_id}';") == '1')
assert sql(f"SELECT COUNT(*) FROM payments.messages WHERE streamid LIKE '%-{registration_id.replace('-', '')}';") == '1'
note('projeção de Payments gravada a partir do event store', espera_s=duration)
buyer.login(member, wrong_password, status=401)
buyer.login(member.upper(), password)
buyer_cookie = buyer.cookie('mymeetings.session')
assert buyer_cookie is not None and any(buyer_cookie.has_nonstandard_attr(name) for name in ('httponly', 'HttpOnly'))
anon.expect('GET', '/api/userAccess/authenticatedUser', status=401)
buyer.expect('GET', '/api/userAccess/authenticatedUser')
countries = json.loads(buyer.expect('GET', '/api/meetings/countries'))
assert any(country['code'] == 'PL' for country in countries)
note('países da migration consultados pela API')
buyer.expect('GET', '/api/userAccess/emails', status=404)
member_hash = sql(f"SELECT password FROM users.Users WHERE Id = '{registration_id}';")
assert member_hash.startswith('AQAAAA'), 'O cadastro deve gravar um hash Identity V3'
note('confirmação e login do novo membro', http_confirmacao=200, http_login=204)

old_admin_hash = sql("SELECT password FROM users.Users WHERE Login = 'testAdmin@mail.com';")
admin.login('testAdmin@mail.com', 'testAdminPass')
admin_cookie = admin.cookie('mymeetings.session')
assert admin_cookie is not None and any(admin_cookie.has_nonstandard_attr(name) for name in ('httponly', 'HttpOnly'))
admin_hash = sql("SELECT password FROM users.Users WHERE Login = 'testAdmin@mail.com';")
assert admin_hash.startswith('AQAAAA'), 'A conta legada deve migrar ao formato Identity'
if not old_admin_hash.startswith('AQAAAA'):
    assert admin_hash != old_admin_hash
admin.expect('GET', '/api/userAccess/emails', status=404)
note('caixa de e-mails fora da API', anonimo=404, membro=404, administrador=404)
buyer.expect('POST', proposal_route, data={
    'name': group_name, 'description': 'Proposta de laboratório para validar os módulos originais.',
    'locationCity': 'Varsóvia', 'locationCountryCode': 'PL',
})
proposal = lookup(proposal_route, buyer, lambda item: item['name'] == group_name)
assert proposal, 'O membro precisa enxergar a proposta logo após o commit'
proposal_id = proposal['id']
assert proposal['statusCode'] == 'InVerification', proposal['statusCode']
assert not lookup('/api/meetings/MeetingGroups/all', buyer, lambda group: group['id'] == proposal_id)
note('proposta criada em Meetings', http=200, status=proposal['statusCode'], id=proposal_id)

for_review, seconds = poll('proposta recebida em Administration', lambda: lookup(
    administration_route, admin, lambda item: item['id'] == proposal_id))
assert for_review['statusCode'] == 'ToVerify', for_review['statusCode']
note('proposta recebida em Administration', status=for_review['statusCode'], espera_s=seconds)
approval = f'{administration_route}/{proposal_id}/accept'
anon.expect('PATCH', approval, status=401)
buyer.expect('PATCH', approval, status=403)
unchanged = lookup(administration_route, admin, lambda item: item['id'] == proposal_id)
assert unchanged['statusCode'] == 'ToVerify' and unchanged['decisionCode'] == for_review['decisionCode']
assert not lookup('/api/meetings/MeetingGroups/all', buyer, lambda item: item['id'] == proposal_id)
note('aprovação recusada sem alterar a proposta', anonimo=401, membro=403, status=unchanged['statusCode'])
admin.expect('PATCH', approval, status=400, csrf=False)
assert lookup(administration_route, admin, lambda item: item['id'] == proposal_id)['statusCode'] == 'ToVerify'
admin.expect('PATCH', approval)
approved = lookup(administration_route, admin, lambda item: item['id'] == proposal_id)
assert approved['statusCode'] == 'Verified', approved['statusCode']
note('aprovação registrada em Administration', http=200, status=approved['statusCode'], decisao=approved['decisionCode'])

group, seconds = poll('grupo criado em Meetings', lambda: lookup(
    '/api/meetings/MeetingGroups/all', buyer, lambda item: item['id'] == proposal_id))
assert group['name'] == group_name
groups = json.loads(buyer.expect('GET', '/api/meetings/MeetingGroups/all'))
assert sum(item['id'] == proposal_id for item in groups) == 1
details = json.loads(buyer.expect('GET', f'/api/meetings/MeetingGroups/{proposal_id}'))
assert details['name'] == group_name
proposal = lookup(proposal_route, buyer, lambda item: item['id'] == proposal_id)
assert proposal['statusCode'] == 'Accepted', proposal['statusCode']
note('grupo criado e consultado em Meetings', http=200, status_proposta=proposal['statusCode'], espera_s=seconds)
buyer.expect('POST', session + '/logout', status=204)
buyer.expect('GET', '/api/userAccess/authenticatedUser', status=401)
for _ in range(5):
    buyer.login(member, wrong_password, status=401)
buyer.login(member, password, status=401)
assert sql(f"SELECT COUNT(*) FROM users.Users WHERE Id = '{registration_id}' AND LockoutEnd > CURRENT_TIMESTAMP;") == '1'
note('logout e bloqueio após cinco falhas confirmados')

db_secret = subprocess.check_output([
    *compose, 'exec', '-T', 'mymeetingsdb', 'sh', '-ec', 'printf %s "$POSTGRES_PASSWORD"',
], text=True)
console = subprocess.check_output([*compose, 'logs', '--no-color', 'backend', 'migrator'], text=True)
disk = subprocess.check_output([
    *compose, 'exec', '-T', 'backend', 'sh', '-ec', 'find /app/logs -type f -exec cat {} +',
], text=True)
assert db_secret and password and wrong_password
for destination, logs in [('console', console), ('arquivo da API', disk)]:
    assert 'RegisterNewUserCommand' in logs, destination
    for kind, secret in [
        ('senha do cadastro', password), ('senha rejeitada', wrong_password),
        ('senha do administrador de teste', 'testAdminPass'), ('senha do PostgreSQL', db_secret),
        ('link do e-mail', mail_marker), ('sessão do membro', buyer_cookie.value), ('sessão administrativa', admin_cookie.value),
    ]:
        assert secret not in logs, f'{kind} apareceu no {destination}'
note('logs conferidos', destinos=['console da API e do migrador', 'arquivos da API'])
