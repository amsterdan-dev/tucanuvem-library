# A fronteira da máquina virtual

Na bancada Docker os processos ainda dependem do mesmo kernel. Uma falha do hospedeiro pode derrubar dois destinos de uma vez. Esta parte permite inspecionar o percurso com máquinas virtuais descrito nas aulas. É possível salvar e estudar os modelos sem provisionar máquinas.

## Redes que pertencem ao ensaio

Compare a rede definida para o hipervisor com a que o convidado espera encontrar. Não aplique esses endereços ao computador que você usa para ler o livro.

### Arquivo `vm/rede.xml`

```xml
<network>
  <name>travessa-lab</name>
  <bridge name="virbr-travessa" stp="on" delay="0"/>
  <dns enable="no"/>
  <ip address="10.77.40.1" prefix="24"/>
</network>
```

### Arquivo `vm/rede.yaml`

```yaml
network:
  version: 2
  ethernets:
    enp1s0:
      dhcp4: false
      dhcp6: false
      accept-ra: false
      addresses: [10.77.40.21/24]
```

### Arquivo `vm/cloud-init.example`

```example
#cloud-config
hostname: app01
users:
  - name: oficina
    shell: /bin/bash
    groups: [sudo]
    sudo: "ALL=(ALL) NOPASSWD:ALL"
    lock_passwd: true
    ssh_authorized_keys:
      - SUBSTITUIR_PELA_CHAVE_PUBLICA
ssh_pwauth: false
ssh_deletekeys: true
ssh_genkeytypes: [ed25519]
```

### Executável `vm/verificar-porta`

```bash
#!/bin/sh
exec /usr/bin/curl --silent --fail --max-time 1 --cacert /srv/travessa/ca.crt \
  --resolve travessa.test:8443:127.0.0.1 https://travessa.test:8443/api/viva -o /dev/null
```

## Uma função por convidado

Localize a dependência entre o endereço compartilhado e o serviço que responde por ele. Desenhe o que acontece se a máquina continua viva e apenas a aplicação para. Salve estes modelos sem instalá-los. A folha de inventário virá com os registros no final.

### Arquivo `vm/Dockerfile`

```dockerfile
FROM ubuntu:24.04
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends qemu-system-x86 qemu-utils keepalived libvirt-clients libxml2-utils && rm -rf /var/lib/apt/lists/*
```

### Arquivo `vm/compose.yaml`

```yaml
name: travessa-vm
x-vm: &vm
  network_mode: host
  restart: "no"
  labels: {laboratorio: "${CONVIDADO:?somente no convidado do Travessa}"}
services:
  porta:
    <<: *vm
    image: haproxy:3.2-alpine@sha256:80cc099046783f773f9aad9259b516651d9d5ff08c821fd4dfadc3151a2f1546
    environment: {API1: "10.77.40.21:8080", API2: "10.77.40.22:8080", WEB1: "10.77.40.21:3000", WEB2: "10.77.40.22:3000"}
    volumes:
      - ./site.pem:/tls/site.pem:ro
      - ./haproxy.cfg:/usr/local/etc/haproxy/haproxy.cfg:ro
  api:
    <<: *vm
    image: travessa-${LAB}-api:${REVISAO:-v1}
    mem_limit: 384m
    environment:
      NO: ${CONVIDADO}
      PROXY: "${PROXIES}"
      BANCO: ${BANCO}
      ESCUTA: ${IP}
      CHAVES: /anel
      REDIS: ${REDIS-}
    volumes:
      - ./app:/run/lab/app:ro
      - ./cache:/run/lab/cache:ro
      - ./anel.pfx:/run/lab/anel.pfx:ro
      - ./anel:/anel
  web:
    <<: *vm
    image: travessa-${LAB}-web:v1
    mem_limit: 256m
    environment: {NO: "${CONVIDADO}", APP: tarefas, API_INTERNA: "http://${IP}:8080", HOST: "${IP}", PORT: "3000"}
  banco:
    <<: *vm
    image: postgres:18.7-alpine
    mem_limit: 640m
    environment: {POSTGRES_PASSWORD_FILE: /run/lab/banco}
    command: ["postgres","-c","listen_addresses=${IP}","-c","hba_file=/etc/hba.conf","-c","max_connections=32","-c","wal_keep_size=64MB"]
    volumes:
      - dados:/var/lib/postgresql
      - ./hba.conf:/etc/hba.conf:ro
      - ./banco:/run/lab/banco:ro
      - ./app:/run/lab/app:ro
      - ./copia:/run/lab/copia:ro
      - ./inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
      - ./copiar:/copiar:ro
  cache:
    <<: *vm
    image: redis:8.6.10-alpine
    command: ["redis-server","/etc/lab.conf"]
    volumes: ["./redis.conf:/etc/lab.conf:ro"]
volumes:
  dados:
```

