ALTER TABLE characters ADD COLUMN loadout_revision integer NOT NULL DEFAULT 0;
ALTER TABLE items ADD COLUMN asset_key varchar(96), ADD COLUMN equippable boolean NOT NULL DEFAULT false;
CREATE UNIQUE INDEX items_asset_key_key ON items(asset_key);
ALTER TABLE inventory ADD COLUMN equipped boolean NOT NULL DEFAULT false,
                      ADD COLUMN stored boolean NOT NULL DEFAULT false,
                      ADD CONSTRAINT inventory_placement CHECK (NOT (equipped AND stored));
CREATE UNIQUE INDEX inventory_single_equipped ON inventory(character_id) WHERE equipped;
INSERT INTO items (asset_key, name, category, description, equippable)
VALUES ('test.44c.pistol_compact_east', 'Pistol Compact East', 'weapon', 'Pistola inicial', true);
