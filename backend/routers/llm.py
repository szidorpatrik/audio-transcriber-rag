from fastapi import APIRouter
from models import AskRequest, SummarizeRequest, SummaryResponse
from services.llm_service import ask_llm, summarize_llm

router = APIRouter()


@router.post("/ask")
async def ask(request: AskRequest):
    return await ask_llm(request.audio_text, request.question)


@router.post("/summarize", response_model=SummaryResponse)
async def summarize(request: SummarizeRequest):
    return await summarize_llm(request.audio_text)


# ============================================================================
# PERSISTENT DB RESOURCES (/summaries)
# ============================================================================


@router.post("/summaries")
async def create_and_save_summary(request: SummarizeRequest):
    return {"message": "Summary successfully created and stored in database."}


@router.get("/summaries")
async def get_all_summaries():
    return []


@router.get("/summaries/{summary_id}")
async def get_summary(summary_id: int):
    return {"summary_id": summary_id}


@router.put("/summaries/{summary_id}")
async def update_summary(summary_id: int, request: SummarizeRequest):
    return {"message": f"Summary {summary_id} updated successfully."}
