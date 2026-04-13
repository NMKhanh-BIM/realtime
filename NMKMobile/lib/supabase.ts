import { createClient } from '@supabase/supabase-js';
import 'react-native-url-polyfill/auto';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { Platform } from 'react-native';
import { Database } from '../types/database';

const supabaseUrl = process.env.EXPO_PUBLIC_SUPABASE_URL || 'https://placeholder.supabase.co';
const supabaseAnonKey = process.env.EXPO_PUBLIC_SUPABASE_ANON_KEY || 'placeholder-key';

// #region agent log
const _usingPlaceholderUrl = supabaseUrl.includes('placeholder');
const _usingPlaceholderKey = supabaseAnonKey === 'placeholder-key';
fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
  body: JSON.stringify({
    sessionId: '5cec10',
    location: 'supabase.ts:init',
    message: 'supabase env snapshot',
    data: {
      hypothesisId: 'H1',
      usingPlaceholderUrl: _usingPlaceholderUrl,
      usingPlaceholderKey: _usingPlaceholderKey,
      urlLength: supabaseUrl.length,
    },
    timestamp: Date.now(),
  }),
}).catch(() => {});
// #endregion

/** Repo .env template uses YOUR_* — must be replaced with Dashboard → Settings → API values. */
export function isSupabaseConfigured(): boolean {
  const urlBad =
    supabaseUrl.includes('YOUR_PROJECT') || supabaseUrl.includes('placeholder.supabase.co');
  const keyBad =
    supabaseAnonKey === 'YOUR_ANON_KEY' || supabaseAnonKey === 'placeholder-key';
  if (urlBad || keyBad) return false;
  return Boolean(supabaseUrl.startsWith('https://') && supabaseAnonKey.length > 20);
}

// #region agent log
fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
  body: JSON.stringify({
    sessionId: '5cec10',
    location: 'supabase.ts:isSupabaseConfigured',
    message: 'template env check',
    data: {
      hypothesisId: 'H1',
      runId: 'post-fix',
      configured: isSupabaseConfigured(),
      urlHasYourProject: supabaseUrl.includes('YOUR_PROJECT'),
      keyIsYourAnon: supabaseAnonKey === 'YOUR_ANON_KEY',
    },
    timestamp: Date.now(),
  }),
}).catch(() => {});
// #endregion

// Use AsyncStorage for native, localStorage for web
const storage =
  Platform.OS === 'web'
    ? {
        getItem: (key: string) => {
          try {
            return Promise.resolve(
              typeof window !== 'undefined' ? window.localStorage.getItem(key) : null
            );
          } catch {
            return Promise.resolve(null);
          }
        },
        setItem: (key: string, value: string) => {
          try {
            if (typeof window !== 'undefined') window.localStorage.setItem(key, value);
          } catch {}
          return Promise.resolve();
        },
        removeItem: (key: string) => {
          try {
            if (typeof window !== 'undefined') window.localStorage.removeItem(key);
          } catch {}
          return Promise.resolve();
        },
      }
    : AsyncStorage;

export const supabase = createClient<Database>(supabaseUrl, supabaseAnonKey, {
  auth: {
    storage,
    autoRefreshToken: true,
    persistSession: true,
    detectSessionInUrl: false,
  },
});
