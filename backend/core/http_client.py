import asyncio
import logging
import httpx

REQUEST_TIMEOUT = httpx.Timeout(1200.0, connect=10.0)

logger = logging.getLogger(__name__)
_async_client: httpx.AsyncClient | None = None


async def init_async_client() -> None:
    global _async_client
    limits = httpx.Limits(max_keepalive_connections=10, max_connections=20)
    _async_client = httpx.AsyncClient(limits=limits, timeout=REQUEST_TIMEOUT)


async def close_async_client() -> None:
    global _async_client
    if _async_client is None:
        return
    await _async_client.aclose()
    _async_client = None


def get_async_client() -> httpx.AsyncClient:
    if _async_client is None:
        raise RuntimeError("Async HTTP client not initialized.")
    return _async_client


async def async_post_with_retry(url: str, **kwargs) -> httpx.Response:
    """
    Automatic retries for transient errors (502, 503, 504) with exponential backoff.
    """
    backoff = 1
    max_retries = 3

    for attempt in range(max_retries + 1):
        try:
            response = await get_async_client().post(url, **kwargs)

            if response.status_code in [502, 503, 504] and attempt < max_retries:
                logger.warning(
                    "Transient error %s from %s. Retrying in %ds... (Attempt %d/%d)",
                    response.status_code,
                    url,
                    backoff,
                    attempt + 1,
                    max_retries,
                )
                await asyncio.sleep(backoff)
                backoff *= 2
                continue

            response.raise_for_status()
            return response

        except (httpx.HTTPStatusError, httpx.RequestError) as e:
            if attempt == max_retries:
                raise
            logger.warning(
                "Network issue connecting to %s. Retrying in %ds... Error: %s",
                url,
                backoff,
                str(e),
            )
            await asyncio.sleep(backoff)
            backoff *= 2

    raise httpx.RequestError("Max retries exceeded without receiving a response.")
