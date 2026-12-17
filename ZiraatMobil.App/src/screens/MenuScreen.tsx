/**
 * Enkasa Mobil Menü & Profil Ekranı (MenuScreen)
 * - Müşteri Bilgileri Özeti
 * - Güvenlik, Biyometrik ve Bildirim Ayarları
 * - API Sunucu Adresi Yapılandırma
 * - Güvenli Çıkış Butonu
 */

import React, { useState, useEffect } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Pressable,
  Switch,
  Alert,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useNavigation } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import { ZiraatColors, ZiraatMetrics, ZiraatShadows } from '../constants/ZiraatTheme';
import { ZiraatHeader } from '../components/ZiraatHeader';
import { ZiraatButton } from '../components/ZiraatButton';
import { BankaApi, getApiBaseUrl, setApiBaseUrl, maskTckn } from '../services/bankaApi';
import { HesapOzetiResponse } from '../types/banka';

export const MenuScreen: React.FC = () => {
  const navigation = useNavigation<NativeStackNavigationProp<RootStackParamList>>();
  const insets = useSafeAreaInsets();

  const [biyometrik, setBiyometrik] = useState(true);
  const [bildirimler, setBildirimler] = useState(true);
  const [apiUrl, setApiUrl] = useState(getApiBaseUrl());
  const [hesapOzeti, setHesapOzeti] = useState<HesapOzetiResponse | null>(null);

  useEffect(() => {
    BankaApi.getHesapOzeti(1).then(res => setHesapOzeti(res));
  }, []);

  const getInitials = (name: string) => {
    const parts = name.trim().split(/\s+/);
    if (parts.length >= 2) {
      return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
    }
    return name.slice(0, 2).toUpperCase();
  };

  const adSoyad = hesapOzeti?.adSoyad || 'Can Demir';
  const tcNo = hesapOzeti?.tcNo || '11111111110';
  const musteriNo = hesapOzeti?.id ? `84920${hesapOzeti.id}` : '849201';

  const handleLogout = () => {
    Alert.alert('Güvenli Çıkış', 'Oturumunuzu kapatmak istiyor musunuz?', [
      { text: 'Vazgeç', style: 'cancel' },
      {
        text: 'Çıkış Yap',
        style: 'destructive',
        onPress: () => navigation.replace('Login'),
      },
    ]);
  };

  const handleApiChange = () => {
    Alert.prompt
      ? Alert.prompt(
          'API Sunucu Adresi',
          'Örnek: http://192.168.1.50:5000 veya http://localhost:5000',
          (text) => {
            if (text) {
              setApiBaseUrl(text.trim());
              setApiUrl(text.trim());
            }
          },
          'plain-text',
          apiUrl
        )
      : Alert.alert('API Adresi', `Mevcut API Adresi: ${apiUrl}`);
  };

  return (
    <View style={styles.container}>
      <ZiraatHeader title="Menü & Ayarlar" />

      <ScrollView
        contentContainerStyle={[
          styles.scrollBody,
          { paddingBottom: Math.max(insets.bottom, 24) + 80 },
        ]}
        showsVerticalScrollIndicator={false}
      >
        {/* Kullanıcı Profil Kartı (Break-UI ve TCKN Maskeleme Korumalı) */}
        <View style={styles.profileCard}>
          <View style={styles.avatarCircle}>
            <Text style={styles.avatarText}>{getInitials(adSoyad)}</Text>
          </View>
          <View style={{ flex: 1, minWidth: 0, marginLeft: 14, marginRight: 8 }}>
            <Text style={styles.profileName} numberOfLines={1} ellipsizeMode="tail">
              {adSoyad}
            </Text>
            <Text style={styles.profileMeta}>Müşteri No: {musteriNo}</Text>
            <Text style={styles.profileMeta}>T.C. Kimlik: {maskTckn(tcNo)}</Text>
          </View>
          <View style={styles.badgeVerified}>
            <Ionicons name="checkmark-circle" size={16} color={ZiraatColors.income} />
            <Text style={styles.badgeVerifiedText}>Doğrulandı</Text>
          </View>
        </View>

        {/* Güvenlik Ayarları */}
        <View style={styles.sectionCard}>
          <Text style={styles.sectionTitle}>Güvenlik & Giriş</Text>

          <View style={styles.menuRow}>
            <View style={styles.menuRowLeft}>
              <View style={[styles.menuIconBadge, { backgroundColor: '#E8F5E9' }]}>
                <Ionicons name="finger-print" size={20} color={ZiraatColors.income} />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.menuItemTitle}>Biyometrik Giriş (FaceID / TouchID)</Text>
                <Text style={styles.menuItemSub}>Hızlı ve güvenli doğrulama</Text>
              </View>
            </View>
            <Switch
              value={biyometrik}
              onValueChange={setBiyometrik}
              trackColor={{ false: '#E5E5EA', true: ZiraatColors.primary }}
            />
          </View>

          <View style={styles.menuDivider} />

          <View style={styles.menuRow}>
            <View style={styles.menuRowLeft}>
              <View style={[styles.menuIconBadge, { backgroundColor: '#FFF0F1' }]}>
                <Ionicons name="notifications" size={20} color={ZiraatColors.primary} />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.menuItemTitle}>Hesap Bildirimleri</Text>
                <Text style={styles.menuItemSub}>Para transferi ve harcama uyarıları</Text>
              </View>
            </View>
            <Switch
              value={bildirimler}
              onValueChange={setBildirimler}
              trackColor={{ false: '#E5E5EA', true: ZiraatColors.primary }}
            />
          </View>
        </View>

        {/* Sistem & Ağ Yapılandırması */}
        <View style={styles.sectionCard}>
          <Text style={styles.sectionTitle}>Uygulama & Geliştirici</Text>

          <Pressable
            onPress={handleApiChange}
            style={styles.menuRow}
            accessibilityRole="button"
          >
            <View style={styles.menuRowLeft}>
              <View style={[styles.menuIconBadge, { backgroundColor: '#E3F2FD' }]}>
                <Ionicons name="server-outline" size={20} color="#007AFF" />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.menuItemTitle}>Backend Web API Adresi</Text>
                <Text style={styles.menuItemSub} numberOfLines={1}>{apiUrl}</Text>
              </View>
            </View>
            <Ionicons name="chevron-forward" size={18} color={ZiraatColors.textMuted} />
          </Pressable>

          <View style={styles.menuDivider} />

          <View style={styles.menuRow}>
            <View style={styles.menuRowLeft}>
              <View style={[styles.menuIconBadge, { backgroundColor: '#F8F9FA' }]}>
                <Ionicons name="information-circle-outline" size={20} color={ZiraatColors.textSecondary} />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.menuItemTitle}>Sürüm</Text>
                <Text style={styles.menuItemSub}>v1.0.0 (Build 2026.10)</Text>
              </View>
            </View>
          </View>
        </View>

        {/* Çıkış Butonu */}
        <ZiraatButton
          title="Güvenli Çıkış Yap"
          onPress={handleLogout}
          variant="outline"
          size="lg"
          icon={<Ionicons name="log-out-outline" size={20} color={ZiraatColors.primary} />}
          style={{ marginTop: 12 }}
        />
      </ScrollView>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: ZiraatColors.background,
  },
  scrollBody: {
    paddingHorizontal: 16,
    paddingTop: 14,
  },
  profileCard: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 16,
  },
  avatarCircle: {
    width: 50,
    height: 50,
    borderRadius: 25,
    backgroundColor: ZiraatColors.primary,
    alignItems: 'center',
    justifyContent: 'center',
  },
  avatarText: {
    fontSize: 18,
    fontWeight: '800',
    color: '#FFFFFF',
  },
  profileName: {
    fontSize: 16,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  profileMeta: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  badgeVerified: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.incomeBg,
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 8,
  },
  badgeVerifiedText: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.income,
    marginLeft: 4,
  },
  sectionCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 16,
  },
  sectionTitle: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.textSecondary,
    marginBottom: 12,
    textTransform: 'uppercase',
    letterSpacing: 0.5,
  },
  menuRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    minHeight: 48,
  },
  menuRowLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  menuIconBadge: {
    width: 36,
    height: 36,
    borderRadius: 18,
    alignItems: 'center',
    justifyContent: 'center',
  },
  menuItemTitle: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  menuItemSub: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  menuDivider: {
    height: 1,
    backgroundColor: ZiraatColors.divider,
    marginVertical: 10,
  },
});

export default MenuScreen;
