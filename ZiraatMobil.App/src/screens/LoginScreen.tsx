/**
 * S01: Enkasa Mobil Bireysel Giriş Ekranı (LoginScreen)
 * - Saf Bireysel Bankacılık Girişi
 * - Enkasa Kurumsal Amblemi ve Başlığı
 * - T.C. Kimlik Numarası (11 hane numeric klavye)
 * - Dijital Şifre (6 hane numeric PIN)
 * - Beni Hatırla Switch'i
 * - Şifremi Unuttum & Enkasa Onay Linkleri
 * - Kırmızı Enkasa "Giriş Yap" Butonu
 * - 3 Hatalı Girişte BDDK Güvenlik Blokajı
 * - Geliştirici & Test Çekmecesi (En alttaki telif alanına dokunulduğunda açılır)
 * - Apple HIG & Emil Kowalski Mobile-Native standartları (44x44px dokunma alanları)
 */

import React, { useState } from 'react';
import {
  View,
  Text,
  StyleSheet,
  Switch,
  ScrollView,
  KeyboardAvoidingView,
  Platform,
  Alert,
  Pressable,
  Modal,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import {
  ZiraatColors,
  ZiraatMetrics,
  ZiraatShadows,
} from '../constants/ZiraatTheme';
import { ZiraatButton } from '../components/ZiraatButton';
import { ZiraatInput } from '../components/ZiraatInput';
import { BankaApi } from '../services/bankaApi';

type LoginScreenProps = NativeStackScreenProps<RootStackParamList, 'Login'>;

export const LoginScreen: React.FC<LoginScreenProps> = ({ navigation }) => {
  const insets = useSafeAreaInsets();

  // Bireysel Form Durumları
  const [tcNo, setTcNo] = useState('');
  const [parola, setParola] = useState('');
  const [beniHatirla, setBeniHatirla] = useState(true);

  // Ortak Durumlar
  const [loading, setLoading] = useState(false);
  const [hataMesaji, setHataMesaji] = useState('');
  const [blokeMi, setBlokeMi] = useState(false);

  // Gizli Geliştirici / Test Çekmecesi Durumu (Discreet BottomSheet)
  const [devSheetAcik, setDevSheetAcik] = useState(false);

  // Bireysel Müşteri Girişi
  const handleLogin = async () => {
    if (blokeMi) {
      setHataMesaji(
        'Hesabınız 3 hatalı deneme nedeniyle kilitlenmiştir. Lütfen müşteri hizmetleri ile iletişime geçiniz.'
      );
      return;
    }

    setHataMesaji('');

    const cleanTc = tcNo.trim().replace(/[^0-9]/g, '');

    // 4-6 haneli Sicil No girişini anında tespit et ve personele yönlendir
    if (cleanTc.length >= 4 && cleanTc.length <= 6) {
      setHataMesaji(
        'Bu uygulama yalnızca bireysel bankacılık müşterileri (11 haneli TCKN) içindir. Şube ve gişe personeli girişi için Enkasa Şube uygulamasını kullanınız.'
      );
      return;
    }

    if (!cleanTc || cleanTc.length !== 11) {
      setHataMesaji('Lütfen 11 haneli T.C. Kimlik Numaranızı eksiksiz giriniz.');
      return;
    }

    if (!parola || parola.trim().length < 6) {
      setHataMesaji('Dijital şifreniz 6 haneli olmalıdır.');
      return;
    }

    setLoading(true);
    try {
      const response = await BankaApi.girisYap({
        tcNo: tcNo.trim(),
        parola: parola.trim(),
      });

      if (response.basarili) {
        navigation.replace('Main', { screen: 'HomeTab' });
      } else {
        setHataMesaji(response.mesaj || 'Giriş başarısız.');
        if (response.bloke) {
          setBlokeMi(true);
        }
      }
    } catch {
      setHataMesaji('Bağlantı hatası oluştu. Lütfen tekrar deneyiniz.');
    } finally {
      setLoading(false);
    }
  };

  const handleForgotPassword = () => {
    Alert.alert(
      'Şifremi Unuttum',
      'Geçici şifreniz kayıtlı cep telefonunuza SMS olarak iletilecektir.',
      [{ text: 'Tamam' }]
    );
  };

  // Geliştirici Çekmecesinden Demo Can Demir Yükleme
  const fillDemoCanDemir = () => {
    setTcNo('11111111110');
    setParola('584920');
    setHataMesaji('');
    setDevSheetAcik(false);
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
        {/* Üst Logo ve Kurumsal Başlık */}
        <View style={styles.headerArea}>
          <View style={styles.emblemBadge}>
            <Ionicons name="leaf" size={38} color={ZiraatColors.primary} />
          </View>
          <Text
            style={styles.bankName}
            numberOfLines={1}
            adjustsFontSizeToFit
            minimumFontScale={0.85}
          >
            ENKASA
          </Text>
          <Text
            style={styles.welcomeTitle}
            numberOfLines={1}
            adjustsFontSizeToFit
            minimumFontScale={0.8}
          >
            Enkasa Mobil&apos;e Hoş Geldiniz
          </Text>
          <Text
            style={styles.subSubtitle}
            numberOfLines={1}
            adjustsFontSizeToFit
            minimumFontScale={0.85}
          >
            Güvenli İnternet ve Mobil Bankacılık
          </Text>
        </View>

        {/* GİRİŞ FORMU KARTI */}
        <View style={styles.card}>
          {/* T.C. Kimlik Numarası */}
          <ZiraatInput
            label="T.C. Kimlik Numarası"
            placeholder="11 Haneli T.C. Kimlik Numaranız"
            value={tcNo}
            onChangeText={(val) => {
              const cleaned = val.replace(/[^0-9]/g, '').slice(0, 11);
              setTcNo(cleaned);
            }}
            keyboardType="number-pad"
            maxLength={11}
            showClearButton
          />

          {/* 6 Haneli Dijital PIN */}
          <ZiraatInput
            label="Dijital Şifre (PIN)"
            placeholder="6 Haneli Bankacılık Şifreniz"
            value={parola}
            onChangeText={(val) => {
              const cleaned = val.replace(/[^0-9]/g, '').slice(0, 6);
              setParola(cleaned);
            }}
            keyboardType="number-pad"
            maxLength={6}
            secureTextEntry
          />

          {/* Hata Mesajı Banner'ı */}
          {!!hataMesaji && !blokeMi && (
            <View style={styles.errorBanner}>
              <Ionicons
                name="alert-circle"
                size={18}
                color="#D32F2F"
                style={{ marginTop: 2, flexShrink: 0 }}
              />
              <Text style={styles.errorBannerText}>{hataMesaji}</Text>
            </View>
          )}

          {/* 3 Hatalı Giriş Güvenlik Blokaj Kartı */}
          {blokeMi && (
            <View style={styles.lockoutCard}>
              <Ionicons
                name="lock-closed"
                size={24}
                color="#D32F2F"
                style={{ marginTop: 2, flexShrink: 0 }}
              />
              <View style={{ flex: 1, marginLeft: 10 }}>
                <Text style={styles.lockoutTitle}>GÜVENLİK KİLİDİ AKTİF</Text>
                <Text style={styles.lockoutSub}>
                  3 kez hatalı PIN girildiği için oturum kilitlenmiştir. BDDK &
                  Bankacılık Güvenlik Kuralları uyarınca şifre sıfırlanmalıdır.
                </Text>
                <Pressable
                  onPress={() => {
                    BankaApi.resetBloke();
                    setBlokeMi(false);
                    setHataMesaji('');
                  }}
                  style={styles.resetBlokeButton}
                  accessibilityRole="button"
                >
                  <Text style={styles.resetBlokeText}>Kilidi Aç (Test Aracı)</Text>
                </Pressable>
              </View>
            </View>
          )}

          {/* Beni Hatırla Switch'i */}
          <View style={styles.switchRow}>
            <View style={styles.switchLeft}>
              <Ionicons
                name="finger-print-outline"
                size={20}
                color={ZiraatColors.primary}
              />
              <Text style={styles.switchLabel}>Beni Hatırla</Text>
            </View>
            <Switch
              value={beniHatirla}
              onValueChange={setBeniHatirla}
              trackColor={{ false: '#E5E5EA', true: ZiraatColors.primary }}
              thumbColor={Platform.OS === 'android' ? '#FFFFFF' : undefined}
            />
          </View>

          {/* Kırmızı Giriş Butonu */}
          <ZiraatButton
            title={loading ? 'Giriş Yapılıyor...' : 'Giriş Yap'}
            onPress={handleLogin}
            loading={loading}
            disabled={blokeMi}
            size="lg"
            style={styles.loginButton}
          />

          {/* Şifremi Unuttum & Destek Linkleri */}
          <View style={styles.linksRow}>
            <Pressable
              onPress={handleForgotPassword}
              style={styles.linkButton}
              accessibilityRole="button"
            >
              <Text style={styles.linkText} numberOfLines={1}>
                Şifremi Unuttum
              </Text>
            </Pressable>
            <View style={styles.linkDivider} />
            <Pressable
              onPress={() =>
                Alert.alert(
                  'Enkasa Onay',
                  'Enkasa Onay ile cep telefonunuza gelen bildirimi onaylayarak da giriş yapabilirsiniz.'
                )
              }
              style={styles.linkButton}
              accessibilityRole="button"
            >
              <Text style={styles.linkText} numberOfLines={1}>
                Enkasa Onay
              </Text>
            </Pressable>
          </View>
        </View>

        {/* ALT GÜVENLİK BİLGİSİ */}
        <View style={styles.securityFooter}>
          <Ionicons
            name="shield-checkmark-outline"
            size={16}
            color={ZiraatColors.textMuted}
          />
          <Text style={styles.securityText}>
            256-Bit SSL ve BDDK Uçtan Uca Şifreli Bireysel Bankacılık
          </Text>
        </View>

        {/* GİZLİ TEST / GELİŞTİRİCİ ÇEKMECESİ TETİKLEYİCİSİ */}
        <Pressable
          onPress={() => setDevSheetAcik(true)}
          style={styles.discreetDevTrigger}
          accessibilityRole="button"
          accessibilityLabel="Test ve Geliştirici Çekmecesini Aç"
        >
          <Text style={styles.copyrightText}>
            © 2026 Enkasa A.Ş. • Sürüm 2.4.0
          </Text>
          <View style={styles.discreetDevPill}>
            <Ionicons
              name="code-slash-outline"
              size={12}
              color={ZiraatColors.textMuted}
            />
            <Text style={styles.discreetDevPillText}>Hızlı Test</Text>
          </View>
        </Pressable>
      </ScrollView>

      {/* ===================================================================== */}
      {/* ŞIK VE ZARİF GELİŞTİRİCİ TEST ÇEKMECESİ (BottomSheet Modal) */}
      {/* ===================================================================== */}
      <Modal
        visible={devSheetAcik}
        animationType="slide"
        transparent
        onRequestClose={() => setDevSheetAcik(false)}
      >
        <Pressable
          style={styles.modalBackdrop}
          onPress={() => setDevSheetAcik(false)}
        >
          <Pressable style={styles.devSheetCard} onPress={(e) => e.stopPropagation()}>
            {/* Çekmece Çentiği */}
            <View style={styles.sheetHandle} />

            {/* Çekmece Başlığı */}
            <View style={styles.sheetHeader}>
              <View style={styles.sheetHeaderLeft}>
                <View style={styles.sheetIconBadge}>
                  <Ionicons name="construct" size={20} color={ZiraatColors.primary} />
                </View>
                <View>
                  <Text style={styles.sheetTitle}>Hızlı Test Çekmecesi</Text>
                  <Text style={styles.sheetSubtitle}>
                    Müşteri deneyimini test etmek için hızlı doldurucu
                  </Text>
                </View>
              </View>

              <Pressable
                onPress={() => setDevSheetAcik(false)}
                style={styles.sheetCloseBtn}
                accessibilityRole="button"
                accessibilityLabel="Kapat"
              >
                <Ionicons name="close-circle" size={24} color={ZiraatColors.textMuted} />
              </Pressable>
            </View>

            {/* Test Seçenekleri Listesi */}
            <View style={styles.devOptionsList}>
              {/* Seçenek 1: Can Demir (Bireysel) */}
              <Pressable
                onPress={fillDemoCanDemir}
                style={styles.devOptionCard}
                accessibilityRole="button"
              >
                <View style={styles.devOptionIconWrapper}>
                  <Ionicons
                    name="person-circle"
                    size={28}
                    color={ZiraatColors.primary}
                  />
                </View>
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <Text style={styles.devOptionTitle}>Can Demir (Müşteri)</Text>
                  <Text style={styles.devOptionSub}>
                    TCKN: 11111111110 • PIN: 584920
                  </Text>
                </View>
                <Ionicons
                  name="chevron-forward"
                  size={18}
                  color={ZiraatColors.textMuted}
                />
              </Pressable>

              {/* Seçenek 2: Güvenlik Kilidini Sıfırla */}
              <Pressable
                onPress={() => {
                  BankaApi.resetBloke();
                  setBlokeMi(false);
                  setHataMesaji('');
                  Alert.alert('Bilgi', 'Güvenlik blokajı başarıyla sıfırlandı.');
                }}
                style={[styles.devOptionCard, { borderColor: '#FFE5E7' }]}
                accessibilityRole="button"
              >
                <View
                  style={[
                    styles.devOptionIconWrapper,
                    { backgroundColor: '#FFEBEE' },
                  ]}
                >
                  <Ionicons name="key" size={24} color="#D32F2F" />
                </View>
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <Text style={[styles.devOptionTitle, { color: '#D32F2F' }]}>
                    3 Hatalı Giriş Kilidini Aç
                  </Text>
                  <Text style={styles.devOptionSub}>Hesap blokajını anında temizler</Text>
                </View>
                <Ionicons name="refresh" size={18} color="#D32F2F" />
              </Pressable>
            </View>

            {/* Kapat Butonu */}
            <ZiraatButton
              title="Kapat"
              variant="outline"
              onPress={() => setDevSheetAcik(false)}
              style={{ marginTop: 14 }}
            />
          </Pressable>
        </Pressable>
      </Modal>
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
    marginBottom: 20,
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
  switchRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginVertical: 10,
    paddingVertical: 4,
  },
  switchLeft: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  switchLabel: {
    fontSize: 14,
    fontWeight: '500',
    color: ZiraatColors.text,
    marginLeft: 8,
  },
  loginButton: {
    marginTop: 14,
  },
  linksRow: {
    flexDirection: 'row',
    justifyContent: 'center',
    alignItems: 'center',
    marginTop: 18,
  },
  linkButton: {
    minHeight: 44,
    minWidth: 44,
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 8,
  },
  linkText: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.primary,
  },
  linkDivider: {
    width: 1,
    height: 14,
    backgroundColor: ZiraatColors.border,
    marginHorizontal: 12,
  },
  errorBanner: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    backgroundColor: '#FFEBEE',
    paddingHorizontal: 12,
    paddingVertical: 10,
    borderRadius: 8,
    marginBottom: 12,
  },
  errorBannerText: {
    fontSize: 13,
    color: '#D32F2F',
    fontWeight: '500',
    marginLeft: 8,
    flex: 1,
  },
  lockoutCard: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    backgroundColor: '#FFEBEE',
    borderWidth: 1.5,
    borderColor: '#D32F2F',
    borderRadius: 10,
    padding: 14,
    marginBottom: 14,
  },
  lockoutTitle: {
    fontSize: 13,
    fontWeight: '800',
    color: '#D32F2F',
    letterSpacing: 0.5,
  },
  lockoutSub: {
    fontSize: 12,
    color: '#5C1D1D',
    marginTop: 4,
    lineHeight: 17,
  },
  resetBlokeButton: {
    marginTop: 10,
    paddingVertical: 6,
    paddingHorizontal: 10,
    backgroundColor: '#FFFFFF',
    borderRadius: 6,
    borderWidth: 1,
    borderColor: '#D32F2F',
    alignSelf: 'flex-start',
  },
  resetBlokeText: {
    fontSize: 11,
    fontWeight: '700',
    color: '#D32F2F',
  },
  securityFooter: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 20,
    paddingHorizontal: 16,
  },
  securityText: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginLeft: 6,
    textAlign: 'center',
  },
  discreetDevTrigger: {
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 14,
    paddingVertical: 8,
    minHeight: 44,
  },
  copyrightText: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    letterSpacing: 0.3,
  },
  discreetDevPill: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: 'rgba(0, 0, 0, 0.04)',
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 10,
    marginTop: 4,
  },
  discreetDevPillText: {
    fontSize: 10,
    color: ZiraatColors.textMuted,
    marginLeft: 4,
    fontWeight: '600',
  },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.45)',
    justifyContent: 'flex-end',
  },
  devSheetCard: {
    backgroundColor: ZiraatColors.surface,
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    padding: 20,
    ...ZiraatShadows.bottomSheet,
  },
  sheetHandle: {
    width: 40,
    height: 4,
    backgroundColor: '#D1D1D6',
    borderRadius: 2,
    alignSelf: 'center',
    marginBottom: 16,
  },
  sheetHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  sheetHeaderLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  sheetIconBadge: {
    width: 36,
    height: 36,
    borderRadius: 10,
    backgroundColor: ZiraatColors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 10,
  },
  sheetTitle: {
    fontSize: 16,
    fontWeight: '800',
    color: ZiraatColors.text,
  },
  sheetSubtitle: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  sheetCloseBtn: {
    minWidth: 44,
    minHeight: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  devOptionsList: {
    gap: 10,
  },
  devOptionCard: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F8F9FA',
    padding: 12,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E5E5EA',
    minHeight: 52,
  },
  devOptionIconWrapper: {
    width: 40,
    height: 40,
    borderRadius: 20,
    backgroundColor: ZiraatColors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
  },
  devOptionTitle: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  devOptionSub: {
    fontSize: 11,
    color: ZiraatColors.textSecondary,
    marginTop: 2,
  },
});

export default LoginScreen;
