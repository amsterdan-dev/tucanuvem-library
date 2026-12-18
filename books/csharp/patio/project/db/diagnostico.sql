SELECT datname, pg_size_pretty(pg_database_size(datname)) AS tamanho
FROM pg_database WHERE datname IN ('tarefas','catalogo');
SELECT datname,usename,state,wait_event_type,wait_event,count(*)
FROM pg_stat_activity GROUP BY 1,2,3,4,5;
SELECT pid, now()-query_start AS duracao,pg_blocking_pids(pid) AS bloqueadores
FROM pg_stat_activity WHERE state='active' AND pid<>pg_backend_pid();
SELECT relname,n_live_tup,n_dead_tup,last_autovacuum,last_autoanalyze
FROM pg_stat_user_tables WHERE schemaname='patio';
