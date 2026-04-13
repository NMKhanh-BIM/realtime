import React, { useState, useCallback, useEffect } from 'react';
import {
  View,
  Text,
  FlatList,
  TouchableOpacity,
  StyleSheet,
  TextInput,
  Modal,
  ActivityIndicator,
  Alert,
  KeyboardAvoidingView,
  Platform,
} from 'react-native';
import { useRouter, Stack } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { Colors } from '../lib/constants';
import { useTopics } from '../hooks/useTopics';
import { isSupabaseConfigured } from '../lib/supabase';
import TopicCard from '../components/TopicCard';

export default function HomeScreen() {
  const router = useRouter();
  const { topics, loading, createTopic, deleteTopic } = useTopics();
  const [modalVisible, setModalVisible] = useState(false);
  const [newTitle, setNewTitle] = useState('');
  const [creating, setCreating] = useState(false);

  useEffect(() => {
    if (!isSupabaseConfigured()) {
      Alert.alert(
        'Chưa cấu hình Supabase',
        'Trong thư mục NMKMobile, mở file .env và thay YOUR_PROJECT cùng YOUR_ANON_KEY bằng Project URL và anon public key (Supabase Dashboard → Settings → API). Sau đó dừng Expo (Ctrl+C) và chạy lại.',
      );
    }
  }, []);

  const handleCreate = useCallback(async () => {
    if (!newTitle.trim()) return;
    setCreating(true);
    const topic = await createTopic(newTitle.trim());
    setCreating(false);
    if (!topic) {
      // #region agent log
      fetch('http://127.0.0.1:7347/ingest/104d9026-5abb-421e-8b06-052b66c01676', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Debug-Session-Id': '5cec10' },
        body: JSON.stringify({
          sessionId: '5cec10',
          location: 'index.tsx:handleCreate',
          message: 'create returned null no navigation',
          data: { hypothesisId: 'H5' },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      Alert.alert(
        'Không tạo được chủ đề',
        isSupabaseConfigured()
          ? 'Kiểm tra kết nối mạng, bảng topics và quyền trong Supabase (RLS).'
          : 'Cấu hình .env chưa hợp lệ — xem hộp thoại Chưa cấu hình Supabase hoặc sửa EXPO_PUBLIC_SUPABASE_* rồi khởi động lại Expo.'
      );
    }
    if (topic) {
      setNewTitle('');
      setModalVisible(false);
      router.push(`/chat/${topic.id}`);
    }
  }, [newTitle, createTopic, router]);

  const handleDelete = useCallback(
    (id: string, title: string) => {
      Alert.alert('Xóa chủ đề', `Bạn có chắc muốn xóa "${title}"?`, [
        { text: 'Hủy', style: 'cancel' },
        {
          text: 'Xóa',
          style: 'destructive',
          onPress: () => deleteTopic(id),
        },
      ]);
    },
    [deleteTopic]
  );

  return (
    <>
      <Stack.Screen
        options={{
          title: 'NMK',
          headerRight: () => (
            <TouchableOpacity
              onPress={() => setModalVisible(true)}
              style={styles.headerBtn}
              hitSlop={8}
            >
              <Ionicons name="add-circle" size={28} color={Colors.primary} />
            </TouchableOpacity>
          ),
        }}
      />

      <View style={styles.container}>
        {loading ? (
          <View style={styles.center}>
            <ActivityIndicator size="large" color={Colors.primary} />
          </View>
        ) : topics.length === 0 ? (
          <View style={styles.center}>
            <Ionicons name="chatbubbles-outline" size={64} color={Colors.textMuted} />
            <Text style={styles.emptyTitle}>Chưa có chủ đề nào</Text>
            <Text style={styles.emptySubtitle}>
              Nhấn + để tạo chủ đề mới và bắt đầu gửi lệnh
            </Text>
            <TouchableOpacity
              style={styles.createBtn}
              onPress={() => setModalVisible(true)}
              activeOpacity={0.8}
            >
              <Ionicons name="add" size={20} color="#fff" />
              <Text style={styles.createBtnText}>Tạo chủ đề mới</Text>
            </TouchableOpacity>
          </View>
        ) : (
          <FlatList
            data={topics}
            keyExtractor={(item) => item.id}
            contentContainerStyle={styles.list}
            renderItem={({ item }) => (
              <TopicCard
                topic={item}
                onPress={() => router.push(`/chat/${item.id}`)}
                onDelete={() => handleDelete(item.id, item.title)}
              />
            )}
          />
        )}
      </View>

      {/* Create Topic Modal */}
      <Modal
        visible={modalVisible}
        transparent
        animationType="fade"
        onRequestClose={() => setModalVisible(false)}
      >
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
          style={styles.modalOverlay}
        >
          <View style={styles.modalContent}>
            <Text style={styles.modalTitle}>Tạo chủ đề mới</Text>
            <TextInput
              style={styles.modalInput}
              value={newTitle}
              onChangeText={setNewTitle}
              placeholder="Nhập tên chủ đề..."
              placeholderTextColor={Colors.textMuted}
              autoFocus
              maxLength={100}
              onSubmitEditing={handleCreate}
            />
            <View style={styles.modalActions}>
              <TouchableOpacity
                style={styles.modalCancelBtn}
                onPress={() => {
                  setNewTitle('');
                  setModalVisible(false);
                }}
              >
                <Text style={styles.modalCancelText}>Hủy</Text>
              </TouchableOpacity>
              <TouchableOpacity
                style={[
                  styles.modalCreateBtn,
                  !newTitle.trim() && styles.modalCreateBtnDisabled,
                ]}
                onPress={handleCreate}
                disabled={!newTitle.trim() || creating}
              >
                {creating ? (
                  <ActivityIndicator size="small" color="#fff" />
                ) : (
                  <Text style={styles.modalCreateText}>Tạo</Text>
                )}
              </TouchableOpacity>
            </View>
          </View>
        </KeyboardAvoidingView>
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: Colors.background,
  },
  center: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 40,
    gap: 12,
  },
  emptyTitle: {
    color: Colors.text,
    fontSize: 20,
    fontWeight: '700',
    marginTop: 8,
  },
  emptySubtitle: {
    color: Colors.textMuted,
    fontSize: 14,
    textAlign: 'center',
    lineHeight: 20,
  },
  createBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: Colors.primary,
    paddingHorizontal: 20,
    paddingVertical: 12,
    borderRadius: 12,
    marginTop: 8,
    gap: 6,
  },
  createBtnText: {
    color: '#fff',
    fontSize: 15,
    fontWeight: '600',
  },
  list: {
    paddingVertical: 12,
    gap: 0,
  },
  headerBtn: {
    padding: 4,
  },
  // Modal
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.7)',
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 24,
  },
  modalContent: {
    width: '100%',
    backgroundColor: Colors.surface,
    borderRadius: 20,
    padding: 24,
    gap: 16,
  },
  modalTitle: {
    color: Colors.text,
    fontSize: 18,
    fontWeight: '700',
    textAlign: 'center',
  },
  modalInput: {
    backgroundColor: Colors.inputBg,
    borderRadius: 12,
    paddingHorizontal: 16,
    paddingVertical: 12,
    color: Colors.text,
    fontSize: 15,
    borderWidth: 1,
    borderColor: Colors.inputBorder,
  },
  modalActions: {
    flexDirection: 'row',
    gap: 12,
  },
  modalCancelBtn: {
    flex: 1,
    paddingVertical: 12,
    borderRadius: 12,
    backgroundColor: Colors.card,
    alignItems: 'center',
  },
  modalCancelText: {
    color: Colors.textSecondary,
    fontSize: 15,
    fontWeight: '600',
  },
  modalCreateBtn: {
    flex: 1,
    paddingVertical: 12,
    borderRadius: 12,
    backgroundColor: Colors.primary,
    alignItems: 'center',
  },
  modalCreateBtnDisabled: {
    opacity: 0.5,
  },
  modalCreateText: {
    color: '#fff',
    fontSize: 15,
    fontWeight: '600',
  },
});
