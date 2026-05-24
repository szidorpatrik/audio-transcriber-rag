import contextlib
import logging
from fastapi import FastAPI
from db import run_migrations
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

    await init_async_client()

    yield

    logger.info("Shutting down application...")
    await close_async_client()
    logger.info("Async HTTP client successfully closed.")
