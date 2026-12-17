/**
 * Enkasa Şube - Kök Navigasyon Katmanı
 */

import React from 'react';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { RootStackParamList } from '../types/navigation';
import { StaffLoginScreen } from '../screens/StaffLoginScreen';
import { StaffDashboardScreen } from '../screens/StaffDashboardScreen';

const Stack = createNativeStackNavigator<RootStackParamList>();

export const RootNavigator: React.FC = () => {
  return (
    <Stack.Navigator
      initialRouteName="StaffLogin"
      screenOptions={{
        headerShown: false,
        animation: 'slide_from_right',
      }}
    >
      <Stack.Screen name="StaffLogin" component={StaffLoginScreen} />
      <Stack.Screen name="StaffDashboard" component={StaffDashboardScreen} />
    </Stack.Navigator>
  );
};

export default RootNavigator;
