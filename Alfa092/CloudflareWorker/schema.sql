-- Esquema Cloudflare D1 (SQLite) para DONDE MONIN ALFA 0.9.2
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

CREATE TABLE IF NOT EXISTS cloud_purchases (
  purchase_id TEXT PRIMARY KEY,
  local_code TEXT NOT NULL DEFAULT 'NEGOCIO_GENERAL',
  supplier_id TEXT NOT NULL,
  supplier_name TEXT NOT NULL,
  doc_type TEXT NOT NULL CHECK (doc_type IN ('FACTURA_AFECTA', 'FACTURA_EXENTA', 'BOLETA', 'BOLETA_COMPRA', 'NOTA_CREDITO', 'NOTA_DEBITO', 'OTRO', 'OTRO_RESPALDO')),
  folio TEXT NOT NULL,
  issue_date TEXT NOT NULL,
  tax_period TEXT NOT NULL,
  net INTEGER NOT NULL CHECK (net >= 0),
  vat INTEGER NOT NULL CHECK (vat >= 0),
  total INTEGER NOT NULL CHECK (total > 0 AND net + vat = total),
  evidence_ref TEXT NOT NULL DEFAULT '',
  review_status TEXT NOT NULL DEFAULT 'REGISTRADO' CHECK (review_status IN ('REGISTRADO', 'PENDIENTE', 'POTENCIAL', 'RECHAZADO', 'VALIDADO_CON_RESPALDO', 'ANULADO')),
  created_utc TEXT NOT NULL,
  actor TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS vat_remnants (
  tax_period TEXT PRIMARY KEY CHECK (length(tax_period) = 7),
  amount INTEGER NOT NULL CHECK (amount >= 0),
  note TEXT NOT NULL DEFAULT '',
  updated_utc TEXT NOT NULL,
  actor TEXT NOT NULL
);

INSERT OR IGNORE INTO metadata (key, value) VALUES ('schema', '5');
INSERT OR IGNORE INTO metadata (key, value) VALUES ('version', '0.9.2-cloud');
