-- =============================================
-- NMK Mobile - Supabase Database Setup
-- Chạy script này trong Supabase SQL Editor
-- (Dashboard → SQL Editor → New Query)
-- =============================================

-- 1. Tạo bảng topics
CREATE TABLE IF NOT EXISTS public.topics (
  id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
  title TEXT NOT NULL,
  created_at TIMESTAMPTZ DEFAULT now() NOT NULL,
  updated_at TIMESTAMPTZ DEFAULT now() NOT NULL
);

-- 2. Tạo bảng messages
CREATE TABLE IF NOT EXISTS public.messages (
  id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
  topic_id UUID NOT NULL REFERENCES public.topics(id) ON DELETE CASCADE,
  content TEXT NOT NULL,
  action TEXT,
  role TEXT NOT NULL DEFAULT 'user' CHECK (role IN ('user', 'system')),
  revit_status TEXT,
  created_at TIMESTAMPTZ DEFAULT now() NOT NULL
);

-- 3. Tạo index cho messages theo topic_id (tăng tốc query)
CREATE INDEX IF NOT EXISTS idx_messages_topic_id ON public.messages(topic_id);
CREATE INDEX IF NOT EXISTS idx_messages_created_at ON public.messages(created_at);
CREATE INDEX IF NOT EXISTS idx_messages_revit_pending ON public.messages(revit_status) WHERE revit_status = 'pending';
CREATE INDEX IF NOT EXISTS idx_topics_updated_at ON public.topics(updated_at DESC);

-- 4. Tắt RLS tạm thời cho debug (BẬT LẠI khi deploy production!)
ALTER TABLE public.topics DISABLE ROW LEVEL SECURITY;
ALTER TABLE public.messages DISABLE ROW LEVEL SECURITY;

-- 5. Bật Realtime cho cả 2 bảng
-- (Cũng cần bật trong Dashboard: Database → Replication → chọn topics + messages)
ALTER PUBLICATION supabase_realtime ADD TABLE public.topics;
ALTER PUBLICATION supabase_realtime ADD TABLE public.messages;

-- 6. Tạo function tự động cập nhật updated_at cho topics
CREATE OR REPLACE FUNCTION public.update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at = now();
  RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- 7. Tạo trigger tự động updated_at
DROP TRIGGER IF EXISTS set_topics_updated_at ON public.topics;
CREATE TRIGGER set_topics_updated_at
  BEFORE UPDATE ON public.topics
  FOR EACH ROW
  EXECUTE FUNCTION public.update_updated_at_column();

-- =============================================
-- DONE! Bây giờ bạn có thể chạy app.
-- Đừng quên:
-- 1. Copy Supabase URL + Anon Key vào file .env
-- 2. Bật Realtime trong Dashboard
-- =============================================
