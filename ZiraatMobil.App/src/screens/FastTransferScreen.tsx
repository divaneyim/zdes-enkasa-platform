/**
 * S03: Enkasa Mobil FAST Para Transferi Ekranı (FastTransferScreen)
 * - Kaynak Hesap Seçici ve Kullanılabilir Bakiye
 * - Alıcı Tipi: [IBAN ile] veya [Kolay Adres (Telefon/TCKN)]
 * - Otomatik TR IBAN Boşluk Formatlama
 * - Tutar Girişi ve Hızlı Seçim Çipleri (100, 250, 500, 1.000 TL)
 * - 7/24 FAST Masrafsız Bilgilendirme Rozeti (0,00 TL Masraf)
 * - Apple Stili Onay Bottom Sheet Modalı
 * - Başarılı İşlemde S05 ReceiptScreen Dekontuna Yönlendirme
 */

import React, { useState, useEffect } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Pressable,
  KeyboardAvoidingView,
  Platform,
  Modal,
  Alert,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import { ZiraatColors, ZiraatMetrics, ZiraatTypography, ZiraatShadows } from '../constants/ZiraatTheme';
import { ZiraatHeader } from '../components/ZiraatHeader';
import { ZiraatButton } from '../components/ZiraatButton';
import { ZiraatInput } from '../components/ZiraatInput';
import { BankaApi } from '../services/bankaApi';
import { HesapOzetiResponse } from '../types/banka';

interface FastTransferScreenProps {
  route?: any;
  navigation?: any;
}

const QUICK_AMOUNTS = [100, 250, 500, 1000];