### Arquivo `vm/hba.conf`

```text
local all all trust
host tarefas app_tarefas 10.77.40.21/32 scram-sha-256
host tarefas app_tarefas 10.77.40.22/32 scram-sha-256
host replication fluxo 10.77.40.32/32 scram-sha-256
host replication fluxo 10.77.40.31/32 scram-sha-256
```

### Arquivo `vm/keepalived.conf`

```text
global_defs {
  dynamic_interfaces
  enable_script_security
  script_user root
}
vrrp_script saude {
  script "/usr/local/sbin/travessa-porta"
  interval 2
  timeout 2
  fall 2
  rise 2
  init_fail
}
vrrp_instance TRAVESSA {
  version 3
  state BACKUP
  interface enp1s0
  virtual_router_id 77
  priority 140
  advert_int 1
  unicast_src_ip 10.77.40.10
  unicast_peer {
    10.77.40.11
  }
  virtual_ipaddress {
    10.77.40.9/24 dev enp1s0
  }
  track_script {
    saude
  }
}
```

### Executável `vm/pacotes`

```bash
#!/bin/bash
source "$(dirname "$0")/../ops/base"
umask 077
perfil=${1:-padrao}
[[ "$perfil" == padrao || "$perfil" == compacto ]] || exit 2
rede=10.77.40
banco=$rede.31
proxies=$rede.10,$rede.11
if [[ $perfil == compacto ]];then banco=$rede.22;proxies=$rede.21;fi
mkdir "$D/pacotes"
for n in app01 app02 lb01 lb02 db01 db02;do
  if [[ $perfil == compacto && $n != app* ]]; then continue;fi
  case $n in lb01) ip=10;;lb02) ip=11;;app01) ip=21;;app02) ip=22;;db01) ip=31;;db02) ip=32;;esac
  d=$D/pacotes/$n
  mkdir "$d"
  echo "$n" > "$d/no"
  cp vm/compose.yaml "$D/ca.crt" "$d/"
  printf 'LAB=%s\nCONVIDADO=%s\nIP=%s.%s\nBANCO=%s\nPROXIES=%s\nREVISAO=v1\n' "$LAB" "$n" "$rede" "$ip" "$banco" "$proxies" > "$d/.env"
  if [[ $n == app* ]];then
    cp "$D"/{app,anel.pfx,cache} "$d/"
  fi
  if [[ $n == db* || ($perfil == compacto && $n == app02) ]];then
    if [[ $n == db* ]];then cp "$D/app" "$d/";fi
    cp "$D"/{copia,banco} vm/hba.conf db/{inicio.sql,expandir.sql,copiar,estado.sql} "$d/"
    printf 'bind %s\nrequirepass %s\nmaxmemory 32mb\nsave ""\n' "$rede.$ip" "$(cat "$D/cache")" > "$d/redis.conf"
  fi
  if [[ $n == lb* || ($perfil == compacto && $n == app01) ]];then
    cp "$D/site.pem" lb/{haproxy.cfg,controle.mjs} vm/{verificar-porta,keepalived.conf} "$d/"
    if [[ $n == lb02 ]];then sed -i 's/priority 140/priority 100/;s/40\.10/40.T/g;s/40\.11/40.10/g;s/40\.T/40.11/g' "$d/keepalived.conf";fi
  fi
  chmod 444 "$d"/*
  chmod 600 "$d/.env"
done
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em F · O que guardar de cada ensaio](Montagem%20F%20-%20O%20que%20guardar%20de%20cada%20ensaio.md)
