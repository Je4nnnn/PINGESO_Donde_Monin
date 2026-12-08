-- Esquema Cloudflare D1 (SQLite) para DONDE MONIN ALFA 0.9.1
-- Aplicar con: npx wrangler d1 execute donde-monin-d1 --remote --file=schema.sql

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS metadata (
  key TEXT PRIMARY KEY,
  value TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS locations (
  truck_id TEXT PRIMARY KEY,
  code TEXT UNIQUE NOT NULL,
  display_name TEXT NOT NULL,
  business_status TEXT NOT NULL DEFAULT 'ACTIVE' CHECK (business_status IN ('ACTIVE', 'INACTIVE')),
  created_utc TEXT NOT NULL,
  updated_utc TEXT NOT NULL,
  status_changed_utc TEXT,
  revision INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS devices (
  device_id TEXT PRIMARY KEY,
  truck_id TEXT UNIQUE NOT NULL REFERENCES locations(truck_id),
  label TEXT UNIQUE NOT NULL,
  last_success TEXT,
  pending INTEGER,
  pending_at TEXT,
  failed INTEGER,
  highwater INTEGER,
  source_sales_total INTEGER,
  source_sales_count INTEGER
);

CREATE TABLE IF NOT EXISTS credentials (
  subject TEXT PRIMARY KEY,
  token_hash TEXT NOT NULL,
  role TEXT NOT NULL CHECK (role IN ('ADMIN', 'DEVICE')),
  active INTEGER NOT NULL CHECK (active IN (0, 1)),
  revision INTEGER NOT NULL DEFAULT 1,
  expires_at REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS events (
  event_id TEXT PRIMARY KEY,
  device_id TEXT NOT NULL REFERENCES devices(device_id),
  sequence INTEGER NOT NULL,
  truck_id TEXT NOT NULL,
  reference TEXT NOT NULL,
  type TEXT NOT NULL,
  schema_version INTEGER NOT NULL,
  occurred_utc TEXT NOT NULL,
  payload TEXT NOT NULL,
  payload_hash TEXT NOT NULL,
  receipt TEXT NOT NULL UNIQUE,
  accepted_utc TEXT NOT NULL,
  UNIQUE (device_id, sequence),
  UNIQUE (truck_id, type, reference)
);

CREATE TABLE IF NOT EXISTS entity_claims (
  truck_id TEXT NOT NULL,
  entity_key TEXT NOT NULL,
  event_id TEXT NOT NULL UNIQUE REFERENCES events(event_id),
  PRIMARY KEY (truck_id, entity_key)
);

CREATE TABLE IF NOT EXISTS errors (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  utc TEXT NOT NULL,
  subject TEXT NOT NULL,
  code TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS audit (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  utc TEXT NOT NULL,
  subject TEXT NOT NULL,
  action TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS auth_rate_limits (
  bucket_key TEXT PRIMARY KEY,
  failures INTEGER NOT NULL DEFAULT 0,
  window_start REAL NOT NULL
);

INSERT OR IGNORE INTO metadata (key, value) VALUES ('schema', '4');
INSERT OR IGNORE INTO metadata (key, value) VALUES ('version', '0.9.1-cloud');
