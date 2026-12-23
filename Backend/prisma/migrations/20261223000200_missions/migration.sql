CREATE TYPE "MissionState" AS ENUM ('ACTIVE', 'READY', 'COMPLETED');
CREATE TABLE "MissionRun" (
  "characterId" UUID NOT NULL REFERENCES characters(id) ON DELETE CASCADE ON UPDATE CASCADE,
  "key" TEXT NOT NULL,
  "scope" TEXT NOT NULL,
  "state" "MissionState" NOT NULL DEFAULT 'ACTIVE',
  "objectives" TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[],
  "startedAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "completedAt" TIMESTAMP(3),
  PRIMARY KEY ("characterId", "key", "scope"),
  CHECK (("state" = 'COMPLETED') = ("completedAt" IS NOT NULL))
);
