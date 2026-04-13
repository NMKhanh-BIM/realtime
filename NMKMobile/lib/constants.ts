// Action keywords that can be detected in messages
export const ACTION_KEYWORDS = [
  'SELECT',
  'CREATE',
  'DELETE',
  'UPDATE',
  'FIND',
  'EXPORT',
  'COPY',
  'MOVE',
  'INSERT',
  'FILTER',
] as const;

export type ActionKeyword = (typeof ACTION_KEYWORDS)[number];

// Color mapping for each action keyword
export const ACTION_COLORS: Record<ActionKeyword, string> = {
  SELECT: '#3b82f6',   // blue
  CREATE: '#22c55e',   // green
  DELETE: '#ef4444',   // red
  UPDATE: '#f59e0b',   // amber
  FIND: '#8b5cf6',     // violet
  EXPORT: '#06b6d4',   // cyan
  COPY: '#6366f1',     // indigo
  MOVE: '#ec4899',     // pink
  INSERT: '#10b981',   // emerald
  FILTER: '#f97316',   // orange
};

// Detect action keyword from message content
export function detectAction(content: string): ActionKeyword | null {
  const upper = content.toUpperCase();
  for (const keyword of ACTION_KEYWORDS) {
    if (upper.includes(keyword)) {
      return keyword;
    }
  }
  return null;
}

// Tất cả loại đối tượng mà NMK Revit executor nhận diện được
const REVIT_ELEMENT_WORD =
  /(cot|cột|column|tuong|tường|wall|san|sàn|floor|slab|dam|dầm|beam|mong|móng|foundation|footing|cua|cửa|door|window|mai|mái|roof|tran|trần|ceiling|stair|railing|ong|ống|pipe|duct|gio|gió|conduit|tray|den|đèn|light|lighting|furniture|model|parking|site|road|duong|đường|plumbing|electrical|fixture)/i;

// Mở rộng actions — bất kỳ action nào kèm từ khóa element đều được xếp vào hàng đợi Revit
const REVIT_ACTIONS = new Set<ActionKeyword>([
  'SELECT', 'CREATE', 'DELETE', 'UPDATE', 'FIND', 'MOVE', 'COPY', 'EXPORT',
]);

/** Tin nhắn đưa vào hàng đợi Revit (messages.revit_status = pending). */
export function shouldQueueRevitColumnCommand(
  action: ActionKeyword | null,
  content: string
): boolean {
  if (!action || !REVIT_ACTIONS.has(action)) return false;
  return REVIT_ELEMENT_WORD.test(content);
}

// App theme colors
export const Colors = {
  background: '#0d0d0d',
  surface: '#1a1a2e',
  surfaceLight: '#16213e',
  card: '#1e1e3a',
  cardHover: '#2a2a4a',
  primary: '#6c5ce7',
  primaryLight: '#a29bfe',
  accent: '#00cec9',
  text: '#ffffff',
  textSecondary: '#a0a0b8',
  textMuted: '#6c6c80',
  userBubble: '#6c5ce7',
  systemBubble: '#2d2d44',
  inputBg: '#1e1e3a',
  inputBorder: '#3a3a5c',
  danger: '#ef4444',
  dangerBg: '#2d1515',
  success: '#22c55e',
  separator: '#2a2a3c',
};
