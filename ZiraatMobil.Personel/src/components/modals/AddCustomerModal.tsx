/**
 * Yeni Müşteri Tanımlama Formu (AddCustomerModal.tsx)
 * Enkasa Şube Gişe Protokolü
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
  Alert,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { ZiraatColors, ZiraatShadows } from '../../constants/ZiraatTheme';
import { ZiraatButton } from '../ZiraatButton';
import { ZiraatInput } from '../ZiraatInput';
import { PersonelApi, dogrulaTcKimlik } from '../../services/personelApi';

interface AddCustomerModalProps {
  visible: boolean;
  onClose: () => void;
  onCustomerAdded: () => void;
}

export const AddCustomerModal: React.FC<AddCustomerModalProps> = ({
  visible,
  onClose,
  onCustomerAdded,
}) => {
  const [tcNo, setTcNo] = useState('');
  const [adSoyad, setAdSoyad] = useState('');
  const [telefon, setTelefon] = useState('');
  const [adres, setAdres] = useState('');
  const [ilkBakiye, setIlkBakiye] = useState('');
  const [sifre, setSifre] = useState('');
  const [loading, setLoading] = useState(false);
  const [hataMesaji, setHataMesaji] = useState('');

  const handleSave = async () => {
    setHataMesaji('');

    const cleanTc = tcNo.trim();
    if (cleanTc.length !== 11) {
      setHataMesaji('T.C. Kimlik Numarası tam 11 hane olmalıdır.');
      return;
    }

    if (!dogrulaTcKimlik(cleanTc)) {
      setHataMesaji('Geçersiz T.C. Kimlik Numarası (Algoritmik kontrol başarısız).');
      return;
    }

    if (!adSoyad.trim() || adSoyad.trim().length < 3) {
      setHataMesaji('Lütfen geçerli ad ve soyad giriniz.');
      return;
    }

    if (sifre.length < 6) {
      setHataMesaji('Dijital bankacılık PIN şifresi en az 6 hane olmalıdır.');
      return;
    }

    const parsedBakiye = parseFloat(ilkBakiye.replace(',', '.')) || 0;
    if (parsedBakiye < 0) {
      setHataMesaji('Açılış bakiyesi 0 veya daha büyük bir tutar olmalıdır.');
      return;
    }

    setLoading(true);
    try {
      const response = await PersonelApi.musteriEkle({
        tcNo: cleanTc,
        adSoyad: adSoyad.trim(),
        telefon: telefon.trim(),
        adres: adres.trim(),
        ilkBakiye: parsedBakiye,
        sifre: sifre.trim(),
      });

      if (response.basarili) {
        Alert.alert('Kayıt Başarılı', response.mesaj, [
          {
            text: 'Tamam',
            onPress: () => {
              // Formu temizle
              setTcNo('');
              setAdSoyad('');
              setTelefon('');
              setAdres('');
              setIlkBakiye('');
              setSifre('');
              onCustomerAdded();
              onClose();
            },
          },
        ]);
      } else {
        setHataMesaji(response.mesaj || 'Müşteri kaydı tamamlanamadı.');
      }
    } catch {
      setHataMesaji('Sunucu iletişim hatası oluştu.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal visible={visible} animationType="slide" transparent onRequestClose={onClose}>
      <KeyboardAvoidingView
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        style={styles.modalOverlay}
      >
        <View style={styles.modalContent}>
          {/* Header */}
          <View style={styles.modalHeader}>
            <View style={styles.titleGroup}>
              <View style={styles.iconBadge}>
                <Ionicons name="person-add" size={20} color={ZiraatColors.primary} />
              </View>
              <View>
                <Text style={styles.title}>Yeni Müşteri Tanımlama</Text>
                <Text style={styles.subtitle}>Şube Gişe Müşteri Açılış Protokolü</Text>
              </View>
            </View>

            <Pressable
              onPress={onClose}
              style={styles.closeBtn}
              accessibilityRole="button"
              accessibilityLabel="Kapat"
            >
              <Ionicons name="close" size={22} color={ZiraatColors.text} />
            </Pressable>
          </View>

          {/* Form Alanı */}
          <ScrollView showsVerticalScrollIndicator={false} style={{ maxHeight: 460 }}>
            {!!hataMesaji && (
              <View style={styles.errorBox}>
                <Ionicons name="alert-circle" size={18} color="#D32F2F" />
                <Text style={styles.errorText}>{hataMesaji}</Text>
              </View>
            )}

            <ZiraatInput
              label="T.C. Kimlik Numarası *"
              placeholder="11 Haneli TCKN"
              value={tcNo}
              onChangeText={(val: string) => setTcNo(val.replace(/[^0-9]/g, '').slice(0, 11))}
              keyboardType="number-pad"
              maxLength={11}
              showClearButton
              helperText="11 haneli TCKN (Algoritmik Mod-10/11 kontrolü uygulanır)"
            />

            <ZiraatInput
              label="Ad Soyad *"
              placeholder="Örn: Ahmet Yılmaz"
              value={adSoyad}
              onChangeText={(val: string) => setAdSoyad(val)}
              autoCapitalize="words"
            />

            <ZiraatInput
              label="Cep Telefonu"
              placeholder="05xx xxx xx xx"
              value={telefon}
              onChangeText={(val: string) => setTelefon(val)}
              keyboardType="phone-pad"
            />

            <ZiraatInput
              label="İkametgâh Adresi"
              placeholder="İlçe / İl"
              value={adres}
              onChangeText={(val: string) => setAdres(val)}
            />

            <ZiraatInput
              label="İlk Açılış Bakiyesi (TL)"
              placeholder="0,00"
              value={ilkBakiye}
              onChangeText={(val: string) => setIlkBakiye(val)}
              keyboardType="numeric"
              helperText="İsteğe bağlı başlangıç mevduat tutarı (TL)"
            />

            <ZiraatInput
              label="İlk Dijital PIN Şifresi (6 Hane) *"
              placeholder="6 Haneli Sayısal PIN"
              value={sifre}
              onChangeText={(val: string) => setSifre(val.replace(/[^0-9]/g, '').slice(0, 6))}
              keyboardType="number-pad"
              maxLength={6}
              secureTextEntry
              autoCapitalize="none"
              autoCorrect={false}
              spellCheck={false}
              helperText="Müşterinin mobil/ATM ilk girişinde kullanacağı 6 haneli PIN"
            />

            <View style={styles.noticeBox}>
              <Ionicons name="information-circle-outline" size={16} color={ZiraatColors.primary} />
              <Text style={styles.noticeText}>
                Müşteri kaydıyla birlikte vadesiz TL mevduat hesabı ve IBAN numarası otomatik üretilecektir.
              </Text>
            </View>
          </ScrollView>

          {/* Butonlar */}
          <View style={styles.buttonsRow}>
            <ZiraatButton
              title="İptal"
              variant="outline"
              onPress={onClose}
              style={{ flex: 1, marginRight: 10 }}
            />
            <ZiraatButton
              title={loading ? 'Kaydediliyor...' : 'Müşteriyi Kaydet'}
              onPress={handleSave}
              loading={loading}
              style={{ flex: 2 }}
            />
          </View>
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
});

export default AddCustomerModal;
