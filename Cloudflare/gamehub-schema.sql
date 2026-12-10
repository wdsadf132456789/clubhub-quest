CREATE TABLE IF NOT EXISTS rooms (
  code TEXT PRIMARY KEY CHECK (length(code) = 4),
  actor TEXT NOT NULL,
  expires_at INTEGER NOT NULL
);
