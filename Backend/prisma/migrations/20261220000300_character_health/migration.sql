ALTER TABLE "characters"
  ADD COLUMN "hp" INTEGER NOT NULL DEFAULT 100,
  ADD COLUMN "max_hp" INTEGER NOT NULL DEFAULT 100,
  ADD COLUMN "hp_version" INTEGER NOT NULL DEFAULT 0,
  ADD CONSTRAINT "character_hp_bounds" CHECK (max_hp > 0 AND hp BETWEEN 0 AND max_hp AND hp_version >= 0);

CREATE TABLE "health_events" (
  "character_id" UUID NOT NULL REFERENCES "characters"("id") ON DELETE CASCADE ON UPDATE CASCADE,
  "request_id" UUID NOT NULL,
  "kind" TEXT NOT NULL,
  "argument" INTEGER NOT NULL,
  "hp" INTEGER NOT NULL,
  "max_hp" INTEGER NOT NULL,
  "hp_version" INTEGER NOT NULL,
  PRIMARY KEY ("character_id", "request_id")
);
