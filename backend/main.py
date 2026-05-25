import logging
from fastapi import FastAPI
from core.lifespan import lifespan
from routers import llm, transcription, database

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
) 

app = FastAPI(lifespan=lifespan)
app.include_router(llm.router)
app.include_router(transcription.router)
app.include_router(database.router)
