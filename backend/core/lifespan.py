import contextlib
import logging
import asyncio
from fastapi import FastAPI
from core.db import run_migrations, init_db_pool, close_db_pool
from core.http_client import init_async_client, close_async_client
from services.transcription_worker import transcription_worker

logger = logging.getLogger(__name__)

# Store the worker task
_worker_task: asyncio.Task | None = None


@contextlib.asynccontextmanager
async def lifespan(app: FastAPI):
    global _worker_task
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

    # Start background worker
    try:
        _worker_task = asyncio.create_task(transcription_worker())
        logger.info("Transcription worker started.")
    except Exception as e:
        logger.error(f"Failed to start transcription worker: {e}", exc_info=True)

    yield

    logger.info("Shutting down application...")
    
    # Cancel worker task
    if _worker_task and not _worker_task.done():
        _worker_task.cancel()
        try:
            await _worker_task
        except asyncio.CancelledError:
            logger.info("Transcription worker stopped.")
    
    await close_db_pool()
    await close_async_client()
    logger.info("Application shutdown completed.")
