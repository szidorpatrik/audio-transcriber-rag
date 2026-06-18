from fastapi import FastAPI
from pydantic import BaseModel
from sentence_transformers import SentenceTransformer
import torch

app = FastAPI(title="Embedding Service")

model = SentenceTransformer("mixedbread-ai/mxbai-embed-large-v1")


class EmbeddingRequest(BaseModel):
    text: str


class EmbeddingResponse(BaseModel):
    embedding: list[float]


@app.post("/embeddings")
async def create_embedding(request: EmbeddingRequest):
    if torch.cuda.is_available():
        device = "cuda"
    elif torch.backends.mps.is_available():
        device = "mps"
    else:
        device = "cpu"

    text_to_embed = request.text

    if not text_to_embed.startswith("search_document:") and not text_to_embed.startswith("search_query:"):
        text_to_embed = f"search_document: {text_to_embed}"

    embedding = model.encode(text_to_embed, normalize_embeddings=True, device=device)
    
    return EmbeddingResponse(embedding=embedding.tolist())


@app.get("/health")
async def health():
    return {"status": "healthy", "device": str(model.device)}
