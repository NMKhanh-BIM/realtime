import React, { useRef, useEffect, useCallback } from 'react';
import {
  View,
  FlatList,
  StyleSheet,
  ActivityIndicator,
  Text,
  KeyboardAvoidingView,
  Platform,
  Alert,
  TouchableOpacity,
} from 'react-native';
import { useLocalSearchParams, Stack } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { Colors, detectAction } from '../../lib/constants';
import { useMessages } from '../../hooks/useMessages';
import { useTopics } from '../../hooks/useTopics';
import ChatBubble from '../../components/ChatBubble';
import ChatInput from '../../components/ChatInput';

export default function ChatScreen() {
  const { topicId } = useLocalSearchParams<{ topicId: string }>();
  const { messages, loading, sendMessage, deleteMessage } = useMessages(topicId!);
  const { topics } = useTopics();
  const flatListRef = useRef<FlatList>(null);

  const currentTopic = topics.find(t => t.id === topicId);

  // Auto-scroll to bottom when new messages arrive
  useEffect(() => {
    if (messages.length > 0) {
      setTimeout(() => {
        flatListRef.current?.scrollToEnd({ animated: true });
      }, 100);
    }
  }, [messages.length]);

  const handleSend = useCallback(
    async (text: string) => {
      await sendMessage(text, 'user');
      // Auto-reply để tạo cảm giác tương tác (role=system → Revit không thực thi)
      const action = detectAction(text);
      const reply = action
        ? `✅ Đã nhận lệnh ${action} — đang chuyển tới Revit...`
        : `💬 Đã ghi nhận yêu cầu.`;
      await sendMessage(reply, 'system');
    },
    [sendMessage]
  );

  const handleDeleteMessage = useCallback(
    async (messageId: string) => {
      const success = await deleteMessage(messageId);
      if (!success) {
        Alert.alert('Lỗi', 'Không thể xóa tin nhắn');
      }
    },
    [deleteMessage]
  );

  return (
    <>
      <Stack.Screen
        options={{
          title: currentTopic?.title || 'Chat',
          headerBackTitle: 'Quay lại',
        }}
      />
      <KeyboardAvoidingView
        style={styles.container}
        behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
        keyboardVerticalOffset={100}
      >
        {loading ? (
          <View style={styles.center}>
          <ActivityIndicator size="large" color={Colors.primary} />
          </View>
        ) : messages.length === 0 ? (
          <View style={styles.center}>
            <View style={styles.emptyIcon}>
              <Ionicons name="terminal-outline" size={48} color={Colors.primary} />
            </View>
            <Text style={styles.emptyTitle}>Bắt đầu gửi lệnh</Text>
            <Text style={styles.emptySubtitle}>
              Gõ hoặc nói lệnh với các từ khóa:{'\n'}
              <Text style={styles.keyword}>SELECT</Text> •{' '}
              <Text style={styles.keyword}>CREATE</Text> •{' '}
              <Text style={styles.keyword}>DELETE</Text> •{' '}
              <Text style={styles.keyword}>UPDATE</Text>
              {'\n'}
              <Text style={styles.keyword}>FIND</Text> •{' '}
              <Text style={styles.keyword}>EXPORT</Text> •{' '}
              <Text style={styles.keyword}>COPY</Text> •{' '}
              <Text style={styles.keyword}>MOVE</Text>
            </Text>
          </View>
        ) : (
          <FlatList
            ref={flatListRef}
            data={messages}
            keyExtractor={(item) => item.id}
            contentContainerStyle={styles.list}
            renderItem={({ item }) => (
              <ChatBubble message={item} onDelete={handleDeleteMessage} />
            )}
            onContentSizeChange={() => {
              flatListRef.current?.scrollToEnd({ animated: true });
            }}
          />
        )}

        <ChatInput onSend={handleSend} />
      </KeyboardAvoidingView>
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
  emptyIcon: {
    width: 80,
    height: 80,
    borderRadius: 24,
    backgroundColor: Colors.primary + '15',
    justifyContent: 'center',
    alignItems: 'center',
  },
  emptyTitle: {
    color: Colors.text,
    fontSize: 20,
    fontWeight: '700',
  },
  emptySubtitle: {
    color: Colors.textMuted,
    fontSize: 13,
    textAlign: 'center',
    lineHeight: 22,
  },
  keyword: {
    color: Colors.primaryLight,
    fontWeight: '700',
    fontSize: 13,
  },
  list: {
    paddingVertical: 12,
  },
});
