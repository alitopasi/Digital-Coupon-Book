import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';
import { BookCoverColors, IrbidbookButtonSizes, IrbidbookColors as C } from '../../../constants/theme';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { usePurchases, type Purchase } from '../../../providers/purchase-provider';
import { formatDate } from '@/utils/date-format';

const coverColors: Record<string, string> = {
  'irbid-2026': BookCoverColors.irbid,
  restaurants: BookCoverColors.restaurants,
  winter: BookCoverColors.winter,
  outings: BookCoverColors.outings,
  lifestyle: BookCoverColors.lifestyle,
};

export default function HistoryScreen() {
  const { language, isRTL } = useLanguage();
  const { purchases } = usePurchases();
  const ar = language === 'ar';
  const t = (arabic: string, english: string) => ar ? arabic : english;
  const orderedPurchases = [...purchases].sort(
    (a, b) => new Date(b.boughtAt).getTime() - new Date(a.boughtAt).getTime(),
  );

  const openReceipt = (purchase: Purchase) => router.push({
    pathname: '/purchase-success',
    params: {
      bookId: purchase.bookId,
      bookTitle: purchase.title,
      orderNumber: purchase.id,
      purchasedAt: purchase.boughtAt,
      expiresAt: purchase.expiresAt,
      discountCode: purchase.discountCode ?? '',
      paymentMethod: purchase.paymentMethod,
      intent: purchase.intent ?? 'buy',
      amount: String(purchase.amount),
      recipientPhone: purchase.giftTo ?? '',
    },
  } as never);

  const formatAmount = (amount: number) =>
    `${new Intl.NumberFormat(ar ? 'ar-JO' : 'en-JO', {
      minimumFractionDigits: 3,
      maximumFractionDigits: 3,
    }).format(amount)} ${t('د.أ', 'JOD')}`;

  return (
    <SafeAreaView style={styles.safe} edges={['top']}>
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={[styles.header, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
          <Text style={[styles.title, { textAlign: isRTL ? 'right' : 'left' }]}>
            {t('سجل المشتريات', 'Purchase history')}
          </Text>
          <Text style={[styles.subtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
            {t('إيصالاتك والدفاتر المرسلة كهدية', 'Receipts and books sent as gifts')}
          </Text>
        </View>

        {orderedPurchases.length === 0 ? (
          <View style={styles.empty}>
            <Ionicons name="receipt-outline" size={30} color={C.inkSoft} />
            <Text style={styles.emptyText}>{t('لا توجد مشتريات بعد.', 'No purchases yet.')}</Text>
            <Pressable onPress={() => router.replace('/tabs' as never)} style={styles.browseButton}>
              <Text style={styles.browseText}>{t('تصفح الدفاتر', 'Browse books')}</Text>
            </Pressable>
          </View>
        ) : (
          <View style={styles.list}>
            {orderedPurchases.map((purchase) => {
              const sentAsGift = purchase.intent === 'gift' || !!purchase.giftTo;
              return (
                <View key={purchase.id} style={[styles.card, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                  <View style={[styles.cover, { backgroundColor: coverColors[purchase.bookId] ?? C.primaryPressed }]}>
                    <Ionicons name="book-outline" size={23} color={C.inkOnDark} />
                    <Text numberOfLines={3} style={styles.coverTitle}>{purchase.title}</Text>
                  </View>
                  <View style={styles.details}>
                    <View style={[styles.cardHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                      <Text numberOfLines={2} style={[styles.bookTitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                        {purchase.title}
                      </Text>
                      <Text style={[styles.badge, sentAsGift ? styles.giftBadge : styles.completeBadge]}>
                        {sentAsGift
                          ? purchase.giftClaimedAt
                            ? t('تم استلام الهدية', 'Gift claimed')
                            : t('بانتظار الاستلام', 'Awaiting claim')
                          : t('مكتمل', 'Complete')}
                      </Text>
                    </View>
                    <Text style={[styles.meta, { textAlign: isRTL ? 'right' : 'left' }]}>
                      {t('تاريخ الشراء', 'Purchased')}: {formatDate(purchase.boughtAt, language)}
                    </Text>
                    {purchase.giftTo ? (
                      <Text numberOfLines={1} style={[styles.giftRecipient, { textAlign: isRTL ? 'right' : 'left' }]}>
                        {t('أُرسلت إلى', 'Sent to')}: {purchase.giftTo}
                      </Text>
                    ) : null}
                    {purchase.giftClaimedAt ? (
                      <Text style={[styles.meta, { textAlign: isRTL ? 'right' : 'left' }]}>
                        {t('تاريخ الاستلام', 'Claimed')}: {formatDate(purchase.giftClaimedAt, language)}
                      </Text>
                    ) : null}
                    <View style={[styles.footer, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                      <Text style={styles.amount}>{formatAmount(purchase.amount)}</Text>
                      <Pressable
                        accessibilityRole="button"
                        onPress={() => openReceipt(purchase)}
                        style={[styles.receiptButton, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}
                      >
                        <Ionicons name="receipt-outline" size={14} color={C.inkSoft} />
                        <Text style={styles.receiptText}>{t('الإيصال', 'Receipt')}</Text>
                        <Ionicons name={isRTL ? 'chevron-back' : 'chevron-forward'} size={13} color={C.inkSoft} />
                      </Pressable>
                    </View>
                  </View>
                </View>
              );
            })}
          </View>
        )}
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  content: { paddingHorizontal: 16, paddingTop: 12, paddingBottom: 24 },
  header: { paddingBottom: 14, borderBottomWidth: 1, borderBottomColor: C.borderCard },
  title: { color: C.ink, fontSize: 20, fontWeight: '900' },
  subtitle: { marginTop: 3, color: C.inkSoft, fontSize: 11 },
  list: { gap: 12, paddingTop: 16 },
  card: { gap: 12, padding: 12, borderRadius: 16, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  cover: { width: 82, minHeight: 112, alignItems: 'center', justifyContent: 'center', gap: 8, padding: 7, borderRadius: 10 },
  coverTitle: { color: C.inkOnDark, fontSize: 9, fontWeight: '800', textAlign: 'center', lineHeight: 13 },
  details: { flex: 1, justifyContent: 'space-between', gap: 7, paddingVertical: 1 },
  cardHeading: { alignItems: 'flex-start', gap: 7 },
  bookTitle: { flex: 1, color: C.ink, fontSize: 13, fontWeight: '800', lineHeight: 18 },
  badge: { overflow: 'hidden', paddingHorizontal: 7, paddingVertical: 4, borderRadius: 7, fontSize: 8, fontWeight: '700' },
  completeBadge: { color: C.primaryPressed, backgroundColor: C.primarySoft },
  giftBadge: { color: C.clay, backgroundColor: C.claySoft },
  meta: { color: C.inkSoft, fontSize: 10 },
  giftRecipient: { color: C.inkSoft, fontSize: 10 },
  footer: { alignItems: 'center', justifyContent: 'space-between', gap: 7, marginTop: 3 },
  amount: { color: C.primaryPressed, fontSize: 11, fontWeight: '900' },
  receiptButton: { minHeight: IrbidbookButtonSizes.compact, alignItems: 'center', justifyContent: 'center', gap: 4, paddingHorizontal: 10, borderWidth: 1, borderColor: C.border, borderRadius: 12 },
  receiptText: { color: C.inkSoft, fontSize: 9, fontWeight: '700' },
  empty: { alignItems: 'center', gap: 12, marginTop: 22, paddingHorizontal: 20, paddingVertical: 36, borderRadius: 17, backgroundColor: C.surface },
  emptyText: { color: C.inkSoft, fontSize: 12, textAlign: 'center' },
  browseButton: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', marginTop: 2, paddingHorizontal: 17, borderRadius: 16, backgroundColor: C.primaryPressed },
  browseText: { color: C.white, fontSize: 11, fontWeight: '800' },
});
