BEGIN;
CREATE TABLE bank_accounts (
  pix_key UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  character_id UUID UNIQUE REFERENCES characters(id) ON DELETE SET NULL ON UPDATE CASCADE,
  balance BIGINT NOT NULL DEFAULT 100000,
  CHECK (balance >= 0 AND (character_id IS NOT NULL OR balance = 0))
);

CREATE TABLE bank_transfers (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  sequence BIGSERIAL UNIQUE NOT NULL,
  request_id UUID NOT NULL,
  sender_key UUID NOT NULL REFERENCES bank_accounts(pix_key) ON DELETE RESTRICT ON UPDATE CASCADE,
  recipient_key UUID NOT NULL REFERENCES bank_accounts(pix_key) ON DELETE RESTRICT ON UPDATE CASCADE,
  sender_name TEXT NOT NULL,
  recipient_name TEXT NOT NULL,
  amount BIGINT NOT NULL CHECK (amount > 0),
  created_at TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  notified_at TIMESTAMPTZ(3),
  UNIQUE (sender_key, request_id),
  CHECK (sender_key <> recipient_key)
);
CREATE INDEX bank_transfers_sender_key_sequence_idx ON bank_transfers(sender_key, sequence);
CREATE INDEX bank_transfers_recipient_key_sequence_idx ON bank_transfers(recipient_key, sequence);
CREATE INDEX bank_pending_idx ON bank_transfers(recipient_key, sequence) WHERE notified_at IS NULL;

-- Install before backfill so a concurrent creation cannot miss its one opening balance.
CREATE FUNCTION open_bb_account() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  INSERT INTO bank_accounts(character_id) VALUES (NEW.id);
  RETURN NEW;
END $$;
CREATE TRIGGER open_bb_account AFTER INSERT ON characters
  FOR EACH ROW EXECUTE FUNCTION open_bb_account();
INSERT INTO bank_accounts(character_id) SELECT id FROM characters ON CONFLICT (character_id) DO NOTHING;
COMMIT;
