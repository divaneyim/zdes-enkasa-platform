/**
 * S04: Enkasa Mobil Kartlarım & Borç Ödeme Ekranı (CardsScreen)
 * - Enkasa Kart Combo Görsel Kart Bileşeni
 * - İnternet Alışverişi Yetki Switch'i
 * - Limit, Güncel Dönem Borcu ve Asgari Tutar İstatistikleri
 * - Borç Ödeme Bottom Sheet Çekmecesi:
 *     - [Dönem Borcunun Tamamı]
 *     - [Asgari Tutar]
 *     - [Farklı Tutar]
 * - İşlem Sonunda Enkasa Dekont Ekranına Yönlendirme
 */

import React, { useState, useEffect, useCallback } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Pressable,
  Switch,
  Modal,
  Alert,
  Platform,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useNavigation } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import { ZiraatColors, ZiraatMetrics, ZiraatTypography, ZiraatShadows } from '../constants/ZiraatTheme';
import { ZiraatHeader } from '../components/ZiraatHeader';
import { ZiraatButton } from '../components/ZiraatButton';
import { ZiraatInput } from '../components/ZiraatInput';
import { BankCardVisual } from '../components/BankCardVisual';
import { BankaApi } from '../services/bankaApi';
import { HesapOzetiResponse } from '../types/banka';

