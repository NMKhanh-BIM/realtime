import React from 'react';
import { View, Text, StyleSheet, TouchableOpacity, Alert, Platform } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { Message } from '../types/database';
import { Colors } from '../lib/constants';
import ActionBadge from './ActionBadge';

interface ChatBubbleProps {
  message: Message;
  onDelete?: (messageId: string) => void;
}

export default function ChatBubble({ message, onDelete }: ChatBubbleProps) {
  const isUser = message.role === 'user';

  const handleDelete = () => {
    if (Platform.OS === 'web') {
      // Alert.alert with custom buttons is unreliable on web — use window.confirm directly
      if (window.confirm('Bạn có chắc muốn xóa tin nhắn này?')) {
        onDelete?.(message.id);
      }
      return;
    }
    Alert.alert(
      'Xóa tin nhắn',
      'Bạn có chắc muốn xóa tin nhắn này?',
      [
        { text: 'Hủy', style: 'cancel' },
        {
          text: 'Xóa',
          style: 'destructive',
          onPress: () => onDelete?.(message.id),
        },
      ]
    );
  };

  // Render status badge for Revit execution status
  const renderRevitStatus = () => {
    if (!message.revit_status) return null;

    let statusText = '';
    let statusColor = Colors.textMuted;

    switch (message.revit_status) {
      case 'pending':
        statusText = '⏳ Đang chờ Revit...';
        statusColor = '#FFA500';
        break;
      case 'completed':
        statusText = '✓ Đã hoàn thành';
        statusColor = '#4CAF50';
        break;
      case 'failed':
        statusText = '✗ Thất bại';
        statusColor = '#F44336';
        break;
      case 'cancelled':
        statusText = '⊗ Đã hủy';
        statusColor = '#9E9E9E';
        break;
      default:
        return null;
    }

    return (
      <View style={styles.statusBadge}>
        <Text style={[styles.statusText, { color: statusColor }]}>{statusText}</Text>
      </View>
    );
  };

  return (
    <View style={[styles.wrapper, isUser ? styles.wrapperUser : styles.wrapperSystem]}>
      <View style={[styles.bubble, isUser ? styles.bubbleUser : styles.bubbleSystem]}>
        <View style={styles.bubbleHeader}>
          <View style={{ flex: 1 }}>
            <Text style={[styles.content, isUser ? styles.contentUser : styles.contentSystem]}>
              {message.content}
            </Text>
          </View>
          {onDelete && (
            <TouchableOpacity
              onPress={handleDelete}
              hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
              style={styles.deleteBtn}
            >
              <Ionicons 
                name="trash-outline" 
                size={16} 
                color={isUser ? '#ffffff80' : Colors.textMuted} 
              />
            </TouchableOpacity>
          )}
        </View>
        {message.action && <ActionBadge action={message.action} />}
        {renderRevitStatus()}
        <Text style={styles.time}>
          {new Date(message.created_at).toLocaleTimeString([], {
            hour: '2-digit',
            minute: '2-digit',
          })}
        </Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: {
    paddingHorizontal: 16,
    marginVertical: 4,
  },
  wrapperUser: {
    alignItems: 'flex-end',
  },
  wrapperSystem: {
    alignItems: 'flex-start',
  },
  bubble: {
    maxWidth: '82%',
    paddingHorizontal: 14,
    paddingVertical: 10,
    borderRadius: 18,
  },
  bubbleHeader: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 8,
  },
  deleteBtn: {
    paddingTop: 2,
  },
  bubbleUser: {
    backgroundColor: Colors.userBubble,
    borderBottomRightRadius: 4,
  },
  bubbleSystem: {
    backgroundColor: Colors.systemBubble,
    borderBottomLeftRadius: 4,
  },
  content: {
    fontSize: 15,
    lineHeight: 21,
  },
  contentUser: {
    color: '#ffffff',
  },
  contentSystem: {
    color: Colors.text,
  },
  time: {
    fontSize: 10,
    color: Colors.textMuted,
    marginTop: 4,
    alignSelf: 'flex-end',
  },
  statusBadge: {
    marginTop: 6,
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 8,
    backgroundColor: 'rgba(0, 0, 0, 0.05)',
  },
  statusText: {
    fontSize: 11,
    fontWeight: '600',
  },
});
