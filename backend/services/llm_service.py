import json
import logging
import httpx
from fastapi import HTTPException
from pydantic_core import ValidationError
from config import settings
from core.http_client import async_post_with_retry
from models import SummaryResponse
from prompts import ASK_SYSTEM_PROMPT, SUMMARIZE_SYSTEM_PROMPT, CLEANUP_PROMPT

logger = logging.getLogger(__name__)


async def ask_llm(audio_text: str, question: str) -> dict:
    # TODO
    payload = {
        "messages": [
            {"role": "system", "content": ASK_SYSTEM_PROMPT},
            {
                "role": "user",
                "content": f"Transcript:\n{audio_text}\n\nQuestion:\n{question}",
            },
        ]
    }

    try:
        response = await async_post_with_retry(settings.LLM_URL, json=payload)
        return response.json()
    except (httpx.HTTPStatusError, httpx.RequestError) as e:
        logger.exception("LLM communication failed permanently after retries")
        raise HTTPException(status_code=502, detail=f"LLM communication error: {str(e)}")


async def summarize_llm(audio_text: str) -> SummaryResponse:
    """
    Stateless endpoint: Generates summary JSON from LLM but does NOT save it.
    """
    payload = {
        "messages": [
            {"role": "system", "content": SUMMARIZE_SYSTEM_PROMPT},
            {"role": "user", "content": f"Transcript:\n{audio_text}"},
        ]
    }

    raw_json = None
    content_str = None

    try:
        llm_response = await async_post_with_retry(settings.LLM_URL, json=payload)

        # Extract the actual content from OpenAI-style response
        if isinstance(llm_response, dict) and "choices" in llm_response:
            content_str = llm_response["choices"][0]["message"]["content"]
        else:
            content_str = (
                llm_response.json()["choices"][0]["message"]["content"]
                if hasattr(llm_response, "json")
                else str(llm_response)
            )

        # Clean possible markdown/code fences
        content_str = content_str.strip()
        if content_str.startswith("```json"):
            content_str = content_str.split("```json")[1]
        if content_str.endswith("```"):
            content_str = content_str.rsplit("```", 1)[0]

        # Parse the JSON string
        raw_json = json.loads(content_str)

        # Validate with Pydantic
        validated = SummaryResponse.model_validate(raw_json)

        return validated

    except json.JSONDecodeError as e:
        logger.error(f"Failed to parse JSON from LLM: {e}")
        if raw_json or "content_str" in locals():
            logger.error(
                f"Raw content was: {content_str if 'content_str' in locals() else raw_json}"
            )
        raise HTTPException(status_code=502, detail="LLM returned invalid JSON format.")

    except ValidationError as e:
        logger.error(f"LLM returned invalid structure: {e}")
        if raw_json:
            logger.error(f"Raw parsed JSON: {raw_json}")
        raise HTTPException(
            status_code=502,
            detail="LLM returned malformed summary structure. Please try again.",
        )
    except Exception as e:
        logger.exception("Unexpected error during summarization")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")


async def cleanup_transcript(raw_transcript: str) -> str:
    payload = {
        "messages": [
            {"role": "system", "content": CLEANUP_PROMPT},
            {"role": "user", "content": f"Raw Transcript:\n{raw_transcript}"},
        ]
    }

    try:
        response = await async_post_with_retry(settings.LLM_URL, json=payload)
        return response.json()["choices"][0]["message"]["content"].strip()
    except (httpx.HTTPStatusError, httpx.RequestError) as e:
        logger.exception("LLM communication failed during transcript cleanup")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error during cleanup: {str(e)}"
        )
    except Exception as e:
        logger.exception("Unexpected error during transcript cleanup")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")

