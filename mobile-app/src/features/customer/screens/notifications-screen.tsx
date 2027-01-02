import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { usePurchases } from '@/providers/purchase-provider';
import { formatDateTime } from '@/utils/date-format';
import { getNotebookBook } from './book-notebook-screen';

type NotificationEvent = {
  id: string;
  at: string;
  title: string;
  detail: string;
  icon: React.ComponentProps<typeof Ionicons>['name'];
  bookId?: string;
};

export default function NotificationsScreen() {
  const { language, isRTL } = useLanguage();
  const { purchases } = usePurchases();
  const params = useLocalSearchParams<{ type?: string | string[]; bookId?: string | string[]; sentAt?: string | string[] }>();
  const [read, setRead] = useState<Set<string>>(() => new Set());
  const t = (ar: string, en: string) => isRTL ? ar : en;
  const type = Array.isArray(params.type) ? params.type[0] : params.type;
  const routeBookId = Array.isArray(params.bookId) ? params.bookId[0] : params.bookId;
  const sentAt = Array.isArray(params.sentAt) ? params.sentAt[0] : params.sentAt;
  const publishedBook = type === 'book-published' && routeBookId
    ? getNotebookBook(routeBookId)
    : undefined;
  const events: NotificationEvent[] = [
    ...purchases.flatMap((purchase): NotificationEvent[] => [
      {
        id: purchase.id,
        at: purchase.boughtAt,
        title: purchase.intent === 'gift'
          ? t('تم إرسال هدية', 'Gift sent')
          : purchase.giftTo
            ? t('وصلتك هدية', 'You received a gift')
            : t('تم تأكيد الشراء', 'Purchase confirmed'),
        detail: purchase.title,
        icon: purchase.giftTo ? 'gift-outline' : 'receipt-outline',
      },
      ...(purchase.intent === 'gift' && purchase.giftClaimedAt ? [{
        id: `gift-claimed:${purchase.id}`,
        at: purchase.giftClaimedAt,
        title: t('استلم المستلم هديتك', 'Your gift was claimed'),
        detail: purchase.title,
        icon: 'gift-outline' as const,
      }] : []),
      ...purchase.vouchers.flatMap((voucher) => voucher.history.map((use) => ({
        id: `${voucher.key}:${use.at}`,
        at: use.at,
        title: t('تم استخدام كوبون', 'Coupon redeemed'),
        detail: `${purchase.title} · ${t(use.branch.ar, use.branch.en)}`,
        icon: 'ticket-outline' as const,
      }))),
      ...[14, 3].flatMap((days) => {
        const at = new Date(purchase.expiresAt).getTime() - days * 86_400_000;
        return purchase.intent !== 'gift' && Number.isFinite(at) && at <= Date.now() && Date.now() < new Date(purchase.expiresAt).getTime()
          ? [{
            id: `${purchase.id}:${days}`,
            at: new Date(at).toISOString(),
            title: t(`ينتهي الدفتر خلال ${days} يومًا`, `Book expires in ${days} days`),
            detail: purchase.title,
            icon: 'time-outline' as const,
          }]
          : [];
      }),
    ]),
    ...(publishedBook ? [{
      id: `book-published:${publishedBook.id}`,
      at: sentAt || new Date().toISOString(),
      title: t('كتاب جديد متاح', 'New book published'),
      detail: language === 'ar' ? publishedBook.titleAr : publishedBook.titleEn,
      icon: 'book-outline' as const,
      bookId: publishedBook.id,
    }] : []),
  ].sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime());
  const row = { flexDirection: isRTL ? 'row-reverse' as const : 'row' as const };
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  return <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
    <View style={[styles.header, row]}>
      <Pressable accessibilityLabel={t('رجوع', 'Back')} onPress={() => router.back()} style={styles.button}><Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={22} color={C.ink} /></Pressable>
      <Text style={styles.title}>{t('الإشعارات', 'Notifications')}</Text><View style={styles.button} />
    </View>
    <ScrollView contentContainerStyle={styles.content}>
      {!!events.length && <Pressable onPress={() => setRead(new Set(events.map((event) => event.id)))}><Text style={[styles.action, align]}>{t('تحديد الكل كمقروء', 'Mark all as read')}</Text></Pressable>}
      {!events.length && <View style={styles.empty}><Ionicons name="notifications-outline" size={32} color={C.olive} /><Text style={styles.body}>{t('لا توجد إشعارات بعد', 'No notifications yet')}</Text></View>}
      {events.map((event) => <Pressable key={event.id} onPress={() => {
        setRead((current) => new Set([...current, event.id]));
        if (event.bookId) router.push({ pathname: '/book-preview', params: { bookId: event.bookId } });
      }} style={[styles.card, row, !read.has(event.id) && styles.unread]}>
        <View style={styles.icon}><Ionicons name={event.icon} size={21} color={C.olive} /></View>
        <View style={styles.copy}>
          <Text style={[styles.heading, align]}>{event.title}</Text>
          <Text style={[styles.body, align]}>{event.detail}</Text>
          <Text style={[styles.date, align]}>{formatDateTime(event.at, isRTL ? 'ar' : 'en')}</Text>
        </View>
      </Pressable>)}
    </ScrollView>
  </SafeAreaView>;
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper }, header: { height: 54, paddingHorizontal: 14, alignItems: 'center' },
  button: { width: IrbidbookButtonSizes.icon, height: IrbidbookButtonSizes.icon, alignItems: 'center', justifyContent: 'center' },
  title: { flex: 1, textAlign: 'center', color: C.ink, fontSize: 17, fontWeight: '700' },
  content: { padding: 16, gap: 10 }, card: { padding: 14, gap: 12, borderRadius: 16, backgroundColor: C.surface, alignItems: 'flex-start' },
  unread: { borderWidth: 1, borderColor: C.primarySoft }, icon: { width: 40, height: 40, borderRadius: 14, backgroundColor: C.primarySoft, alignItems: 'center', justifyContent: 'center' },
  copy: { flex: 1 }, heading: { color: C.ink, fontSize: 15, fontWeight: '700' }, body: { color: C.inkSoft, fontSize: 13, marginTop: 4 },
  date: { color: C.inkSoft, fontSize: 11, marginTop: 5 }, action: { minHeight: IrbidbookButtonSizes.compact, textAlignVertical: 'center', color: C.olive, fontSize: 13, fontWeight: '700', paddingHorizontal: 8 },
  empty: { alignItems: 'center', padding: 32, gap: 8, backgroundColor: C.surface, borderRadius: 16 },
});
