import contextlib
import logging
from fastapi import FastAPI
from core.db import run_migrations, init_db_pool, close_db_pool
from core.http_client import init_async_client, close_async_client

logger = logging.getLogger(__name__)


@contextlib.asynccontextmanager
async def lifespan(app: FastAPI):
    logger.info("Starting up application...")
    try:
        run_migrations()
        logger.info("Database migrations completed successfully.")
    except Exception as e:
        logger.error(f"Migration failed: {e}", exc_info=True)

    try:
        await init_db_pool()
        logger.info("Database pool initialized successfully.")
    except Exception as e:
        logger.error(f"Database pool initialization failed: {e}", exc_info=True)

    await init_async_client()

    yield

    logger.info("Shutting down application...")
    await close_db_pool()
    await close_async_client()
    logger.info("Application shutdown completed.")

