BEGIN;
LOCK TABLE characters IN SHARE ROW EXCLUSIVE MODE;

-- Character IDs deliberately survive character deletion. Only deleting the user
-- ends the lifetime of the grant ledger.
CREATE TABLE bank_opening_grants (
  character_id UUID PRIMARY KEY,
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
  grant_number INTEGER NOT NULL CHECK (grant_number > 0),
  UNIQUE (user_id, grant_number)
);

-- Every legacy BB account was funded, even when its current balance is zero.
-- The old FK erased deleted character IDs. Use retained creation receipts only
-- if detached BB accounts exist (never count pre-BB deletions on fresh deploys).
WITH funded AS (
  SELECT c.user_id, c.id AS character_id
  FROM characters c JOIN bank_accounts b ON b.character_id = c.id
  UNION
  SELECT r.user_id, r.character_id FROM character_creations r
  WHERE NOT EXISTS (SELECT 1 FROM characters c WHERE c.id = r.character_id)
    AND EXISTS (SELECT 1 FROM bank_accounts WHERE character_id IS NULL)
)
INSERT INTO bank_opening_grants (user_id, character_id, grant_number)
SELECT user_id, character_id, row_number() OVER (PARTITION BY user_id ORDER BY character_id)
FROM funded;

ALTER TABLE bank_accounts ALTER COLUMN balance SET DEFAULT 0;
CREATE OR REPLACE FUNCTION open_bb_account() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
  initial_cents BIGINT := 0;
BEGIN
  -- The unique index arbitrates concurrent inserts, even outside the HTTP API.
  FOR n IN 1..3 LOOP
    INSERT INTO bank_opening_grants (character_id, user_id, grant_number)
    VALUES (NEW.id, NEW.user_id, n)
    ON CONFLICT DO NOTHING;
    IF FOUND THEN
      initial_cents := 100000;
      EXIT;
    END IF;
  END LOOP;
  INSERT INTO bank_accounts(character_id, balance) VALUES (NEW.id, initial_cents);
  RETURN NEW;
END $$;
COMMIT;
