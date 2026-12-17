/**
 * Enkasa Kart Combo Görsel Kart Bileşeni
 * - Enkasa Enkasa Kart Combo Kurumsal Tasarımı
 * - EMV Altın Çip & Temassız Dalga İkonu
 * - Kabartma formatında kart numarası ve son kullanma tarihi
 */

import React from 'react';
import { View, Text, StyleSheet } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { ZiraatColors, ZiraatShadows } from '../constants/ZiraatTheme';

interface BankCardVisualProps {
  cardNumber?: string;
  holderName?: string;
  expiry?: string;
  cardType?: 'combo' | 'credit' | 'debit';
  cvv?: string;
  showFullDetails?: boolean;
}

export const BankCardVisual: React.FC<BankCardVisualProps> = ({
  cardNumber = '9999 0000 0000 0004',
  holderName = 'CAN DEMIR',
  expiry = '12/30',
  cardType = 'combo',
  cvv = '123',
  showFullDetails = false,
}) => {
  const cleanNumber = cardNumber.replace(/\s+/g, '');
  const formattedNumber = showFullDetails
    ? (cleanNumber.length === 16
        ? `${cleanNumber.slice(0, 4)} ${cleanNumber.slice(4, 8)} ${cleanNumber.slice(8, 12)} ${cleanNumber.slice(12, 16)}`
        : cardNumber)
    : (cleanNumber.length === 16
        ? `${cleanNumber.slice(0, 4)} •••• •••• ${cleanNumber.slice(12)}`
        : cardNumber);

  return (
    <View style={styles.cardContainer}>
      <View style={styles.cardBackground}>
        {/* Üst Bar: Banka Başlığı ve Temassız Dalga */}
        <View style={styles.cardHeader}>
          <View style={styles.bankNameWrapper}>
            <View style={styles.miniLogo}>
              <Ionicons name="leaf" size={12} color="#FFFFFF" />
            </View>
            <Text style={styles.bankName}>ENKASA</Text>
          </View>
          <View style={styles.contactlessWrapper}>
            <Ionicons name="wifi" size={20} color="rgba(255, 255, 255, 0.85)" style={{ transform: [{ rotate: '90deg' }] }} />
          </View>
        </View>

        {/* EMV Altın Çip & Enkasa Kart Combo Rozeti */}
        <View style={styles.chipRow}>
          <View style={styles.emvChip}>
            <View style={styles.chipLineHorizontal} />
            <View style={styles.chipLineVertical} />
          </View>
          <View style={styles.comboBadge}>
            <Text style={styles.comboText}>enkasa kart</Text>
            <Text style={styles.comboSub}>COMBO</Text>
          </View>
        </View>

        {/* Maskeli Kart Numarası */}
        <View style={styles.numberWrapper}>
          <Text style={styles.cardNumberText} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.8}>
            {formattedNumber}
          </Text>
        </View>

        {/* Kart Sahibi ve Son Kullanma (Break-UI Korumalı Flex Düzeni) */}
        <View style={styles.footerRow}>
          <View style={styles.holderNameWrapper}>
            <Text style={styles.label}>KART SAHİBİ</Text>
            <Text
              style={styles.holderNameText}
              numberOfLines={1}
              ellipsizeMode="tail"
            >
              {holderName.toUpperCase()}
            </Text>
          </View>
          <View style={styles.expiryWrapper}>
            <Text style={styles.label}>S.K.T</Text>
            <Text style={styles.expiryText}>{expiry}</Text>
          </View>
          {showFullDetails && cvv ? (
            <View style={styles.cvvWrapper}>
              <Text style={styles.label}>CVV</Text>
              <Text style={styles.cvvText}>{cvv}</Text>
            </View>
          ) : null}
          <View style={styles.cardBrandLogo}>
            <View style={[styles.masterCircle, { backgroundColor: '#EB001B' }]} />
            <View style={[styles.masterCircle, { backgroundColor: '#F79E1B', marginLeft: -12, opacity: 0.9 }]} />
          </View>
        </View>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  cardContainer: {
    width: '100%',
    aspectRatio: 1.58, // Standart kredi kartı en-boy oranı (85.60 x 53.98)
    borderRadius: 16,
    overflow: 'hidden',
    ...ZiraatShadows.cardHover,
    marginVertical: 12,
  },
  cardBackground: {
    flex: 1,
    backgroundColor: '#1E1E24',
    padding: 20,
    justifyContent: 'space-between',
    borderWidth: 1,
    borderColor: 'rgba(255, 255, 255, 0.1)',
  },
  cardHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  bankNameWrapper: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  miniLogo: {
    width: 20,
    height: 20,
    borderRadius: 5,
    backgroundColor: ZiraatColors.primary,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 6,
  },
  bankName: {
    fontSize: 13,
    fontWeight: '800',
    color: '#FFFFFF',
    letterSpacing: 1,
  },
  contactlessWrapper: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  chipRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 4,
  },
  emvChip: {
    width: 44,
    height: 32,
    borderRadius: 6,
    backgroundColor: '#D4AF37', // Altın sarısı
    borderWidth: 1,
    borderColor: '#B8972E',
    overflow: 'hidden',
    justifyContent: 'center',
    alignItems: 'center',
  },
  chipLineHorizontal: {
    position: 'absolute',
    width: '100%',
    height: 1,
    backgroundColor: '#A68220',
  },
  chipLineVertical: {
    position: 'absolute',
    height: '100%',
    width: 1,
    backgroundColor: '#A68220',
  },
  comboBadge: {
    alignItems: 'flex-end',
  },
  comboText: {
    fontSize: 15,
    fontWeight: '800',
    color: '#FFFFFF',
    fontStyle: 'italic',
    letterSpacing: 0.5,
  },
  comboSub: {
    fontSize: 10,
    fontWeight: '700',
    color: ZiraatColors.primary,
    letterSpacing: 1.5,
  },
  numberWrapper: {
    marginTop: 8,
  },
  cardNumberText: {
    fontSize: 19,
    fontWeight: '600',
    color: '#FFFFFF',
    letterSpacing: 3,
    fontFamily: 'monospace',
    textShadowColor: 'rgba(0, 0, 0, 0.5)',
    textShadowOffset: { width: 0, height: 1 },
    textShadowRadius: 2,
  },
  footerRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-end',
    marginTop: 6,
  },
  holderNameWrapper: {
    flex: 1,
    minWidth: 0,
    marginRight: 8,
  },
  label: {
    fontSize: 8,
    fontWeight: '600',
    color: 'rgba(255, 255, 255, 0.6)',
    letterSpacing: 0.5,
    marginBottom: 2,
  },
  holderNameText: {
    fontSize: 13,
    fontWeight: '700',
    color: '#FFFFFF',
    letterSpacing: 1,
  },
  expiryWrapper: {
    alignItems: 'center',
    flexShrink: 0,
    marginHorizontal: 8,
  },
  expiryText: {
    fontSize: 13,
    fontWeight: '700',
    color: '#FFFFFF',
    letterSpacing: 1,
  },
  cvvWrapper: {
    alignItems: 'center',
    flexShrink: 0,
    marginHorizontal: 8,
  },
  cvvText: {
    fontSize: 13,
    fontWeight: '700',
    color: '#FFD700',
    letterSpacing: 1,
  },
  cardBrandLogo: {
    flexDirection: 'row',
    alignItems: 'center',
    flexShrink: 0,
  },
  masterCircle: {
    width: 24,
    height: 24,
    borderRadius: 12,
  },
});

export default BankCardVisual;