export const FastTransferScreen: React.FC<FastTransferScreenProps> = ({ route, navigation }) => {
  const insets = useSafeAreaInsets();
  const defaultIban = route.params?.defaultIban || '';
  const defaultAmount = route.params?.defaultAmount ? String(route.params.defaultAmount) : '';

  const [hesapOzeti, setHesapOzeti] = useState<HesapOzetiResponse | null>(null);
  const [aliciTipi, setAliciTipi] = useState<'iban' | 'kolay'>('iban');
  const [aliciIban, setAliciIban] = useState(defaultIban);
  const [aliciAdSoyad, setAliciAdSoyad] = useState('');
  const [tutar, setTutar] = useState(defaultAmount);
  const [aciklama, setAciklama] = useState('');
  const [onayModalAcik, setOnayModalAcik] = useState(false);
  const [islemde, setIslemde] = useState(false);

  useEffect(() => {
    BankaApi.getHesapOzeti(1).then((res) => setHesapOzeti(res));
  }, []);

  // IBAN Formatlayıcı (TR33 0001 0000 ....)
  const formatIbanInput = (text: string) => {
    let cleaned = text.toUpperCase().replace(/[^A-Z0-9]/g, '');
    if (!cleaned.startsWith('TR') && cleaned.length > 0) {
      cleaned = 'TR' + cleaned;
    }
    // 26 karakterle sınırla
    cleaned = cleaned.slice(0, 26);
    // 4'erli bloklar
    const parts = cleaned.match(/.{1,4}/g);
    return parts ? parts.join(' ') : cleaned;
  };

  const handleIbanChange = (val: string) => {
    const formatted = formatIbanInput(val);
    setAliciIban(formatted);

    // Otomatik Demo Alıcı Eşleme Simülasyonu
    if (formatted.length >= 10 && !aliciAdSoyad) {
      if (formatted.includes('0062') || formatted.includes('62')) {
        setAliciAdSoyad('Ahmet Yılmaz');
      } else if (formatted.includes('0015') || formatted.includes('15')) {
        setAliciAdSoyad('Ayşe Kaya');
      } else {
        setAliciAdSoyad('ZDES Sanal Mağaza');
      }
    }
  };

  const handleQuickAmount = (val: number) => {
    setTutar(val.toString());
  };

  const handleDevamEt = () => {
    const numTutar = parseFloat(tutar.replace(',', '.'));
    if (isNaN(numTutar) || numTutar <= 0) {
      Alert.alert('Geçersiz Tutar', 'Lütfen geçerli bir transfer tutarı giriniz.');
      return;
    }

    if (hesapOzeti && numTutar > hesapOzeti.bakiye) {
      Alert.alert(
        'Yetersiz Bakiye',
        `Kullanılabilir bakiyeniz: ${hesapOzeti.bakiye.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL`
      );
      return;
    }

    if (!aliciIban.trim() || aliciIban.trim().length < 10) {
      Alert.alert('Eksik Bilgi', 'Lütfen geçerli bir alıcı IBAN veya Kolay Adres giriniz.');
      return;
    }

    if (!aliciAdSoyad.trim()) {
      Alert.alert('Eksik Bilgi', 'Lütfen alıcı ad ve soyad bilgisini giriniz.');
      return;
    }

    // Onay modalını aç
    setOnayModalAcik(true);
  };

  const handleOnaylaVeGonder = async () => {
    const numTutar = parseFloat(tutar.replace(',', '.'));
    setIslemde(true);

    try {
      const sonuc = await BankaApi.sendFastTransfer({
        musteriId: hesapOzeti?.id ?? 1,
        aliciIbanVeyaHesap: aliciIban.replace(/\s+/g, ''),
        aliciAdSoyad: aliciAdSoyad.trim(),
        tutar: numTutar,
        aciklama: aciklama.trim() || 'FAST Para Transferi',
        kaynakHesapNo: hesapOzeti?.hesapNo ?? '12345678',
      });

      setOnayModalAcik(false);
      setIslemde(false);

      // Başarılı Dekont Ekranına Yönlendir
      navigation.navigate('Receipt', { receipt: sonuc.dekont });
    } catch (err: any) {
      setIslemde(false);
      Alert.alert('İşlem Başarısız', err?.message || 'Transfer gerçekleştirilemedi.');
    }
  };

  const formatCurrency = (val?: number) => {
    if (val === undefined || isNaN(val)) return '0,00 TL';
    return val.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' TL';
  };

  return (
    <KeyboardAvoidingView
      behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
      style={styles.keyboardAvoid}
    >
      <ZiraatHeader
        title="FAST Para Transferi"
        showBack={true}
        onBack={() => navigation.goBack()}
      />

      <ScrollView
        contentContainerStyle={[
          styles.scrollBody,
          { paddingBottom: Math.max(insets.bottom, 24) + 60 },
        ]}
        showsVerticalScrollIndicator={false}
        keyboardShouldPersistTaps="handled"
      >
        {/* Gönderen Hesap Kartı */}
        <View style={styles.sourceCard}>
          <View style={styles.sourceCardHeader}>
            <Text style={styles.sourceCardLabel}>GÖNDEREN HESAP</Text>
            <View style={styles.sourceTag}>
              <Text style={styles.sourceTagText}>Vadesiz TL</Text>
            </View>
          </View>
          <Text style={styles.sourceAccountName}>{hesapOzeti?.adSoyad ?? 'Can Demir'}</Text>
          <Text style={styles.sourceIban}>
            {hesapOzeti?.iban ?? 'TR33 0001 0000 0000 0012 3456 78'}
          </Text>
          <View style={styles.sourceBalanceRow}>
            <Text style={styles.sourceBalanceLabel}>Kullanılabilir Bakiye:</Text>
            <Text
              style={styles.sourceBalanceValue}
              numberOfLines={1}
              adjustsFontSizeToFit
              minimumFontScale={0.7}
            >
              {formatCurrency(hesapOzeti?.bakiye)}
            </Text>
          </View>
        </View>

        {/* 7/24 FAST Bilgi Banner'ı */}
        <View style={styles.fastBanner}>
          <View style={styles.fastIconWrapper}>
            <Ionicons name="flash" size={18} color="#FFFFFF" />
          </View>
          <View style={{ flex: 1, marginLeft: 10 }}>
            <Text style={styles.fastBannerTitle}>7/24 Kesintisiz FAST Transfer</Text>
            <Text style={styles.fastBannerSub}>
              Fon aktarımı anında alıcı hesaba geçer. İşlem Masrafı: 0,00 TL
            </Text>
          </View>
        </View>

        {/* Alıcı Seçim Sekmeleri */}
        <View style={styles.tabContainer}>
          <Pressable
            onPress={() => setAliciTipi('iban')}
            style={[styles.tabButton, aliciTipi === 'iban' && styles.tabButtonActive]}
            accessibilityRole="tab"
          >
            <Ionicons
              name="card-outline"
              size={16}
              color={aliciTipi === 'iban' ? ZiraatColors.primary : ZiraatColors.textSecondary}
            />
            <Text style={[styles.tabText, aliciTipi === 'iban' && styles.tabTextActive]}>
              IBAN ile Transfer
            </Text>
          </Pressable>

          <Pressable
            onPress={() => setAliciTipi('kolay')}
            style={[styles.tabButton, aliciTipi === 'kolay' && styles.tabButtonActive]}
            accessibilityRole="tab"
          >
            <Ionicons
              name="phone-portrait-outline"
              size={16}
              color={aliciTipi === 'kolay' ? ZiraatColors.primary : ZiraatColors.textSecondary}
            />
            <Text style={[styles.tabText, aliciTipi === 'kolay' && styles.tabTextActive]}>
              Kolay Adres (KOLAS)
            </Text>
          </Pressable>
        </View>

        {/* Form Alanları */}
        <View style={styles.formCard}>
          <ZiraatInput
            label={aliciTipi === 'iban' ? 'Alıcı IBAN' : 'Alıcı Telefon / TCKN'}
            placeholder={aliciTipi === 'iban' ? 'TR00 0000 0000 0000 0000 0000 00' : '05XX XXX XX XX'}
            value={aliciIban}
            onChangeText={handleIbanChange}
            autoCapitalize="characters"
            keyboardType={aliciTipi === 'iban' ? 'default' : 'phone-pad'}
            showClearButton
          />

          <ZiraatInput
            label="Alıcı Ad Soyad / Ticari Unvan"
            placeholder="Örn: Ahmet Yılmaz"
            value={aliciAdSoyad}
            onChangeText={setAliciAdSoyad}
            autoCapitalize="words"
            maxLength={50}
            showClearButton
          />

          {/* Tutar Girişi (Ekstrem taşma korumalı) */}
          <ZiraatInput
            label="Transfer Tutarı (TL)"
            placeholder="0,00"
            value={tutar}
            onChangeText={(val) => setTutar(val.replace(/[^0-9,.]/g, ''))}
            keyboardType="decimal-pad"
            maxLength={14}
            showClearButton
          />

          {/* Hızlı Tutar Çipleri */}
          <Text style={styles.quickChipsTitle}>Hızlı Tutarlar</Text>
          <View style={styles.quickChipsRow}>
            {QUICK_AMOUNTS.map((amt) => {
              const isSelected = tutar === amt.toString();
              return (
                <Pressable
                  key={amt}
                  onPress={() => handleQuickAmount(amt)}
                  style={[styles.chip, isSelected && styles.chipActive]}
                  accessibilityRole="button"
                >
                  <Text style={[styles.chipText, isSelected && styles.chipTextActive]}>
                    +{amt} TL
                  </Text>
                </Pressable>
              );
            })}
          </View>

          {/* Açıklama */}
          <ZiraatInput
            label="Açıklama (İsteğe Bağlı)"
            placeholder="Transfer açıklaması yazınız"
            value={aciklama}
            onChangeText={setAciklama}
            maxLength={100}
            showClearButton
          />

          {/* Devam Et Butonu */}
          <ZiraatButton
            title="Devam Et"
            onPress={handleDevamEt}
            size="lg"
            style={{ marginTop: 12 }}
          />
        </View>
      </ScrollView>

      {/* ==================================================================== */}
      {/* Onay Bottom Sheet Modalı */}
      {/* ==================================================================== */}
      <Modal
        visible={onayModalAcik}
        animationType="slide"
        transparent={true}
        onRequestClose={() => setOnayModalAcik(false)}
      >
        <View style={styles.modalOverlay}>
          <View
            style={[
              styles.modalSheet,
              { paddingBottom: Math.max(insets.bottom, 24) + 16 },
            ]}
          >
            <View style={styles.sheetHandle} />

            <View style={styles.sheetHeader}>
              <View style={styles.sheetBadge}>
                <Ionicons name="shield-checkmark" size={24} color={ZiraatColors.primary} />
              </View>
              <Text style={styles.sheetTitle}>Transfer Onayı</Text>
              <Text style={styles.sheetSub}>
                Lütfen transfer detaylarını kontrol ederek onaylayınız.
              </Text>
            </View>

            <View style={styles.summaryCard}>
              <View style={styles.summaryRow}>
                <Text style={styles.summaryLabel}>Gönderen:</Text>
                <Text style={styles.summaryValue}>{hesapOzeti?.adSoyad ?? 'Can Demir'}</Text>
              </View>

              <View style={styles.summaryRow}>
                <Text style={styles.summaryLabel}>Alıcı:</Text>
                <Text style={styles.summaryValue}>{aliciAdSoyad}</Text>
              </View>

              <View style={styles.summaryRow}>
                <Text style={styles.summaryLabel}>Alıcı IBAN:</Text>
                <Text style={styles.summaryValueMonospace}>{aliciIban}</Text>
              </View>

              <View style={styles.summaryRow}>
                <Text style={styles.summaryLabel}>Transfer Tipi:</Text>
                <View style={styles.fastTag}>
                  <Ionicons name="flash" size={12} color="#FFFFFF" />
                  <Text style={styles.fastTagText}>7/24 FAST</Text>
                </View>
              </View>

              <View style={styles.summaryRow}>
                <Text style={styles.summaryLabel}>İşlem Masrafı:</Text>
                <Text style={[styles.summaryValue, { color: ZiraatColors.income, fontWeight: '700' }]}>
                  0,00 TL (Ücretsiz)
                </Text>
              </View>

              <View style={styles.summaryDivider} />

              <View style={styles.summaryRowLarge}>
                <Text style={styles.summaryLabelLarge}>Toplam Tutar:</Text>
                <Text style={styles.summaryValueLarge}>
                  {formatCurrency(parseFloat(tutar.replace(',', '.') || '0'))}
                </Text>
              </View>
            </View>

            <View style={styles.modalButtons}>
              <ZiraatButton
                title={islemde ? 'Transfer İletiliyor...' : 'İşlemi Onayla ve Gönder'}
                onPress={handleOnaylaVeGonder}
                loading={islemde}
                size="lg"
              />
              <Pressable
                onPress={() => setOnayModalAcik(false)}
                style={styles.cancelButton}
                disabled={islemde}
                accessibilityRole="button"
              >
                <Text style={styles.cancelButtonText}>Vazgeç</Text>
              </Pressable>
            </View>
          </View>
        </View>
      </Modal>
    </KeyboardAvoidingView>
  );
};

