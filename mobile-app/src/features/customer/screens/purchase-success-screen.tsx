import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Animated, Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';

import { IrbidbookButtonSizes, IrbidbookColors } from '../../../constants/theme';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { formatDate } from '@/utils/date-format';

type RouteParams = {
  bookId?: string | string[];
  bookTitle?: string | string[];
  orderNumber?: string | string[];
  buyer?: string | string[];
  purchasedAt?: string | string[];
  expiresAt?: string | string[];
  discountCode?: string | string[];
  paymentMethod?: string | string[];
  intent?: string | string[];
  amount?: string | string[];
  validityMonths?: string | string[];
  recipientPhone?: string | string[];
  giftMessage?: string | string[];
};

function first(value?: string | string[]) {
  return Array.isArray(value) ? value[0] : value;
}

export default function PurchaseSuccessScreen() {
  const { language, isRTL, t } = useLanguage();
  const params = useLocalSearchParams<RouteParams>();
  const bookId = first(params.bookId) || 'irbid-2026';
  const bookTitle = first(params.bookTitle) || t('checkout.bookDefault');
  const orderNumber = first(params.orderNumber) || '—';
  const buyer = first(params.buyer) || t('purchaseSuccess.accountBuyer');
  const purchasedAt = first(params.purchasedAt);
  const expiresAt = first(params.expiresAt);
  const discountCode = first(params.discountCode);
  const paymentMethod = first(params.paymentMethod);
  const intent = first(params.intent);
  const recipientPhone = first(params.recipientPhone);
  const giftMessage = first(params.giftMessage);
  const amount = Number(first(params.amount));
  const [pulse] = useState(() => new Animated.Value(0));

  useEffect(() => {
    const animation = Animated.loop(
      Animated.sequence([
        Animated.timing(pulse, { toValue: 1, duration: 1300, useNativeDriver: true }),
        Animated.timing(pulse, { toValue: 0, duration: 1300, useNativeDriver: true }),
      ]),
    );
    animation.start();
    return () => animation.stop();
  }, [pulse]);

  const formatPrice = Number.isFinite(amount)
    ? `${new Intl.NumberFormat(language === 'ar' ? 'ar-JO' : 'en-JO', {
        minimumFractionDigits: 3,
        maximumFractionDigits: 3,
      }).format(amount)} ${t('checkout.currency')}`
    : '—';
  const paymentLabel = paymentMethod === 'apple-pay'
    ? t('purchaseSuccess.applePay')
    : t('purchaseSuccess.bankCard');
  const shortOrderNumber = orderNumber.slice(-4).toUpperCase();
  const gift = intent === 'gift';
  const row = (label: string, value: string, bold = false) => (
    <View style={[styles.receiptRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]} key={label}>
      <Text style={[styles.rowLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{label}</Text>
      <Text style={[styles.rowValue, bold && styles.boldValue, { textAlign: isRTL ? 'left' : 'right' }]}>{value}</Text>
    </View>
  );

  return (
    <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={styles.hero}>
          <View style={styles.checkWrap}>
            <Animated.View
              style={[
                styles.halo,
                {
                  opacity: pulse.interpolate({ inputRange: [0, 1], outputRange: [0.2, 0.55] }),
                  transform: [{ scale: pulse.interpolate({ inputRange: [0, 1], outputRange: [1, 1.28] }) }],
                },
              ]}
            />
            <View style={styles.checkCircle}>
              <Ionicons name="checkmark" size={39} color={IrbidbookColors.white} />
            </View>
          </View>
          <Text style={styles.title}>{gift ? t('purchaseSuccess.giftSentTitle') : t('purchaseSuccess.title')}</Text>
          <Text style={styles.description}>
            {gift
              ? `${t('purchaseSuccess.giftSentDescription')} ${recipientPhone || '—'}`
              : t('purchaseSuccess.description')}
          </Text>
        </View>

        <View style={styles.receipt}>
          <View style={[styles.receiptHeader, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <View style={[styles.bookNameBlock, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
              <Text style={styles.receiptTitle}>{t('purchaseSuccess.receiptTitle')}</Text>
              <Text style={styles.bookTitle}>{bookTitle}</Text>
            </View>
            <Text style={styles.digitalBadge}>{gift ? t('purchaseSuccess.giftDigitalBadge') : t('purchaseSuccess.digitalBadge')}</Text>
          </View>
          <View style={styles.receiptBody}>
            {row(t('purchaseSuccess.orderNumber'), orderNumber)}
            {row(t('purchaseSuccess.buyer'), buyer)}
            {row(t('purchaseSuccess.purchaseDate'), formatDate(purchasedAt, language))}
            {row(t('purchaseSuccess.expiryDate'), formatDate(expiresAt, language), false)}
            {discountCode ? row(t('purchaseSuccess.discountCode'), discountCode) : null}
            {row(t('purchaseSuccess.paymentMethod'), paymentLabel)}
            <View style={styles.dashedDivider} />
            {row(t('purchaseSuccess.amountPaid'), formatPrice, true)}
          </View>
          <View style={[styles.receiptFooter, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <Text style={styles.footerBrand}>{t('purchaseSuccess.brand')}</Text>
            <Text style={styles.footerOrder}>{shortOrderNumber}#</Text>
          </View>
        </View>

        {gift && (
          <View style={[styles.giftBox, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <View style={styles.giftIcon}><Ionicons name="gift-outline" size={24} color={IrbidbookColors.primaryPressed} /></View>
            <View style={styles.giftCopy}>
              <Text style={[styles.giftTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('purchaseSuccess.giftTitle')}</Text>
              <Text style={[styles.giftDescription, { textAlign: isRTL ? 'right' : 'left' }]}>
                {t('purchaseSuccess.recipientPhone')}: {recipientPhone || '—'}
              </Text>
              {!!giftMessage && <Text style={[styles.giftDescription, { textAlign: isRTL ? 'right' : 'left' }]}>{t('purchaseSuccess.giftMessage')}: {giftMessage}</Text>}
            </View>
          </View>
        )}

        <View style={styles.actions}>
          {!gift && <Pressable
            accessibilityRole="button"
            onPress={() => router.replace({ pathname: '/owned-book', params: { bookId } })}
            style={[styles.primaryButton, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}
          >
            <Ionicons name="book-outline" size={20} color={IrbidbookColors.white} />
            <Text style={styles.primaryText}>{t('purchaseSuccess.openBook')}</Text>
          </Pressable>}
          <Pressable
            accessibilityRole="button"
            onPress={() => router.replace('/tabs/books')}
            style={styles.secondaryButton}
          >
            <Text style={styles.secondaryText}>{t('purchaseSuccess.myBooks')}</Text>
          </Pressable>
          <Pressable accessibilityRole="link" onPress={() => router.replace('/tabs')} style={[styles.homeLink, { flexDirection: isRTL ? 'row' : 'row-reverse' }]}>
            <Text style={styles.homeLinkText}>{t('purchaseSuccess.home')}</Text>
            <Ionicons name="home-outline" size={17} color={IrbidbookColors.inkSoft} />
          </Pressable>
        </View>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: { flex: 1, backgroundColor: IrbidbookColors.paper },
  content: { width: '100%', maxWidth: 560, alignSelf: 'center', paddingHorizontal: 14, paddingTop: 10, paddingBottom: 30 },
  hero: { alignItems: 'center', marginBottom: 20 },
  checkWrap: { width: 104, height: 104, alignItems: 'center', justifyContent: 'center' },
  halo: { position: 'absolute', width: 104, height: 104, borderRadius: 52, backgroundColor: IrbidbookColors.surface },
  checkCircle: { width: 56, height: 56, borderRadius: 28, alignItems: 'center', justifyContent: 'center', backgroundColor: IrbidbookColors.olive, elevation: 5, shadowColor: IrbidbookColors.shadow, shadowOpacity: 0.2, shadowRadius: 8, shadowOffset: { width: 0, height: 4 } },
  title: { marginTop: 1, color: IrbidbookColors.ink, fontSize: 21, fontWeight: '900', textAlign: 'center' },
  description: { marginTop: 4, color: IrbidbookColors.inkSoft, fontSize: 13, lineHeight: 20, textAlign: 'center' },
  receipt: { overflow: 'hidden', borderRadius: 12, backgroundColor: IrbidbookColors.surface, elevation: 3, shadowColor: IrbidbookColors.shadow, shadowOpacity: 0.09, shadowRadius: 8, shadowOffset: { width: 0, height: 3 } },
  receiptHeader: { minHeight: 68, alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 14, paddingVertical: 11, backgroundColor: IrbidbookColors.olive },
  bookNameBlock: { flex: 1, marginHorizontal: 8 },
  receiptTitle: { marginBottom: 4, color: IrbidbookColors.whiteStrong, fontSize: 12, fontWeight: '700' },
  bookTitle: { color: IrbidbookColors.white, fontSize: 16, fontWeight: '800' },
  digitalBadge: { overflow: 'hidden', paddingHorizontal: 9, paddingVertical: 5, borderRadius: 14, backgroundColor: IrbidbookColors.whiteSubtle, color: IrbidbookColors.white, fontSize: 10, fontWeight: '700' },
  receiptBody: { paddingHorizontal: 14, paddingTop: 8, paddingBottom: 9 },
  receiptRow: { minHeight: 24, alignItems: 'center', justifyContent: 'space-between', gap: 12 },
  rowLabel: { flex: 1, color: IrbidbookColors.inkSoft, fontSize: 13 },
  rowValue: { flex: 1, color: IrbidbookColors.ink, fontSize: 13, fontWeight: '500' },
  boldValue: { color: IrbidbookColors.olive, fontSize: 16, fontWeight: '900' },
  dashedDivider: { marginTop: 8, marginBottom: 5, borderTopWidth: 1, borderStyle: 'dashed', borderColor: IrbidbookColors.border },
  receiptFooter: { minHeight: 35, alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 14, borderTopWidth: 1, borderTopColor: IrbidbookColors.borderCard },
  footerBrand: { color: IrbidbookColors.inkMuted, fontSize: 10 },
  footerOrder: { color: IrbidbookColors.inkMuted, fontSize: 10 },
  giftBox: { marginTop: 15, padding: 15, alignItems: 'center', gap: 12, borderRadius: 17, borderWidth: 1, borderColor: IrbidbookColors.primarySoft, backgroundColor: IrbidbookColors.primarySoft },
  giftIcon: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderRadius: 13, backgroundColor: IrbidbookColors.surface },
  giftCopy: { flex: 1 },
  giftTitle: { color: IrbidbookColors.ink, fontSize: 14, fontWeight: '800' },
  giftDescription: { marginTop: 3, color: IrbidbookColors.inkSoft, fontSize: 12, lineHeight: 18 },
  actions: { marginTop: 20, gap: 7 },
  primaryButton: { minHeight: IrbidbookButtonSizes.standard, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 9, borderRadius: 16, backgroundColor: IrbidbookColors.olive },
  primaryText: { color: IrbidbookColors.white, fontSize: 15, fontWeight: '800' },
  secondaryButton: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', borderRadius: 16, borderWidth: 1, borderColor: IrbidbookColors.border, backgroundColor: IrbidbookColors.surface },
  secondaryText: { color: IrbidbookColors.ink, fontSize: 14, fontWeight: '700' },
  homeLink: { minHeight: IrbidbookButtonSizes.compact, flexDirection: 'row', alignItems: 'center', justifyContent: 'center' },
  homeLinkText: { color: IrbidbookColors.inkSoft, fontSize: 13, fontWeight: '500' },
});
