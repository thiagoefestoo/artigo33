BEGIN;

CREATE TYPE public."OperationStatus" AS ENUM ('PENDING', 'COMPLETED', 'REJECTED');
CREATE TYPE public."OperationKind" AS ENUM (
    'ECONOMY_CREDIT', 'ECONOMY_DEBIT', 'INVENTORY_GRANT', 'XP_AWARD', 'PURCHASE', 'REWARD'
);

CREATE TABLE public.operations (
    id UUID NOT NULL DEFAULT gen_random_uuid(),
    account_id UUID NOT NULL,
    character_id UUID NOT NULL,
    source VARCHAR(64) NOT NULL,
    intent_id UUID NOT NULL,
    kind public."OperationKind" NOT NULL,
    fingerprint CHAR(64) NOT NULL,
    payload JSONB NOT NULL,
    version INTEGER NOT NULL DEFAULT 1,
    status public."OperationStatus" NOT NULL DEFAULT 'PENDING',
    result JSONB,
    rejection_code VARCHAR(64),
    failure_count INTEGER NOT NULL DEFAULT 0,
    next_attempt_at TIMESTAMPTZ(3) DEFAULT CURRENT_TIMESTAMP,
    created_at TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    finished_at TIMESTAMPTZ(3),

    CONSTRAINT operations_pkey PRIMARY KEY (id),
    CONSTRAINT operations_source_valid CHECK (source ~ '^[a-z][a-z0-9_-]{0,63}$'),
    CONSTRAINT operations_fingerprint_valid CHECK (fingerprint ~ '^[0-9a-f]{64}$'),
    CONSTRAINT operations_payload_valid CHECK (jsonb_typeof(payload) = 'object'),
    CONSTRAINT operations_version_valid CHECK (version > 0),
    CONSTRAINT operations_failure_count_valid CHECK (failure_count >= 0),
    CONSTRAINT operations_result_valid CHECK (
        result IS NULL OR (
            jsonb_typeof(result) = 'object'
            AND jsonb_typeof(result->'formatVersion') = 'number'
            AND result->>'formatVersion' ~ '^[1-9][0-9]*$'
            AND jsonb_typeof(result->'status') = 'number'
            AND result->>'status' ~ '^[24][0-9]{2}$'
            AND jsonb_typeof(result->'headers') = 'object'
            AND jsonb_typeof(result->'body') = 'string'
        ) IS TRUE
    ),
    CONSTRAINT operations_state_valid CHECK ((
        (status = 'PENDING' AND result IS NULL AND rejection_code IS NULL
            AND finished_at IS NULL AND next_attempt_at IS NOT NULL)
        OR (status = 'COMPLETED' AND result IS NOT NULL AND result->>'status' ~ '^2[0-9]{2}$'
            AND rejection_code IS NULL AND finished_at IS NOT NULL AND next_attempt_at IS NULL)
        OR (status = 'REJECTED' AND result IS NOT NULL AND result->>'status' ~ '^4[0-9]{2}$'
            AND rejection_code IS NOT NULL AND btrim(rejection_code) <> ''
            AND finished_at IS NOT NULL AND next_attempt_at IS NULL)
    ) IS TRUE)
);

CREATE UNIQUE INDEX operations_intent_key ON public.operations (account_id, source, intent_id);
CREATE INDEX operations_ready_idx ON public.operations (status, next_attempt_at, id);

CREATE FUNCTION public.guard_operation_history()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP IN ('DELETE', 'TRUNCATE') THEN
        RAISE EXCEPTION 'Operation history cannot be removed' USING ERRCODE = '23514';
    END IF;
    IF TG_OP = 'INSERT' THEN
        IF NEW.status <> 'PENDING' THEN
            RAISE EXCEPTION 'Operation must start pending' USING ERRCODE = '23514';
        END IF;
        RETURN NEW;
    END IF;
    IF OLD.status <> 'PENDING' THEN
        RAISE EXCEPTION 'Terminal operation cannot be changed' USING ERRCODE = '23514';
    END IF;
    IF ROW(NEW.id, NEW.account_id, NEW.character_id, NEW.source,
           NEW.intent_id, NEW.kind, NEW.fingerprint, NEW.payload,
           NEW.version, NEW.created_at)
       IS DISTINCT FROM ROW(OLD.id, OLD.account_id, OLD.character_id, OLD.source,
           OLD.intent_id, OLD.kind, OLD.fingerprint, OLD.payload,
           OLD.version, OLD.created_at) THEN
        RAISE EXCEPTION 'Operation identity and payload are immutable' USING ERRCODE = '23514';
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER operations_guard_history BEFORE INSERT OR UPDATE OR DELETE ON public.operations
    FOR EACH ROW EXECUTE FUNCTION public.guard_operation_history();
CREATE TRIGGER operations_guard_truncate BEFORE TRUNCATE ON public.operations
    FOR EACH STATEMENT EXECUTE FUNCTION public.guard_operation_history();

COMMIT;
