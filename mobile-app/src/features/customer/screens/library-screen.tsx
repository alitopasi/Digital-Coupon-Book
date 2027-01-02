import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { useState } from 'react';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';
import { BookCoverColors, IrbidbookButtonSizes, IrbidbookColors as C } from '../../../constants/theme';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { usePurchases } from '../../../providers/purchase-provider';
import { formatDate } from '@/utils/date-format';

const coverColors: Record<string, string> = {
  'irbid-2026': BookCoverColors.irbid,
  restaurants: BookCoverColors.restaurants,
  winter: BookCoverColors.winter,
  outings: BookCoverColors.outings,
  lifestyle: BookCoverColors.lifestyle,
};

export default function LibraryScreen() {
  const { language, isRTL } = useLanguage();
  const { purchases } = usePurchases();
  const [renderedAt] = useState(() => Date.now());
  const ownedBooks = purchases.filter((purchase) => purchase.intent !== 'gift');
  const ar = language === 'ar';
  const t = (arabic: string, english: string) => ar ? arabic : english;
  const formatMoney = (amount: number) =>
    `${new Intl.NumberFormat(ar ? 'ar-JO' : 'en-JO', {
      minimumFractionDigits: 3,
      maximumFractionDigits: 3,
    }).format(amount)} ${t('د.أ', 'JOD')}`;

  return (
    <SafeAreaView style={styles.safe} edges={['top']}>
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={[styles.header, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
          <Text style={[styles.title, { textAlign: isRTL ? 'right' : 'left' }]}>{t('كتبي', 'My books')}</Text>
          <Text style={[styles.subtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
            {t('دفاتر الكوبونات المملوكة لحسابك', 'Coupon books owned by your account')}
          </Text>
        </View>

        {ownedBooks.length === 0 ? (
          <View style={styles.empty}>
            <Ionicons name="book-outline" size={30} color={C.primaryPressed} />
            <Text style={styles.emptyTitle}>{t('لسّا ما عندك دفاتر.', 'No books yet.')}</Text>
            <Text style={styles.emptyHint}>{t('دفاترك المملوكة رح تظهر هون.', 'Your owned books will appear here.')}</Text>
            <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={styles.browseButton}>
              <Text style={styles.browseText}>{t('تصفح الكتب', 'Browse books')}</Text>
            </Pressable>
          </View>
        ) : (
          ownedBooks.map((purchase) => {
            const expired = new Date(purchase.expiresAt).getTime() < renderedAt;
            const totalUses = purchase.vouchers.reduce((sum, voucher) => sum + voucher.usesTotal, 0);
            const usedUses = purchase.vouchers.reduce(
              (sum, voucher) => sum + voucher.history.length,
              0,
            );
            const tornCount = purchase.vouchers.filter((voucher) => voucher.tornAt).length;
            const progressPercent = totalUses > 0
              ? Math.min(100, Math.round(usedUses / totalUses * 100))
              : 0;
            const progressWidth = `${progressPercent}%` as `${number}%`;

            return (
              <Pressable
                key={purchase.id}
                accessibilityRole="button"
                accessibilityLabel={t(`فتح دفتر ${purchase.title}`, `Open ${purchase.title}`)}
                onPress={() => router.push({ pathname: '/owned-book', params: { bookId: purchase.bookId, purchaseId: purchase.id } })}
                style={styles.bookCard}
              >
                <View style={[styles.bookContent, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                  <View style={[styles.cover, { backgroundColor: coverColors[purchase.bookId] ?? C.primaryPressed }]}>
                    <Ionicons name="book-outline" size={30} color={C.inkOnDark} />
                    <Text numberOfLines={3} style={styles.coverTitle}>{purchase.title}</Text>
                    <Text style={styles.coverPrice}>{formatMoney(purchase.amount)}</Text>
                  </View>

                  <View style={styles.details}>
                    <View style={[styles.bookHead, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                      <View style={styles.bookCopy}>
                        <Text numberOfLines={2} style={[styles.bookTitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                          {purchase.title}
                        </Text>
                        <Text style={[styles.expires, { textAlign: isRTL ? 'right' : 'left' }]}>
                          {t('ينتهي', 'Expires')} {formatDate(purchase.expiresAt, language)}
                        </Text>
                      </View>
                      <Text style={[styles.status, expired ? styles.expired : styles.active]}>
                        {expired ? t('منتهي', 'Expired') : t('نشط', 'Active')}
                      </Text>
                    </View>

                    {purchase.giftTo && purchase.giftTo !== purchase.buyerPhone ? (
                      <Text style={[styles.gift, { textAlign: isRTL ? 'right' : 'left' }]}>
                        {t('هدية إلى', 'Gift for')} {purchase.giftTo}
                      </Text>
                    ) : null}
                    {purchase.giftTo && purchase.intent === 'buy' && purchase.giftTo !== purchase.buyerPhone && (
                      <Text style={[styles.gift, { textAlign: isRTL ? 'right' : 'left' }]}>{t('هدية من', 'Gift from')} {purchase.senderName || purchase.buyerPhone || '—'}</Text>
                    )}

                    <View style={[styles.metrics, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                      <Text style={[styles.metric, { textAlign: isRTL ? 'right' : 'left' }]}>
                        {t('مستخدم', 'Used')} <Text style={styles.metricStrong}>{usedUses} / {totalUses}</Text>
                      </Text>
                      <Text style={[styles.torn, { textAlign: isRTL ? 'left' : 'right' }]}>
                        {t('ممزوع', 'Torn')} {tornCount}
                      </Text>
                    </View>
                    <View style={[styles.progress, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                      <View style={[styles.progressFill, { width: progressWidth }]} />
                    </View>
                  </View>
                </View>

                <View style={[styles.open, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                  <View style={[styles.openLabel, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                    <Ionicons name="book-outline" size={17} color={C.primaryPressed} />
                    <Text style={styles.openText}>{t('افتح الدفتر', 'Open the notebook')}</Text>
                  </View>
                  <View style={[styles.priceRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                    <Text style={styles.price}>{formatMoney(purchase.amount)}</Text>
                    <Ionicons name={isRTL ? 'arrow-forward' : 'arrow-back'} size={17} color={C.primaryPressed} />
                  </View>
                </View>
              </Pressable>
            );
          })
        )}

        {ownedBooks.length > 0 ? (
          <View style={styles.more}>
            <Ionicons name="book-outline" size={22} color={C.primaryPressed} />
            <Text style={styles.moreTitle}>{t('بدك دفتر ثاني؟', 'Want another book?')}</Text>
            <Text style={styles.moreHint}>{t('تقدر تشتري نفس الكتاب أكثر من مرة، أو تهديه لحد ثاني.', 'You can buy the same book again, or gift it to someone.')}</Text>
            <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={styles.moreButton}>
              <Text style={styles.moreButtonText}>{t('تصفح الكتب', 'Browse books')}</Text>
            </Pressable>
          </View>
        ) : null}
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  content: { paddingHorizontal: 16, paddingTop: 12, paddingBottom: 22 },
  header: { paddingBottom: 14, borderBottomWidth: 1, borderBottomColor: C.border },
  title: { color: C.ink, fontSize: 20, fontWeight: '900' },
  subtitle: { marginTop: 3, color: C.inkSoft, fontSize: 11 },
  bookCard: { overflow: 'hidden', marginTop: 12, borderRadius: 17, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  bookContent: { gap: 12, padding: 12 },
  cover: { width: 86, height: 112, alignItems: 'center', justifyContent: 'center', gap: 6, padding: 7, borderRadius: 10 },
  coverTitle: { color: C.inkOnDark, fontSize: 10, fontWeight: '800', textAlign: 'center', lineHeight: 14 },
  coverPrice: { color: C.inkOnDark, fontSize: 10, fontWeight: '900' },
  details: { flex: 1, justifyContent: 'space-between', paddingVertical: 1 },
  bookHead: { alignItems: 'flex-start', gap: 5 },
  bookCopy: { flex: 1, minWidth: 0 },
  bookTitle: { color: C.ink, fontSize: 14, fontWeight: '800', lineHeight: 19 },
  expires: { marginTop: 4, color: C.inkSoft, fontSize: 10 },
  status: { overflow: 'hidden', paddingHorizontal: 7, paddingVertical: 3, borderRadius: 10, fontSize: 9, fontWeight: '800' },
  active: { backgroundColor: C.primarySoft, color: C.primaryPressed },
  expired: { backgroundColor: C.claySoft, color: C.clay },
  gift: { marginTop: 4, color: C.clay, fontSize: 10 },
  metrics: { justifyContent: 'space-between', gap: 8, marginTop: 8 },
  metric: { color: C.inkSoft, fontSize: 10 },
  metricStrong: { color: C.ink, fontWeight: '700' },
  torn: { color: C.clay, fontSize: 10 },
  progress: { height: 6, overflow: 'hidden', marginTop: 5, borderRadius: 4, backgroundColor: C.border },
  progressFill: { height: '100%', borderRadius: 4, backgroundColor: C.primaryPressed },
  open: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 12, borderTopWidth: 1, borderStyle: 'dashed', borderTopColor: C.border },
  openLabel: { alignItems: 'center', gap: 7 },
  openText: { color: C.primaryPressed, fontSize: 12, fontWeight: '800' },
  priceRow: { alignItems: 'center', gap: 7 },
  price: { color: C.inkSoft, fontSize: 10 },
  empty: { alignItems: 'center', gap: 9, marginTop: 26, padding: 24, borderRadius: 18, backgroundColor: C.surface },
  emptyTitle: { color: C.ink, fontSize: 14, fontWeight: '800' },
  emptyHint: { color: C.inkSoft, fontSize: 11, textAlign: 'center' },
  browseButton: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', marginTop: 8, paddingHorizontal: 24, borderRadius: 14, backgroundColor: C.primaryPressed },
  browseText: { color: C.white, fontSize: 12, fontWeight: '800' },
  more: { alignItems: 'center', marginTop: 16, padding: 16, borderWidth: 1, borderStyle: 'dashed', borderColor: C.border, borderRadius: 18 },
  moreTitle: { marginTop: 7, color: C.ink, fontSize: 13, fontWeight: '800' },
  moreHint: { marginTop: 4, color: C.inkSoft, fontSize: 10, textAlign: 'center', lineHeight: 16 },
  moreButton: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', marginTop: 12, paddingHorizontal: 24, borderRadius: 14, backgroundColor: C.primaryPressed },
  moreButtonText: { color: C.white, fontSize: 12, fontWeight: '800' },
});
