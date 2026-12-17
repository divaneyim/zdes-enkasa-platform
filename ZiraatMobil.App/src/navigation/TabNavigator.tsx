/**
 * Enkasa Mobil Alt Sekme Navigasyonu (Bottom Tab Bar)
 * - 4 Temel Sekme: [Ana Sayfa] - [FAST] - [Kartlarım] - [Menü]
 * - Enkasa Kurumsal Kırmızısı Vurgusu (#E30A17)
 * - Safe Area Bottom Inset uyumu ve 44px dokunma alanları
 */

import React from 'react';
import { StyleSheet, View, Text, Platform } from 'react-native';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Ionicons } from '@expo/vector-icons';
import { MainTabParamList } from '../types/navigation';
import { ZiraatColors, ZiraatShadows } from '../constants/ZiraatTheme';

import { HomeScreen } from '../screens/HomeScreen';
import { FastTransferScreen } from '../screens/FastTransferScreen';
import { CardsScreen } from '../screens/CardsScreen';
import { MenuScreen } from '../screens/MenuScreen';

const Tab = createBottomTabNavigator<MainTabParamList>();

export const TabNavigator: React.FC = () => {
  const insets = useSafeAreaInsets();

  return (
    <Tab.Navigator
      initialRouteName="HomeTab"
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: ZiraatColors.primary,
        tabBarInactiveTintColor: ZiraatColors.textMuted,
        tabBarStyle: {
          backgroundColor: '#FFFFFF',
          borderTopColor: '#E5E5EA',
          borderTopWidth: 1,
          height: Platform.OS === 'ios' ? 60 + insets.bottom : 64,
          paddingBottom: Math.max(insets.bottom, 8),
          paddingTop: 8,
          ...ZiraatShadows.cardHover,
        },
        tabBarLabelStyle: {
          fontSize: 11,
          fontWeight: '600',
          marginTop: 2,
        },
      }}
    >
      <Tab.Screen
        name="HomeTab"
        component={HomeScreen}
        options={{
          tabBarLabel: 'Ana Sayfa',
          tabBarIcon: ({ color, focused }) => (
            <Ionicons
              name={focused ? 'home' : 'home-outline'}
              size={22}
              color={color}
            />
          ),
        }}
      />

      <Tab.Screen
        name="FastTab"
        component={FastTransferScreen}
        options={{
          tabBarLabel: 'FAST Transfer',
          tabBarIcon: ({ color, focused }) => (
            <View style={focused ? styles.fastActiveWrapper : undefined}>
              <Ionicons
                name={focused ? 'flash' : 'flash-outline'}
                size={22}
                color={focused ? ZiraatColors.primary : color}
              />
            </View>
          ),
        }}
      />

      <Tab.Screen
        name="CardsTab"
        component={CardsScreen}
        options={{
          tabBarLabel: 'Kartlarım',
          tabBarIcon: ({ color, focused }) => (
            <Ionicons
              name={focused ? 'card' : 'card-outline'}
              size={22}
              color={color}
            />
          ),
        }}
      />

      <Tab.Screen
        name="MenuTab"
        component={MenuScreen}
        options={{
          tabBarLabel: 'Menü',
          tabBarIcon: ({ color, focused }) => (
            <Ionicons
              name={focused ? 'grid' : 'grid-outline'}
              size={22}
              color={color}
            />
          ),
        }}
      />
    </Tab.Navigator>
  );
};

const styles = StyleSheet.create({
  fastActiveWrapper: {
    padding: 2,
  },
});

export default TabNavigator;
