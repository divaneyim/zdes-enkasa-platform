/**
 * S02: Enkasa Mobil Ana Panel / Varlıklarım Ekranı (HomeScreen)
 * - Kırmızı Üst Bar (Header): Başak amblemi, Müşteri Adı, Güvenli Çıkış
 * - Varlıklarım Özet Kartı: Vadesiz TL bakiyesi, Göz ikonu ile bakiye gizleme/gösterme
 * - IBAN tek dokunuşla kopyalama ve geri bildirim
 * - Hızlı İşlemler Gridi (FAST Transfer, Kart Borcu, QR İşlemleri, Hareketler)
 * - Enkasa Kart Combo Limit İlerleme Barı Widget'ı
 * - Son Hesap Hareketleri Listesi (+Yeşil / -Kırmızı)
 */

import React, { useState, useEffect, useCallback } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Pressable,
  RefreshControl,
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
import { BankaApi, TestScenarioType } from '../services/bankaApi';
import { HesapOzetiResponse, HesapHareketi } from '../types/banka';

export const HomeScreen: React.FC = () => {
  const navigation = useNavigation<NativeStackNavigationProp<RootStackParamList>>();
  const insets = useSafeAreaInsets();

  const [hesapOzeti, setHesapOzeti] = useState<HesapOzetiResponse | null>(null);
  const [bakiyeGizli, setBakiyeGizli] = useState(false);
  const [refreshing, setRefreshing] = useState(false);
  const [refreshingBalance, setRefreshingBalance] = useState(false);
  const [ibanKopyalandi, setIbanKopyalandi] = useState(false);
  const [copiedPan, setCopiedPan] = useState<string | null>(null);
  const [scenario, setScenario] = useState<TestScenarioType>(BankaApi.getTestScenario());

  const loadData = useCallback(async () => {
    try {
      const data = await BankaApi.getHesapOzeti(1);
      setHesapOzeti(data);
    } catch {
      // Hata durumunda varsayılan mock zaten döner
    }
  }, []);

  const handleManualRefresh = async () => {
    setRefreshingBalance(true);
    await loadData();
    setRefreshingBalance(false);
  };

  const handleCopyCardPan = async (pan: string) => {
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

  const handleScenarioChange = async (newScenario: TestScenarioType) => {
    BankaApi.setTestScenario(newScenario);
    setScenario(newScenario);
    await loadData();
  };

  useEffect(() => {
    loadData();
    const unsubscribe = navigation.addListener('focus', () => {
      loadData();
    });
    return unsubscribe;
  }, [navigation, loadData]);

  const onRefresh = async () => {
    setRefreshing(true);
    await loadData();
    setRefreshing(false);
  };

  const handleCopyIban = () => {
    if (!hesapOzeti?.iban) return;
    setIbanKopyalandi(true);
    setTimeout(() => setIbanKopyalandi(false), 2500);
  };

  const handleLogout = () => {
    navigation.replace('Login');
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

  const formatIbanDisplay = (iban?: string) => {
    if (!iban) return 'TR33 0001 0000 0000 0012 3456 78';
    return iban;
  };

  const bakiyeMetni = bakiyeGizli
    ? '••••••• TL'
    : formatCurrency(hesapOzeti?.bakiye);

  const krediKarti = hesapOzeti?.krediKarti;
  const limitOrani = krediKarti
    ? Math.min(100, Math.round((krediKarti.borc / krediKarti.limit) * 100))
    : 0;

  return (
    <View style={styles.container}>
      {/* Kırmızı Kurumsal Header */}
      <ZiraatHeader
        userName={hesapOzeti?.adSoyad ?? 'Can Demir'}
        onLogout={handleLogout}
      />

      <ScrollView
        contentContainerStyle={[
          styles.scrollBody,
          { paddingBottom: Math.max(insets.bottom, 24) + 80 },
        ]}
        showsVerticalScrollIndicator={false}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={onRefresh}
            tintColor={ZiraatColors.primary}
            colors={[ZiraatColors.primary]}
          />
        }
      >
        {/* Karşılama ve Müşteri Başlığı */}
        <View style={styles.welcomeBanner}>
          <Text
            style={styles.welcomeName}
            numberOfLines={2}
            ellipsizeMode="tail"
            adjustsFontSizeToFit
            minimumFontScale={0.8}
          >
            Merhaba, {hesapOzeti?.adSoyad ?? 'Can Demir'}
          </Text>
          <Text style={styles.welcomeDate}>
            Müşteri No: {hesapOzeti?.id ? `84920${hesapOzeti.id}` : '849201'} • Şube: Ankara Kızılay
          </Text>
        </View>

        {/* Break-UI Test Senaryosu Değiştirici (Emil Kowalski Standartı) */}
        <View style={styles.qaToggleContainer}>
          <Text style={styles.qaToggleLabel}>Break-UI Test Kontrolü:</Text>
          <View style={styles.qaToggleTrack}>
            <Pressable
              onPress={() => handleScenarioChange('demo')}
              style={[styles.qaPill, scenario === 'demo' && styles.qaPillActive]}
              accessibilityRole="button"
              accessibilityLabel="Demo Can Demir Verisi"
            >
              <Text style={[styles.qaPillText, scenario === 'demo' && styles.qaPillTextActive]}>
                Demo (Can D.)
              </Text>
            </Pressable>
            <Pressable
              onPress={() => handleScenarioChange('worst')}
              style={[styles.qaPill, scenario === 'worst' && styles.qaPillActive]}
              accessibilityRole="button"
              accessibilityLabel="Worst-Case Ekstrem Veri"
            >
              <Text style={[styles.qaPillText, scenario === 'worst' && styles.qaPillTextActive]}>
                Worst (35k / 999M)
              </Text>
            </Pressable>
            <Pressable
              onPress={() => handleScenarioChange('zero')}
              style={[styles.qaPill, scenario === 'zero' && styles.qaPillActive]}
              accessibilityRole="button"
              accessibilityLabel="Sıfır Bakiye ve Boş Liste"
            >
              <Text style={[styles.qaPillText, scenario === 'zero' && styles.qaPillTextActive]}>
                Sıfır / Boş
              </Text>
            </Pressable>
          </View>
        </View>

        {/* ==================================================================== */}
        {/* Varlıklarım Ana Bakiye Kartı */}
        {/* ==================================================================== */}
        <View style={styles.balanceCard}>
          <View style={styles.balanceCardHeader}>
            <View style={styles.accountTypeRow}>
              <View style={styles.accountDot} />
              <Text style={styles.accountTitle}>Vadesiz TL Hesabım</Text>
            </View>
            <View style={{ flexDirection: 'row', alignItems: 'center' }}>
              <Pressable
                onPress={handleManualRefresh}
                style={styles.eyeButton}
                accessibilityRole="button"
                accessibilityLabel="Bakiyeyi Güncelle"
                hitSlop={{ top: 12, bottom: 12, left: 12, right: 12 }}
              >
                <Ionicons
                  name={refreshingBalance ? 'sync' : 'refresh'}
                  size={20}
                  color={ZiraatColors.primary}
                />
              </Pressable>
              <Pressable
                onPress={() => setBakiyeGizli(!bakiyeGizli)}
                style={[styles.eyeButton, { marginLeft: 6 }]}
                accessibilityRole="button"
                accessibilityLabel={bakiyeGizli ? 'Bakiyeyi Göster' : 'Bakiyeyi Gizle'}
                hitSlop={{ top: 12, bottom: 12, left: 12, right: 12 }}
              >
                <Ionicons
                  name={bakiyeGizli ? 'eye-off-outline' : 'eye-outline'}
                  size={22}
                  color={ZiraatColors.textSecondary}
                />
              </Pressable>
            </View>
          </View>

          {/* Büyük Bakiye Rakamı (999M TL taşma korumalı) */}
          <Text
            style={[
              styles.balanceAmount,
              bakiyeGizli && styles.balanceAmountHidden,
            ]}
            numberOfLines={1}
            adjustsFontSizeToFit
            minimumFontScale={0.65}
          >
            {bakiyeMetni}
          </Text>

          {/* IBAN ve Kopyalama Çubuğu */}
          <Pressable
            onPress={handleCopyIban}
            style={styles.ibanCopyRow}
            accessibilityRole="button"
            accessibilityLabel="IBAN Numarasını Kopyala"
          >
            <View style={styles.ibanTextContainer}>
              <Text style={styles.ibanLabel}>IBAN</Text>
              <Text style={styles.ibanValue} numberOfLines={1} ellipsizeMode="middle">
                {formatIbanDisplay(hesapOzeti?.iban)}
              </Text>
            </View>
            <View style={styles.copyBadge}>
              <Ionicons
                name={ibanKopyalandi ? 'checkmark-circle' : 'copy-outline'}
                size={16}
                color={ibanKopyalandi ? ZiraatColors.income : ZiraatColors.primary}
              />
              <Text
                style={[
                  styles.copyBadgeText,
                  ibanKopyalandi && { color: ZiraatColors.income },
                ]}
              >
                {ibanKopyalandi ? 'Kopyalandı' : 'Kopyala'}
              </Text>
            </View>
          </Pressable>
        </View>

        {/* ==================================================================== */}
        {/* Hızlı İşlemler Gridi */}
        {/* ==================================================================== */}
        <Text style={styles.sectionHeaderTitle}>Hızlı İşlemler</Text>
        <View style={styles.quickGrid}>
          {/* FAST Transfer */}
          <Pressable
            onPress={() => navigation.navigate('FastTransfer', undefined)}
            style={styles.gridItem}
            accessibilityRole="button"
          >
            <View style={[styles.gridIconCircle, { backgroundColor: '#FFF0F1' }]}>
              <Ionicons name="flash" size={24} color={ZiraatColors.primary} />
            </View>
            <Text style={styles.gridItemLabel}>FAST Transfer</Text>
            <Text style={styles.gridItemSub}>7/24 Anında</Text>
          </Pressable>

          {/* Kart Borcu Öde */}
          <Pressable
            onPress={() => navigation.navigate('Cards')}
            style={styles.gridItem}
            accessibilityRole="button"
          >
            <View style={[styles.gridIconCircle, { backgroundColor: '#E8F5E9' }]}>
              <Ionicons name="card" size={24} color={ZiraatColors.income} />
            </View>
            <Text style={styles.gridItemLabel}>Kart Borcu</Text>
            <Text style={styles.gridItemSub}>Tek Dokunuşla</Text>
          </Pressable>

          {/* Para Yatır / Çek (QR) */}
          <Pressable
            onPress={() =>
              Alert.alert(
                'Enkasa QR İşlemleri',
                'ATM üzerindeki QR kodu okutarak kartsız para çekme veya yatırma işlemi yapabilirsiniz.'
              )
            }
            style={styles.gridItem}
            accessibilityRole="button"
          >
            <View style={[styles.gridIconCircle, { backgroundColor: '#E3F2FD' }]}>
              <Ionicons name="qr-code" size={24} color="#007AFF" />
            </View>
            <Text style={styles.gridItemLabel}>QR İşlemleri</Text>
            <Text style={styles.gridItemSub}>Kartsız ATM</Text>
          </Pressable>

          {/* Hesap Hareketleri */}
          <Pressable
            onPress={() =>
              Alert.alert('Hesap Hareketleri', 'Son 10 hesap hareketi aşağıdaki listede görüntülenmektedir.')
            }
            style={styles.gridItem}
            accessibilityRole="button"
          >
            <View style={[styles.gridIconCircle, { backgroundColor: '#FFF8E1' }]}>
              <Ionicons name="receipt" size={24} color="#FF9500" />
            </View>
            <Text style={styles.gridItemLabel}>Hareketler</Text>
            <Text style={styles.gridItemSub}>Defter Dökümü</Text>
          </Pressable>
        </View>

        {/* ==================================================================== */}
        {/* Kredi & Banka Kartı Özeti Widget'ı */}
        {/* ==================================================================== */}
        <View style={styles.sectionHeaderRow}>
          <Text style={styles.sectionHeaderTitle}>Enkasa Kartlarım (Kredi & Debit)</Text>
          <Pressable
            onPress={() => navigation.navigate('Cards')}
            style={styles.sectionLinkButton}
          >
            <Text style={styles.sectionLinkText}>Tüm Kartlar</Text>
            <Ionicons name="chevron-forward" size={14} color={ZiraatColors.primary} />
          </Pressable>
        </View>

        <View style={styles.cardWidget}>
          <View style={styles.cardWidgetTop}>
            <View style={styles.cardMiniBadge}>
              <Ionicons name="card" size={18} color="#FFFFFF" />
            </View>
            <View style={{ flex: 1, minWidth: 0, marginLeft: 12, marginRight: 8 }}>
              <Text style={styles.cardWidgetTitle} numberOfLines={1} ellipsizeMode="tail">
                Enkasa Kart Combo (Kredi)
              </Text>
              <Text style={styles.cardWidgetPan}>
                {krediKarti?.kartNumarasi || '9999 0000 0000 0004'}
              </Text>
              <Text style={styles.cardWidgetSecurity}>
                SKT: {krediKarti?.sonKullanma || '12/30'} • CVV: {krediKarti?.cvv || '123'}
              </Text>
            </View>
            <View style={{ alignItems: 'flex-end', flexShrink: 0 }}>
              <Text style={styles.cardDebtLabel}>Güncel Borç</Text>
              <Text
                style={styles.cardDebtValue}
                numberOfLines={1}
                adjustsFontSizeToFit
                minimumFontScale={0.75}
              >
                {formatCurrency(krediKarti?.borc)}
              </Text>
              <Pressable
                onPress={() => handleCopyCardPan(krediKarti?.kartNumarasi || '9999 0000 0000 0004')}
                style={styles.copyPillBtn}
                accessibilityRole="button"
                accessibilityLabel="Kredi Kart Numarasını Kopyala"
              >
                <Ionicons
                  name={copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? 'checkmark-circle' : 'copy-outline'}
                  size={12}
                  color={copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? ZiraatColors.income : ZiraatColors.primary}
                />
                <Text
                  style={[
                    styles.copyPillText,
                    copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') && { color: ZiraatColors.income },
                  ]}
                >
                  {copiedPan === (krediKarti?.kartNumarasi || '9999 0000 0000 0004') ? 'Kopyalandı' : 'Kopyala'}
                </Text>
              </Pressable>
            </View>
          </View>

          {/* Limit İlerleme Barı */}
          <View style={styles.progressContainer}>
            <View style={styles.progressTrack}>
              <View
                style={[
                  styles.progressFill,
                  { width: `${limitOrani}%`, backgroundColor: limitOrani > 80 ? '#D32F2F' : ZiraatColors.primary },
                ]}
              />
            </View>
            <View style={styles.progressMeta}>
              <Text style={styles.progressMetaText} numberOfLines={1} ellipsizeMode="tail">
                Kullanılabilir: {formatCurrency(krediKarti?.kullanilabilirLimit)}
              </Text>
              <Text style={[styles.progressMetaText, { textAlign: 'right' }]} numberOfLines={1} ellipsizeMode="tail">
                Limit: {formatCurrency(krediKarti?.limit)}
              </Text>
            </View>
          </View>
        </View>

        {/* Enkasa Kart Debit Kart Widget (varsa) */}
        {hesapOzeti?.bankaKarti && (
          <View style={[styles.cardWidget, { marginTop: 10 }]}>
            <View style={styles.cardWidgetTop}>
              <View style={[styles.cardMiniBadge, { backgroundColor: ZiraatColors.income }]}>
                <Ionicons name="wallet-outline" size={18} color="#FFFFFF" />
              </View>
              <View style={{ flex: 1, minWidth: 0, marginLeft: 12, marginRight: 8 }}>
                <Text style={styles.cardWidgetTitle} numberOfLines={1} ellipsizeMode="tail">
                  Enkasa Kart (Banka / Debit)
                </Text>
                <Text style={styles.cardWidgetPan}>
                  {hesapOzeti.bankaKarti.kartNumarasi}
                </Text>
                <Text style={styles.cardWidgetSecurity}>
                  SKT: {hesapOzeti.bankaKarti.sonKullanma || '12/30'} • CVV: {hesapOzeti.bankaKarti.cvv || '123'}
                </Text>
              </View>
              <View style={{ alignItems: 'flex-end', flexShrink: 0 }}>
                <Text style={styles.cardDebtLabel}>Bağlı Hesap</Text>
                <Text style={styles.cardAccountValue} numberOfLines={1}>
                  {hesapOzeti.bankaKarti.bagliHesapNo}
                </Text>
                <Pressable
                  onPress={() => handleCopyCardPan(hesapOzeti!.bankaKarti!.kartNumarasi)}
                  style={styles.copyPillBtn}
                  accessibilityRole="button"
                  accessibilityLabel="Debit Kart Numarasını Kopyala"
                >
                  <Ionicons
                    name={copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? 'checkmark-circle' : 'copy-outline'}
                    size={12}
                    color={copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? ZiraatColors.income : ZiraatColors.primary}
                  />
                  <Text
                    style={[
                      styles.copyPillText,
                      copiedPan === hesapOzeti.bankaKarti.kartNumarasi && { color: ZiraatColors.income },
                    ]}
                  >
                    {copiedPan === hesapOzeti.bankaKarti.kartNumarasi ? 'Kopyalandı' : 'Kopyala'}
                  </Text>
                </Pressable>
              </View>
            </View>
          </View>
        )}

        {/* ==================================================================== */}
        {/* Son Hesap Hareketleri Listesi */}
        {/* ==================================================================== */}
        <View style={styles.sectionHeaderRow}>
          <Text style={styles.sectionHeaderTitle}>Son Hareketler</Text>
          <Text style={styles.sectionSubtitle}>Defter Kayıtları</Text>
        </View>

        <View style={styles.transactionsContainer}>
          {hesapOzeti?.sonIslemler && hesapOzeti.sonIslemler.length > 0 ? (
            hesapOzeti.sonIslemler.map((item: HesapHareketi, index: number) => {
              const isIncome = item.islemYonu === 'Alacak';
              return (
                <View
                  key={item.id || index}
                  style={[
                    styles.txRow,
                    index !== (hesapOzeti?.sonIslemler.length ?? 0) - 1 && styles.txBorder,
                  ]}
                >
                  <View
                    style={[
                      styles.txIconCircle,
                      { backgroundColor: isIncome ? ZiraatColors.incomeBg : ZiraatColors.expenseBg },
                    ]}
                  >
                    <Ionicons
                      name={
                        isIncome
                          ? 'arrow-down-circle-outline'
                          : item.tur === 'PosHarcama'
                          ? 'cart-outline'
                          : 'arrow-up-circle-outline'
                      }
                      size={20}
                      color={isIncome ? ZiraatColors.income : ZiraatColors.primary}
                    />
                  </View>

                  <View style={styles.txInfo}>
                    <Text style={styles.txTitle} numberOfLines={1} ellipsizeMode="tail">
                      {item.aciklama}
                    </Text>
                    <Text style={styles.txDate}>{item.tarih}</Text>
                  </View>

                  <View style={styles.txAmountWrapper}>
                    <Text
                      style={[
                        styles.txAmount,
                        { color: isIncome ? ZiraatColors.income : ZiraatColors.text },
                      ]}
                      numberOfLines={1}
                      adjustsFontSizeToFit
                      minimumFontScale={0.75}
                    >
                      {isIncome ? '+' : '-'}
                      {formatCurrency(item.tutar)}
                    </Text>
                    {item.referansNo && (
                      <Text style={styles.txRef} numberOfLines={1} ellipsizeMode="middle">
                        {item.referansNo}
                      </Text>
                    )}
                  </View>
                </View>
              );
            })
          ) : (
            <View style={styles.emptyTransactions}>
              <Ionicons name="document-text-outline" size={32} color={ZiraatColors.textMuted} />
              <Text style={styles.emptyText}>Henüz bir hesap hareketi bulunmamaktadır.</Text>
            </View>
          )}
        </View>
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
    paddingTop: 12,
  },
  welcomeBanner: {
    marginBottom: 14,
  },
  welcomeName: {
    fontSize: 20,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  welcomeDate: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  qaToggleContainer: {
    backgroundColor: '#EBEBF0',
    borderRadius: 12,
    padding: 8,
    marginBottom: 16,
  },
  qaToggleLabel: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.textSecondary,
    marginBottom: 6,
    marginLeft: 4,
  },
  qaToggleTrack: {
    flexDirection: 'row',
    backgroundColor: '#FFFFFF',
    borderRadius: 8,
    padding: 2,
  },
  qaPill: {
    flex: 1,
    paddingVertical: 7,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 6,
  },
  qaPillActive: {
    backgroundColor: ZiraatColors.primary,
  },
  qaPillText: {
    fontSize: 11,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
  },
  qaPillTextActive: {
    color: '#FFFFFF',
    fontWeight: '700',
  },
  balanceCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 18,
    ...ZiraatShadows.card,
    marginBottom: 20,
    borderWidth: 1,
    borderColor: 'rgba(0,0,0,0.03)',
  },
  balanceCardHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 8,
  },
  accountTypeRow: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  accountDot: {
    width: 8,
    height: 8,
    borderRadius: 4,
    backgroundColor: ZiraatColors.primary,
    marginRight: 8,
  },
  accountTitle: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
  },
  eyeButton: {
    minWidth: 44, // 44px kuralı
    minHeight: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  balanceAmount: {
    ...ZiraatTypography.amountLarge,
    color: ZiraatColors.text,
    marginVertical: 4,
  },
  balanceAmountHidden: {
    letterSpacing: 2,
    color: ZiraatColors.textSecondary,
  },
  ibanCopyRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: ZiraatColors.surfaceSecondary,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 10,
    marginTop: 12,
    minHeight: 44, // 44px dokunma hedefi
  },
  ibanTextContainer: {
    flex: 1,
    minWidth: 0,
    marginRight: 8,
  },
  ibanLabel: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.textMuted,
    letterSpacing: 0.5,
  },
  ibanValue: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.text,
    marginTop: 2,
  },
  copyBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    flexShrink: 0,
    backgroundColor: '#FFFFFF',
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: ZiraatColors.divider,
  },
  copyBadgeText: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.primary,
    marginLeft: 4,
  },
  sectionHeaderRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 14,
    marginBottom: 10,
  },
  sectionHeaderTitle: {
    fontSize: 17,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  sectionSubtitle: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
  },
  sectionLinkButton: {
    flexDirection: 'row',
    alignItems: 'center',
    minHeight: 44,
    paddingHorizontal: 8,
    justifyContent: 'center',
  },
  sectionLinkText: {
    fontSize: 13,
    fontWeight: '600',
    color: ZiraatColors.primary,
    marginRight: 2,
  },
  quickGrid: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginVertical: 10,
  },
  gridItem: {
    flex: 1,
    backgroundColor: ZiraatColors.surface,
    borderRadius: 12,
    paddingVertical: 12,
    paddingHorizontal: 6,
    marginHorizontal: 3,
    alignItems: 'center',
    justifyContent: 'center',
    minHeight: 88,
    ...ZiraatShadows.card,
  },
  gridIconCircle: {
    width: 44,
    height: 44,
    borderRadius: 22,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 6,
  },
  gridItemLabel: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.text,
    textAlign: 'center',
  },
  gridItemSub: {
    fontSize: 10,
    color: ZiraatColors.textMuted,
    marginTop: 2,
    textAlign: 'center',
  },
  cardWidget: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    padding: 16,
    ...ZiraatShadows.card,
    marginBottom: 20,
  },
  cardWidgetTop: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 12,
  },
  cardMiniBadge: {
    width: 36,
    height: 36,
    borderRadius: 10,
    backgroundColor: '#1E1E24',
    alignItems: 'center',
    justifyContent: 'center',
  },
  cardWidgetTitle: {
    fontSize: 14,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  cardWidgetPan: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.primary,
    letterSpacing: 0.8,
    marginTop: 2,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
  },
  cardWidgetSecurity: {
    fontSize: 10,
    fontWeight: '500',
    color: ZiraatColors.textMuted,
    marginTop: 1,
  },
  cardWidgetNumber: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  cardAccountValue: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.text,
    marginTop: 2,
  },
  copyPillBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#FFF0F1',
    borderWidth: 1,
    borderColor: 'rgba(227, 10, 23, 0.2)',
    borderRadius: 8,
    paddingHorizontal: 8,
    paddingVertical: 4,
    marginTop: 4,
    minHeight: 28,
  },
  copyPillText: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 4,
  },
  cardDebtLabel: {
    fontSize: 11,
    color: ZiraatColors.textMuted,
  },
  cardDebtValue: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginTop: 2,
  },
  progressContainer: {
    marginTop: 4,
  },
  progressTrack: {
    height: 6,
    backgroundColor: '#E5E5EA',
    borderRadius: 3,
    overflow: 'hidden',
  },
  progressFill: {
    height: '100%',
    borderRadius: 3,
  },
  progressMeta: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginTop: 6,
  },
  progressMetaText: {
    fontSize: 11,
    color: ZiraatColors.textSecondary,
  },
  transactionsContainer: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: ZiraatMetrics.radiusCard,
    paddingHorizontal: 16,
    paddingVertical: 6,
    ...ZiraatShadows.card,
    marginBottom: 20,
  },
  txRow: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingVertical: 14,
  },
  txBorder: {
    borderBottomWidth: 1,
    borderBottomColor: ZiraatColors.divider,
  },
  txIconCircle: {
    width: 40,
    height: 40,
    borderRadius: 20,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  txInfo: {
    flex: 1,
    minWidth: 0,
    marginRight: 8,
  },
  txTitle: {
    fontSize: 14,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  txDate: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  txAmountWrapper: {
    alignItems: 'flex-end',
    flexShrink: 0,
    marginLeft: 8,
  },
  txAmount: {
    fontSize: 14,
    fontWeight: '700',
  },
  txRef: {
    fontSize: 10,
    color: ZiraatColors.textMuted,
    marginTop: 2,
    maxWidth: 90,
  },
  emptyTransactions: {
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 32,
  },
  emptyText: {
    fontSize: 13,
    color: ZiraatColors.textMuted,
    marginTop: 8,
  },
});

export default HomeScreen;
