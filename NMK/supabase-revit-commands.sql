-- Đã bỏ bảng revit_commands. Revit đọc bảng public.messages (cột revit_status).
-- Chạy một lần nếu DB cũ chưa có cột:

ALTER TABLE public.messages ADD COLUMN IF NOT EXISTS revit_status TEXT;

CREATE INDEX IF NOT EXISTS idx_messages_revit_pending ON public.messages(revit_status) WHERE revit_status = 'pending';

-- Giá trị thường dùng: pending | completed | cancelled | failed (NULL = tin thường).
