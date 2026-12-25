#!/bin/sh
set -eu
SENHA_MESA="$(cat /run/secrets/mesa)"
SENHA_MIGRADOR="$(cat /run/secrets/migrador)"
test -n "$SENHA_MESA" && test -n "$SENHA_MIGRADOR" || exit 1
export SENHA_MESA SENHA_MIGRADOR
psql -U postgres -d resma -v ON_ERROR_STOP=1 <<'SQL'
\getenv web SENHA_MESA
\getenv migracao SENHA_MIGRADOR
CREATE ROLE mesa LOGIN PASSWORD :'web';
CREATE ROLE migrador LOGIN PASSWORD :'migracao';
CREATE EXTENSION IF NOT EXISTS vector;
GRANT CREATE, USAGE ON SCHEMA public TO migrador;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO mesa;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO mesa;
SQL
