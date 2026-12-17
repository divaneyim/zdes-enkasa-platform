/**
 * Enkasa Mobil Üst Başlık (Header) Bileşeni
 * - Enkasa Kurumsal Kırmızısı (#E30A17)
 * - Safe area top insets uyumu
 * - Bildirim zili ve güvenli çıkış aksiyonları
 * - 44x44px dokunma alanları
 */

import React from 'react';
import {
  View,
  Text,
  StyleSheet,
  Pressable,
  Alert,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Ionicons } from '@expo/vector-icons';
import { ZiraatColors, ZiraatShadows } from '../constants/ZiraatTheme';

interface ZiraatHeaderProps {
  userName?: string;
  onLogout?: () => void;
  showBack?: boolean;
  onBack?: () => void;
  title?: string;
}

export const ZiraatHeader: React.FC<ZiraatHeaderProps> = ({
  userName = 'Can Demir',
  onLogout,
  showBack = false,
  onBack,
  title,
}) => {
  const insets = useSafeAreaInsets();

  const handleLogoutPress = () => {
    Alert.alert(
      'Güvenli Çıkış',
      'Enkasa Mobil oturumunuzu sonlandırmak istiyor musunuz?',
      [
        { text: 'Vazgeç', style: 'cancel' },
        {
          text: 'Çıkış Yap',
          style: 'destructive',
          onPress: () => {
            if (onLogout) onLogout();
          },
        },
      ]
    );
  };

  const handleNotifications = () => {
    Alert.alert('Bildirimler', 'Yeni bir hesap bildiriminiz bulunmamaktadır.');
  };

  return (
    <View style={[styles.container, { paddingTop: Math.max(insets.top, 16) }]}>
      <View style={styles.content}>
        {showBack ? (
          <Pressable
            onPress={onBack}
            style={styles.iconButton}
            hitSlop={{ top: 10, bottom: 10, left: 10, right: 10 }}
            accessibilityRole="button"
            accessibilityLabel="Geri Dön"
          >
            <Ionicons name="chevron-back" size={26} color="#FFFFFF" />
          </Pressable>
        ) : (
          <View style={styles.brandWrapper}>
            {/* Enkasa Amblemi */}
            <View style={styles.logoBadge}>
              <Ionicons name="leaf" size={16} color={ZiraatColors.primary} />
            </View>
            <View>
              <Text style={styles.brandSub}>ENKASA</Text>
              <Text style={styles.brandTitle}>Enkasa Mobil</Text>
            </View>
          </View>
        )}

        {title ? (
          <Text style={styles.centerTitle} numberOfLines={1}>
            {title}
          </Text>
        ) : null}

        <View style={styles.actions}>
          {!showBack && (
            <>
              {/* Bildirim Zili */}
              <Pressable
                onPress={handleNotifications}
                style={styles.iconButton}
                accessibilityRole="button"
                accessibilityLabel="Bildirimler"
              >
                <Ionicons name="notifications-outline" size={22} color="#FFFFFF" />
                <View style={styles.notificationDot} />
              </Pressable>

              {/* Güvenli Çıkış */}
              <Pressable
                onPress={handleLogoutPress}
                style={styles.iconButton}
                accessibilityRole="button"
                accessibilityLabel="Güvenli Çıkış"
              >
                <Ionicons name="power-outline" size={22} color="#FFFFFF" />
              </Pressable>
            </>
          )}
        </View>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    backgroundColor: ZiraatColors.primary,
    paddingBottom: 14,
    ...ZiraatShadows.header,
  },
  content: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 16,
    minHeight: 48,
  },
  brandWrapper: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  logoBadge: {
    width: 32,
    height: 32,
    borderRadius: 8,
    backgroundColor: '#FFFFFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 10,
    shadowColor: '#000',
    shadowOffset: { width: 0, height: 1 },
    shadowOpacity: 0.2,
    shadowRadius: 2,
    elevation: 2,
  },
  brandSub: {
    fontSize: 10,
    fontWeight: '700',
    color: 'rgba(255, 255, 255, 0.8)',
    letterSpacing: 0.8,
  },
  brandTitle: {
    fontSize: 16,
    fontWeight: '800',
    color: '#FFFFFF',
    letterSpacing: 0.3,
  },
  centerTitle: {
    fontSize: 18,
    fontWeight: '700',
    color: '#FFFFFF',
    textAlign: 'center',
  },
  actions: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  iconButton: {
    width: 44, // 44px kuralı
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
    marginLeft: 4,
    borderRadius: 22,
  },
  notificationDot: {
    position: 'absolute',
    top: 10,
    right: 10,
    width: 8,
    height: 8,
    borderRadius: 4,
    backgroundColor: '#FFCC00',
    borderWidth: 1.5,
    borderColor: ZiraatColors.primary,
  },
});

export default ZiraatHeader;
