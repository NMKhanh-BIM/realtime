import React from 'react';
import { View, Text, StyleSheet } from 'react-native';
import { ACTION_COLORS, ActionKeyword } from '../lib/constants';

interface ActionBadgeProps {
  action: string;
}

export default function ActionBadge({ action }: ActionBadgeProps) {
  const color = ACTION_COLORS[action as ActionKeyword] || '#6c6c80';

  return (
    <View style={[styles.badge, { backgroundColor: color + '20', borderColor: color + '60' }]}>
      <View style={[styles.dot, { backgroundColor: color }]} />
      <Text style={[styles.text, { color }]}>{action}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: {
    flexDirection: 'row',
    alignItems: 'center',
    alignSelf: 'flex-start',
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 12,
    borderWidth: 1,
    marginTop: 6,
    gap: 4,
  },
  dot: {
    width: 6,
    height: 6,
    borderRadius: 3,
  },
  text: {
    fontSize: 10,
    fontWeight: '700',
    letterSpacing: 0.5,
  },
});