const styles = StyleSheet.create({
  keyboardAvoid: {
    flex: 1,
    backgroundColor: ZiraatColors.background,
  },
  scrollBody: {
    paddingHorizontal: 16,
    paddingTop: 16,
  },
  sourceCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 14,
  },
  sourceCardHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 6,
  },
  sourceCardLabel: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.textMuted,
    letterSpacing: 0.8,
  },
  sourceTag: {
    backgroundColor: ZiraatColors.primaryLight,
    paddingHorizontal: 8,
    paddingVertical: 2,
    borderRadius: 6,
  },
  sourceTagText: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.primaryDark,
  },
  sourceAccountName: {
    fontSize: 16,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  sourceIban: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  sourceBalanceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 10,
    paddingTop: 10,
    borderTopWidth: 1,
    borderTopColor: ZiraatColors.divider,
  },
  sourceBalanceLabel: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
  },
  sourceBalanceValue: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.income,
  },
  fastBanner: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#E8F5E9',
    borderRadius: 12,
    padding: 12,
    marginBottom: 16,
    borderWidth: 1,
    borderColor: 'rgba(16, 124, 65, 0.2)',
  },
  fastIconWrapper: {
    width: 32,
    height: 32,
    borderRadius: 16,
    backgroundColor: ZiraatColors.income,
    alignItems: 'center',
    justifyContent: 'center',
  },
  fastBannerTitle: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.income,
  },
  fastBannerSub: {
    fontSize: 11,
    color: '#2E7D32',
    marginTop: 2,
  },
  tabContainer: {
    flexDirection: 'row',
    backgroundColor: '#E5E5EA',
    borderRadius: 10,
    padding: 3,
    marginBottom: 16,
  },
  tabButton: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 10,
    borderRadius: 8,
    minHeight: 44, // 44px dokunma hedefi
  },
  tabButtonActive: {
    backgroundColor: '#FFFFFF',
    ...ZiraatShadows.card,
  },
  tabText: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
    marginLeft: 6,
  },
  tabTextActive: {
    color: ZiraatColors.primary,
  },
  formCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 18,
    ...ZiraatShadows.card,
  },
  quickChipsTitle: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
    marginBottom: 8,
    marginTop: -4,
  },
  quickChipsRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  chip: {
    flex: 1,
    minHeight: 44, // 44px
    backgroundColor: ZiraatColors.surfaceSecondary,
    borderRadius: 10,
    alignItems: 'center',
    justifyContent: 'center',
    marginHorizontal: 3,
    borderWidth: 1,
    borderColor: ZiraatColors.divider,
  },
  chipActive: {
    backgroundColor: ZiraatColors.primaryLight,
    borderColor: ZiraatColors.primary,
  },
  chipText: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  chipTextActive: {
    color: ZiraatColors.primaryDark,
    fontWeight: '700',
  },
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.5)',
    justifyContent: 'flex-end',
  },
  modalSheet: {
    backgroundColor: '#FFFFFF',
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    paddingHorizontal: 20,
    paddingTop: 12,
    ...ZiraatShadows.bottomSheet,
  },
  sheetHandle: {
    width: 40,
    height: 5,
    borderRadius: 2.5,
    backgroundColor: '#D1D1D6',
    alignSelf: 'center',
    marginBottom: 14,
  },
  sheetHeader: {
    alignItems: 'center',
    marginBottom: 16,
  },
  sheetBadge: {
    width: 48,
    height: 48,
    borderRadius: 24,
    backgroundColor: ZiraatColors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 8,
  },
  sheetTitle: {
    fontSize: 20,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  sheetSub: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
    textAlign: 'center',
  },
  summaryCard: {
    backgroundColor: ZiraatColors.surfaceSecondary,
    borderRadius: 14,
    padding: 16,
    marginBottom: 20,
  },
  summaryRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    paddingVertical: 6,
  },
  summaryLabel: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
    width: 105,
    flexShrink: 0,
  },
  summaryValue: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.text,
    flex: 1,
    minWidth: 0,
    textAlign: 'right',
  },
  summaryValueMonospace: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.text,
    fontFamily: 'monospace',
    flex: 1,
    minWidth: 0,
    textAlign: 'right',
  },
  fastTag: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.income,
    paddingHorizontal: 8,
    paddingVertical: 2,
    borderRadius: 6,
  },
  fastTagText: {
    fontSize: 11,
    fontWeight: '700',
    color: '#FFFFFF',
    marginLeft: 4,
  },
  summaryDivider: {
    height: 1,
    backgroundColor: ZiraatColors.divider,
    marginVertical: 10,
  },
  summaryRowLarge: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  summaryLabelLarge: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  summaryValueLarge: {
    fontSize: 20,
    fontWeight: '800',
    color: ZiraatColors.primary,
  },
  modalButtons: {
    gap: 10,
  },
  cancelButton: {
    minHeight: 44, // 44px
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 4,
  },
  cancelButtonText: {
    fontSize: 15,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
  },
});

export default FastTransferScreen;
