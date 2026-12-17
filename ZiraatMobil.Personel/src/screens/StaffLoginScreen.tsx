/**
 * Enkasa Şube - Giriş Ekranı (StaffLoginScreen.tsx)
 * Yalnızca Enkasa yetkili şube ve gişe personeli erişimine açıktır.
 */

import React, { useState } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  KeyboardAvoidingView,
  Platform,
  Pressable,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import {
  ZiraatColors,
  ZiraatShadows,
} from '../constants/ZiraatTheme';
import { ZiraatButton } from '../components/ZiraatButton';
import { ZiraatInput } from '../components/ZiraatInput';
import { PersonelApi } from '../services/personelApi';

type StaffLoginScreenProps = NativeStackScreenProps<RootStackParamList, 'StaffLogin'>;

export const StaffLoginScreen: React.FC<StaffLoginScreenProps> = ({ navigation }) => {
  const insets = useSafeAreaInsets();

  const [sicilNo, setSicilNo] = useState('');
  const [personelPin, setPersonelPin] = useState('');
  const [subeKodu, setSubeKodu] = useState('0100');
  const [loading, setLoading] = useState(false);
  const [hataMesaji, setHataMesaji] = useState('');

  const handleSicilChange = (val: string) => {
    const raw = val.trim();
    const digitsOnly = raw.replace(/[^0-9]/g, '');

    // 11 haneli TCKN giriş denemesini anında tespit et ve engelle
    if (raw.length === 11 || digitsOnly.length === 11) {
      setHataMesaji(
        'Bu terminal yalnızca yetkili banka personeli (Sicil No) girişine açıktır. Bireysel müşteri girişi için Enkasa Mobil Müşteri uygulamasını kullanınız.'
      );
      setSicilNo('');
      return;
    }

    setHataMesaji('');
    setSicilNo(digitsOnly.slice(0, 6));
  };

  const handleLogin = async () => {
    setHataMesaji('');

    const cleanSicil = sicilNo.trim().replace(/[^0-9]/g, '');

    if (cleanSicil.length === 11) {
      setHataMesaji(
        'Bu terminal yalnızca yetkili banka personeli (Sicil No) girişine açıktır. Bireysel müşteri girişi için Enkasa Mobil Müşteri uygulamasını kullanınız.'
      );
      return;
    }

    if (cleanSicil.length < 4 || cleanSicil.length > 6) {
      setHataMesaji('Lütfen 4-6 haneli yetkili Personel Sicil Numarasını giriniz (Örn: 1001, 1002).');
      return;
    }

    if (!personelPin || personelPin.trim().length < 6) {
      setHataMesaji('6 haneli Personel PIN şifrenizi giriniz.');
      return;
    }

    if (!subeKodu || subeKodu.trim().length < 3) {
      setHataMesaji('Lütfen 4 haneli Şube Kodunu giriniz (Örn: 0100).');
      return;
    }

    setLoading(true);
    try {
      const response = await PersonelApi.personelGiris({
        sicilVeyaTc: cleanSicil,
        pin: personelPin.trim(),
        subeKodu: subeKodu.trim(),
      });

      if (response.basarili && response.personel) {
        navigation.replace('StaffDashboard', { personel: response.personel });
      } else {
        setHataMesaji(response.mesaj || 'Personel doğrulaması başarısız.');
      }
    } catch {
      setHataMesaji('Personel yetkilendirme servisine bağlanılamadı.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <KeyboardAvoidingView
      behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      style={styles.keyboardAvoid}
    >
      <ScrollView
        contentContainerStyle={[
          styles.scrollContent,
          {
            paddingTop: Math.max(insets.top, 20) + 16,
            paddingBottom: Math.max(insets.bottom, 20) + 20,
          },
        ]}
        showsVerticalScrollIndicator={false}
        keyboardShouldPersistTaps="handled"
      >
        {/* Üst Logo ve Başlık */}
        <View style={styles.headerArea}>
          <View style={styles.emblemBadge}>
            <Ionicons name="shield-checkmark" size={38} color={ZiraatColors.primary} />
          </View>
          <Text style={styles.bankName}>ENKASA</Text>
          <Text style={styles.welcomeTitle}>Şube & Gişe Operasyonları</Text>
          <Text style={styles.subSubtitle}>Yetkili Personel Yönetim Portalı</Text>
        </View>

        {/* Giriş Formu Kartı */}
        <View style={styles.card}>
          <View style={styles.terminalBadge}>
            <Ionicons name="terminal-outline" size={16} color={ZiraatColors.primary} />
            <Text style={styles.terminalBadgeText}>ŞUBE GİŞE TERMİNALİ (0100 - KADIKÖY)</Text>
          </View>

          {/* Sicil Numarası */}
          <ZiraatInput
            label="Personel Sicil Numarası (4-6 Hane)"
            placeholder="Örn: 1001 veya 1002"
            value={sicilNo}
            onChangeText={handleSicilChange}
            keyboardType="number-pad"
            maxLength={6}
            autoCapitalize="none"
            autoCorrect={false}
            spellCheck={false}
            showClearButton
            helperText="Yalnızca banka personeli sicil girişi yapılabilir. TCKN kabul edilmez."
          />

          {/* Personel PIN */}
          <ZiraatInput
            label="Personel Güvenlik PIN'i (6 Hane)"
            placeholder="Örn: 123456"
            value={personelPin}
            onChangeText={(val: string) => {
              const cleaned = val.replace(/[^0-9]/g, '').slice(0, 6);
              setPersonelPin(cleaned);
            }}
            keyboardType="number-pad"
            maxLength={6}
            secureTextEntry
            autoCapitalize="none"
            autoCorrect={false}
            spellCheck={false}
          />

          {/* Şube Kodu */}
          <ZiraatInput
            label="Şube Kodu"
            placeholder="Şube Kodu (Örn: 0100)"
            value={subeKodu}
            onChangeText={(val: string) => setSubeKodu(val.replace(/[^0-9]/g, '').slice(0, 4))}
            keyboardType="number-pad"
            maxLength={4}
          />

          {/* Hata Mesajı */}
          {!!hataMesaji && (
            <View style={styles.errorBanner}>
              <Ionicons name="alert-circle" size={18} color="#D32F2F" />
              <Text style={styles.errorBannerText}>{hataMesaji}</Text>
            </View>
          )}

          {/* Giriş Butonu */}
          <ZiraatButton
            title={loading ? 'Doğrulanıyor...' : 'Personel Girişi Yap'}
            onPress={handleLogin}
            loading={loading}
            size="lg"
            style={styles.loginButton}
          />

          <View style={styles.securityNotice}>
            <Ionicons name="lock-closed-outline" size={15} color={ZiraatColors.textMuted} />
            <Text style={styles.securityNoticeText}>
              Girişler şube iç denetim ve BDDK log mekanizması altında kayıt altına alınmaktadır.
            </Text>
          </View>
        </View>

        {/* Alt Bilgi */}
        <View style={styles.footer}>
          <Text style={styles.footerText}>
            © 2026 Enkasa A.Ş. • Şube İç Operasyon Portalı v2.4.0
          </Text>
        </View>
      </ScrollView>
    </KeyboardAvoidingView>
  );
};

const styles = StyleSheet.create({
  keyboardAvoid: {
    flex: 1,
    backgroundColor: ZiraatColors.background,
  },
  scrollContent: {
    flexGrow: 1,
    paddingHorizontal: 20,
    justifyContent: 'center',
  },
  headerArea: {
    alignItems: 'center',
    marginBottom: 16,
  },
  emblemBadge: {
    width: 68,
    height: 68,
    borderRadius: 20,
    backgroundColor: '#FFFFFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 10,
    borderWidth: 1.5,
    borderColor: 'rgba(227, 10, 23, 0.15)',
    ...ZiraatShadows.card,
  },
  bankName: {
    fontSize: 12,
    fontWeight: '800',
    color: ZiraatColors.primary,
    letterSpacing: 1.2,
    marginBottom: 4,
  },
  welcomeTitle: {
    fontSize: 22,
    fontWeight: '800',
    color: ZiraatColors.text,
    textAlign: 'center',
  },
  subSubtitle: {
    fontSize: 14,
    color: ZiraatColors.textMuted,
    marginTop: 3,
  },
  card: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: 18,
    padding: 20,
    ...ZiraatShadows.card,
  },
  terminalBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F8F9FA',
    padding: 8,
    borderRadius: 8,
    marginBottom: 14,
  },
  terminalBadgeText: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.textSecondary,
    marginLeft: 6,
  },
  errorBanner: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#FFEBEE',
    padding: 10,
    borderRadius: 8,
    marginBottom: 12,
  },
  errorBannerText: {
    fontSize: 12,
    color: '#D32F2F',
    fontWeight: '600',
    marginLeft: 6,
    flex: 1,
  },
  loginButton: {
    marginTop: 10,
  },
  securityNotice: {
    flexDirection: 'row',
    alignItems: 'center',
    marginTop: 14,
    paddingHorizontal: 4,
  },
  securityNoticeText: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginLeft: 6,
    flex: 1,
    lineHeight: 15,
  },
  footer: {
    alignItems: 'center',
    marginTop: 20,
  },
  footerText: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
  },
});

export default StaffLoginScreen;
