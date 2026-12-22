CREATE TABLE "storage_points" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "code" VARCHAR(64) NOT NULL,
  "name" VARCHAR(96) NOT NULL,
  "type" VARCHAR(24) NOT NULL DEFAULT 'PERSONAL',
  "x" DOUBLE PRECISION NOT NULL,
  "y" DOUBLE PRECISION NOT NULL DEFAULT 0,
  "z" DOUBLE PRECISION NOT NULL,
  "interaction_radius" DOUBLE PRECISION NOT NULL DEFAULT 3,
  "capacity_slots" INTEGER NOT NULL DEFAULT 60,
  "capacity_weight_grams" INTEGER NOT NULL DEFAULT 100000,
  "active" BOOLEAN NOT NULL DEFAULT true,
  "configuration_version" INTEGER NOT NULL DEFAULT 1,
  "metadata" JSONB NOT NULL DEFAULT '{}',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "storage_points_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "storage_points_code_key" UNIQUE ("code"),
  CONSTRAINT "storage_points_radius_check" CHECK ("interaction_radius" > 0 AND "interaction_radius" <= 20),
  CONSTRAINT "storage_points_capacity_check" CHECK ("capacity_slots" > 0 AND "capacity_weight_grams" >= 0)
);
CREATE INDEX "storage_points_active_x_z_idx" ON "storage_points"("active", "x", "z");

CREATE TABLE "storage_containers" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "point_id" UUID NOT NULL,
  "owner_character_id" UUID NOT NULL,
  "active" BOOLEAN NOT NULL DEFAULT true,
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "storage_containers_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "storage_containers_point_id_owner_character_id_key" UNIQUE ("point_id", "owner_character_id"),
  CONSTRAINT "storage_containers_point_id_fkey" FOREIGN KEY ("point_id") REFERENCES "storage_points"("id") ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT "storage_containers_owner_character_id_fkey" FOREIGN KEY ("owner_character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE INDEX "storage_containers_owner_character_id_active_idx" ON "storage_containers"("owner_character_id", "active");

CREATE TABLE "storage_items" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "container_id" UUID NOT NULL,
  "item_id" UUID NOT NULL,
  "quantity" INTEGER NOT NULL,
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "updated_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "storage_items_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "storage_items_container_id_item_id_key" UNIQUE ("container_id", "item_id"),
  CONSTRAINT "storage_items_quantity_check" CHECK ("quantity" > 0),
  CONSTRAINT "storage_items_container_id_fkey" FOREIGN KEY ("container_id") REFERENCES "storage_containers"("id") ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT "storage_items_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE INDEX "storage_items_item_id_idx" ON "storage_items"("item_id");

CREATE TABLE "storage_permissions" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "container_id" UUID NOT NULL,
  "character_id" UUID NOT NULL,
  "permission" VARCHAR(16) NOT NULL DEFAULT 'READ',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "storage_permissions_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "storage_permissions_container_id_character_id_permission_key" UNIQUE ("container_id", "character_id", "permission"),
  CONSTRAINT "storage_permissions_permission_check" CHECK ("permission" IN ('READ', 'DEPOSIT', 'WITHDRAW', 'MANAGE')),
  CONSTRAINT "storage_permissions_container_id_fkey" FOREIGN KEY ("container_id") REFERENCES "storage_containers"("id") ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT "storage_permissions_character_id_fkey" FOREIGN KEY ("character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE INDEX "storage_permissions_character_id_idx" ON "storage_permissions"("character_id");

CREATE TABLE "storage_operations" (
  "id" UUID NOT NULL DEFAULT gen_random_uuid(),
  "operation_id" UUID NOT NULL,
  "request_hash" CHAR(64) NOT NULL,
  "container_id" UUID NOT NULL,
  "actor_character_id" UUID NOT NULL,
  "item_id" UUID NOT NULL,
  "action" VARCHAR(12) NOT NULL,
  "quantity" INTEGER NOT NULL,
  "result" JSONB NOT NULL DEFAULT '{}',
  "created_at" TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT "storage_operations_pkey" PRIMARY KEY ("id"),
  CONSTRAINT "storage_operations_operation_id_key" UNIQUE ("operation_id"),
  CONSTRAINT "storage_operations_quantity_check" CHECK ("quantity" > 0),
  CONSTRAINT "storage_operations_action_check" CHECK ("action" IN ('DEPOSIT', 'WITHDRAW')),
  CONSTRAINT "storage_operations_container_id_fkey" FOREIGN KEY ("container_id") REFERENCES "storage_containers"("id") ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT "storage_operations_actor_character_id_fkey" FOREIGN KEY ("actor_character_id") REFERENCES "characters"("id") ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT "storage_operations_item_id_fkey" FOREIGN KEY ("item_id") REFERENCES "items"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE INDEX "storage_operations_container_id_created_at_idx" ON "storage_operations"("container_id", "created_at");
CREATE INDEX "storage_operations_actor_character_id_created_at_idx" ON "storage_operations"("actor_character_id", "created_at");
