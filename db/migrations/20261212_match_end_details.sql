BEGIN;

ALTER TABLE matches
    ADD COLUMN IF NOT EXISTS end_reason text;

COMMIT;
