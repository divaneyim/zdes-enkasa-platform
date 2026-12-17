/**
 * Enkasa Mobil Kök Navigasyon Katmanı (Root Stack Navigator)
 * - Oturum Öncesi: LoginScreen
 * - Oturum Sonrası: MainTabNavigator, FastTransferScreen, CardsScreen, ReceiptScreen
 */

import React from 'react';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { RootStackParamList } from '../types/navigation';

import { LoginScreen } from '../screens/LoginScreen';
import { TabNavigator } from './TabNavigator';
import { FastTransferScreen } from '../screens/FastTransferScreen';
import { CardsScreen } from '../screens/CardsScreen';
import { ReceiptScreen } from '../screens/ReceiptScreen';

const Stack = createNativeStackNavigator<RootStackParamList>();

export const RootNavigator: React.FC = () => {
  return (
    <Stack.Navigator
      initialRouteName="Login"
      screenOptions={{
        headerShown: false,
        animation: 'slide_from_right',
      }}
    >
      <Stack.Screen name="Login" component={LoginScreen} />
      <Stack.Screen name="Main" component={TabNavigator} />
      <Stack.Screen
        name="FastTransfer"
        component={FastTransferScreen}
        options={{
          animation: 'slide_from_bottom',
        }}
      />
      <Stack.Screen name="Cards" component={CardsScreen} />
      <Stack.Screen
        name="Receipt"
        component={ReceiptScreen}
        options={{
          animation: 'fade',
          gestureEnabled: false,
        }}
      />
    </Stack.Navigator>
  );
};

export default RootNavigator;
