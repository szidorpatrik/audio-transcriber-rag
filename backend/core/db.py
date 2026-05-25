import os
import glob
import psycopg2
import asyncpg
import logging
import config

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
)
logger = logging.getLogger(__name__)

# Connection pool for async operations
_db_pool = None


async def init_db_pool():
    """Initialize async connection pool"""
    global _db_pool
    _db_pool = await asyncpg.create_pool(
        host=config.settings.POSTGRES_HOST,
        port=config.settings.POSTGRES_PORT,
        user=config.settings.POSTGRES_USER,
        password=config.settings.POSTGRES_PASSWORD,
        database=config.settings.POSTGRES_DB,
        min_size=5,
        max_size=20,
    )
    logger.info("Database connection pool initialized")


async def close_db_pool():
    """Close async connection pool"""
    global _db_pool
    if _db_pool:
        await _db_pool.close()
        logger.info("Database connection pool closed")


async def get_db_pool():
    """Get the async connection pool"""
    if _db_pool is None:
        raise RuntimeError("Database pool not initialized. Call init_db_pool() first.")
    return _db_pool


def get_db_connection():
    """Get synchronous connection for migrations"""
    return psycopg2.connect(
        dbname=config.settings.POSTGRES_DB,
        user=config.settings.POSTGRES_USER,
        password=config.settings.POSTGRES_PASSWORD,
        host=config.settings.POSTGRES_HOST,
    )


def run_migrations():
    conn = get_db_connection()
    cur = conn.cursor()

    # Create migrations tracking table
    cur.execute("""
        CREATE TABLE IF NOT EXISTS migrations (
            id SERIAL PRIMARY KEY,
            version INT NOT NULL UNIQUE,
            name VARCHAR(255) NOT NULL,
            applied_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
        );
    """)
    conn.commit()

    # Get already applied migrations
    cur.execute("SELECT version FROM migrations ORDER BY version")
    applied = {row[0] for row in cur.fetchall()}

    # Find all migration files (001_*, 002_*, etc.)
    migration_files = sorted(glob.glob("migrations/*.sql"))

    for file_path in migration_files:
        filename = os.path.basename(file_path)

        try:
            version_str = filename.split("_")[0]
            version = int(version_str)
            name = filename
        except (IndexError, ValueError):
            logging.warning(f"Skipping invalid migration file: {filename}")
            continue

        if version in applied:
            logging.info(f"Migration {filename} already applied.")
            continue

        logging.info(f"Applying migration: {filename}")

        with open(file_path, "r", encoding="utf-8") as f:
            migration_sql = f.read()

        # Execute the full migration script
        cur.execute(migration_sql)

        # Record successful application
        cur.execute(
            "INSERT INTO migrations (version, name) VALUES (%s, %s)", (version, name)
        )
        conn.commit()

        logging.info(f"Migration {filename} applied successfully.")

    cur.close()
    conn.close()
    logging.info("All migrations completed.")
