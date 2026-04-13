export type Topic = {
  id: string;
  title: string;
  created_at: string;
  updated_at: string;
};

export type Message = {
  id: string;
  topic_id: string;
  content: string;
  action: string | null;
  role: 'user' | 'system';
  created_at: string;
  /** Hàng đợi Revit: pending | completed | cancelled | failed */
  revit_status: string | null;
};

/** Kiểu cho createClient<Database> (@supabase/supabase-js v2). */
export type Database = {
  public: {
    Tables: {
      topics: {
        Row: Topic;
        Insert: {
          id?: string;
          title: string;
          created_at?: string;
          updated_at?: string;
        };
        Update: Partial<{ title: string; updated_at: string }>;
        Relationships: [];
      };
      messages: {
        Row: Message;
        Insert: {
          id?: string;
          topic_id: string;
          content: string;
          action?: string | null;
          role?: 'user' | 'system';
          revit_status?: string | null;
          created_at?: string;
        };
        Update: Partial<{
          content: string;
          action: string | null;
          role: 'user' | 'system';
          revit_status: string | null;
        }>;
        Relationships: [
          {
            foreignKeyName: 'messages_topic_id_fkey';
            columns: ['topic_id'];
            isOneToOne: false;
            referencedRelation: 'topics';
            referencedColumns: ['id'];
          },
        ];
      };
    };
    Views: {
      [_ in never]: never;
    };
    Functions: {
      [_ in never]: never;
    };
    Enums: {
      [_ in never]: never;
    };
    CompositeTypes: {
      [_ in never]: never;
    };
  };
};
