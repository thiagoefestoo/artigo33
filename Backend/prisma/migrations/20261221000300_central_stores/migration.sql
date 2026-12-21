ALTER TYPE "OperationKind" ADD VALUE 'STORE_PURCHASE';
ALTER TYPE "OperationKind" ADD VALUE 'STORE_SELL';

CREATE TABLE "stores" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "code" VARCHAR(64) NOT NULL,
  "name" VARCHAR(96) NOT NULL,
  "description" TEXT NOT NULL DEFAULT '',
  "category" VARCHAR(32) NOT NULL,
  "x" DOUBLE PRECISION NOT NULL,
  "y" DOUBLE PRECISION NOT NULL DEFAULT 0,
  "z" DOUBLE PRECISION NOT NULL,
  "interaction_radius" DOUBLE PRECISION NOT NULL DEFAULT 3,
  "active" BOOLEAN NOT NULL DEFAULT true,
  "configuration_version" INTEGER NOT NULL DEFAULT 1,
  "metadata" JSONB NOT NULL DEFAULT '{}',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "stores_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "stores_code_key" UNIQUE ("code"),
  CONSTRAINT "stores_valid_values" CHECK ("interaction_radius" BETWEEN 1 AND 12 AND "configuration_version" > 0 AND "x" BETWEEN -60 AND 60 AND "z" BETWEEN -60 AND 60 AND "y" BETWEEN -20 AND 200)
);
CREATE INDEX "stores_active_x_z_idx" ON "stores"("active", "x", "z");

CREATE TABLE "store_products" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "store_id" UUID NOT NULL,
  "item_id" UUID NOT NULL,
  "buy_price_reais" INTEGER,
  "sell_price_reais" INTEGER,
  "stock" INTEGER,
  "max_buy_quantity" INTEGER NOT NULL DEFAULT 99,
  "max_sell_quantity" INTEGER NOT NULL DEFAULT 99,
  "arbitrage_approved" BOOLEAN NOT NULL DEFAULT false,
  "enabled" BOOLEAN NOT NULL DEFAULT true,
  "metadata" JSONB NOT NULL DEFAULT '{}',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "store_products_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "store_products_store_item_key" UNIQUE ("store_id", "item_id"),
  CONSTRAINT "store_products_valid_values" CHECK (("buy_price_reais" IS NULL OR "buy_price_reais" > 0) AND ("sell_price_reais" IS NULL OR "sell_price_reais" > 0) AND ("stock" IS NULL OR "stock" >= 0) AND "max_buy_quantity" BETWEEN 1 AND 10000 AND "max_sell_quantity" BETWEEN 1 AND 10000 AND ("arbitrage_approved" OR "buy_price_reais" IS NULL OR "sell_price_reais" IS NULL OR "sell_price_reais" <= "buy_price_reais"))
);
CREATE INDEX "store_products_store_enabled_idx" ON "store_products"("store_id", "enabled");
ALTER TABLE "store_products" ADD CONSTRAINT "store_products_store_id_fkey" FOREIGN KEY ("store_id") REFERENCES "stores"("id") ON DELETE CASCADE ON UPDATE CASCADE;
ALTER TABLE "store_products" ADD CONSTRAINT "store_products_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE;

CREATE TABLE "store_operations" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "operation_id" UUID NOT NULL,
  "character_id" UUID NOT NULL,
  "store_id" UUID NOT NULL,
  "store_product_id" UUID NOT NULL,
  "item_id" UUID NOT NULL,
  "direction" VARCHAR(8) NOT NULL,
  "quantity" INTEGER NOT NULL,
  "unit_price_reais" INTEGER NOT NULL,
  "total_reais" INTEGER NOT NULL,
  "balance_after" INTEGER NOT NULL,
  "stock_after" INTEGER,
  "inventory_after" INTEGER NOT NULL,
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "store_operations_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "store_operations_operation_id_key" UNIQUE ("operation_id"),
  CONSTRAINT "store_operations_valid_values" CHECK ("direction" IN ('BUY', 'SELL') AND "quantity" > 0 AND "unit_price_reais" > 0 AND "total_reais" > 0 AND "balance_after" >= 0 AND ("stock_after" IS NULL OR "stock_after" >= 0) AND "inventory_after" >= 0)
);
CREATE INDEX "store_operations_character_created_idx" ON "store_operations"("character_id", "created_at");
CREATE INDEX "store_operations_store_created_idx" ON "store_operations"("store_id", "created_at");
ALTER TABLE "store_operations" ADD CONSTRAINT "store_operations_operation_id_fkey" FOREIGN KEY ("operation_id") REFERENCES "operations"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "store_operations" ADD CONSTRAINT "store_operations_character_id_fkey" FOREIGN KEY ("character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "store_operations" ADD CONSTRAINT "store_operations_store_id_fkey" FOREIGN KEY ("store_id") REFERENCES "stores"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "store_operations" ADD CONSTRAINT "store_operations_store_product_id_fkey" FOREIGN KEY ("store_product_id") REFERENCES "store_products"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
ALTER TABLE "store_operations" ADD CONSTRAINT "store_operations_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE;
