CREATE TABLE "dice_rolls" (
  "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  "user_id" UUID NOT NULL REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE,
  "request_id" UUID NOT NULL,
  "character_id" UUID NOT NULL,
  "faces" INTEGER NOT NULL,
  "roll_values" INTEGER[] NOT NULL,
  "modifier" INTEGER NOT NULL,
  "total" INTEGER NOT NULL,
  "created_at" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE ("user_id", "request_id")
);
CREATE INDEX "dice_rolls_user_id_created_at_idx" ON "dice_rolls" ("user_id", "created_at");
