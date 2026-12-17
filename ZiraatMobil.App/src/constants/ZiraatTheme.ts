/**
 * Enkasa Mobil Kurumsal Tasarım Sistemi & Token'ları
 * WCAG 2.1 AA kontrast ve mobil dokunma ergonomisi standartlarına uyumludur.
 */

export const ZiraatColors = {
  // Kurumsal Marka Renkleri (Enkasa Deep Emerald)
  primary: '#065F46',           // Enkasa Zümrüt Yeşili
  primaryDark: '#044E39',       // Aktif/Basılı Zümrüt (Pressed)
  primaryLight: '#ECFDF5',      // Açık Zümrüt Vurgu Zemini
  primaryGradientEnd: '#064E3B',// Derin kurumsal zümrüt

  // Zemin ve Kart Renkleri
  background: '#F4F5F7',        // Kurumsal açık gri zemin
  surface: '#FFFFFF',           // Kart ve panel beyazı
  surfaceSecondary: '#F8F9FA',  // İkincil panel zemini
  divider: '#E5E5EA',           // İnce ayırıcı çizgiler
  border: '#D1D1D6',            // Giriş input kenarlıkları

  // Tipografi ve Metin Renkleri (WCAG 2.1 AA)
  text: '#1C1C1E',              // Birincil koyu metin
  textSecondary: '#4B5563',     // Açıklama metinleri
  textMuted: '#59595E',         // Yardımcı etiketler (>= 7.0:1 kontrast)
  textLight: '#FFFFFF',         // Koyu zemin üzeri beyaz metin

  // Finansal Durum Renkleri
  income: '#047857',            // Para Girişi (Alacak / Yeşil)
  incomeBg: '#ECFDF5',          // Yeşil rozet zemini
  expense: '#B91C1C',           // Para Çıkışı (Borç / Kırmızı)
  expenseBg: '#FEF2F2',         // Kırmızı rozet zemini
  warning: '#B45309',           // Uyarı rozeti (Amber)
  warningBg: '#FFFBEB',         // Uyarı rozeti zemini
  info: '#3730A3',              // Bilgilendirme / Link (Enkasa Indigo)

  // Kart Bileşeni Özel Renkleri (Enkasa Kart Combo)
  cardGold: '#D4AF37',          // EMV Çip altın sarısı
  cardDarkCombo: '#0F172A',     // Combo Kart Premium Koyu Gradyan
  cardRedCombo: '#065F46',      // Combo Kart Zümrüt Gradyan

  // Saydamlık Katmanları
  overlay: 'rgba(15, 23, 42, 0.45)',
  translucentRed: 'rgba(6, 95, 70, 0.08)',
};

export const ZiraatMetrics = {
  // Apple HIG & Mobile-Native Minimum Dokunma Hedefi (44x44px)
  touchMinTarget: 44,
  buttonHeight: 50,
  inputHeight: 50,

  // Radyuslar
  radiusSmall: 8,
  radiusInput: 12,
  radiusCard: 14,
  radiusModal: 20,
  radiusPill: 999,

  // Boşluklar (Spacing)
  spacingXs: 4,
  spacingSm: 8,
  spacingMd: 12,
  spacingLg: 16,
  spacingXl: 20,
  spacingXxl: 24,
  spacingSection: 32,
};

export const ZiraatTypography = {
  titleLarge: {
    fontSize: 26,
    fontWeight: '700' as const,
    lineHeight: 32,
    color: ZiraatColors.text,
  },
  titleMedium: {
    fontSize: 20,
    fontWeight: '700' as const,
    lineHeight: 26,
    color: ZiraatColors.text,
  },
  titleSmall: {
    fontSize: 17,
    fontWeight: '600' as const,
    lineHeight: 22,
    color: ZiraatColors.text,
  },
  bodyRegular: {
    fontSize: 15,
    fontWeight: '400' as const,
    lineHeight: 20,
    color: ZiraatColors.text,
  },
  bodyMedium: {
    fontSize: 15,
    fontWeight: '500' as const,
    lineHeight: 20,
    color: ZiraatColors.text,
  },
  bodyBold: {
    fontSize: 15,
    fontWeight: '600' as const,
    lineHeight: 20,
    color: ZiraatColors.text,
  },
  caption: {
    fontSize: 13,
    fontWeight: '400' as const,
    lineHeight: 18,
    color: ZiraatColors.textMuted,
  },
  captionMedium: {
    fontSize: 13,
    fontWeight: '500' as const,
    lineHeight: 18,
    color: ZiraatColors.textSecondary,
  },
  amountLarge: {
    fontSize: 28,
    fontWeight: '700' as const,
    letterSpacing: -0.5,
    color: ZiraatColors.text,
  },
};

export const ZiraatShadows = {
  card: {
    shadowColor: '#000000',
    shadowOffset: { width: 0, height: 3 },
    shadowOpacity: 0.07,
    shadowRadius: 8,
    elevation: 3,
  },
  cardHover: {
    shadowColor: '#000000',
    shadowOffset: { width: 0, height: 6 },
    shadowOpacity: 0.12,
    shadowRadius: 12,
    elevation: 6,
  },
  header: {
    shadowColor: '#BA0812',
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.25,
    shadowRadius: 6,
    elevation: 4,
  },
  bottomSheet: {
    shadowColor: '#000000',
    shadowOffset: { width: 0, height: -4 },
    shadowOpacity: 0.12,
    shadowRadius: 16,
    elevation: 10,
  },
};

export default {
  colors: ZiraatColors,
  metrics: ZiraatMetrics,
  typography: ZiraatTypography,
  shadows: ZiraatShadows,
};
