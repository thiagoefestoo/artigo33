CREATE TYPE "PlayerTradeState" AS ENUM ('REQUESTED', 'OPEN', 'COMPLETED', 'CANCELLED', 'EXPIRED');

CREATE TABLE "player_trades" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "request_id" UUID NOT NULL,
  "initiator_character_id" UUID NOT NULL,
  "target_character_id" UUID NOT NULL,
  "state" "PlayerTradeState" NOT NULL DEFAULT 'REQUESTED',
  "version" INTEGER NOT NULL DEFAULT 1,
  "initiator_money" INTEGER NOT NULL DEFAULT 0,
  "target_money" INTEGER NOT NULL DEFAULT 0,
  "initiator_confirmed_version" INTEGER NOT NULL DEFAULT 0,
  "target_confirmed_version" INTEGER NOT NULL DEFAULT 0,
  "expires_at" TIMESTAMPTZ(3) NOT NULL,
  "completed_at" TIMESTAMPTZ(3),
  "cancel_reason" VARCHAR(64),
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "player_trades_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "player_trades_distinct_participants" CHECK ("initiator_character_id" <> "target_character_id"),
  CONSTRAINT "player_trades_valid_values" CHECK ("version" > 0 AND "initiator_money" >= 0 AND "target_money" >= 0 AND "initiator_confirmed_version" BETWEEN 0 AND "version" AND "target_confirmed_version" BETWEEN 0 AND "version")
);

CREATE TABLE "player_trade_offers" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "trade_id" UUID NOT NULL,
  "owner_character_id" UUID NOT NULL,
  "item_id" UUID NOT NULL,
  "quantity" INTEGER NOT NULL,
  CONSTRAINT "player_trade_offers_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "player_trade_offers_quantity_positive" CHECK ("quantity" BETWEEN 1 AND 10000)
);

CREATE TABLE "player_trade_events" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "trade_id" UUID NOT NULL,
  "event" VARCHAR(24) NOT NULL,
  "actor_id" UUID,
  "reason" VARCHAR(64),
  "snapshot" JSONB NOT NULL DEFAULT '{}',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "player_trade_events_pkey" PRIMARY KEY ("id")
);

CREATE UNIQUE INDEX "player_trades_initiator_request_key" ON "player_trades"("initiator_character_id", "request_id");
CREATE INDEX "player_trades_state_expiry_idx" ON "player_trades"("state", "expires_at");
CREATE INDEX "player_trades_initiator_state_idx" ON "player_trades"("initiator_character_id", "state");
CREATE INDEX "player_trades_target_state_idx" ON "player_trades"("target_character_id", "state");
CREATE UNIQUE INDEX "player_trade_offers_trade_owner_item_key" ON "player_trade_offers"("trade_id", "owner_character_id", "item_id");
CREATE INDEX "player_trade_offers_owner_item_idx" ON "player_trade_offers"("owner_character_id", "item_id");
CREATE INDEX "player_trade_events_trade_created_idx" ON "player_trade_events"("trade_id", "created_at");

ALTER TABLE "player_trades" ADD CONSTRAINT "player_trades_initiator_character_id_fkey" FOREIGN KEY ("initiator_character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "player_trades" ADD CONSTRAINT "player_trades_target_character_id_fkey" FOREIGN KEY ("target_character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "player_trade_offers" ADD CONSTRAINT "player_trade_offers_trade_id_fkey" FOREIGN KEY ("trade_id") REFERENCES "player_trades"("id") ON DELETE CASCADE ON UPDATE CASCADE;
ALTER TABLE "player_trade_offers" ADD CONSTRAINT "player_trade_offers_owner_character_id_fkey" FOREIGN KEY ("owner_character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "player_trade_offers" ADD CONSTRAINT "player_trade_offers_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "player_trade_events" ADD CONSTRAINT "player_trade_events_trade_id_fkey" FOREIGN KEY ("trade_id") REFERENCES "player_trades"("id") ON DELETE CASCADE ON UPDATE CASCADE;
