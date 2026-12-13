\set ON_ERROR_STOP on
\encoding UTF8

-- CHI CHAY TREN DATABASE LOCAL/TEST. Xoa tat ca du lieu bang nghiep vu trong public,
-- bao gom tai khoan, nhat ky, thong bao, de tai va dot; giu nguyen schema va migration history.
-- Bat buoc truyen -v confirm_full_reset=ERASE_ALL_APP_DATA khi chay bang psql.

SELECT set_config('app.demo_reset_confirmation', :'confirm_full_reset', false);

DO $guard$
BEGIN
    IF current_setting('app.demo_reset_confirmation', true) IS DISTINCT FROM 'ERASE_ALL_APP_DATA' THEN
        RAISE EXCEPTION 'Reset refused. Pass -v confirm_full_reset=ERASE_ALL_APP_DATA to confirm.';
    END IF;
END $guard$;

BEGIN;

DO $clean$
DECLARE
    v_tables text;
BEGIN
    SELECT string_agg(format('%I.%I', n.nspname, c.relname), ', ' ORDER BY c.relname)
    INTO v_tables
    FROM pg_class c
    JOIN pg_namespace n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public'
      AND c.relkind IN ('r', 'p')
      AND c.relispartition = false
      AND c.relname <> '__EFMigrationsHistory';

    IF v_tables IS NULL THEN
        RAISE EXCEPTION 'No public application tables found; reset cancelled.';
    END IF;

    EXECUTE format('TRUNCATE TABLE %s RESTART IDENTITY CASCADE', v_tables);
    RAISE NOTICE 'Cleared all public application tables; migration history was preserved.';
END $clean$;

COMMIT;