export const CardsScreen: React.FC = () => {
  const navigation = useNavigation<NativeStackNavigationProp<RootStackParamList>>();
  const insets = useSafeAreaInsets();

  const [hesapOzeti, setHesapOzeti] = useState<HesapOzetiResponse | null>(null);
  const [internetYetki, setInternetYetki] = useState(true);
  const [odemeModalAcik, setOdemeModalAcik] = useState(false);
  const [odemeTipi, setOdemeTipi] = useState<'tam' | 'asgari' | 'diger'>('tam');
  const [digerTutar, setDigerTutar] = useState('');
  const [islemde, setIslemde] = useState(false);
  const [kartBilgileriGorunsun, setKartBilgileriGorunsun] = useState(true);
  const [copiedPan, setCopiedPan] = useState<string | null>(null);
  const [refreshing, setRefreshing] = useState(false);

  const loadData = useCallback(async () => {
    try {
      const data = await BankaApi.getHesapOzeti(1);
      setHesapOzeti(data);
      if (data.krediKarti) {
        setInternetYetki(data.krediKarti.internetYetkisi);
      }
    } catch {
      // Mock verisi otomatik yüklenir
    }
  }, []);

  const handleRefresh = async () => {
    setRefreshing(true);
    await loadData();
    setRefreshing(false);
  };

  const handleCopyCard = async (pan: string) => {
    const clean = pan.replace(/\s+/g, '');
    try {
      if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(clean);
      }
    } catch {
      // ignore
    }
    setCopiedPan(pan);
    setTimeout(() => setCopiedPan(null), 2000);
  };

  useEffect(() => {
    loadData();
    const unsubscribe = navigation.addListener('focus', () => {
      loadData();
    });
    return unsubscribe;
  }, [navigation, loadData]);

  const handleToggleInternet = async (val: boolean) => {
    setInternetYetki(val);
    await BankaApi.toggleInternetYetkisi(val);
  };

  const formatCurrency = (val?: number) => {
    if (val === undefined || isNaN(val)) return '0,00 TL';
    return (
      val.toLocaleString('tr-TR', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }) + ' TL'
    );
  };

  const krediKarti = hesapOzeti?.krediKarti;
  const borc = krediKarti?.borc ?? 3420;
  const limit = krediKarti?.limit ?? 50000;
  const kullanilabilir = krediKarti?.kullanilabilirLimit ?? (limit - borc);
  const asgari = krediKarti?.asgariTutar ?? Math.round(borc * 0.2);

  const getSeciliOdemeTutari = (): number => {
    if (odemeTipi === 'tam') return borc;
    if (odemeTipi === 'asgari') return asgari;
    const parsed = parseFloat(digerTutar.replace(',', '.'));
    return isNaN(parsed) ? 0 : parsed;
  };

  const handleBorcOdeOnay = async () => {
    const tutar = getSeciliOdemeTutari();
    if (tutar <= 0) {
      Alert.alert('Geçersiz Tutar', 'Lütfen 0 TL’den büyük bir ödeme tutarı seçiniz.');
      return;
    }

    if (hesapOzeti && tutar > hesapOzeti.bakiye) {
      Alert.alert(
        'Yetersiz Bakiye',
        `Vadesiz hesabınızda yeterli bakiye bulunmuyor. Kullanılabilir bakiye: ${formatCurrency(
          hesapOzeti.bakiye
        )}`
      );
      return;
    }

    setIslemde(true);
    try {
      const sonuc = await BankaApi.payCardDebt({
        musteriId: hesapOzeti?.id ?? 1,
        kartId: krediKarti?.id ?? 101,
        tutar,
        kaynakHesapNo: hesapOzeti?.hesapNo ?? '12345678',
      });

      setOdemeModalAcik(false);
      setIslemde(false);
      await loadData();

      // Dekont Ekranına Yönlendir
      navigation.navigate('Receipt', { receipt: sonuc.dekont });
    } catch (err: any) {
      setIslemde(false);
      Alert.alert('Hata', err?.message || 'Borç ödeme işlemi tamamlanamadı.');
    }
  };

  return (
    <View style={styles.container}>
      <ZiraatHeader title="Kartlarım" />

      <ScrollView
        contentContainerStyle={[
          styles.scrollBody,
          { paddingBottom: Math.max(insets.bottom, 24) + 80 },
        ]}
        showsVerticalScrollIndicator={false}
      >
        {/* Enkasa Kart Combo Görsel Kartı */}
        <BankCardVisual
          cardNumber={krediKarti?.kartNumarasi || '9999 0000 0000 0004'}
          holderName={hesapOzeti?.adSoyad || 'CAN DEMIR'}
          expiry={krediKarti?.sonKullanma || '12/30'}
          cvv={krediKarti?.cvv || '123'}
          showFullDetails={kartBilgileriGorunsun}
          cardType="combo"
        />

        {/* Canlı Senkronizasyon & Bakiye Yenileme Butonu */}
        <Pressable
          onPress={handleRefresh}
          style={styles.syncRefreshButton}
          accessibilityRole="button"
          accessibilityLabel="Kart Borcu ve Bakiyeyi Güncelle"
        >
          <Ionicons
            name={refreshing ? 'sync' : 'refresh'}
            size={18}
            color={ZiraatColors.primary}
          />
          <Text style={styles.syncRefreshText}>
            {refreshing ? 'Banka Servisinden Güncelleniyor...' : 'Canlı Senkronizasyon (ZDES & POS Alışverişleri)'}
          </Text>
        </Pressable>

        {/* 16 Haneli Kart Bilgileri ve Kopyalama Kartı */}
        <View style={styles.cardInfoPanel}>
          <View style={styles.cardInfoPanelHeader}>
            <View style={{ flexDirection: 'row', alignItems: 'center' }}>
              <Ionicons name="card-outline" size={18} color={ZiraatColors.primary} />
              <Text style={styles.cardInfoPanelTitle}>Kart Bilgileri (ZDES / POS)</Text>
            </View>
            <Pressable
              onPress={() => setKartBilgileriGorunsun(!kartBilgileriGorunsun)}
              style={styles.toggleVisibilityBtn}
              accessibilityRole="button"
              accessibilityLabel={kartBilgileriGorunsun ? 'Bilgileri Gizle' : 'Bilgileri Göster'}
            >
              <Ionicons
                name={kartBilgileriGorunsun ? 'eye-off-outline' : 'eye-outline'}
                size={18}
                color={ZiraatColors.textSecondary}
              />
              <Text style={styles.toggleVisibilityText}>
                {kartBilgileriGorunsun ? 'Gizle' : 'Göster'}
              </Text>
            </Pressable>
          </View>

          {/* Enkasa Kart Combo Kredi Kartı */}
          <View style={styles.cardItemRow}>
            <View style={{ flex: 1, marginRight: 10 }}>
              <Text style={styles.cardItemLabel}>Enkasa Kart Combo (Kredi)</Text>
              <Text style={styles.cardItemPan}>
                {kartBilgileriGorunsun
                  ? (krediKarti?.kartNumarasi || '9999 0000 0000 0004')
                  : '9999 •••• •••• 0004'}
              </Text>
              <Text style={styles.cardItemMeta}>
                SKT: {krediKarti?.sonKullanma || '12/30'} • CVV: {kartBilgileriGorunsun ? (krediKarti?.cvv || '123') : '•••'}
              </Text>
            </View>
            <Pressable
              onPress={() => handleCopyCard(krediKarti?.kartNumarasi || '9999 0000 0000 0004')}
              style={styles.copyButton}
              accessibilityRole="button"
              accessibilityLabel="16 Haneli Kredi Kart Numarasını Kopyala"
            >
              <Ionicons
                name={copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? 'checkmark-circle' : 'copy-outline'}
                size={18}
                color={copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? ZiraatColors.income : ZiraatColors.primary}
              />
              <Text
                style={[
                  styles.copyButtonText,
                  copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') && { color: ZiraatColors.income },
                ]}
              >
                {copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? 'Kopyalandı' : 'Kopyala'}
              </Text>
            </Pressable>
          </View>

          {/* Enkasa Kart Debit Banka Kartı */}
          {hesapOzeti?.bankaKarti && (
            <View style={[styles.cardItemRow, { marginTop: 12, borderTopWidth: 1, borderTopColor: '#F0F0F2', paddingTop: 12 }]}>
              <View style={{ flex: 1, marginRight: 10 }}>
                <Text style={[styles.cardItemLabel, { color: ZiraatColors.income }]}>Enkasa Kart (Banka / Debit)</Text>
                <Text style={styles.cardItemPan}>
                  {kartBilgileriGorunsun
                    ? hesapOzeti.bankaKarti.kartNumarasi
                    : '9998 •••• •••• 0005'}
                </Text>
                <Text style={styles.cardItemMeta}>
                  SKT: {hesapOzeti.bankaKarti.sonKullanma || '12/30'} • CVV: {kartBilgileriGorunsun ? (hesapOzeti.bankaKarti.cvv || '123') : '•••'}
                </Text>
              </View>
              <Pressable
                onPress={() => handleCopyCard(hesapOzeti!.bankaKarti!.kartNumarasi)}
                style={styles.copyButton}
                accessibilityRole="button"
                accessibilityLabel="16 Haneli Debit Kart Numarasını Kopyala"
              >
                <Ionicons
                  name={copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? 'checkmark-circle' : 'copy-outline'}
                  size={18}
                  color={copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? ZiraatColors.income : ZiraatColors.primary}
                />
                <Text
                  style={[
                    styles.copyButtonText,
                    copiedPan === hesapOzeti.bankaKarti.kartNumarasi && { color: ZiraatColors.income },
                  ]}
                >
                  {copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? 'Kopyalandı' : 'Kopyala'}
                </Text>
              </Pressable>
            </View>
          )}
        </View>

        {/* Ana Eylem: Borç Öde Butonu */}
        <View style={styles.actionCard}>
          <View style={styles.debtMainRow}>
            <View style={styles.debtLeftCol}>
              <Text style={styles.debtHeaderLabel}>GÜNCEL DÖNEM BORCU</Text>
              <Text
                style={styles.debtHeaderAmount}
                numberOfLines={1}
                adjustsFontSizeToFit
                minimumFontScale={0.7}
              >
                {formatCurrency(borc)}
              </Text>
              <Text style={styles.minDebtText}>Asgari Ödeme: {formatCurrency(asgari)}</Text>
            </View>
            <View style={styles.debtButtonWrapper}>
              <ZiraatButton
                title="Borç Öde"
                onPress={() => setOdemeModalAcik(true)}
                disabled={borc <= 0}
                size="md"
                style={{ paddingHorizontal: 20 }}
              />
            </View>
          </View>
        </View>

        {/* Kart Finansal Limit Özeti */}
        <View style={styles.detailsCard}>
          <Text style={styles.cardSectionTitle}>Limit ve Bakiye Durumu</Text>

          <View style={styles.detailRow}>
            <Text style={styles.detailLabel}>Toplam Kart Limiti</Text>
            <Text style={styles.detailValue}>{formatCurrency(limit)}</Text>
          </View>

          <View style={styles.detailRow}>
            <Text style={styles.detailLabel}>Kullanılabilir Limit</Text>
            <Text style={[styles.detailValue, { color: ZiraatColors.income }]}>
              {formatCurrency(kullanilabilir)}
            </Text>
          </View>

          <View style={styles.detailRow}>
            <Text style={styles.detailLabel}>Hesap Kesim Tarihi</Text>
            <Text style={styles.detailValue}>Her ayın 15'i</Text>
          </View>

          <View style={styles.detailRow}>
            <Text style={styles.detailLabel}>Son Ödeme Tarihi</Text>
            <Text style={[styles.detailValue, { color: ZiraatColors.primary }]}>
              05.11.2026
            </Text>
          </View>
        </View>

        {/* Kart Güvenlik ve Ayarlar */}
        <View style={styles.detailsCard}>
          <Text style={styles.cardSectionTitle}>Kart Ayarları ve Güvenlik</Text>

          <View style={styles.settingRow}>
            <View style={styles.settingLeft}>
              <View style={[styles.settingIconBadge, { backgroundColor: '#E3F2FD' }]}>
                <Ionicons name="globe-outline" size={20} color="#007AFF" />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.settingTitle}>İnternet Alışveriş Yetkisi</Text>
                <Text style={styles.settingSub}>E-Ticaret ve Sanal POS işlemleri</Text>
              </View>
            </View>
            <Switch
              value={internetYetki}
              onValueChange={handleToggleInternet}
              trackColor={{ false: '#E5E5EA', true: ZiraatColors.primary }}
              thumbColor={Platform.OS === 'android' ? '#FFFFFF' : undefined}
            />
          </View>

          <View style={[styles.settingRow, { marginTop: 12 }]}>
            <View style={styles.settingLeft}>
              <View style={[styles.settingIconBadge, { backgroundColor: '#FFF3E0' }]}>
                <Ionicons name="wifi-outline" size={20} color="#FF9500" />
              </View>
              <View style={{ marginLeft: 12 }}>
                <Text style={styles.settingTitle}>Temassız Ödeme</Text>
                <Text style={styles.settingSub}>Şifresiz 1.500 TL limit</Text>
              </View>
            </View>
            <View style={styles.activeTag}>
              <Text style={styles.activeTagText}>Aktif</Text>
            </View>
          </View>
        </View>
      </ScrollView>

      {/* ==================================================================== */}
      {/* Borç Ödeme Modal Çekmecesi */}
      {/* ==================================================================== */}
      <Modal
        visible={odemeModalAcik}
        animationType="slide"
        transparent={true}
        onRequestClose={() => setOdemeModalAcik(false)}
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
              <Text style={styles.sheetTitle}>Kart Borcu Öde</Text>
              <Text style={styles.sheetSub}>
                Ödemeyi gerçekleştireceğiniz tutarı seçiniz.
              </Text>
            </View>

            {/* Kaynak Vadesiz Hesap Gösterimi */}
            <View style={styles.paymentSourceBox}>
              <Text style={styles.paymentSourceLabel}>Ödenecek Hesap (Vadesiz TL)</Text>
              <View style={styles.paymentSourceRow}>
                <Text style={styles.paymentSourceName}>{hesapOzeti?.adSoyad ?? 'Can Demir'}</Text>
                <Text style={styles.paymentSourceBalance}>
                  Bakiye: {formatCurrency(hesapOzeti?.bakiye)}
                </Text>
              </View>
            </View>

            {/* Ödeme Tutarı Seçenekleri */}
            <View style={styles.optionsList}>
              {/* Dönem Borcunun Tamamı */}
              <Pressable
                onPress={() => setOdemeTipi('tam')}
                style={[styles.optionCard, odemeTipi === 'tam' && styles.optionCardActive]}
                accessibilityRole="button"
              >
                <View style={styles.optionLeft}>
                  <View
                    style={[
                      styles.radioCircle,
                      odemeTipi === 'tam' && styles.radioCircleActive,
                    ]}
                  >
                    {odemeTipi === 'tam' && <View style={styles.radioDot} />}
                  </View>
                  <View style={{ marginLeft: 10 }}>
                    <Text style={styles.optionTitle}>Dönem Borcunun Tamamı</Text>
                    <Text style={styles.optionSub}>Faizsiz borç kapatma</Text>
                  </View>
                </View>
                <Text style={styles.optionAmount} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.75}>
                  {formatCurrency(borc)}
                </Text>
              </Pressable>

              {/* Asgari Ödeme Tutarı */}
              <Pressable
                onPress={() => setOdemeTipi('asgari')}
                style={[styles.optionCard, odemeTipi === 'asgari' && styles.optionCardActive]}
                accessibilityRole="button"
              >
                <View style={styles.optionLeft}>
                  <View
                    style={[
                      styles.radioCircle,
                      odemeTipi === 'asgari' && styles.radioCircleActive,
                    ]}
                  >
                    {odemeTipi === 'asgari' && <View style={styles.radioDot} />}
                  </View>
                  <View style={{ marginLeft: 10 }}>
                    <Text style={styles.optionTitle}>Asgari Ödeme Tutarı</Text>
                    <Text style={styles.optionSub}>Gecikmeyi önleyen tutar</Text>
                  </View>
                </View>
                <Text style={styles.optionAmount} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.75}>
                  {formatCurrency(asgari)}
                </Text>
              </Pressable>

              {/* Farklı Bir Tutar */}
              <Pressable
                onPress={() => setOdemeTipi('diger')}
                style={[styles.optionCard, odemeTipi === 'diger' && styles.optionCardActive]}
                accessibilityRole="button"
              >
                <View style={styles.optionLeft}>
                  <View
                    style={[
                      styles.radioCircle,
                      odemeTipi === 'diger' && styles.radioCircleActive,
                    ]}
                  >
                    {odemeTipi === 'diger' && <View style={styles.radioDot} />}
                  </View>
                  <View style={{ marginLeft: 10 }}>
                    <Text style={styles.optionTitle}>Farklı Tutar</Text>
                    <Text style={styles.optionSub}>Ödemek istediğiniz miktar</Text>
                  </View>
                </View>
              </Pressable>
            </View>

            {/* Serbest Tutar Girişi (Farklı Tutar Seçildiğinde) */}
            {odemeTipi === 'diger' && (
              <ZiraatInput
                label="Ödeme Tutarı (TL)"
                placeholder="0,00"
                value={digerTutar}
                onChangeText={(val) => setDigerTutar(val.replace(/[^0-9,.]/g, ''))}
                keyboardType="decimal-pad"
                autoFocus
              />
            )}

            {/* Aksiyon Butonları */}
            <View style={{ marginTop: 14, gap: 10 }}>
              <ZiraatButton
                title={
                  islemde
                    ? 'Borç Ödeniyor...'
                    : `Ödemeyi Tamamla (${formatCurrency(getSeciliOdemeTutari())})`
                }
                onPress={handleBorcOdeOnay}
                loading={islemde}
                size="lg"
              />
              <Pressable
                onPress={() => setOdemeModalAcik(false)}
                style={styles.cancelBtn}
                accessibilityRole="button"
              >
                <Text style={styles.cancelBtnText}>Vazgeç</Text>
              </Pressable>
            </View>
          </View>
        </View>
      </Modal>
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
    paddingTop: 12,
  },
  actionCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 16,
  },
  debtMainRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  debtLeftCol: {
    flex: 1,
    minWidth: 0,
    marginRight: 12,
  },
  debtButtonWrapper: {
    flexShrink: 0,
  },
  debtHeaderLabel: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.textMuted,
    letterSpacing: 0.8,
  },
  debtHeaderAmount: {
    fontSize: 22,
    fontWeight: '800',
    color: ZiraatColors.primary,
    marginTop: 2,
  },
  minDebtText: {
    fontSize: 12,
    color: ZiraatColors.textSecondary,
    marginTop: 2,
  },
  detailsCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 16,
  },
  cardSectionTitle: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.text,
    marginBottom: 12,
  },
  detailRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingVertical: 10,
    borderBottomWidth: 1,
    borderBottomColor: ZiraatColors.divider,
  },
  detailLabel: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
    flexShrink: 0,
    marginRight: 8,
  },
  detailValue: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
    flex: 1,
    textAlign: 'right',
  },
  settingRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    minHeight: 48,
  },
  settingLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  settingIconBadge: {
    width: 36,
    height: 36,
    borderRadius: 18,
    alignItems: 'center',
    justifyContent: 'center',
  },
  settingTitle: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  settingSub: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  activeTag: {
    backgroundColor: ZiraatColors.incomeBg,
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 8,
  },
  activeTagText: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.income,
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
  sheetTitle: {
    fontSize: 20,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  sheetSub: {
    fontSize: 13,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  paymentSourceBox: {
    backgroundColor: ZiraatColors.surfaceSecondary,
    borderRadius: 12,
    padding: 12,
    marginBottom: 14,
  },
  paymentSourceLabel: {
    fontSize: 11,
    fontWeight: '600',
    color: ZiraatColors.textMuted,
  },
  paymentSourceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 4,
  },
  paymentSourceName: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  paymentSourceBalance: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.income,
  },
  optionsList: {
    gap: 10,
    marginBottom: 14,
  },
  optionCard: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: ZiraatColors.surfaceSecondary,
    borderRadius: 12,
    padding: 14,
    borderWidth: 1.5,
    borderColor: 'transparent',
    minHeight: 52, // 44px kuralı
  },
  optionCardActive: {
    borderColor: ZiraatColors.primary,
    backgroundColor: ZiraatColors.primaryLight,
  },
  optionLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
    minWidth: 0,
    marginRight: 8,
  },
  radioCircle: {
    width: 20,
    height: 20,
    borderRadius: 10,
    borderWidth: 2,
    borderColor: ZiraatColors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  radioCircleActive: {
    borderColor: ZiraatColors.primary,
  },
  radioDot: {
    width: 10,
    height: 10,
    borderRadius: 5,
    backgroundColor: ZiraatColors.primary,
  },
  optionTitle: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  optionSub: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  optionAmount: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.primary,
    flexShrink: 0,
    textAlign: 'right',
  },
  cancelBtn: {
    minHeight: 44, // 44px
    alignItems: 'center',
    justifyContent: 'center',
  },
  cancelBtnText: {
    fontSize: 15,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
  },
  syncRefreshButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: '#FFF0F1',
    borderWidth: 1,
    borderColor: 'rgba(227, 10, 23, 0.25)',
    borderRadius: 12,
    paddingVertical: 12,
    paddingHorizontal: 14,
    marginBottom: 14,
    minHeight: 44,
  },
  syncRefreshText: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 8,
    flex: 1,
  },
  cardInfoPanel: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: 16,
    padding: 16,
    marginBottom: 14,
    ...ZiraatShadows.card,
  },
  cardInfoPanelHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  cardInfoPanelTitle: {
    fontSize: 13,
    fontWeight: '800',
    color: ZiraatColors.text,
    marginLeft: 6,
  },
  toggleVisibilityBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    minHeight: 44,
    minWidth: 44,
    paddingHorizontal: 8,
    justifyContent: 'center',
  },
  toggleVisibilityText: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
    marginLeft: 4,
  },
  cardItemRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: '#F8F9FA',
    padding: 12,
    borderRadius: 12,
  },
  cardItemLabel: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.primary,
  },
  cardItemPan: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.text,
    letterSpacing: 1.5,
    marginVertical: 4,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
  },
  cardItemMeta: {
    fontSize: 11,
    fontWeight: '500',
    color: ZiraatColors.textMuted,
  },
  copyButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: '#FFFFFF',
    borderWidth: 1,
    borderColor: ZiraatColors.border,
    borderRadius: 10,
    paddingHorizontal: 12,
    minHeight: 44,
    minWidth: 80,
  },
  copyButtonText: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 6,
  },
});

export default CardsScreen;
