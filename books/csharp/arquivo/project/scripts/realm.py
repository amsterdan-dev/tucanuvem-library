import json
import secrets
from pathlib import Path

secret = secrets.token_urlsafe(40)
Path("/exchange/service").write_text(secret)
audience = {
    "name": "destino", "protocol": "openid-connect",
    "protocolMapper": "oidc-audience-mapper",
    "config": {"included.custom.audience": "arquivo-api",
               "access.token.claim": "true", "id.token.claim": "false"}
}


def scope(name):
    return {"name": name, "protocol": "openid-connect",
            "attributes": {"include.in.token.scope": "true"}}


service = {
    "clientId": "relatorio", "protocol": "openid-connect", "enabled": True,
    "publicClient": False, "secret": secret, "serviceAccountsEnabled": True,
    "standardFlowEnabled": False, "directAccessGrantsEnabled": False,
    "defaultClientScopes": ["arquivo.ler"], "protocolMappers": [audience]
}
public = {
    "clientId": "balcao", "protocol": "openid-connect", "enabled": True,
    "publicClient": True, "standardFlowEnabled": True,
    "directAccessGrantsEnabled": False,
    "redirectUris": ["http://127.0.0.1:7541/volta"],
    "attributes": {"pkce.code.challenge.method": "S256"},
    "defaultClientScopes": ["arquivo.ler"],
    "optionalClientScopes": ["arquivo.editar"],
    "protocolMappers": [audience, {
        "name": "sujeito", "protocol": "openid-connect",
        "protocolMapper": "oidc-sub-mapper", "config": {"access.token.claim": "true"}
    }]
}
people = []
for i, name in enumerate(["ana", "leo", "rui", "bia"], 1):
    password = secrets.token_urlsafe(32)
    Path("/desk/" + name).write_text(password)
    people.append({
        "id": f"aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa{i}",
        "username": name, "enabled": True, "emailVerified": True,
        "email": name + "@example.invalid", "firstName": name, "lastName": "Teste",
        "credentials": [{"type": "password", "value": password, "temporary": False}]
    })
realm = {
    "realm": "arquivo", "enabled": True, "sslRequired": "all",
    "clientScopes": [scope("arquivo.ler"), scope("arquivo.editar")],
    "clients": [service, public], "users": people
}
Path("/authority/arquivo-realm.json").write_text(json.dumps(realm))
