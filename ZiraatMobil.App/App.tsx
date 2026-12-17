/**
 * Enkasa Mobil - React Native / Expo Ana Uygulama Giriş Noktası
 * Apple Human Interface Guidelines & Emil Kowalski Mobile-Native Standartları
 */

import React from 'react';
import { StyleSheet, View } from 'react-native';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { NavigationContainer } from '@react-navigation/native';
import { StatusBar } from 'expo-status-bar';
import { RootNavigator } from './src/navigation/RootNavigator';
import { ZiraatColors } from './src/constants/ZiraatTheme';

export default function App() {
  return (
    <SafeAreaProvider>
      <View style={styles.rootContainer}>
        <StatusBar style="light" />
        <NavigationContainer>
          <RootNavigator />
        </NavigationContainer>
      </View>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  rootContainer: {
    flex: 1,
    backgroundColor: ZiraatColors.background,
  },
});
