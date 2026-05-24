import os

class Settings:
    # ==================== Application ====================
    ENVIRONMENT: str = os.getenv("ENVIRONMENT", "development")
    
    # ==================== PostgreSQL ====================
    POSTGRES_CONTAINER_NAME: str = os.getenv("POSTGRES_CONTAINER_NAME", "db")
    POSTGRES_USER: str = os.getenv("POSTGRES_USER", "postgres")
    POSTGRES_PASSWORD: str = os.getenv("POSTGRES_PASSWORD", "")
    POSTGRES_DB: str = os.getenv("POSTGRES_DB", "")
    POSTGRES_PORT: int = int(os.getenv("POSTGRES_PORT", 5432))
    
    # ==================== Services URLs ====================
    WHISPER_URL: str = os.getenv("WHISPER_URL", "http://whisper:8080")
    LLM_URL: str = os.getenv("LLM_URL", "http://llm:8080")
    
    # ==================== Backend ====================
    BACKEND_PORT: int = int(os.getenv("BACKEND_PORT", 8000))

    @property
    def DATABASE_URL(self) -> str:
        return (
            f"postgresql+asyncpg://{self.POSTGRES_USER}:"
            f"{self.POSTGRES_PASSWORD}@{self.POSTGRES_CONTAINER_NAME}:"
            f"{self.POSTGRES_PORT}/{self.POSTGRES_DB}"
        )

settings = Settings()
