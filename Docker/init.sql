-- Enable pgvector extension
CREATE EXTENSION IF NOT EXISTS vector;

-- Memory records table with vector embedding support
CREATE TABLE IF NOT EXISTS memory_records (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id VARCHAR(100) NOT NULL,
    content TEXT NOT NULL,
    embedding vector(1536),
    category VARCHAR(50) NOT NULL DEFAULT 'general',
    importance_score DOUBLE PRECISION NOT NULL DEFAULT 0.5,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    expires_at TIMESTAMPTZ,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

-- IVFFlat index for approximate nearest neighbor search
-- ponytail: IVFFlat for fast approximate search; switch to HNSW for higher recall at the cost of index build time
-- 100 lists is a reasonable default for ~100K records; increase to sqrt(record_count) for larger datasets
CREATE INDEX IF NOT EXISTS idx_memory_records_embedding 
    ON memory_records 
    USING ivf (embedding vector_cosine_ops)
    WITH (lists = 100);

CREATE INDEX IF NOT EXISTS idx_memory_records_user_id ON memory_records (user_id);
CREATE INDEX IF NOT EXISTS idx_memory_records_category ON memory_records (category);
CREATE INDEX IF NOT EXISTS idx_memory_records_expires ON memory_records (expires_at) WHERE expires_at IS NOT NULL;

-- Conversation summaries table
CREATE TABLE IF NOT EXISTS conversation_summaries (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    conversation_id VARCHAR(100) NOT NULL,
    user_id VARCHAR(100) NOT NULL,
    summary TEXT NOT NULL,
    key_topics TEXT,
    message_count INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_conversation_summaries_conv_id ON conversation_summaries (conversation_id);
CREATE INDEX IF NOT EXISTS idx_conversation_summaries_user_id ON conversation_summaries (user_id);

-- User profiles table
CREATE TABLE IF NOT EXISTS user_profiles (
    user_id VARCHAR(100) PRIMARY KEY,
    preferences TEXT NOT NULL DEFAULT '{}',
    skills TEXT NOT NULL DEFAULT '[]',
    technologies TEXT NOT NULL DEFAULT '[]',
    interests TEXT NOT NULL DEFAULT '[]',
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);