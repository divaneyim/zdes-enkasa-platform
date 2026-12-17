/**
 * Enkasa Mobil Güvenli ve Ergonomik Input Bileşeni
 * - 44px+ dokunma ve etkileşim alanı
 * - Aktif odaklanma (Focus) kırmızılığı
 * - Klavye ve hata uyarıları entegrasyonu
 */

import React, { useState } from 'react';
import {
  View,
  TextInput,
  Text,
  StyleSheet,
  TextInputProps,
  Pressable,
  ViewStyle,
  StyleProp,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { ZiraatColors, ZiraatMetrics } from '../constants/ZiraatTheme';

interface ZiraatInputProps extends TextInputProps {
  label?: string;
  error?: string;
  helperText?: string;
  containerStyle?: StyleProp<ViewStyle>;
  rightIconName?: keyof typeof Ionicons.glyphMap;
  onRightIconPress?: () => void;
  showClearButton?: boolean;
}

export const ZiraatInput: React.FC<ZiraatInputProps> = ({
  label,
  error,
  helperText,
  containerStyle,
  rightIconName,
  onRightIconPress,
  showClearButton,
  value,
  onChangeText,
  secureTextEntry,
  ...rest
}) => {
  const [isFocused, setIsFocused] = useState(false);
  const [isSecure, setIsSecure] = useState(secureTextEntry);

  const toggleSecure = () => {
    setIsSecure(!isSecure);
  };

  const handleClear = () => {
    if (onChangeText) {
      onChangeText('');
    }
  };

  return (
    <View style={[styles.container, containerStyle]}>
      {label && <Text style={styles.label}>{label}</Text>}

      <View
        style={[
          styles.inputWrapper,
          isFocused && styles.inputWrapperFocused,
          !!error && styles.inputWrapperError,
        ]}
      >
        <TextInput
          style={styles.input}
          value={value}
          onChangeText={onChangeText}
          placeholderTextColor={ZiraatColors.textMuted}
          onFocus={() => setIsFocused(true)}
          onBlur={() => setIsFocused(false)}
          secureTextEntry={isSecure}
          autoCapitalize={rest.autoCapitalize ?? (secureTextEntry ? 'none' : undefined)}
          autoCorrect={rest.autoCorrect ?? (secureTextEntry ? false : undefined)}
          spellCheck={rest.spellCheck ?? (secureTextEntry ? false : undefined)}
          selectionColor={ZiraatColors.primary}
          {...rest}
        />

        {/* Temizle Butonu */}
        {showClearButton && !!value && !secureTextEntry && (
          <Pressable
            onPress={handleClear}
            style={styles.actionIcon}
            hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
            accessibilityRole="button"
            accessibilityLabel="Metni Temizle"
          >
            <Ionicons name="close-circle" size={18} color={ZiraatColors.textMuted} />
          </Pressable>
        )}

        {/* Şifre Maskeleme / Göster Butonu */}
        {secureTextEntry !== undefined && (
          <Pressable
            onPress={toggleSecure}
            style={styles.actionIcon}
            hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
            accessibilityRole="button"
            accessibilityLabel={isSecure ? 'Şifreyi Göster' : 'Şifreyi Gizle'}
          >
            <Ionicons
              name={isSecure ? 'eye-outline' : 'eye-off-outline'}
              size={20}
              color={ZiraatColors.textSecondary}
            />
          </Pressable>
        )}

        {/* Özel Sağ İkon */}
        {rightIconName && secureTextEntry === undefined && (
          <Pressable
            onPress={onRightIconPress}
            disabled={!onRightIconPress}
            style={styles.actionIcon}
            hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
          >
            <Ionicons name={rightIconName} size={20} color={ZiraatColors.primary} />
          </Pressable>
        )}
      </View>

      {error ? (
        <Text style={styles.errorText}>{error}</Text>
      ) : helperText ? (
        <Text style={styles.helperText}>{helperText}</Text>
      ) : null}
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    marginBottom: 16,
    width: '100%',
  },
  label: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
    marginBottom: 6,
  },
  inputWrapper: {
    flexDirection: 'row',
    alignItems: 'center',
    height: ZiraatMetrics.inputHeight, // 50px (>= 44px)
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusInput,
    borderWidth: 1.2,
    borderColor: ZiraatColors.border,
    paddingHorizontal: 14,
  },
  inputWrapperFocused: {
    borderColor: ZiraatColors.primary,
    backgroundColor: '#FFFFFF',
    shadowColor: ZiraatColors.primary,
    shadowOffset: { width: 0, height: 1 },
    shadowOpacity: 0.1,
    shadowRadius: 3,
    elevation: 1,
  },
  inputWrapperError: {
    borderColor: '#D32F2F',
    backgroundColor: '#FFF8F8',
  },
  input: {
    flex: 1,
    minWidth: 0,
    fontSize: 16, // Mobil tarayıcıda otomatik zoom yapmaması için en az 16px
    color: ZiraatColors.text,
    height: '100%',
  },
  actionIcon: {
    minWidth: 44,
    minHeight: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  errorText: {
    fontSize: 12,
    color: '#D32F2F',
    marginTop: 4,
    marginLeft: 4,
  },
  helperText: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 4,
    marginLeft: 4,
  },
});

export default ZiraatInput;
