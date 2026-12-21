ALTER TABLE "characters" ADD COLUMN "appearance_version" INTEGER NOT NULL DEFAULT 0;

-- Keep receipts after character deletion so delayed retries cannot recreate it.
CREATE TABLE "character_creations" (
  "user_id" UUID NOT NULL REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE,
  "request_id" UUID NOT NULL,
  "character_id" UUID NOT NULL,
  "payload" TEXT NOT NULL,
  PRIMARY KEY ("user_id", "request_id")
);
