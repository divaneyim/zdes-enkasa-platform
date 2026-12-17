/**
 * Anında Kart Basma & Limit Tahsisi Modalı (IssueCardModal.tsx)
 * Enkasa Kart Combo Kredi Kartı & Enkasa Kart Debit
 */

import React, { useState } from 'react';
import {
  View,
  Text,
  StyleSheet,
  Modal,
  ScrollView,
  KeyboardAvoidingView,
  Platform,
  Pressable,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import {
  ZiraatColors,
  ZiraatShadows,
} from '../../constants/ZiraatTheme';
import { ZiraatButton } from '../ZiraatButton';
import { ZiraatInput } from '../ZiraatInput';
import { PersonelApi } from '../../services/personelApi';
import { PersonelMusteriOzeti } from '../../types/personel';

interface IssueCardModalProps {
  visible: boolean;
  onClose: () => void;
  musteri: PersonelMusteriOzeti | null;
  onCardIssued: () => void;
}

export const IssueCardModal: React.FC<IssueCardModalProps> = ({
  visible,
  onClose,
  musteri,
  onCardIssued,
}) => {
  const [kartTuru, setKartTuru] = useState<'Kredi' | 'Banka'>('Kredi');
  const [krediLimiti, setKrediLimiti] = useState('50000');
  const [loading, setLoading] = useState(false);
  const [hataMesaji, setHataMesaji] = useState('');
  const [copied, setCopied] = useState(false);
  const [basilanKart, setBasilanKart] = useState<{
    kartNo: string;
    limit?: number;
    tur: string;
    cvv: string;
    sonKullanma: string;
  } | null>(null);

  const handleIssue = async () => {
    if (!musteri) return;

    setHataMesaji('');
    const limitSayi = parseFloat(krediLimiti.replace(/[^0-9]/g, '')) || 0;

    if (kartTuru === 'Kredi' && limitSayi < 1000) {
      setHataMesaji('Kredi kartı limiti en az 1.000 TL olmalıdır.');
      return;
    }

    setLoading(true);
    try {
      const response = await PersonelApi.kartBas({
        musteriId: musteri.id,
        kartTuru,
        limit: limitSayi,
      });

      if (response.basarili) {
        setBasilanKart({
          kartNo: response.kartNumarasi || (kartTuru === 'Kredi' ? '9999 0000 0000 0004' : '9998 0000 0000 0005'),
          limit: response.limit,
          tur: kartTuru,
          cvv: response.cvv || '123',
          sonKullanma: response.sonKullanma || '12/30',
        });
        onCardIssued();
      } else {
        setHataMesaji(response.mesaj || 'Kart basımı başarısız oldu.');
      }
    } catch {
      setHataMesaji('Kart basımı sırasında bağlantı hatası oluştu.');
    } finally {
      setLoading(false);
    }
  };

  const handleCopyCard = async () => {
    if (!basilanKart) return;
    const copyText = `${basilanKart.kartNo.replace(/\s+/g, '')}`;
    try {
      if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(copyText);
      }
    } catch {
      // ignore
    }
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const handleCloseInternal = () => {
    setBasilanKart(null);
    setHataMesaji('');
    setKartTuru('Kredi');
    setKrediLimiti('50000');
    onClose();
  };

  return (
    <Modal visible={visible} animationType="slide" transparent onRequestClose={handleCloseInternal}>
      <KeyboardAvoidingView
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        style={styles.modalOverlay}
      >
        <View style={styles.modalContent}>
          {/* Header */}
          <View style={styles.modalHeader}>
            <View style={styles.titleGroup}>
              <View style={styles.iconBadge}>
                <Ionicons name="card" size={20} color={ZiraatColors.primary} />
              </View>
              <View>
                <Text style={styles.title}>Anında Kart Basımı</Text>
                <Text style={styles.subtitle}>Şube Gişe Kart Basım & Limit Tahsisi</Text>
              </View>
            </View>

            <Pressable
              onPress={handleCloseInternal}
              style={styles.closeBtn}
              accessibilityRole="button"
              accessibilityLabel="Kapat"
            >
              <Ionicons name="close" size={22} color={ZiraatColors.text} />
            </Pressable>
          </View>

          {/* Başarı Ekranı */}
          {basilanKart ? (
            <View style={styles.resultContainer}>
              <View style={styles.resultBadge}>
                <Ionicons name="checkmark-circle" size={48} color={ZiraatColors.income} />
              </View>
              <Text style={styles.resultTitle}>Kart Başarıyla Basıldı!</Text>
              <Text style={styles.resultSubtitle}>
                {musteri?.adSoyad} adına{' '}
                {basilanKart.tur === 'Kredi' ? 'Enkasa Kart Combo Kredi Kartı' : 'Enkasa Kart Debit Kartı'}{' '}
                hazırlanmıştır.
              </Text>

              {/* Fiziksel Kart Görünümü */}
              <View style={styles.cardVisual}>
                <View style={styles.cardVisualTop}>
                  <Text style={styles.cardVisualBank}>ENKASA</Text>
                  <Ionicons name="wifi" size={18} color="#FFFFFF" />
                </View>
                <View style={styles.cardChip} />
                <Text
                  style={styles.cardPan}
                  numberOfLines={1}
                  adjustsFontSizeToFit
                  minimumFontScale={0.7}
                >
                  {basilanKart.kartNo}
                </Text>
                <View style={styles.cardVisualBottom}>
                  <Text
                    style={styles.cardHolder}
                    numberOfLines={1}
                    ellipsizeMode="tail"
                  >
                    {musteri?.adSoyad}
                  </Text>
                  <View style={styles.cardSecurityRow}>
                    <Text style={styles.cardExp}>SKT: {basilanKart.sonKullanma}</Text>
                    <Text style={styles.cardCvv}>CVV: {basilanKart.cvv}</Text>
                  </View>
                </View>
              </View>

              {/* Kartı Kopyala Butonu */}
              <Pressable
                onPress={handleCopyCard}
                style={styles.copyCardButton}
                accessibilityRole="button"
                accessibilityLabel="16 Haneli Kart Numarasını Kopyala"
              >
                <Ionicons
                  name={copied ? 'checkmark-circle' : 'copy-outline'}
                  size={18}
                  color={copied ? ZiraatColors.income : ZiraatColors.primary}
                />
                <Text style={[styles.copyCardButtonText, copied && { color: ZiraatColors.income }]}>
                  {copied ? 'Kart Numarası Kopyalandı!' : '16 Haneli Kart Numarasını Kopyala'}
                </Text>
              </Pressable>

              {basilanKart.tur === 'Kredi' && (
                <View style={styles.limitBadge}>
                  <Text style={styles.limitText}>
                    Tahsis Edilen Kredi Limiti:{' '}
                    {(basilanKart.limit || 50000).toLocaleString('tr-TR', {
                      minimumFractionDigits: 2,
                    })}{' '}
                    TL
                  </Text>
                </View>
              )}

              <ZiraatButton
                title="Operasyonu Tamamla"
                onPress={handleCloseInternal}
                style={{ marginTop: 20, width: '100%' }}
              />
            </View>
          ) : (
            // Kart Basma Formu
            <ScrollView showsVerticalScrollIndicator={false}>
              {/* Müşteri Bilgisi */}
              {musteri && (
                <View style={styles.summaryBox}>
                  <Ionicons name="person-circle" size={32} color={ZiraatColors.primary} />
                  <View style={{ marginLeft: 10, flex: 1 }}>
                    <Text style={styles.summaryName}>{musteri.adSoyad}</Text>
                    <Text style={styles.summaryDetails}>
                      TC: {musteri.tcNo} • Hesap: {musteri.hesapNo}
                    </Text>
                  </View>
                </View>
              )}

              {/* Hata Mesajı */}
              {!!hataMesaji && (
                <View style={styles.errorBox}>
                  <Ionicons name="alert-circle" size={18} color="#D32F2F" />
                  <Text style={styles.errorText}>{hataMesaji}</Text>
                </View>
              )}

              {/* Kart Türü Segmented Switcher */}
              <Text style={styles.fieldLabel}>Kart Türü Seçimi *</Text>
              <View style={styles.segmentedContainer}>
                <Pressable
                  onPress={() => setKartTuru('Kredi')}
                  style={[styles.segmentTab, kartTuru === 'Kredi' && styles.segmentTabActive]}
                  accessibilityRole="tab"
                  accessibilityState={{ selected: kartTuru === 'Kredi' }}
                >
                  <Ionicons
                    name="card"
                    size={16}
                    color={kartTuru === 'Kredi' ? '#FFFFFF' : ZiraatColors.textSecondary}
                  />
                  <Text
                    style={[
                      styles.segmentTabText,
                      kartTuru === 'Kredi' && styles.segmentTabTextActive,
                    ]}
                  >
                    Enkasa Kart Combo (Kredi)
                  </Text>
                </Pressable>

                <Pressable
                  onPress={() => setKartTuru('Banka')}
                  style={[styles.segmentTab, kartTuru === 'Banka' && styles.segmentTabActive]}
                  accessibilityRole="tab"
                  accessibilityState={{ selected: kartTuru === 'Banka' }}
                >
                  <Ionicons
                    name="wallet-outline"
                    size={16}
                    color={kartTuru === 'Banka' ? '#FFFFFF' : ZiraatColors.textSecondary}
                  />
                  <Text
                    style={[
                      styles.segmentTabText,
                      kartTuru === 'Banka' && styles.segmentTabTextActive,
                    ]}
                  >
                    Enkasa Kart (Debit)
                  </Text>
                </Pressable>
              </View>

              {/* Kredi Kartı Limit Alanı */}
              {kartTuru === 'Kredi' ? (
                <View style={{ marginTop: 14 }}>
                  <ZiraatInput
                    label="Tahsis Edilecek Kredi Kartı Limiti (TL) *"
                    placeholder="Örn: 50000"
                    value={krediLimiti}
                    onChangeText={(val: string) => setKrediLimiti(val.replace(/[^0-9]/g, ''))}
                    keyboardType="numeric"
                  />

                  {/* Hızlı Limit Butonları */}
                  <Text style={styles.quickLabel}>Hızlı Limit Seçimi:</Text>
                  <View style={styles.quickLimitRow}>
                    {['25000', '50000', '100000', '250000', '500000'].map((lim: string) => (
                      <Pressable
                        key={lim}
                        onPress={() => setKrediLimiti(lim)}
                        style={[
                          styles.quickLimitChip,
                          krediLimiti === lim && styles.quickLimitChipActive,
                        ]}
                        accessibilityRole="button"
                      >
                        <Text
                          style={[
                            styles.quickLimitChipText,
                            krediLimiti === lim && styles.quickLimitChipTextActive,
                          ]}
                        >
                          {(parseInt(lim, 10) / 1000).toFixed(0)} Bin TL
                        </Text>
                      </Pressable>
                    ))}
                  </View>

                  <View style={styles.noticeBox}>
                    <Ionicons name="shield-checkmark" size={16} color={ZiraatColors.income} />
                    <Text style={styles.noticeText}>
                      KKB skoru ve şube gelir belgesi teyit edilmiş sayılarak limit anında tahsis edilecektir.
                    </Text>
                  </View>
                </View>
              ) : (
                <View style={[styles.noticeBox, { marginTop: 16 }]}>
                  <Ionicons name="information-circle-outline" size={16} color={ZiraatColors.primary} />
                  <Text style={styles.noticeText}>
                    {musteri?.hesapNo} numaralı vadesiz mevduat hesabına bağlı ATM ve POS yetkili Banka Kartı üretilecektir.
                  </Text>
                </View>
              )}

              {/* Butonlar */}
              <View style={[styles.buttonsRow, { marginTop: 20 }]}>
                <ZiraatButton
                  title="Vazgeç"
                  variant="outline"
                  onPress={handleCloseInternal}
                  style={{ flex: 1, marginRight: 10 }}
                />
                <ZiraatButton
                  title={loading ? 'Basılıyor...' : 'Kartı Bas ve Teslim Et'}
                  onPress={handleIssue}
                  loading={loading}
                  style={{ flex: 2 }}
                />
              </View>
            </ScrollView>
          )}
        </View>
      </KeyboardAvoidingView>
    </Modal>
  );
};

const styles = StyleSheet.create({
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.5)',
    justifyContent: 'flex-end',
  },
  modalContent: {
    backgroundColor: ZiraatColors.surface,
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    padding: 20,
    ...ZiraatShadows.bottomSheet,
  },
  modalHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  titleGroup: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  iconBadge: {
    width: 38,
    height: 38,
    borderRadius: 10,
    backgroundColor: ZiraatColors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 10,
  },
  title: {
    fontSize: 18,
    fontWeight: '800',
    color: ZiraatColors.text,
  },
  subtitle: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  closeBtn: {
    width: 44,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  summaryBox: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F8F9FA',
    padding: 12,
    borderRadius: 12,
    marginBottom: 14,
  },
  summaryName: {
    fontSize: 15,
    fontWeight: '700',
    color: ZiraatColors.text,
  },
  summaryDetails: {
    fontSize: 12,
    color: ZiraatColors.textMuted,
    marginTop: 2,
  },
  errorBox: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#FFEBEE',
    padding: 10,
    borderRadius: 8,
    marginBottom: 12,
  },
  errorText: {
    fontSize: 12,
    color: '#D32F2F',
    fontWeight: '600',
    marginLeft: 6,
    flex: 1,
  },
  fieldLabel: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.text,
    marginBottom: 8,
  },
  segmentedContainer: {
    flexDirection: 'row',
    backgroundColor: '#F2F2F7',
    padding: 3,
    borderRadius: 12,
  },
  segmentTab: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    minHeight: 44,
    borderRadius: 10,
  },
  segmentTabActive: {
    backgroundColor: ZiraatColors.primary,
    ...ZiraatShadows.card,
  },
  segmentTabText: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.textSecondary,
    marginLeft: 6,
  },
  segmentTabTextActive: {
    color: '#FFFFFF',
    fontWeight: '700',
  },
  quickLabel: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.textMuted,
    marginBottom: 6,
  },
  quickLimitRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
    marginBottom: 10,
  },
  quickLimitChip: {
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 16,
    backgroundColor: '#F2F2F7',
    minHeight: 44,
    justifyContent: 'center',
    alignItems: 'center',
  },
  quickLimitChipActive: {
    backgroundColor: '#FFF0F1',
    borderWidth: 1.5,
    borderColor: ZiraatColors.primary,
  },
  quickLimitChipText: {
    fontSize: 12,
    fontWeight: '600',
    color: ZiraatColors.text,
  },
  quickLimitChipTextActive: {
    color: ZiraatColors.primaryDark,
    fontWeight: '700',
  },
  noticeBox: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    backgroundColor: '#F8F9FA',
    padding: 10,
    borderRadius: 8,
    marginVertical: 10,
  },
  noticeText: {
    fontSize: 12,
    color: ZiraatColors.textSecondary,
    marginLeft: 6,
    flex: 1,
    lineHeight: 16,
  },
  buttonsRow: {
    flexDirection: 'row',
    alignItems: 'center',
    marginTop: 14,
  },
  resultContainer: {
    alignItems: 'center',
    paddingVertical: 10,
  },
  resultBadge: {
    marginBottom: 10,
  },
  resultTitle: {
    fontSize: 20,
    fontWeight: '800',
    color: ZiraatColors.text,
    textAlign: 'center',
  },
  resultSubtitle: {
    fontSize: 13,
    color: ZiraatColors.textSecondary,
    textAlign: 'center',
    marginTop: 4,
    marginBottom: 16,
  },
  cardVisual: {
    width: '100%',
    height: 160,
    borderRadius: 16,
    backgroundColor: '#1C1C1E',
    padding: 16,
    justifyContent: 'space-between',
    ...ZiraatShadows.cardHover,
  },
  cardVisualTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  cardVisualBank: {
    fontSize: 13,
    fontWeight: '800',
    color: '#FFFFFF',
    letterSpacing: 1,
  },
  cardChip: {
    width: 32,
    height: 24,
    borderRadius: 4,
    backgroundColor: '#D4AF37',
  },
  cardPan: {
    fontSize: 17,
    fontWeight: '700',
    color: '#FFFFFF',
    letterSpacing: 2,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
  },
  cardVisualBottom: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  cardHolder: {
    fontSize: 12,
    fontWeight: '600',
    color: '#FFFFFF',
    textTransform: 'uppercase',
    flex: 1,
    marginRight: 8,
  },
  cardExp: {
    fontSize: 11,
    fontWeight: '600',
    color: 'rgba(255, 255, 255, 0.85)',
  },
  cardSecurityRow: {
    alignItems: 'flex-end',
  },
  cardCvv: {
    fontSize: 11,
    fontWeight: '700',
    color: '#FFD700',
    marginTop: 2,
    fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace',
  },
  copyCardButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: '#F2F2F7',
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderRadius: 12,
    marginTop: 14,
    minHeight: 44,
  },
  copyCardButtonText: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.primary,
    marginLeft: 8,
  },
  limitBadge: {
    backgroundColor: '#E8F5E9',
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 20,
    marginTop: 14,
  },
  limitText: {
    fontSize: 13,
    fontWeight: '700',
    color: ZiraatColors.income,
  },
});

export default IssueCardModal;
