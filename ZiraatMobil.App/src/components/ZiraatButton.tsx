/**
 * Enkasa Mobil Dokunmatik Eylem Butonu (Apple HIG & Mobile-Native)
 * - En az 44x44px dokunma hedefi (touchMinTarget: 44px)
 * - Basma anında tactile haptic / visual scale & opacity tepkisi
 * - Çift tıklama / lag önleme
 */

import React, { useRef } from 'react';
import {
  Text,
  StyleSheet,
  ActivityIndicator,
  Animated,
  Pressable,
  ViewStyle,
  TextStyle,
  StyleProp,
} from 'react-native';
import { ZiraatColors, ZiraatMetrics } from '../constants/ZiraatTheme';

interface ZiraatButtonProps {
  title: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary' | 'outline' | 'ghost' | 'dark';
  size?: 'sm' | 'md' | 'lg';
  loading?: boolean;
  disabled?: boolean;
  icon?: React.ReactNode;
  style?: StyleProp<ViewStyle>;
  textStyle?: StyleProp<TextStyle>;
  testID?: string;
}

export const ZiraatButton: React.FC<ZiraatButtonProps> = ({
  title,
  onPress,
  variant = 'primary',
  size = 'md',
  loading = false,
  disabled = false,
  icon,
  style,
  textStyle,
  testID,
}) => {
  const scaleAnim = useRef(new Animated.Value(1)).current;

  const handlePressIn = () => {
    Animated.spring(scaleAnim, {
      toValue: 0.97,
      useNativeDriver: true,
      speed: 50,
      bounciness: 0,
    }).start();
  };

  const handlePressOut = () => {
    Animated.spring(scaleAnim, {
      toValue: 1,
      useNativeDriver: true,
      speed: 40,
      bounciness: 4,
    }).start();
  };

  const isPrimary = variant === 'primary';
  const isSecondary = variant === 'secondary';
  const isOutline = variant === 'outline';
  const isGhost = variant === 'ghost';
  const isDark = variant === 'dark';

  const getBackgroundColor = (pressed: boolean) => {
    if (disabled) return '#E5E5EA';
    if (isPrimary) return pressed ? ZiraatColors.primaryDark : ZiraatColors.primary;
    if (isSecondary) return pressed ? '#FFE5E7' : ZiraatColors.primaryLight;
    if (isOutline || isGhost) return pressed ? 'rgba(227, 10, 23, 0.06)' : 'transparent';
    if (isDark) return pressed ? '#000000' : '#1C1C1E';
    return ZiraatColors.primary;
  };

  const getTextColor = () => {
    if (disabled) return '#8E8E93';
    if (isPrimary || isDark) return '#FFFFFF';
    if (isSecondary || isOutline || isGhost) return ZiraatColors.primary;
    return '#FFFFFF';
  };

  const getHeight = () => {
    if (size === 'sm') return 44;
    if (size === 'lg') return 54;
    return ZiraatMetrics.buttonHeight; // 50
  };

  return (
    <Animated.View style={{ transform: [{ scale: scaleAnim }] }}>
      <Pressable
        testID={testID}
        onPress={onPress}
        onPressIn={handlePressIn}
        onPressOut={handlePressOut}
        disabled={disabled || loading}
        accessibilityRole="button"
        accessibilityState={{ disabled: disabled || loading }}
        style={({ pressed }) => [
          styles.base,
          {
            backgroundColor: getBackgroundColor(pressed),
            height: getHeight(),
            borderColor: isOutline ? ZiraatColors.primary : 'transparent',
            borderWidth: isOutline ? 1.5 : 0,
            opacity: disabled ? 0.6 : 1,
          },
          style,
        ]}
      >
        {loading ? (
          <ActivityIndicator color={getTextColor()} size="small" />
        ) : (
          <>
            {icon && <>{icon}</>}
            <Text
              style={[
                styles.text,
                {
                  color: getTextColor(),
                  fontSize: size === 'sm' ? 14 : size === 'lg' ? 17 : 16,
                  marginLeft: icon ? 8 : 0,
                },
                textStyle,
              ]}
              numberOfLines={1}
              ellipsizeMode="tail"
            >
              {title}
            </Text>
          </>
        )}
      </Pressable>
    </Animated.View>
  );
};

const styles = StyleSheet.create({
  base: {
    minHeight: ZiraatMetrics.touchMinTarget, // 44px kuralı
    borderRadius: ZiraatMetrics.radiusCard,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 20,
    // Apple-style soft shadow on primary buttons
    shadowColor: ZiraatColors.primary,
    shadowOffset: { width: 0, height: 2 },
    shadowOpacity: 0.15,
    shadowRadius: 4,
    elevation: 2,
  },
  text: {
    fontWeight: '700',
    textAlign: 'center',
    letterSpacing: 0.2,
  },
});

export default ZiraatButton;
