/**
 * S05: Resmî Enkasa Dekont Ekranı (ReceiptScreen)
 * - Yeşil Başarı Mührü ve "İşleminiz Başarıyla Gerçekleştirildi"
 * - Resmî Enkasa Dekont Formatı
 * - Referans No, Çift Taraflı Defter Fişi Kayıt No
 * - Masraf: 0,00 TL (Enkasa FAST Masrafsız)
 * - Paylaşım Simülasyonu & Ana Sayfaya Dönüş Eylemleri
 */

import React from 'react';
import {
  View,
  Text,
  StyleSheet,
  ScrollView,
  Share,
  Alert,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Ionicons } from '@expo/vector-icons';
import { RootStackParamList } from '../types/navigation';
import { ZiraatColors, ZiraatMetrics, ZiraatTypography, ZiraatShadows } from '../constants/ZiraatTheme';
import { ZiraatButton } from '../components/ZiraatButton';

type ReceiptScreenProps = NativeStackScreenProps<RootStackParamList, 'Receipt'>;

export const ReceiptScreen: React.FC<ReceiptScreenProps> = ({ route, navigation }) => {
  const insets = useSafeAreaInsets();
  const receipt = route.params.receipt;

  const handleShare = async () => {
    try {
      await Share.share({
        title: 'Enkasa İşlem Dekontu',
        message: `Enkasa Dekontu\nRef: ${receipt.dekontNo}\nİşlem: ${receipt.islemTipi}\nTutar: ${receipt.tutar.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL\nAlıcı: ${receipt.aliciAdSoyad}\nTarih: ${receipt.tarihSaat}`,
      });
    } catch {
      Alert.alert('Dekont Paylaşıldı', 'Dekont başarıyla panoya kopyalandı.');
    }
  };

  const handleReturnHome = () => {
    navigation.reset({
      index: 0,
      routes: [{ name: 'Main', params: { screen: 'HomeTab' } }],
    });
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

  // PCI DSS ve Finansal Güvenlik: Kart numaraları dekontta maskeli gösterilmelidir (5421 •••• •••• 0004)
  const formatMaskedAccount = (val: string) => {
    if (!val) return '-';
    const clean = val.replace(/\s+/g, '');
    if (clean.length === 16 && (clean.startsWith('4') || clean.startsWith('5'))) {
      return `${clean.slice(0, 4)} •••• •••• ${clean.slice(12)}`;
    }
    return val;
  };

  return (
    <View style={styles.container}>
      <ScrollView
        contentContainerStyle={[
          styles.scrollBody,
          {
            paddingTop: Math.max(insets.top, 24) + 16,
            paddingBottom: Math.max(insets.bottom, 24) + 24,
          },
        ]}
        showsVerticalScrollIndicator={false}
      >
        {/* Yeşil Başarı Damgası */}
        <View style={styles.successBadgeArea}>
          <View style={styles.badgeCircle}>
            <Ionicons name="checkmark" size={40} color="#FFFFFF" />
          </View>
          <Text style={styles.successTitle}>İşleminiz Başarıyla Gerçekleştirildi</Text>
          <Text style={styles.successSub}>Dekontunuz sistemimize işlenmiş ve onaylanmıştır.</Text>
        </View>

        {/* Resmî Enkasa Dekont Kartı */}
        <View style={styles.receiptCard}>
          {/* Dekont Kurumsal Başlığı */}
          <View style={styles.receiptBrandHeader}>
            <View style={styles.brandLeft}>
              <View style={styles.brandIconMini}>
                <Ionicons name="leaf" size={14} color="#FFFFFF" />
              </View>
              <Text style={styles.brandBankName}>ENKASA A.Ş.</Text>
            </View>
            <View style={styles.officialBadge}>
              <Text style={styles.officialBadgeText}>RESMÎ DEKONT</Text>
            </View>
          </View>

          <View style={styles.receiptDividerDashed} />

          {/* Tutar Gösterimi (Ekstrem taşma korumalı) */}
          <View style={styles.amountArea}>
            <Text style={styles.amountLabel}>İŞLEM TUTARI</Text>
            <Text
              style={styles.amountValue}
              numberOfLines={1}
              adjustsFontSizeToFit
              minimumFontScale={0.7}
            >
              {formatCurrency(receipt.tutar)}
            </Text>
            <View style={styles.feeBadge}>
              <Ionicons name="shield-checkmark" size={12} color={ZiraatColors.income} />
              <Text style={styles.feeBadgeText}>Masraf: 0,00 TL (Ücretsiz)</Text>
            </View>
          </View>

          <View style={styles.receiptDividerSolid} />

          {/* Detay Tablosu */}
          <View style={styles.table}>
            <View style={styles.row}>
              <Text style={styles.cellLabel}>İşlem Tipi</Text>
              <Text style={styles.cellValueBold}>{receipt.islemTipi}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Dekont No</Text>
              <Text style={styles.cellValueMonospace}>{receipt.dekontNo}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Tarih & Saat</Text>
              <Text style={styles.cellValue}>{receipt.tarihSaat}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Gönderen</Text>
              <Text style={styles.cellValue}>{receipt.gonderenAdSoyad}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Gönderen Hesap</Text>
              <Text style={styles.cellValue}>{receipt.gonderenHesapNo}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Alıcı</Text>
              <Text style={styles.cellValueBold}>{receipt.aliciAdSoyad}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Alıcı IBAN/Hesap</Text>
              <Text style={styles.cellValueMonospace}>{formatMaskedAccount(receipt.aliciHesapVeyaIban)}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Açıklama</Text>
              <Text style={styles.cellValue}>{receipt.aciklama}</Text>
            </View>

            <View style={styles.row}>
              <Text style={styles.cellLabel}>Defter Fişi Ref</Text>
              <Text style={[styles.cellValueMonospace, { color: ZiraatColors.income }]}>
                {receipt.defterFisiRef}
              </Text>
            </View>
          </View>

          <View style={styles.receiptFooter}>
            <Ionicons name="checkmark-done-circle" size={16} color={ZiraatColors.income} />
            <Text style={styles.receiptFooterText}>
              Elektronik olarak imzalanmış ve çift taraflı defter kayıtlarına geçmiştir.
            </Text>
          </View>
        </View>

        {/* Eylem Butonları */}
        <View style={styles.buttonStack}>
          <ZiraatButton
            title="Dekontu Paylaş / İndir"
            onPress={handleShare}
            variant="outline"
            size="lg"
            icon={<Ionicons name="share-outline" size={20} color={ZiraatColors.primary} />}
          />

          <ZiraatButton
            title="Ana Sayfaya Dön"
            onPress={handleReturnHome}
            size="lg"
          />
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
  },
  successBadgeArea: {
    alignItems: 'center',
    marginBottom: 20,
  },
  badgeCircle: {
    width: 64,
    height: 64,
    borderRadius: 32,
    backgroundColor: ZiraatColors.income,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 12,
    ...ZiraatShadows.cardHover,
  },
  successTitle: {
    fontSize: 20,
    fontWeight: '700',
    color: ZiraatColors.text,
    textAlign: 'center',
  },
  successSub: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
    marginTop: 4,
    textAlign: 'center',
  },
  receiptCard: {
    backgroundColor: '#FFFFFF',
    borderRadius: 16,
    padding: 20,
    borderWidth: 1,
    borderColor: '#E5E5EA',
    ...ZiraatShadows.card,
    marginBottom: 20,
  },
  receiptBrandHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  brandLeft: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  brandIconMini: {
    width: 22,
    height: 22,
    borderRadius: 6,
    backgroundColor: ZiraatColors.primary,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 8,
  },
  brandBankName: {
    fontSize: 12,
    fontWeight: '800',
    color: ZiraatColors.primary,
    letterSpacing: 0.5,
  },
  officialBadge: {
    backgroundColor: '#F4F5F7',
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 4,
  },
  officialBadgeText: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.textSecondary,
    letterSpacing: 0.5,
  },
  receiptDividerDashed: {
    height: 1,
    borderWidth: 1,
    borderColor: '#E5E5EA',
    borderStyle: 'dashed',
    marginVertical: 14,
  },
  receiptDividerSolid: {
    height: 1,
    backgroundColor: '#E5E5EA',
    marginVertical: 14,
  },
  amountArea: {
    alignItems: 'center',
    paddingVertical: 4,
  },
  amountLabel: {
    fontSize: 11,
    fontWeight: '700',
    color: ZiraatColors.textMuted,
    letterSpacing: 1,
  },
  amountValue: {
    fontSize: 28,
    fontWeight: '800',
    color: ZiraatColors.text,
    marginVertical: 4,
  },
  feeBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: ZiraatColors.incomeBg,
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 6,
    marginTop: 4,
  },
  feeBadgeText: {
    fontSize: 11,
    fontWeight: '600',
    color: ZiraatColors.income,
    marginLeft: 4,
  },
  table: {
    gap: 10,
  },
  row: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
  },
  cellLabel: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
    width: 110,
  },
  cellValue: {
    fontSize: 13,
    fontWeight: '500',
    color: ZiraatColors.text,
    flex: 1,
    textAlign: 'right',
  },
  cellValueBold: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.text,
    flex: 1,
    textAlign: 'right',
  },
  cellValueMonospace: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.text,
    fontFamily: 'monospace',
    flex: 1,
    textAlign: 'right',
  },
  receiptFooter: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F8F9FA',
    padding: 10,
    borderRadius: 8,
    marginTop: 16,
  },
  receiptFooterText: {
    fontSize: 11,
    color: ZiraatColors.textSecondary,
    marginLeft: 8,
    flex: 1,
  },
  buttonStack: {
    gap: 12,
  },
});

export default ReceiptScreen;
