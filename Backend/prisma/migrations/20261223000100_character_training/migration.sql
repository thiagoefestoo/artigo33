BEGIN;
ALTER TABLE characters
  ADD COLUMN "trainingCareer" "Career",
  ADD COLUMN "trainingId" uuid,
  ADD COLUMN "trainingObjectives" text[] NOT NULL DEFAULT '{}',
  ADD COLUMN "trainingFinalPassed" boolean NOT NULL DEFAULT false,
  ADD COLUMN "careerRank" integer NOT NULL DEFAULT 0 CHECK ("careerRank" BETWEEN 0 AND 8),
  ADD COLUMN "factionSlot" integer CHECK ("factionSlot" IN (1, 2)),
  ADD CONSTRAINT training_state CHECK (
    ("trainingCareer" IS NULL AND "trainingId" IS NULL AND cardinality("trainingObjectives") = 0 AND NOT "trainingFinalPassed")
    OR (career = 'UNEMPLOYED' AND "trainingCareer" IS NOT NULL AND "trainingCareer" <> 'UNEMPLOYED' AND "trainingId" IS NOT NULL)
  ),
  ADD CONSTRAINT civilian_state CHECK (career <> 'UNEMPLOYED' OR ("careerRank" = 0 AND "factionSlot" IS NULL));

CREATE FUNCTION guard_career_change() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  IF NEW.career <> OLD.career AND (
    OLD.career <> 'UNEMPLOYED' OR OLD.level < 10 OR OLD."trainingCareer" IS DISTINCT FROM NEW.career
    OR NOT OLD."trainingFinalPassed" OR cardinality(OLD."trainingObjectives") = 0
  ) THEN RAISE EXCEPTION 'Invalid career change'; END IF;
  RETURN NEW;
END $$;
CREATE TRIGGER guard_career_change BEFORE UPDATE OF career ON characters
FOR EACH ROW EXECUTE FUNCTION guard_career_change();
COMMIT;
