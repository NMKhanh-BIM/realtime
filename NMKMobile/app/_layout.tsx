import React from 'react';
import { Drawer } from 'expo-router/drawer';
import { StatusBar } from 'expo-status-bar';
import { Colors } from '../lib/constants';
import CustomDrawer from '../components/CustomDrawer';
import { GestureHandlerRootView } from 'react-native-gesture-handler';

export default function RootLayout() {
  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      <StatusBar style="light" />
      <Drawer
        drawerContent={(props) => <CustomDrawer {...props} />}
        screenOptions={{
          headerStyle: {
            backgroundColor: Colors.surface,
          },
          headerTintColor: Colors.text,
          headerTitleStyle: {
            fontWeight: '700',
          },
          drawerStyle: {
            backgroundColor: Colors.surface,
            width: 280,
          },
          sceneContainerStyle: {
            backgroundColor: Colors.background,
          },
          headerShown: true,
        }}
      >
        <Drawer.Screen
          name="index"
          options={{
            title: 'NMK',
            drawerLabel: 'Trang chủ',
          }}
        />
        <Drawer.Screen
          name="chat/[topicId]"
          options={{
            headerShown: true,
            drawerItemStyle: { display: 'none' },
          }}
        />
      </Drawer>
    </GestureHandlerRootView>
  );
}
