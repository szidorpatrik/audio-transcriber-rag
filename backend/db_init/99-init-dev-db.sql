-- Create user if not exists
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'raguser_dev') THEN
        CREATE USER raguser_dev WITH PASSWORD 'Password1!';
    END IF;
END
$$;

-- Create database
CREATE DATABASE ragdb_dev OWNER raguser_dev;

GRANT ALL PRIVILEGES ON DATABASE ragdb_dev TO raguser_dev;

\c ragdb_dev

CREATE EXTENSION IF NOT EXISTS vector;

GRANT ALL PRIVILEGES ON SCHEMA public TO raguser_dev;
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO raguser_dev;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO raguser_dev;
GRANT ALL PRIVILEGES ON ALL FUNCTIONS IN SCHEMA public TO raguser_dev;

ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL ON TABLES TO raguser_dev;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL ON SEQUENCES TO raguser_dev;
