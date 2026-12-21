CREATE TYPE "WorldDropState" AS ENUM ('ACTIVE', 'CLAIMED', 'EXPIRED');
CREATE TYPE "WorldDropSource" AS ENUM ('VOLUNTARY', 'DEATH');

CREATE TABLE "world_drops" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "item_id" UUID NOT NULL,
    "source_character_id" UUID,
    "origin_character_key" UUID NOT NULL,
    "request_id" UUID NOT NULL,
    "source" "WorldDropSource" NOT NULL,
    "quantity" INTEGER NOT NULL,
    "durability" INTEGER,
    "instance_metadata" JSONB NOT NULL DEFAULT '{}',
    "x" DOUBLE PRECISION NOT NULL,
    "y" DOUBLE PRECISION NOT NULL,
    "z" DOUBLE PRECISION NOT NULL,
    "state" "WorldDropState" NOT NULL DEFAULT 'ACTIVE',
    "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "expires_at" TIMESTAMPTZ(3) NOT NULL,
    "collected_at" TIMESTAMPTZ(3),
    "collected_by_character_id" UUID,
    CONSTRAINT "world_drops_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "world_drops_quantity_positive" CHECK ("quantity" > 0),
    CONSTRAINT "world_drops_durability_nonnegative" CHECK ("durability" IS NULL OR "durability" >= 0),
    CONSTRAINT "world_drops_world_bounds" CHECK ("x" BETWEEN -60 AND 60 AND "z" BETWEEN -60 AND 60 AND "y" BETWEEN -20 AND 200),
    CONSTRAINT "world_drops_expiry_after_creation" CHECK ("expires_at" > "created_at")
);

CREATE TABLE "world_drop_claims" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "drop_id" UUID NOT NULL,
    "actor_character_key" UUID NOT NULL,
    "character_id" UUID,
    "request_id" UUID NOT NULL,
    "quantity" INTEGER NOT NULL,
    "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "world_drop_claims_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "world_drop_claims_quantity_positive" CHECK ("quantity" > 0)
);

CREATE UNIQUE INDEX "world_drops_origin_request_item_key" ON "world_drops"("origin_character_key", "request_id", "item_id");
CREATE INDEX "world_drops_state_expires_at_idx" ON "world_drops"("state", "expires_at");
CREATE INDEX "world_drops_x_z_idx" ON "world_drops"("x", "z");
CREATE UNIQUE INDEX "world_drop_claims_actor_request_key" ON "world_drop_claims"("actor_character_key", "request_id");
CREATE INDEX "world_drop_claims_drop_id_created_at_idx" ON "world_drop_claims"("drop_id", "created_at");

ALTER TABLE "world_drops" ADD CONSTRAINT "world_drops_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "world_drops" ADD CONSTRAINT "world_drops_source_character_id_fkey" FOREIGN KEY ("source_character_id") REFERENCES "characters"("id") ON DELETE SET NULL ON UPDATE CASCADE;
ALTER TABLE "world_drops" ADD CONSTRAINT "world_drops_collected_by_character_id_fkey" FOREIGN KEY ("collected_by_character_id") REFERENCES "characters"("id") ON DELETE SET NULL ON UPDATE CASCADE;
ALTER TABLE "world_drop_claims" ADD CONSTRAINT "world_drop_claims_drop_id_fkey" FOREIGN KEY ("drop_id") REFERENCES "world_drops"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "world_drop_claims" ADD CONSTRAINT "world_drop_claims_character_id_fkey" FOREIGN KEY ("character_id") REFERENCES "characters"("id") ON DELETE SET NULL ON UPDATE CASCADE;
