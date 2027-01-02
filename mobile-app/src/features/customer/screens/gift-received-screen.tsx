import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { formatDate } from '@/utils/date-format';
import { useAuth } from '@/providers/auth-provider';
import { usePurchases } from '@/providers/purchase-provider';
import { getNotebookBook } from './book-notebook-screen';

export default function GiftReceivedScreen() {
  const params = useLocalSearchParams<{ purchaseId?: string | string[] }>();
  const purchaseId = Array.isArray(params.purchaseId) ? params.purchaseId[0] : params.purchaseId;
  const { language, isRTL, t } = useLanguage();
  const { phone } = useAuth();
  const { purchases, claimGift } = usePurchases();
  const purchase = purchases.find((item) =>
    item.id === purchaseId &&
    item.intent === 'buy' &&
    item.giftTo === phone,
  );
  const book = purchase ? getNotebookBook(purchase.bookId) : undefined;
  const [renderedAt] = useState(() => Date.now());
  const isExpired = !!purchase && renderedAt >= new Date(purchase.expiresAt).getTime();

  // Claim once when a valid gift appears for the signed-in recipient.
  useEffect(() => {
    if (purchase && !purchase.giftClaimedAt) claimGift(purchase.id);
  }, [claimGift, purchase]);

  const row = { flexDirection: isRTL ? 'row-reverse' as const : 'row' as const };
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };

  return (
    <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={[styles.topBar, row]}>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={t('common.browse')}
            onPress={() => router.replace('/tabs')}
            style={styles.backButton}
          >
            <Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={22} color={C.ink} />
          </Pressable>
          <Text style={styles.brand}>{t('home.title')}</Text>
          <View style={styles.backButton} />
        </View>

        {purchase ? (
          <View style={styles.card}>
            <View style={styles.giftIcon}>
              <Ionicons name="gift" size={30} color={C.primaryPressed} />
            </View>
            <Text style={styles.eyebrow}>{t('giftReceived.title')}</Text>
            <Text style={styles.sender}>
              {t('giftReceived.from')} {purchase.senderName || purchase.buyerPhone || '—'}
            </Text>

            <View style={[styles.bookCover, { backgroundColor: book?.coverColor ?? C.olive }]}>
              <Ionicons name="book-outline" size={38} color={C.inkOnDark} />
              <Text style={styles.bookTitle}>
                {book ? (language === 'ar' ? book.titleAr : book.titleEn) : purchase.title}
              </Text>
              <Text style={styles.bookSubtitle}>{t('preview.notebook')}</Text>
            </View>

            {!!purchase.giftMessage && (
              <View style={[styles.message, row]}>
                <Ionicons name="chatbubble-ellipses-outline" size={18} color={C.olive} />
                <View style={styles.messageCopy}>
                  <Text style={[styles.messageLabel, align]}>{t('giftReceived.messageLabel')}</Text>
                  <Text style={[styles.messageText, align]}>{purchase.giftMessage}</Text>
                </View>
              </View>
            )}

            <View style={[styles.expiry, row]}>
              <Ionicons name="calendar-outline" size={18} color={isExpired ? C.clay : C.olive} />
              <View style={styles.expiryCopy}>
                <Text style={[styles.expiryLabel, align, isExpired && styles.expiredText]}>
                  {isExpired ? t('giftReceived.expired') : t('giftReceived.expires')}
                </Text>
                <Text style={[styles.expiryDate, align]}>{formatDate(purchase.expiresAt, language)}</Text>
              </View>
            </View>
            <Text style={styles.validityNote}>{t('giftReceived.validityNote')}</Text>

            <Pressable
              accessibilityRole="button"
              onPress={() => router.replace({
                pathname: '/owned-book',
                params: { bookId: purchase.bookId, purchaseId: purchase.id },
              })}
              style={[styles.primaryButton, row]}
            >
              <Ionicons name="book-outline" size={19} color={C.surface} />
              <Text style={styles.primaryButtonText}>{t('giftReceived.openBook')}</Text>
            </Pressable>
            <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs/books')} style={styles.secondaryButton}>
              <Text style={styles.secondaryButtonText}>{t('giftReceived.viewBooks')}</Text>
            </Pressable>
          </View>
        ) : (
          <View style={styles.emptyCard}>
            <View style={styles.giftIcon}>
              <Ionicons name="gift-outline" size={29} color={C.primaryPressed} />
            </View>
            <Text style={styles.emptyTitle}>{t('giftReceived.notFoundTitle')}</Text>
            <Text style={styles.emptyMessage}>{t('giftReceived.notFoundMessage')}</Text>
            <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={styles.primaryButton}>
              <Text style={styles.primaryButtonText}>{t('common.browse')}</Text>
            </Pressable>
          </View>
        )}
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  content: { flexGrow: 1, paddingHorizontal: 20, paddingBottom: 28 },
  topBar: { height: 54, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  backButton: { width: 40, height: 40, alignItems: 'center', justifyContent: 'center' },
  brand: { color: C.ink, fontSize: 15, fontWeight: '800' },
  card: { flex: 1, alignItems: 'center', marginTop: 16, padding: 20, borderRadius: 24, backgroundColor: C.surface },
  giftIcon: { width: 64, height: 64, alignItems: 'center', justifyContent: 'center', borderRadius: 22, backgroundColor: C.primarySoft },
  eyebrow: { marginTop: 14, color: C.ink, fontSize: 23, fontWeight: '900', textAlign: 'center' },
  sender: { marginTop: 5, color: C.inkSoft, fontSize: 14, fontWeight: '700', textAlign: 'center' },
  bookCover: { width: '100%', minHeight: 166, alignItems: 'center', justifyContent: 'center', gap: 7, marginTop: 22, padding: 18, borderRadius: 18 },
  bookTitle: { color: C.inkOnDark, fontSize: 19, fontWeight: '900', textAlign: 'center' },
  bookSubtitle: { color: C.whiteFaint, fontSize: 12, fontWeight: '600' },
  message: { width: '100%', alignItems: 'flex-start', gap: 10, marginTop: 16, padding: 14, borderRadius: 15, backgroundColor: C.primarySoft },
  messageCopy: { flex: 1 },
  messageLabel: { color: C.olive, fontSize: 11, fontWeight: '800' },
  messageText: { marginTop: 5, color: C.ink, fontSize: 14, lineHeight: 21 },
  expiry: { width: '100%', alignItems: 'center', gap: 10, marginTop: 16, paddingHorizontal: 4 },
  expiryCopy: { flex: 1 },
  expiryLabel: { color: C.inkSoft, fontSize: 11, fontWeight: '700' },
  expiryDate: { marginTop: 3, color: C.ink, fontSize: 13, fontWeight: '800' },
  expiredText: { color: C.clay },
  validityNote: { alignSelf: 'stretch', marginTop: 8, color: C.inkSoft, fontSize: 11, textAlign: 'center' },
  primaryButton: { minHeight: IrbidbookButtonSizes.standard, alignSelf: 'stretch', alignItems: 'center', justifyContent: 'center', gap: 8, marginTop: 22, paddingHorizontal: 16, borderRadius: 16, backgroundColor: C.primaryPressed },
  primaryButtonText: { color: C.surface, fontSize: 14, fontWeight: '800' },
  secondaryButton: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', marginTop: 4, paddingHorizontal: 12 },
  secondaryButtonText: { color: C.olive, fontSize: 13, fontWeight: '700' },
  emptyCard: { flex: 1, alignItems: 'center', justifyContent: 'center', marginTop: 16, padding: 24, borderRadius: 24, backgroundColor: C.surface },
  emptyTitle: { marginTop: 14, color: C.ink, fontSize: 19, fontWeight: '900', textAlign: 'center' },
  emptyMessage: { marginTop: 7, color: C.inkSoft, fontSize: 13, lineHeight: 20, textAlign: 'center' },
});
