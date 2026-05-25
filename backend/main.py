import logging
from fastapi import FastAPI
from core.lifespan import lifespan
from routers import llm, transcription, database

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
) 

#TODO: Fix error responses, currently logs what should be returned and returns what should be logged.

app = FastAPI(lifespan=lifespan)
app.include_router(llm.router, prefix="/api") 
app.include_router(transcription.router, prefix="/api")
app.include_router(database.router, prefix="/api")
