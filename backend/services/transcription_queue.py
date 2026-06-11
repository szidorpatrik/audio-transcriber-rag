"""
In-memory queue for managing transcription jobs.
In production, consider using Redis or Celery.
"""

import asyncio
import logging
from typing import Optional, Dict, Any
from dataclasses import dataclass

logger = logging.getLogger(__name__)


@dataclass
class TranscriptionJob:
    transcript_id: str
    file_path: str
    language: str
    title: str
    filename: str


class TranscriptionQueue:
    def __init__(self):
        self.queue: asyncio.Queue[TranscriptionJob] = asyncio.Queue()
        self.processing: Dict[str, bool] = {}

    async def enqueue(self, job: TranscriptionJob) -> None:
        """Add a transcription job to the queue"""
        await self.queue.put(job)
        logger.info(
            "Queued transcription job: %s (file: %s)", job.transcript_id, job.filename
        )

    async def dequeue(self) -> Optional[TranscriptionJob]:
        """Get next job from queue (blocking if empty)"""
        try:
            job = await asyncio.wait_for(self.queue.get(), timeout=1.0)
            self.processing[job.transcript_id] = True
            return job
        except asyncio.TimeoutError:
            return None

    def mark_done(self, transcript_id: str) -> None:
        """Mark job as done"""
        self.processing.pop(transcript_id, None)

    def is_processing(self, transcript_id: str) -> bool:
        """Check if job is being processed"""
        return self.processing.get(transcript_id, False)

    def queue_size(self) -> int:
        """Get queue size"""
        return self.queue.qsize()

    async def clear(self) -> None:
        """Clear queue"""
        while not self.queue.empty():
            try:
                self.queue.get_nowait()
            except asyncio.QueueEmpty:
                break


# Global queue instance
_queue: Optional[TranscriptionQueue] = None


async def get_queue() -> TranscriptionQueue:
    """Get or create global queue"""
    global _queue
    if _queue is None:
        _queue = TranscriptionQueue()
    return _queue
