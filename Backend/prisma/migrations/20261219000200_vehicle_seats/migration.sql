CREATE TABLE world_vehicles (
  id text PRIMARY KEY,
  seats text[] NOT NULL,
  pose jsonb NOT NULL,
  updated_at timestamptz NOT NULL DEFAULT now()
);
INSERT INTO world_vehicles VALUES
 ('world-polo-001', ARRAY['driver','front-right','rear-left','rear-right'],
  '{"x":1.55,"y":0.16,"z":2.4,"qx":0,"qy":0,"qz":0,"qw":1,"speed":0}', now());

CREATE TABLE vehicle_seats (
  vehicle text NOT NULL REFERENCES world_vehicles(id) ON DELETE CASCADE,
  seat text NOT NULL,
  occupant uuid NOT NULL UNIQUE REFERENCES characters(id) ON DELETE CASCADE,
  lease uuid NOT NULL DEFAULT gen_random_uuid(),
  expires timestamptz NOT NULL,
  PRIMARY KEY(vehicle, seat)
);
