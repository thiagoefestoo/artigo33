BEGIN;
CREATE TYPE "Career" AS ENUM ('UNEMPLOYED','CRIMINAL','POLICE','BUSINESS');
ALTER TABLE characters
  ADD COLUMN career "Career" NOT NULL DEFAULT 'UNEMPLOYED',
  ADD COLUMN "careerLevel" integer NOT NULL DEFAULT 0 CHECK ("careerLevel" >= 0),
  ADD COLUMN "careerXp" integer NOT NULL DEFAULT 0 CHECK ("careerXp" >= 0),
  ADD COLUMN "careerJoinedAt" timestamp(3),
  ADD COLUMN profession text NOT NULL DEFAULT 'Desempregado',
  ADD COLUMN respect integer NOT NULL DEFAULT 0,
  ADD COLUMN "assetCents" bigint NOT NULL DEFAULT 0 CHECK ("assetCents" >= 0),
  ADD COLUMN "cityMs" bigint NOT NULL DEFAULT 0 CHECK ("cityMs" >= 0),
  ADD COLUMN "cityThrough" bigint NOT NULL DEFAULT 0,
  ADD COLUMN energy integer NOT NULL DEFAULT 100 CHECK (energy BETWEEN 0 AND 100),
  ADD COLUMN hunger integer NOT NULL DEFAULT 0 CHECK (hunger BETWEEN 0 AND 100),
  ADD COLUMN thirst integer NOT NULL DEFAULT 0 CHECK (thirst BETWEEN 0 AND 100),
  ADD COLUMN breath integer NOT NULL DEFAULT 100 CHECK (breath BETWEEN 0 AND 100),
  ADD COLUMN stress integer NOT NULL DEFAULT 0 CHECK (stress BETWEEN 0 AND 100),
  ADD COLUMN hygiene integer NOT NULL DEFAULT 100 CHECK (hygiene BETWEEN 0 AND 100),
  ADD COLUMN driving integer NOT NULL DEFAULT 0 CHECK (driving BETWEEN 0 AND 100),
  ADD COLUMN piloting integer NOT NULL DEFAULT 0 CHECK (piloting BETWEEN 0 AND 100),
  ADD COLUMN fitness integer NOT NULL DEFAULT 0 CHECK (fitness BETWEEN 0 AND 100),
  ADD COLUMN mechanics integer NOT NULL DEFAULT 0 CHECK (mechanics BETWEEN 0 AND 100),
  ADD COLUMN technology integer NOT NULL DEFAULT 0 CHECK (technology BETWEEN 0 AND 100),
  ADD COLUMN medicine integer NOT NULL DEFAULT 0 CHECK (medicine BETWEEN 0 AND 100),
  ADD COLUMN negotiation integer NOT NULL DEFAULT 0 CHECK (negotiation BETWEEN 0 AND 100),
  ADD COLUMN cooking integer NOT NULL DEFAULT 0 CHECK (cooking BETWEEN 0 AND 100),
  ADD COLUMN fishing integer NOT NULL DEFAULT 0 CHECK (fishing BETWEEN 0 AND 100),
  ADD COLUMN marksmanship integer NOT NULL DEFAULT 0 CHECK (marksmanship BETWEEN 0 AND 100),
  ADD CONSTRAINT career_consistency CHECK (
    (career = 'UNEMPLOYED' AND "careerLevel" = 0 AND "careerXp" = 0 AND "careerJoinedAt" IS NULL)
    OR (career <> 'UNEMPLOYED' AND "careerJoinedAt" IS NOT NULL)
  );

CREATE TABLE "CareerChange" (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  "characterId" uuid NOT NULL REFERENCES characters(id) ON DELETE CASCADE ON UPDATE CASCADE,
  "createdAt" timestamp(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "fromCareer" "Career" NOT NULL, "toCareer" "Career" NOT NULL, CHECK ("fromCareer" <> "toCareer")
);
CREATE INDEX "CareerChange_characterId_createdAt_idx" ON "CareerChange" ("characterId","createdAt");
CREATE TABLE "CareerMission" (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  "characterId" uuid NOT NULL REFERENCES characters(id) ON DELETE CASCADE ON UPDATE CASCADE,
  "createdAt" timestamp(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  career "Career" NOT NULL CHECK (career <> 'UNEMPLOYED'), "missionKey" text NOT NULL, UNIQUE ("characterId",career,"missionKey")
);
CREATE INDEX "CareerMission_characterId_createdAt_idx" ON "CareerMission" ("characterId","createdAt");
CREATE TABLE "CriminalRecord" (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  "characterId" uuid NOT NULL REFERENCES characters(id) ON DELETE CASCADE ON UPDATE CASCADE,
  "createdAt" timestamp(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
  description text NOT NULL
);
CREATE INDEX "CriminalRecord_characterId_createdAt_idx" ON "CriminalRecord" ("characterId","createdAt");
COMMIT;
