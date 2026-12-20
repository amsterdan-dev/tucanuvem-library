#!/bin/sh
set -eu
umask 077
dir=$(mktemp -d)
copy="ensaio_$(tr -d '-' </proc/sys/kernel/random/uuid)"
created=no
finish() {
    if [ "$created" = yes ]; then dropdb -U estoque "$copy"; fi
    rm -r -- "$dir"
}
trap finish 0
query() {
    psql -X -v ON_ERROR_STOP=1 -U estoque -d "$1" -At -c "$2"
}
extract() {
    query "$1" 'COPY (SELECT id,code,balance,shelf FROM parts ORDER BY id) TO STDOUT' > "$dir/$2.p"
    query "$1" 'COPY (SELECT id,part_id,quantity,operation FROM withdrawals ORDER BY id) TO STDOUT' > "$dir/$2.w"
    query "$1" 'COPY (SELECT * FROM "__EFMigrationsHistory" ORDER BY 1) TO STDOUT' > "$dir/$2.m"
}
extract estoque original
pg_dump -U estoque -d estoque -Fc -f "$dir/base.dump"
pg_restore --list "$dir/base.dump" > "$dir/indice"
grep -q 'TABLE DATA public parts ' "$dir/indice"
createdb -U estoque -T template0 "$copy"
created=yes
pg_restore -U estoque --single-transaction --exit-on-error -d "$copy" "$dir/base.dump"
extract "$copy" restaurado
for suffix in p w m; do
    cmp "$dir/original.$suffix" "$dir/restaurado.$suffix"
done
query "$copy" 'SELECT count(*),coalesce(sum(balance),0) FROM parts'
query "$copy" 'SELECT count(*),coalesce(sum(quantity),0) FROM withdrawals'
test "$(query "$copy" 'SELECT count(*) FROM "__EFMigrationsHistory"')" -eq 6

query "$copy" "BEGIN;
INSERT INTO parts(code,balance) VALUES ('R-'||gen_random_uuid(),1);
INSERT INTO withdrawals(part_id,quantity,operation)
VALUES (currval(pg_get_serial_sequence('parts','id')),1,gen_random_uuid());
UPDATE parts SET balance=balance-1
WHERE id=currval(pg_get_serial_sequence('parts','id'));
DO \$prova\$
DECLARE
    violated text;
BEGIN
    BEGIN
        INSERT INTO withdrawals(part_id,quantity,operation)
        SELECT part_id,quantity,operation FROM withdrawals
        WHERE part_id=currval(pg_get_serial_sequence('parts','id'));
        RAISE EXCEPTION 'A cópia não recusou a operação repetida.';
    EXCEPTION WHEN unique_violation THEN
        GET STACKED DIAGNOSTICS violated = CONSTRAINT_NAME;
        IF violated IS DISTINCT FROM 'ux_operation' THEN
            RAISE;
        END IF;
    END;
    IF NOT EXISTS (
        SELECT 1 FROM parts p JOIN withdrawals w ON w.part_id=p.id
        WHERE p.id=currval(pg_get_serial_sequence('parts','id'))
          AND p.balance=0 AND p.shelf='PENDENTE'
        GROUP BY p.id HAVING count(*)=1 AND sum(w.quantity)=1
    ) THEN
        RAISE EXCEPTION 'Confira o saldo, a prateleira e a saída na cópia.';
    END IF;
END
\$prova\$;
ROLLBACK;" >/dev/null
extract "$copy" depois
cmp "$dir/original.p" "$dir/depois.p"
cmp "$dir/original.w" "$dir/depois.w"
echo 'OK — cópia restaurada, linhas, migrations e escrita conferidas'
