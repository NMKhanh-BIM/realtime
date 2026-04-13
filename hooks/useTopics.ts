import { useState, useEffect, useCallback } from 'react';
import { supabase } from '../lib/supabase';
import { Topic } from '../types/database';

export function useTopics() {
  const [topics, setTopics] = useState<Topic[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchTopics = useCallback(async () => {
    try {
      const { data, error } = await supabase
        .from('topics')
        .select('*')
        .order('updated_at', { ascending: false });

      if (error) throw error;
      setTopics(data || []);
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'useTopics.ts:fetchTopics',
          message: 'topics fetch ok',
          data: { hypothesisId: 'H1', count: data?.length ?? 0 },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
    } catch (err) {
      console.error('Error fetching topics:', err);
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'useTopics.ts:fetchTopics',
          message: 'topics fetch failed',
          data: {
            hypothesisId: 'H1',
            errName: err instanceof Error ? err.name : 'unknown',
            errMessage: err instanceof Error ? err.message : String(err),
          },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchTopics();

    // Subscribe to realtime changes - use unique channel name to avoid conflicts
    const channelName = `topics-realtime-${Date.now()}-${Math.random().toString(36).substring(7)}`;
    const channel = supabase
      .channel(channelName)
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'topics' },
        (payload) => {
          if (payload.eventType === 'INSERT') {
            setTopics((prev) => [payload.new as Topic, ...prev]);
          } else if (payload.eventType === 'UPDATE') {
            setTopics((prev) =>
              prev.map((t) =>
                t.id === (payload.new as Topic).id ? (payload.new as Topic) : t
              )
            );
          } else if (payload.eventType === 'DELETE') {
            setTopics((prev) =>
              prev.filter((t) => t.id !== (payload.old as any).id)
            );
          }
        }
      )
      .subscribe();

    return () => {
      channel.unsubscribe();
      supabase.removeChannel(channel);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []); // Run once on mount - fetchTopics is stable

  const createTopic = useCallback(async (title: string) => {
    try {
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'useTopics.ts:createTopic',
          message: 'createTopic before insert',
          data: { hypothesisId: 'H5', titleLen: title.length },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      const { data, error } = await supabase
        .from('topics')
        .insert({ title })
        .select()
        .single();

      if (error) {
        // #region agent log
        fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
          body: JSON.stringify({
            sessionId: '5cec10',
            location: 'useTopics.ts:createTopic',
            message: 'createTopic supabase error',
            data: {
              hypothesisId: 'H2',
              code: error.code,
              message: error.message,
              details: error.details,
              hint: error.hint,
            },
            timestamp: Date.now(),
          }),
        }).catch(() => {});
        // #endregion
        const netHint =
          typeof error.message === 'string' &&
          (error.message.includes('Failed to fetch') || error.message.includes('Network'));
        if (netHint) {
          // #region agent log
          fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
            body: JSON.stringify({
              sessionId: '5cec10',
              location: 'useTopics.ts:createTopic',
              message: 'createTopic network suspected',
              data: { hypothesisId: 'H3' },
              timestamp: Date.now(),
            }),
          }).catch(() => {});
          // #endregion
        }
        if (error.code === 'PGRST116') {
          // #region agent log
          fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
            body: JSON.stringify({
              sessionId: '5cec10',
              location: 'useTopics.ts:createTopic',
              message: 'createTopic single row missing',
              data: { hypothesisId: 'H4' },
              timestamp: Date.now(),
            }),
          }).catch(() => {});
          // #endregion
        }
        throw error;
      }
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'useTopics.ts:createTopic',
          message: 'createTopic success',
          data: { hypothesisId: 'H5', hasId: !!data?.id },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      return data;
    } catch (err) {
      console.error('Error creating topic:', err);
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'useTopics.ts:createTopic',
          message: 'createTopic catch',
          data: {
            hypothesisId: 'H2',
            errName: err instanceof Error ? err.name : 'unknown',
            errMessage: err instanceof Error ? err.message : String(err),
          },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      return null;
    }
  }, []);

  const deleteTopic = useCallback(async (id: string) => {
    try {
      // Optimistically remove from UI
      setTopics((prev) => prev.filter((t) => t.id !== id));

      // Delete all messages in the topic first
      await supabase.from('messages').delete().eq('topic_id', id);
      
      // Then delete the topic
      const { error } = await supabase.from('topics').delete().eq('id', id);
      
      if (error) {
        // Rollback on error
        fetchTopics();
        throw error;
      }

      return true;
    } catch (err) {
      console.error('Error deleting topic:', err);
      return false;
    }
  }, [fetchTopics]);

  const updateTopicTimestamp = useCallback(async (id: string) => {
    try {
      await supabase
        .from('topics')
        .update({ updated_at: new Date().toISOString() })
        .eq('id', id);
    } catch (err) {
      console.error('Error updating topic timestamp:', err);
    }
  }, []);

  return { topics, loading, createTopic, deleteTopic, updateTopicTimestamp, refetch: fetchTopics };
}
