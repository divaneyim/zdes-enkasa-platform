/**
 * Enkasa Şube - Ana Operasyon Paneli (StaffDashboardScreen.tsx)
 * - Kemal Arı (Gişe Yetkilisi) - 0100 Kadıköy Şubesi
 * - Müşteri Portföy Sorgulama ve Canlı Filtreleme
 * - Yeni Müşteri Tanımlama Modal Entegrasyonu
 * - Anında Kart Basma & Limit Tahsisi Modal Entegrasyonu
 * - Güvenli Çıkış ile Oturum Kapatma
 */

import React, { useState, useEffect, useCallback } from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Pressable,
  RefreshControl,
  Platform,
  Alert,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import {
  PersonelProfili,
  PersonelMusteriOzeti,
} from '../types/personel';
import {
  ZiraatColors,
  ZiraatShadows,
} from '../constants/ZiraatTheme';
import { ZiraatInput } from '../components/ZiraatInput';
import { AddCustomerModal } from '../components/modals/AddCustomerModal';
import { IssueCardModal } from '../components/modals/IssueCardModal';
import { PersonelApi, DEMO_PERSONEL } from '../services/personelApi';

type StaffDashboardProps = NativeStackScreenProps<RootStackParamList, 'StaffDashboard'>;

export const StaffDashboardScreen: React.FC<StaffDashboardProps> = ({ navigation, route }) => {
  const insets = useSafeAreaInsets();
  const personel: PersonelProfili = route.params?.personel ?? DEMO_PERSONEL;

  // Veri ve Liste Durumları
  const [musteriler, setMusteriler] = useState<PersonelMusteriOzeti[]>([]);
  const [aramaSorgusu, setAramaSorgusu] = useState('');
  const [loading, setLoading] = useState(false);
  const [refreshing, setRefreshing] = useState(false);

  // Modal Durumları
  const [addCustomerModalVisible, setAddCustomerModalVisible] = useState(false);
  const [issueCardModalVisible, setIssueCardModalVisible] = useState(false);
  const [secilenMusteri, setSecilenMusteri] = useState<PersonelMusteriOzeti | null>(null);
  const [copiedCard, setCopiedCard] = useState<string | null>(null);

  const handleCopyPan = async (pan: string) => {
    const clean = pan.replace(/\s+/g, '');
    try {
      if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(clean);
      }
    } catch {
      // ignore
    }
    setCopiedCard(pan);
    setTimeout(() => setCopiedCard(null), 2000);
  };

  const yukleMusteriler = useCallback(async (sorgu: string = '') => {
    try {
      setLoading(true);
      const liste = await PersonelApi.musteriAra(sorgu);
      setMusteriler(liste);
    } catch {
      Alert.alert('Hata', 'Müşteri portföyü alınamadı.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    yukleMusteriler(aramaSorgusu);
  }, [aramaSorgusu, yukleMusteriler]);

  const onRefresh = async () => {
    setRefreshing(true);
    await yukleMusteriler(aramaSorgusu);
    setRefreshing(false);
  };

  const handleLogout = () => {
    Alert.alert(
      'Personel Oturumu Kapatılıyor',
      'Gişe operasyon panelinden çıkış yapmak istiyor musunuz?',
      [
        { text: 'Vazgeç', style: 'cancel' },
        {
          text: 'Güvenli Çıkış',
          style: 'destructive',
          onPress: () => navigation.replace('StaffLogin'),
        },
      ]
    );
  };

  const formatTL = (tutar?: number) => {
    if (tutar === undefined || isNaN(tutar)) return '0,00 TL';
    return (
      tutar.toLocaleString('tr-TR', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }) + ' TL'
    );
  };

  const handleOpenIssueCard = (m: PersonelMusteriOzeti) => {
    setSecilenMusteri(m);
    setIssueCardModalVisible(true);
  };

  // İstatistikler
  const toplamMusteri = musteriler.length;
  const toplamMevduat = musteriler.reduce((sum: number, m: PersonelMusteriOzeti) => sum + (m.bakiye || 0), 0);
  const toplamKart = musteriler.reduce(
    (sum: number, m: PersonelMusteriOzeti) => sum + (m.krediKartiAdet || 0) + (m.bankaKartiAdet || 0),
    0
  );

  return (
    <View style={styles.container}>
      {/* 1. Üst Bar ve Yetkili Kartı */}
      <View style={[styles.headerContainer, { paddingTop: Math.max(insets.top, 16) }]}>
        <View style={styles.headerTop}>
          <View style={styles.headerLeft}>
            <View style={styles.headerLogoBadge}>
              <Ionicons name="leaf" size={18} color={ZiraatColors.primary} />
            </View>
            <View>
              <Text style={styles.headerBankName}>ENKASA</Text>
              <Text style={styles.headerTitle}>Şube & Gişe Operasyonları</Text>
            </View>
          </View>

          <Pressable
            onPress={handleLogout}
            style={styles.logoutButton}
            accessibilityRole="button"
            accessibilityLabel="Personel Çıkışı"
          >
            <Ionicons name="log-out-outline" size={20} color="#FFFFFF" />
            <Text style={styles.logoutText}>Çıkış</Text>
          </Pressable>
        </View>

        {/* Personel Kimlik Rozeti */}
        <View style={styles.staffBadgeCard}>
          <View style={styles.staffAvatar}>
            <Ionicons name="shield-checkmark" size={22} color="#FFFFFF" />
          </View>
          <View style={{ flex: 1, marginLeft: 12 }}>
            <View style={styles.staffNameRow}>
              <Text
                style={[styles.staffName, { flex: 1, marginRight: 8 }]}
                numberOfLines={1}
                ellipsizeMode="tail"
              >
                {personel.adSoyad}
              </Text>
              <View style={styles.badgePill}>
                <Text style={styles.badgePillText}>{personel.unvan}</Text>
              </View>
            </View>
            <View style={styles.staffSubRow}>
              <Ionicons name="business-outline" size={13} color="rgba(255, 255, 255, 0.85)" />
              <Text style={styles.staffSubText}>
                {personel.subeAdi} ({personel.subeKodu})
              </Text>
              <Text style={styles.staffDot}>•</Text>
              <Text style={styles.staffSubText}>Sicil: {personel.sicilNo}</Text>
            </View>
          </View>
        </View>
      </View>

      {/* 2. Ana İçerik */}
      <ScrollView
        contentContainerStyle={[
          styles.scrollContent,
          { paddingBottom: Math.max(insets.bottom, 20) + 24 },
        ]}
        showsVerticalScrollIndicator={false}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={onRefresh}
            colors={[ZiraatColors.primary]}
            tintColor={ZiraatColors.primary}
          />
        }
      >
        {/* Şube İstatistikleri */}
        <View style={styles.statsRow}>
          <View style={styles.statCard}>
            <Ionicons name="people" size={20} color={ZiraatColors.primary} />
            <Text
              style={styles.statNumber}
              numberOfLines={1}
              adjustsFontSizeToFit
              minimumFontScale={0.65}
            >
              {toplamMusteri}
            </Text>
            <Text style={styles.statLabel}>Kayıtlı Müşteri</Text>
          </View>

          <View style={styles.statCard}>
            <Ionicons name="wallet" size={20} color={ZiraatColors.income} />
            <Text
              style={[styles.statNumber, { color: ZiraatColors.income }]}
              numberOfLines={1}
              adjustsFontSizeToFit
              minimumFontScale={0.6}
            >
              {formatTL(toplamMevduat).split(' ')[0]}
            </Text>
            <Text style={styles.statLabel}>Mevduat (TL)</Text>
          </View>

          <View style={styles.statCard}>
            <Ionicons name="card" size={20} color="#FF9500" />
            <Text
              style={styles.statNumber}
              numberOfLines={1}
              adjustsFontSizeToFit
              minimumFontScale={0.65}
            >
              {toplamKart}
            </Text>
            <Text style={styles.statLabel}>Aktif Kart</Text>
          </View>
        </View>

        {/* Eylem Çubuğu: Müşteri Portföyü + Yeni Müşteri Butonu */}
        <View style={styles.actionBar}>
          <View>
            <Text style={styles.sectionTitle}>Müşteri Portföyü</Text>
            <Text style={styles.sectionSubtitle}>Şubeye bağlı hesap ve kart operasyonları</Text>
          </View>

          <Pressable
            onPress={() => setAddCustomerModalVisible(true)}
            style={styles.addCustomerBtn}
            accessibilityRole="button"
            accessibilityLabel="Yeni Müşteri Tanımla"
          >
            <Ionicons name="person-add" size={16} color="#FFFFFF" style={{ marginRight: 6 }} />
            <Text style={styles.addCustomerBtnText}>Yeni Müşteri</Text>
          </Pressable>
        </View>

        {/* Arama Alanı */}
        <View style={styles.searchContainer}>
          <Ionicons
            name="search"
            size={20}
            color={ZiraatColors.textMuted}
            style={styles.searchIcon}
          />
          <ZiraatInput
            placeholder="TCKN, Ad Soyad veya Hesap No ile ara..."
            value={aramaSorgusu}
            onChangeText={(val: string) => setAramaSorgusu(val)}
            showClearButton
            containerStyle={styles.searchInputContainer}
          />
        </View>

        {/* Müşteri Listesi */}
        {loading && !refreshing ? (
          <View style={styles.emptyContainer}>
            <Text style={styles.emptyText}>Müşteri bilgileri sorgulanıyor...</Text>
          </View>
        ) : musteriler.length === 0 ? (
          <View style={styles.emptyContainer}>
            <Ionicons name="file-tray-outline" size={48} color={ZiraatColors.textMuted} />
            <Text style={styles.emptyTitle}>Kayıt Bulunamadı</Text>
            <Text style={styles.emptyText}>
              &quot;{aramaSorgusu}&quot; kriterine uygun müşteri bulunamadı. Yeni müşteri eklemek için
              yukarıdaki butonu kullanabilirsiniz.
            </Text>
          </View>
        ) : (
          musteriler.map((m: PersonelMusteriOzeti) => (
            <View key={m.id} style={styles.customerCard}>
              {/* Üst Bilgi */}
              <View style={styles.customerHeader}>
                <View style={styles.customerAvatar}>
                  <Text style={styles.customerAvatarText}>
                    {m.adSoyad
                      .split(' ')
                      .map((p: string) => p[0])
                      .join('')
                      .slice(0, 2)
                      .toUpperCase()}
                  </Text>
                </View>

                <View style={{ flex: 1, marginLeft: 12, marginRight: 8 }}>
                  <Text
                    style={styles.customerName}
                    numberOfLines={1}
                    ellipsizeMode="tail"
                  >
                    {m.adSoyad}
                  </Text>
                  <View style={styles.customerSubRow}>
                    <Text style={styles.customerTc}>TC: {m.tcNo}</Text>
                    <Text style={styles.customerDot}>•</Text>
                    <Text style={styles.customerAccount}>Hesap: {m.hesapNo}</Text>
                  </View>
                </View>

                {/* Vadesiz Bakiye */}
                <View style={styles.customerBalanceWrapper}>
                  <Text style={styles.customerBalanceLabel}>Vadesiz TL</Text>
                  <Text
                    style={styles.customerBalanceValue}
                    numberOfLines={1}
                    adjustsFontSizeToFit
                    minimumFontScale={0.7}
                  >
                    {formatTL(m.bakiye)}
                  </Text>
                </View>
              </View>

              {/* IBAN */}
              <View style={styles.ibanRow}>
                <Ionicons name="barcode-outline" size={14} color={ZiraatColors.textMuted} />
                <Text style={styles.ibanText} numberOfLines={1}>
                  {m.iban}
                </Text>
              </View>

              {/* Kart Durumu & Eylem */}
              <View style={styles.cardStatusRow}>
                <View style={styles.cardBadgesGroup}>
                  {/* Kredi Kartı Rozeti */}
                  <View
                    style={[
                      styles.cardBadge,
                      m.krediKartiAdet > 0 ? styles.badgeActiveRed : styles.badgeInactive,
                    ]}
                  >
                    <Ionicons
                      name="card"
                      size={13}
                      color={m.krediKartiAdet > 0 ? ZiraatColors.primary : ZiraatColors.textMuted}
                    />
                    <Text
                      style={[
                        styles.cardBadgeText,
                        m.krediKartiAdet > 0 && { color: ZiraatColors.primaryDark },
                      ]}
                    >
                      {m.krediKartiAdet > 0
                        ? `Enkasa Kart Combo (${formatTL(m.krediKarti?.limit || 50000).split(',')[0]} TL)`
                        : 'Kredi Kartı Yok'}
                    </Text>
                  </View>

                  {/* Debit Kart Rozeti */}
                  <View
                    style={[
                      styles.cardBadge,
                      m.bankaKartiAdet > 0 ? styles.badgeActiveGreen : styles.badgeInactive,
                    ]}
                  >
                    <Ionicons
                      name="wallet-outline"
                      size={13}
                      color={m.bankaKartiAdet > 0 ? ZiraatColors.income : ZiraatColors.textMuted}
                    />
                    <Text
                      style={[
                        styles.cardBadgeText,
                        m.bankaKartiAdet > 0 && { color: ZiraatColors.income },
                      ]}
                    >
                      {m.bankaKartiAdet > 0 ? 'Debit Aktif' : 'Debit Yok'}
                    </Text>
                  </View>
                </View>

                {/* Kart Bas Butonu */}
                <Pressable
                  onPress={() => handleOpenIssueCard(m)}
                  style={styles.issueCardButton}
                  accessibilityRole="button"
                  accessibilityLabel="Kart Bas ve Limit Tahsis Et"
                >
                  <Ionicons name="card-outline" size={15} color={ZiraatColors.primary} />
                  <Text style={styles.issueCardButtonText}>Kart Bas</Text>
                </Pressable>
              </View>

              {/* Kart Bilgileri Detay Görünümü (16 Haneli PAN, SKT, CVV) */}
              {(m.krediKarti || m.bankaKarti) && (
                <View style={styles.cardDetailsBox}>
                  {m.krediKarti && (
                    <View style={styles.cardDetailItem}>
                      <View style={{ flex: 1, marginRight: 8 }}>
                        <View style={styles.cardDetailHeaderRow}>
                          <Ionicons name="card" size={14} color={ZiraatColors.primary} />
                          <Text style={styles.cardDetailTitle}>Enkasa Kart Combo (Kredi)</Text>
                        </View>
                        <Text style={styles.cardDetailPan}>{m.krediKarti.kartNumarasi}</Text>
                        <View style={styles.cardDetailMetaRow}>
                          <Text style={styles.cardDetailMetaText}>SKT: {m.krediKarti.sonKullanma}</Text>
                          <Text style={styles.cardDetailMetaDot}>•</Text>
                          <Text style={styles.cardDetailMetaText}>CVV: {m.krediKarti.cvv || '123'}</Text>
                          <Text style={styles.cardDetailMetaDot}>•</Text>
                          <Text style={styles.cardDetailMetaText}>Limit: {formatTL(m.krediKarti.limit)}</Text>
                        </View>
                      </View>
                      <Pressable
                        onPress={() => handleCopyPan(m.krediKarti!.kartNumarasi)}
                        style={styles.copyIconButton}
                        accessibilityRole="button"
                        accessibilityLabel="Kredi Kart Numarasını Kopyala"
                      >
                        <Ionicons
                          name={copiedCard === m.krediKarti.kartNumarasi ? 'checkmark-circle' : 'copy-outline'}
                          size={18}
                          color={copiedCard === m.krediKarti.kartNumarasi ? ZiraatColors.income : ZiraatColors.primary}
                        />
                      </Pressable>
                    </View>
                  )}

                  {m.bankaKarti && (
                    <View style={[styles.cardDetailItem, m.krediKarti ? { marginTop: 8 } : undefined]}>
                      <View style={{ flex: 1, marginRight: 8 }}>
                        <View style={styles.cardDetailHeaderRow}>
                          <Ionicons name="wallet-outline" size={14} color={ZiraatColors.income} />
                          <Text style={[styles.cardDetailTitle, { color: ZiraatColors.income }]}>
                            Enkasa Kart (Debit / Banka)
                          </Text>
                        </View>
                        <Text style={styles.cardDetailPan}>{m.bankaKarti.kartNumarasi}</Text>
                        <View style={styles.cardDetailMetaRow}>
                          <Text style={styles.cardDetailMetaText}>SKT: {m.bankaKarti.sonKullanma}</Text>
                          <Text style={styles.cardDetailMetaDot}>•</Text>
                          <Text style={styles.cardDetailMetaText}>CVV: {m.bankaKarti.cvv || '123'}</Text>
                          <Text style={styles.cardDetailMetaDot}>•</Text>
                          <Text style={styles.cardDetailMetaText}>Hesap: {m.bankaKarti.bagliHesapNo}</Text>
                        </View>
                      </View>
                      <Pressable
                        onPress={() => handleCopyPan(m.bankaKarti!.kartNumarasi)}
                        style={styles.copyIconButton}
                        accessibilityRole="button"
                        accessibilityLabel="Banka Kart Numarasını Kopyala"
                      >
                        <Ionicons
                          name={copiedCard === m.bankaKarti.kartNumarasi ? 'checkmark-circle' : 'copy-outline'}
                          size={18}
                          color={copiedCard === m.bankaKarti.kartNumarasi ? ZiraatColors.income : ZiraatColors.primary}
                        />
                      </Pressable>
                    </View>
                  )}
                </View>
              )}
            </View>
          ))
        )}
      </ScrollView>

      {/* 3. Modallar */}
      <AddCustomerModal
        visible={addCustomerModalVisible}
        onClose={() => setAddCustomerModalVisible(false)}
        onCustomerAdded={() => yukleMusteriler(aramaSorgusu)}
      />

      <IssueCardModal
        visible={issueCardModalVisible}
        onClose={() => setIssueCardModalVisible(false)}
        musteri={secilenMusteri}
        onCardIssued={() => yukleMusteriler(aramaSorgusu)}
      />
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: ZiraatColors.background,
  },
  headerContainer: {
    backgroundColor: ZiraatColors.primary,
    paddingHorizontal: 16,
    paddingBottom: 16,
    ...ZiraatShadows.header,
  },
  headerTop: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  headerLeft: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  headerLogoBadge: {
    width: 34,
    height: 34,
    borderRadius: 8,
    backgroundColor: '#FFFFFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 10,
    ...ZiraatShadows.card,
  },
  headerBankName: {
    fontSize: 10,
    fontWeight: '800',
    color: 'rgba(255, 255, 255, 0.85)',
    letterSpacing: 0.8,
  },
  headerTitle: {
    fontSize: 15,
    fontWeight: '800',
    color: '#FFFFFF',
    letterSpacing: 0.2,
  },
  logoutButton: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: 'rgba(0, 0, 0, 0.2)',
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 20,
    minHeight: 44,
    minWidth: 44,
    justifyContent: 'center',
  },
  logoutText: {
    color: '#FFFFFF',
    fontSize: 13,
    fontWeight: '700',
    marginLeft: 6,
  },
  staffBadgeCard: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: 'rgba(255, 255, 255, 0.12)',
    padding: 12,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: 'rgba(255, 255, 255, 0.2)',
  },
  staffAvatar: {
    width: 40,
    height: 40,
    borderRadius: 20,
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  staffNameRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  staffName: {
    fontSize: 16,
    fontWeight: '800',
    color: '#FFFFFF',
  },
  badgePill: {
    backgroundColor: '#FFFFFF',
    paddingHorizontal: 8,
    paddingVertical: 2,
    borderRadius: 10,
  },
  badgePillText: {
    fontSize: 10,
    fontWeight: '800',
    color: ZiraatColors.primaryDark,
  },
  staffSubRow: {
    flexDirection: 'row',
    alignItems: 'center',
    marginTop: 3,
  },
  staffSubText: {
    fontSize: 12,
    color: 'rgba(255, 255, 255, 0.9)',
    marginLeft: 4,
  },
  staffDot: {
    color: 'rgba(255, 255, 255, 0.6)',
    marginHorizontal: 6,
  },
  scrollContent: {
    paddingHorizontal: 16,
    paddingTop: 16,
  },
  statsRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  statCard: {
    flex: 1,
    backgroundColor: ZiraatColors.surface,
    padding: 12,
    borderRadius: 12,
    marginHorizontal: 4,
    alignItems: 'center',
    ...ZiraatShadows.card,
  },
  statNumber: {
    fontSize: 17,
    fontWeight: '800',
    color: ZiraatColors.text,
    marginTop: 4,
  },
  statLabel: {
    fontSize: 11,
    fontWeight: '500',
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  actionBar: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  sectionTitle: {
    fontSize: 18,
    fontWeight: '800',
    color: ZiraatColors.text,
  },
  sectionSubtitle: {
    fontSize: 12,
    color: ZiraatColors.textSecondary,
    marginTop: 2,
  },
  addCustomerBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.primary,
    paddingHorizontal: 14,
    paddingVertical: 10,
    borderRadius: 22,
    minHeight: 44,
    ...ZiraatShadows.card,
  },
  addCustomerBtnText: {
    color: '#FFFFFF',
    fontSize: 13,
    fontWeight: '700',
  },
  searchContainer: {
    position: 'relative',
    marginBottom: 14,
  },
  searchIcon: {
    position: 'absolute',
    left: 14,
    top: 15,
    zIndex: 2,
  },
  searchInputContainer: {
    marginBottom: 0,
  },
  customerCard: {
    backgroundColor: ZiraatColors.surface,
    borderRadius: 14,
    padding: 14,
    marginBottom: 12,
    ...ZiraatShadows.card,
  },
  customerHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  customerAvatar: {
    width: 44,
    height: 44,
    borderRadius: 22,
    backgroundColor: ZiraatColors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
  },
  customerAvatarText: {
    fontSize: 16,
    fontWeight: '800',
    color: ZiraatColors.primary,
  },
  customerName: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  customerSubRow: {
    flexDirection: 'row',
    alignItems: 'center',
    marginTop: 2,
  },
  customerTc: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
  },
  customerDot: {
    color: ZiraatColors.textMuted,
    marginHorizontal: 4,
  },
  customerAccount: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
  },
  customerBalanceWrapper: {
    alignItems: 'flex-end',
    maxWidth: '42%',
    minWidth: 90,
  },
  customerBalanceLabel: {
    fontSize: 10,
    fontWeight: '600',
    color: ZiraatColors.textMuted,
  },
  customerBalanceValue: {
    fontSize: 15,
    fontWeight: '800',
    color: ZiraatColors.income,
    marginTop: 1,
  },
  ibanRow: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.background,
    paddingHorizontal: 8,
    paddingVertical: 5,
    borderRadius: 6,
    marginTop: 10,
  },
  ibanText: {
    fontSize: 11,
    color: ZiraatColors.textSecondary,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
    marginLeft: 6,
    flex: 1,
  },
  cardStatusRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginTop: 10,
    paddingTop: 10,
    borderTopWidth: 1,
    borderTopColor: ZiraatColors.divider,
  },
  cardBadgesGroup: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    flex: 1,
  },
  cardBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 8,
    marginRight: 6,
    marginVertical: 2,
  },
  badgeActiveRed: {
    backgroundColor: '#FFF0F1',
  },
  badgeActiveGreen: {
    backgroundColor: '#E8F5E9',
  },
  badgeInactive: {
    backgroundColor: '#F2F2F7',
  },
  cardBadgeText: {
    fontSize: 11,
    fontWeight: '600',
    color: ZiraatColors.textMuted,
    marginLeft: 4,
  },
  issueCardButton: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#FFF0F1',
    borderWidth: 1,
    borderColor: 'rgba(227, 10, 23, 0.3)',
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 18,
    minHeight: 44,
    justifyContent: 'center',
  },
  issueCardButtonText: {
    fontSize: 12,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 4,
  },
  cardDetailsBox: {
    marginTop: 12,
    paddingTop: 12,
    borderTopWidth: 1,
    borderTopColor: '#F0F0F2',
  },
  cardDetailItem: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: '#F8F9FA',
    padding: 10,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: '#EAEAEA',
  },
  cardDetailHeaderRow: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  cardDetailTitle: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 5,
  },
  cardDetailPan: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.text,
    letterSpacing: 1,
    marginVertical: 3,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
  },
  cardDetailMetaRow: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  cardDetailMetaText: {
    fontSize: 11,
    fontWeight: '500',
    color: ZiraatColors.textMuted,
  },
  cardDetailMetaDot: {
    fontSize: 10,
    color: ZiraatColors.textMuted,
    marginHorizontal: 4,
  },
  copyIconButton: {
    minWidth: 44,
    minHeight: 44,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: '#FFFFFF',
    borderRadius: 10,
    borderWidth: 1,
    borderColor: ZiraatColors.border,
  },
  emptyContainer: {
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 40,
    paddingHorizontal: 20,
  },
  emptyTitle: {
    fontSize: 16,
    fontWeight: '700',
    color: ZiraatColors.text,
    marginTop: 12,
  },
  emptyText: {
    fontSize: 13,
    color: ZiraatColors.textMuted,
    textAlign: 'center',
    marginTop: 4,
  },
});

export default StaffDashboardScreen;
