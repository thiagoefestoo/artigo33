ALTER TABLE items
  ADD COLUMN code varchar(96),
  ADD COLUMN subcategory varchar(64),
  ADD COLUMN icon_key varchar(96),
  ADD COLUMN prefab_key varchar(96),
  ADD COLUMN unit_weight_grams integer,
  ADD COLUMN stack_limit integer NOT NULL DEFAULT 1,
  ADD COLUMN rarity varchar(32),
  ADD COLUMN equipment_slot varchar(32),
  ADD COLUMN max_durability integer,
  ADD COLUMN usable boolean NOT NULL DEFAULT false,
  ADD COLUMN storable boolean NOT NULL DEFAULT true,
  ADD COLUMN droppable boolean NOT NULL DEFAULT false,
  ADD COLUMN discardable boolean NOT NULL DEFAULT false,
  ADD COLUMN transferable boolean NOT NULL DEFAULT false,
  ADD COLUMN tradable boolean NOT NULL DEFAULT false,
  ADD COLUMN reference_price_cents integer,
  ADD COLUMN active boolean NOT NULL DEFAULT true,
  ADD COLUMN metadata jsonb NOT NULL DEFAULT '{}'::jsonb,
  ADD COLUMN definition_version integer NOT NULL DEFAULT 1;

UPDATE items
SET code = COALESCE(asset_key, 'legacy.' || replace(id::text, '-', '')),
    subcategory = CASE WHEN asset_key = 'test.44c.pistol_compact_east' THEN 'handgun' ELSE NULL END,
    icon_key = CASE WHEN asset_key = 'test.44c.pistol_compact_east' THEN 'pistol_compact_east' ELSE NULL END,
    prefab_key = CASE WHEN asset_key = 'test.44c.pistol_compact_east' THEN 'PistolCompactEast' ELSE NULL END,
    equipment_slot = CASE WHEN equippable THEN 'hand_right' ELSE NULL END;

ALTER TABLE items ALTER COLUMN code SET NOT NULL;
CREATE UNIQUE INDEX items_code_key ON items(code);
CREATE INDEX items_category_active_idx ON items(category, active);

ALTER TABLE items
  ADD CONSTRAINT items_asset_key_matches_code CHECK (asset_key IS NULL OR asset_key = code),
  ADD CONSTRAINT items_code_format CHECK (code ~ '^[a-z0-9][a-z0-9._-]{0,95}$'),
  ADD CONSTRAINT items_category_format CHECK (category ~ '^[a-z][a-z0-9_]{0,31}$'),
  ADD CONSTRAINT items_weight_nonnegative CHECK (unit_weight_grams IS NULL OR unit_weight_grams >= 0),
  ADD CONSTRAINT items_stack_limit_positive CHECK (stack_limit BETWEEN 1 AND 2147483647),
  ADD CONSTRAINT items_durability_positive CHECK (max_durability IS NULL OR max_durability > 0),
  ADD CONSTRAINT items_reference_price_nonnegative CHECK (reference_price_cents IS NULL OR reference_price_cents >= 0),
  ADD CONSTRAINT items_definition_version_positive CHECK (definition_version > 0);
