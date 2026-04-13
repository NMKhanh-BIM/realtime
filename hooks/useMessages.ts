import { useState, useEffect, useCallback, useRef } from 'react';
import { supabase } from '../lib/supabase';
import { Message } from '../types/database';
import { detectAction, shouldQueueRevitColumnCommand } from '../lib/constants';

export function useMessages(topicId: string) {
  const [messages, setMessages] = useState<Message[]>([]);
  const [loading, setLoading] = useState(true);
  const channelRef = useRef<ReturnType<typeof supabase.channel> | null>(null);

  const fetchMessages = useCallback(async () => {
    if (!topicId) return;
    try {
      const { data, error } = await supabase
        .from('messages')
        .select('*')
        .eq('topic_id', topicId)
        .order('created_at', { ascending: true });

      if (error) throw error;
      setMessages(data || []);
    } catch (err) {
      console.error('Error fetching messages:', err);
    } finally {
      setLoading(false);
    }
  }, [topicId]);

  useEffect(() => {
    if (!topicId) return;

    fetchMessages();

    // Subscribe to realtime changes - use unique channel name
    const channelName = `messages-${topicId}-${Date.now()}-${Math.random().toString(36).substring(7)}`;
    const channel = supabase
      .channel(channelName)
      .on(
        'postgres_changes',
        {
          event: 'INSERT',
          schema: 'public',
          table: 'messages',
          filter: `topic_id=eq.${topicId}`,
        },
        (payload) => {
          const newMessage = payload.new as Message;
          setMessages((prev) => {
            // Avoid duplicates
            if (prev.some((m) => m.id === newMessage.id)) return prev;
            return [...prev, newMessage];
          });
        }
      )
      .on(
        'postgres_changes',
        {
          event: 'UPDATE',
          schema: 'public',
          table: 'messages',
          filter: `topic_id=eq.${topicId}`,
        },
        (payload) => {
          const updatedMessage = payload.new as Message;
          setMessages((prev) =>
            prev.map((m) => (m.id === updatedMessage.id ? updatedMessage : m))
          );
        }
      )
      .on(
        'postgres_changes',
        {
          event: 'DELETE',
          schema: 'public',
          table: 'messages',
          filter: `topic_id=eq.${topicId}`,
        },
        (payload) => {
          setMessages((prev) =>
            prev.filter((m) => m.id !== (payload.old as any).id)
          );
        }
      )
      .subscribe();

    channelRef.current = channel;

    return () => {
      if (channelRef.current) {
        channelRef.current.unsubscribe();
        supabase.removeChannel(channelRef.current);
        channelRef.current = null;
      }
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [topicId]); // Only re-subscribe when topicId changes

  const sendMessage = useCallback(
    async (content: string, role: 'user' | 'system' = 'user') => {
      if (!topicId || !content.trim()) return null;

      const action = detectAction(content);
      const trimmed = content.trim();

      try {
        const insert: {
          topic_id: string;
          content: string;
          action: ReturnType<typeof detectAction>;
          role: 'user' | 'system';
          revit_status?: string;
        } = {
          topic_id: topicId,
          content: trimmed,
          action,
          role,
        };
        // Chỉ đặt revit_status cho user messages — system auto-reply không bao giờ chạy Revit
        if (role === 'user' && shouldQueueRevitColumnCommand(action, trimmed)) {
          insert.revit_status = 'pending';
        }

        const { data, error } = await supabase
          .from('messages')
          .insert(insert)
          .select()
          .single();

        if (error) throw error;

        // Immediately add to local state for instant UI update
        if (data) {
          setMessages((prev) => {
            // Avoid duplicates
            if (prev.some((m) => m.id === data.id)) return prev;
            return [...prev, data];
          });
        }

        // Update topic timestamp
        await supabase
          .from('topics')
          .update({ updated_at: new Date().toISOString() })
          .eq('id', topicId);

        return data;
      } catch (err) {
        console.error('Error sending message:', err);
        return null;
      }
    },
    [topicId]
  );

  const deleteMessage = useCallback(
    async (messageId: string) => {
      if (!topicId) return false;

      try {
        // Optimistically remove from UI immediately
        setMessages((prev) => prev.filter((m) => m.id !== messageId));

        // Delete the message from database
        const { error } = await supabase
          .from('messages')
          .delete()
          .eq('id', messageId);

        if (error) {
          // Rollback on error - refetch messages
          fetchMessages();
          throw error;
        }

        // Update topic timestamp
        await supabase
          .from('topics')
          .update({ updated_at: new Date().toISOString() })
          .eq('id', topicId);

        return true;
      } catch (err) {
        console.error('Error deleting message:', err);
        return false;
      }
    },
    [topicId, fetchMessages]
  );

  return { messages, loading, sendMessage, deleteMessage, refetch: fetchMessages };
}
