SELECT pg_is_in_recovery(), pg_last_wal_receive_lsn(), pg_last_wal_replay_lsn();
SELECT application_name,state,sync_state,sent_lsn,write_lsn,flush_lsn,replay_lsn,
       pg_wal_lsn_diff(sent_lsn,replay_lsn) AS bytes_atras
FROM pg_stat_replication;
SELECT count(*),sum(size) AS bytes FROM pg_ls_waldir();
SELECT datname,usename,state,wait_event_type,count(*) FROM pg_stat_activity
GROUP BY 1,2,3,4;
