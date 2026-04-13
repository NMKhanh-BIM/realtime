import React, { useState } from 'react';
import {
  View,
  Text,
  StyleSheet,
  TouchableOpacity,
  FlatList,
  TextInput,
  Modal,
  ActivityIndicator,
  Alert,
  Platform,
} from 'react-native';
import { DrawerContentScrollView } from '@react-navigation/drawer';
import { Ionicons } from '@expo/vector-icons';
import { useRouter } from 'expo-router';
import { Colors } from '../lib/constants';
import { useTopics } from '../hooks/useTopics';
import { isSupabaseConfigured } from '../lib/supabase';

export default function CustomDrawer(props: any) {
  const router = useRouter();
  const { topics, loading, createTopic, deleteTopic } = useTopics();
  const [modalVisible, setModalVisible] = useState(false);
  const [newTitle, setNewTitle] = useState('');
  const [creating, setCreating] = useState(false);

  const handleCreateTopic = async () => {
    if (!newTitle.trim()) return;
    setCreating(true);
    const topic = await createTopic(newTitle.trim());
    setCreating(false);
    
    if (!topic) {
      Alert.alert(
        'Không tạo được chủ đề',
        isSupabaseConfigured()
          ? 'Kiểm tra kết nối mạng, bảng topics và quyền trong Supabase (RLS).'
          : 'Cấu hình .env chưa hợp lệ.'
      );
      return;
    }
    
    setNewTitle('');
    setModalVisible(false);
    props.navigation.closeDrawer();
    router.push(`/chat/${topic.id}`);
  };

  const handleTopicPress = (topicId: string) => {
    props.navigation.closeDrawer();
    router.push(`/chat/${topicId}`);
  };

  const handleDeleteTopic = (id: string, title: string) => {
    if (Platform.OS === 'web') {
      if (window.confirm(`Bạn có chắc muốn xóa "${title}"?`)) {
        deleteTopic(id);
      }
      return;
    }
    Alert.alert('Xóa chủ đề', `Bạn có chắc muốn xóa "${title}"?`, [
      { text: 'Hủy', style: 'cancel' },
      {
        text: 'Xóa',
        style: 'destructive',
        onPress: () => deleteTopic(id),
      },
    ]);
  };

  return (
    <>
      <DrawerContentScrollView
        {...props}
        style={styles.drawer}
        contentContainerStyle={styles.drawerContent}
      >
        {/* Header */}
        <View style={styles.header}>
          <View style={styles.headerTop}>
            <Text style={styles.headerTitle}>NMK Mobile</Text>
            <TouchableOpacity
              onPress={() => setModalVisible(true)}
              hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
            >
              <Ionicons name="add-circle" size={28} color={Colors.primary} />
            </TouchableOpacity>
          </View>
          <Text style={styles.headerSubtitle}>Revit Remote Commands</Text>
        </View>

        {/* Topics List */}
        <View style={styles.section}>
          <View style={styles.sectionHeader}>
            <Ionicons name="chatbubbles" size={18} color={Colors.textMuted} />
            <Text style={styles.sectionTitle}>Chủ đề gần đây</Text>
          </View>

          {loading ? (
            <View style={styles.loadingContainer}>
              <ActivityIndicator size="small" color={Colors.primary} />
            </View>
          ) : topics.length === 0 ? (
            <View style={styles.emptyContainer}>
              <Text style={styles.emptyText}>Chưa có chủ đề nào</Text>
              <Text style={styles.emptySubtext}>Nhấn + để tạo mới</Text>
            </View>
          ) : (
            <FlatList
              data={topics}
              keyExtractor={(item) => item.id}
              scrollEnabled={false}
              renderItem={({ item }) => (
                <View style={styles.topicItemContainer}>
                  <TouchableOpacity
                    style={styles.topicItem}
                    onPress={() => handleTopicPress(item.id)}
                  >
                    <Ionicons
                      name="chatbubble-ellipses-outline"
                      size={18}
                      color={Colors.textSecondary}
                    />
                    <Text style={styles.topicText} numberOfLines={1}>
                      {item.title}
                    </Text>
                  </TouchableOpacity>
                  <TouchableOpacity
                    style={styles.deleteBtn}
                    onPress={() => handleDeleteTopic(item.id, item.title)}
                    hitSlop={{ top: 5, bottom: 5, left: 5, right: 5 }}
                  >
                    <Ionicons name="trash-outline" size={16} color={Colors.danger} />
                  </TouchableOpacity>
                </View>
              )}
            />
          )}
        </View>

        {/* Navigation Items */}
        <View style={styles.section}>
          <View style={styles.sectionHeader}>
            <Ionicons name="menu" size={18} color={Colors.textMuted} />
            <Text style={styles.sectionTitle}>Menu</Text>
          </View>

          <TouchableOpacity
            style={styles.menuItem}
            onPress={() => {
              props.navigation.closeDrawer();
              router.push('/');
            }}
          >
            <Ionicons name="home-outline" size={20} color={Colors.textSecondary} />
            <Text style={styles.menuText}>Trang chủ</Text>
          </TouchableOpacity>

          <TouchableOpacity style={styles.menuItem}>
            <Ionicons name="settings-outline" size={20} color={Colors.textSecondary} />
            <Text style={styles.menuText}>Cài đặt</Text>
          </TouchableOpacity>

          <TouchableOpacity style={styles.menuItem}>
            <Ionicons name="information-circle-outline" size={20} color={Colors.textSecondary} />
            <Text style={styles.menuText}>Giới thiệu</Text>
          </TouchableOpacity>
        </View>
      </DrawerContentScrollView>

      {/* Create Topic Modal */}
      <Modal
        visible={modalVisible}
        transparent
        animationType="fade"
        onRequestClose={() => setModalVisible(false)}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <View style={styles.modalHeader}>
              <Text style={styles.modalTitle}>Tạo chủ đề mới</Text>
              <TouchableOpacity onPress={() => setModalVisible(false)}>
                <Ionicons name="close" size={24} color={Colors.text} />
              </TouchableOpacity>
            </View>

            <TextInput
              style={styles.modalInput}
              value={newTitle}
              onChangeText={setNewTitle}
              placeholder="Nhập tên chủ đề..."
              placeholderTextColor={Colors.textMuted}
              autoFocus
              onSubmitEditing={handleCreateTopic}
            />

            <TouchableOpacity
              style={[styles.modalBtn, !newTitle.trim() && styles.modalBtnDisabled]}
              onPress={handleCreateTopic}
              disabled={!newTitle.trim() || creating}
            >
              {creating ? (
                <ActivityIndicator size="small" color="#fff" />
              ) : (
                <Text style={styles.modalBtnText}>Tạo</Text>
              )}
            </TouchableOpacity>
          </View>
        </View>
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  drawer: {
    backgroundColor: Colors.surface,
  },
  drawerContent: {
    paddingTop: 0,
  },
  header: {
    padding: 20,
    paddingTop: 60,
    backgroundColor: Colors.background,
    borderBottomWidth: 1,
    borderBottomColor: Colors.separator,
  },
  headerTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 4,
  },
  headerTitle: {
    fontSize: 24,
    fontWeight: '700',
    color: Colors.text,
  },
  headerSubtitle: {
    fontSize: 13,
    color: Colors.textMuted,
    marginTop: 2,
  },
  section: {
    paddingVertical: 16,
    borderBottomWidth: 1,
    borderBottomColor: Colors.separator,
  },
  sectionHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 20,
    marginBottom: 12,
    gap: 8,
  },
  sectionTitle: {
    fontSize: 13,
    fontWeight: '600',
    color: Colors.textMuted,
    textTransform: 'uppercase',
    letterSpacing: 0.5,
  },
  loadingContainer: {
    padding: 20,
    alignItems: 'center',
  },
  emptyContainer: {
    padding: 20,
    alignItems: 'center',
  },
  emptyText: {
    fontSize: 14,
    color: Colors.textMuted,
    marginBottom: 4,
  },
  emptySubtext: {
    fontSize: 12,
    color: Colors.textMuted,
  },
  topicItemContainer: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 16,
    paddingVertical: 2,
  },
  topicItem: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    paddingVertical: 10,
    paddingHorizontal: 12,
    borderRadius: 8,
    gap: 12,
  },
  topicText: {
    flex: 1,
    fontSize: 14,
    color: Colors.text,
  },
  deleteBtn: {
    padding: 8,
  },
  menuItem: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 20,
    paddingVertical: 12,
    gap: 12,
  },
  menuText: {
    fontSize: 15,
    color: Colors.text,
  },
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.5)',
    justifyContent: 'center',
    alignItems: 'center',
    padding: 20,
  },
  modalContent: {
    backgroundColor: Colors.surface,
    borderRadius: 16,
    padding: 20,
    width: '100%',
    maxWidth: 400,
  },
  modalHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 16,
  },
  modalTitle: {
    fontSize: 18,
    fontWeight: '600',
    color: Colors.text,
  },
  modalInput: {
    backgroundColor: Colors.inputBg,
    borderRadius: 8,
    paddingHorizontal: 16,
    paddingVertical: 12,
    fontSize: 15,
    color: Colors.text,
    borderWidth: 1,
    borderColor: Colors.inputBorder,
    marginBottom: 16,
  },
  modalBtn: {
    backgroundColor: Colors.primary,
    borderRadius: 8,
    paddingVertical: 12,
    alignItems: 'center',
  },
  modalBtnDisabled: {
    opacity: 0.5,
  },
  modalBtnText: {
    color: '#fff',
    fontSize: 16,
    fontWeight: '600',
  },
});
