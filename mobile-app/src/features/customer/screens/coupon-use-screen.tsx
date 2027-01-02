import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import QRCode from 'react-native-qrcode-svg';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '../../../constants/theme';
import { getNotebookOffer } from './book-notebook-screen';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { usePurchases } from '../../../providers/purchase-provider';
import { formatDate } from '@/utils/date-format';

const OLIVE = C.olive;
const REDEEM_CODE_TTL_SECONDS = 60;
type RouteParams = { purchaseId?: string | string[]; key?: string | string[] };
type IconName = React.ComponentProps<typeof Ionicons>['name'];

function createRedeemCode() {
  const alphabet = '23456789ABCDEFGHJKLMNPQRSTUVWXYZ';
  return `IB-${Array.from({ length: 6 }, () => alphabet[Math.floor(Math.random() * alphabet.length)]).join('')}`;
}

function first(value?: string | string[]) {
  return Array.isArray(value) ? value[0] : value;
}

export default function CouponUseScreen() {
  const { language, isRTL } = useLanguage();
  const params = useLocalSearchParams<RouteParams>();
  const { purchases } = usePurchases();
  const [codeWindow, setCodeWindow] = useState(() => ({
    code: createRedeemCode(),
    expiresAt: Date.now() + REDEEM_CODE_TTL_SECONDS * 1000,
  }));
  const [clockNow, setClockNow] = useState(() => Date.now());
  const ar = language === 'ar';
  const t = (arabic: string, english: string) => ar ? arabic : english;
  const purchaseId = first(params.purchaseId);
  const voucherKey = first(params.key);
  const purchase = purchases.find((item) => item.id === purchaseId);
  const voucher = purchase?.vouchers.find((item) => item.key === voucherKey);
  const offer = purchase && voucher
    ? getNotebookOffer(purchase.bookId, voucher.voucherId)
    : undefined;
  useEffect(() => {
    const interval = setInterval(() => {
      const timestamp = Date.now();
      setClockNow(timestamp);
      if (timestamp >= codeWindow.expiresAt) {
        setCodeWindow({
          code: createRedeemCode(),
          expiresAt: timestamp + REDEEM_CODE_TTL_SECONDS * 1000,
        });
      }
    }, 1000);
    return () => clearInterval(interval);
  }, [codeWindow.expiresAt]);
  const codeSecondsLeft = Math.max(0, Math.ceil((codeWindow.expiresAt - clockNow) / 1000));
  const [now] = useState(() => Date.now());
  const expired = purchase ? now >= new Date(purchase.expiresAt).getTime() : false;
  const missing = !purchase || !voucher || !offer;
  const providerMismatch = !!purchase && !!voucher && !offer;
  const sentAsGift = purchase?.intent === 'gift';
  const exhausted = !!voucher && voucher.usesLeft <= 0;
  const unavailable = missing || sentAsGift || expired || exhausted || !!voucher?.tornAt;
  const statusText = missing
    ? t('غير صالح', 'Invalid')
    : sentAsGift
      ? t('غير فعّال', 'Inactive')
    : expired
      ? t('منتهي', 'Expired')
      : voucher?.tornAt
        ? t('ممزوع', 'Torn')
        : exhausted
        ? t('مستخدم', 'Used')
        : t('نشط', 'Active');
  const inactiveTitle = sentAsGift
    ? t('هذا الدفتر غير مفعّل لهذا الحساب', 'This book is not active for this account')
    : expired
      ? t('انتهت صلاحية الكوبون', 'This coupon expired')
      : voucher?.tornAt && !exhausted
        ? t('تمزّق هذا الكوبون', 'This coupon was torn out')
        : t('استُخدم الكوبون بالكامل', 'This coupon is fully used');
  const inactiveDescription = sentAsGift
    ? t('الدفتر مُسجّل كهدية مرسلة ولا يمكن استخدام قسائمه من حساب المرسل.', 'This book is recorded as a sent gift and cannot be redeemed from the sender account.')
    : expired
      ? t('انتهت صلاحية الدفتر؛ سيبقى أثر الكوبون في الدفتر.', 'The book expired; the coupon stub will remain in the notebook.')
      : voucher?.tornAt && !exhausted
        ? t('هذه القصاصة ممزقة بالفعل ولا يمكن استخدامها مرة أخرى.', 'This coupon stub is already torn and cannot be used again.')
      : t('اكتملت استخداماته؛ سيبقى أثر الكوبون في الدفتر.', 'All uses are complete; the coupon stub will remain in the notebook.');
  const missingReason = !purchase
    ? t('لم يتم العثور على طلب الشراء المرتبط بهذا الرابط.', 'The purchase linked to this screen could not be found.')
    : !voucher
      ? t('مفتاح الكوبون غير مرتبط بهذا الطلب.', 'This coupon key is not linked to this purchase.')
      : providerMismatch
        ? t('بيانات الكوبون لا تطابق الدفتر أو المزوّد المرتبط به.', 'The coupon does not match its assigned book or provider.')
        : t('بيانات الكوبون غير مكتملة.', 'Coupon details are incomplete.');

  const goBack = () => {
    if (!purchase) {
      router.back();
      return;
    }
    router.replace({
      pathname: '/owned-book',
      params: { bookId: purchase.bookId, purchaseId: purchase.id, voucherId: voucher?.voucherId },
    });
  };

  const infoRow = (icon: IconName, value: string) => (
    <View key={`${icon}-${value}`} style={[styles.infoRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
      <Ionicons name={icon} size={15} color={OLIVE} />
      <Text style={[styles.infoText, { textAlign: isRTL ? 'right' : 'left' }]}>{value}</Text>
    </View>
  );

  if (missing || !purchase || !voucher || !offer) {
    return (
      <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
        <View style={styles.notFound}>
          <Ionicons name="ticket-outline" size={30} color={C.inkSoft} />
          <Text style={styles.notFoundText}>{t('لم نعثر على هذا الكوبون', 'Coupon not found')}</Text>
          <Text style={styles.notFoundReason}>{missingReason}</Text>
          <Pressable onPress={() => router.back()} style={styles.backFallback}>
            <Text style={styles.backFallbackText}>{t('رجوع', 'Go back')}</Text>
          </Pressable>
        </View>
      </SafeAreaView>
    );
  }

  return (
    <SafeAreaView style={styles.safe} edges={['top']}>
      <View style={[styles.topBar, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
        <Pressable accessibilityRole="button" accessibilityLabel={t('رجوع', 'Back')} onPress={goBack} style={styles.backButton}>
          <Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={20} color={C.ink} />
        </Pressable>
        <View style={styles.topCopy}>
          <Text numberOfLines={1} style={[styles.topTitle, { textAlign: isRTL ? 'right' : 'left' }]}>
            {ar ? offer.providerAr : offer.providerEn}
          </Text>
          <Text numberOfLines={1} style={[styles.topSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
            {t('اعرض تفاصيل العرض عند المزوّد', 'Show offer details to the provider')}
          </Text>
        </View>
        <Text style={[styles.statusBadge, unavailable ? styles.inactiveBadge : styles.activeBadge]}>{statusText}</Text>
      </View>

      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
          <View style={styles.couponCard}>
          <View style={[styles.couponHeader, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <View style={styles.offerIcon}>
              <Ionicons name={offer.icon} size={21} color={OLIVE} />
            </View>
            <View style={styles.offerCopy}>
              <Text style={[styles.offerTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{ar ? offer.titleAr : offer.titleEn}</Text>
              <Text style={[styles.offerSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                {ar ? offer.providerAr : offer.providerEn} · {ar ? offer.valueAr : offer.valueEn}
              </Text>
            </View>
          </View>
          <View style={[styles.usesRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <View>
              <Text style={[styles.usesLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('الاستخدامات المتبقية', 'Uses left')}</Text>
              <Text style={styles.usesCount}>{voucher.usesLeft}<Text style={styles.usesTotal}> / {voucher.usesTotal}</Text></Text>
            </View>
            <View style={[styles.useDots, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              {Array.from({ length: voucher.usesTotal }, (_, index) => (
                <View key={index} style={[styles.useDot, index < voucher.usesTotal - voucher.usesLeft ? styles.usedDot : styles.remainingDot]} />
              ))}
            </View>
          </View>
        </View>

        <View style={[styles.codeCard, unavailable && styles.inactiveCodeCard]}>
          {unavailable ? (
            <View style={styles.inactiveContent}>
              <View style={styles.inactiveIcon}><Ionicons name={expired ? 'time-outline' : 'ticket-outline'} size={25} color={C.clay} /></View>
              <Text style={styles.inactiveTitle}>{inactiveTitle}</Text>
              <Text style={styles.inactiveDescription}>{inactiveDescription}</Text>
            </View>
            ) : (
            <>
              <Text style={styles.codeEyebrow}>{t('رمز الكوبون', 'Coupon code')}</Text>
              <View accessible accessibilityLabel={t('رمز QR للاستخدام', 'Redemption QR code')} style={styles.qrFrame}>
                <QRCode value={codeWindow.code} size={156} color={C.ink} backgroundColor={C.white} quietZone={8} ecl="M" />
              </View>
              <Text selectable style={styles.redeemCodeText}>{codeWindow.code}</Text>
              <View style={[styles.codeTimer, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <Ionicons name="time-outline" size={15} color={codeSecondsLeft <= 10 ? C.clay : OLIVE} />
                <Text style={[styles.codeTimerText, codeSecondsLeft <= 10 && styles.codeTimerWarning]}>
                  {t(`يتغيّر الرمز بعد ${codeSecondsLeft} ثانية`, `Code changes in ${codeSecondsLeft}s`)}
                </Text>
              </View>
              <Text style={styles.codeNotice}>
                {t('اعرض QR للمزوّد، أو أعطه الرمز الظاهر لإدخاله يدويًا إذا تعذّر المسح.', 'Show the QR to the provider, or give them the visible code to enter manually if scanning fails.')}
              </Text>
            </>
          )}
          <View pointerEvents="none" style={styles.leftNotch} />
          <View pointerEvents="none" style={styles.rightNotch} />
        </View>

        <View style={styles.providerCard}>
          {infoRow('location-outline', ar ? offer.branchAr : offer.branchEn)}
          {infoRow('time-outline', ar ? offer.hoursAr : offer.hoursEn)}
        </View>

        <View style={styles.termsCard}>
          <Text style={[styles.termsTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('الشروط والأحكام', 'Terms & conditions')}</Text>
          <Text style={[styles.termsText, { textAlign: isRTL ? 'right' : 'left' }]}>{ar ? offer.termsAr : offer.termsEn}</Text>
        </View>

        <View style={styles.historySection}>
          <Text style={[styles.historyTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('سجل الاستخدام', 'Use history')}</Text>
          {voucher.history.length === 0 ? (
            <Text style={[styles.historyEmpty, { textAlign: isRTL ? 'right' : 'left' }]}>
              {t('لم يُستخدم هذا الكوبون بعد. سيظهر هنا سجل استخدامه الأول.', 'This coupon has not been used yet. Its first use will appear here.')}
            </Text>
          ) : (
            <View style={styles.historyList}>
              {[...voucher.history].reverse().map((use) => (
                <View key={use.at} style={[styles.historyItem, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                  <View style={styles.historyIcon}><Ionicons name="checkmark" size={16} color={OLIVE} /></View>
                  <View style={styles.historyCopy}>
                    <Text style={[styles.historyBranch, { textAlign: isRTL ? 'right' : 'left' }]}>{ar ? use.branch.ar : use.branch.en}</Text>
                    <Text style={[styles.historyDate, { textAlign: isRTL ? 'right' : 'left' }]}>
                      {formatDate(use.at, language)}{use.staff ? ` · ${use.staff}` : ''}
                    </Text>
                  </View>
                  <Text style={styles.confirmed}>{t('مؤكد', 'Confirmed')}</Text>
                </View>
              ))}
            </View>
          )}
        </View>
        <View style={styles.bottomSpace} />
      </ScrollView>

    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  topBar: { minHeight: 62, alignItems: 'center', gap: 12, paddingHorizontal: 16, paddingVertical: 10, borderBottomWidth: 1, borderBottomColor: C.borderSoft, backgroundColor: C.paper },
  backButton: { width: IrbidbookButtonSizes.icon, height: IrbidbookButtonSizes.icon, flexShrink: 0, alignItems: 'center', justifyContent: 'center', borderRadius: 12, backgroundColor: C.surface, borderWidth: 1, borderColor: C.borderSoft },
  topCopy: { flex: 1, minWidth: 0 },
  topTitle: { color: C.ink, fontSize: 17, fontWeight: '800' },
  topSubtitle: { marginTop: 1, color: C.inkSoft, fontSize: 11 },
  statusBadge: { overflow: 'hidden', paddingHorizontal: 9, paddingVertical: 5, borderRadius: 12, fontSize: 9, fontWeight: '800' },
  activeBadge: { color: OLIVE, backgroundColor: C.primarySoft },
  inactiveBadge: { color: C.clay, backgroundColor: C.claySoft },
  content: { paddingHorizontal: 16, paddingTop: 16, paddingBottom: 0 },
  couponCard: { overflow: 'hidden', borderRadius: 16, borderWidth: 1, borderColor: C.borderSoft, backgroundColor: C.surface },
  couponHeader: { minHeight: 76, alignItems: 'center', gap: 12, padding: 16, borderBottomWidth: 1, borderStyle: 'dashed', borderBottomColor: C.borderCard },
  offerIcon: { width: 44, height: 44, flexShrink: 0, alignItems: 'center', justifyContent: 'center', borderRadius: 10, backgroundColor: C.primarySoft },
  offerCopy: { flex: 1, minWidth: 0 },
  offerTitle: { color: C.ink, fontSize: 15, fontWeight: '800', lineHeight: 19 },
  offerSubtitle: { marginTop: 3, color: C.inkSoft, fontSize: 10 },
  usesRow: { minHeight: 68, alignItems: 'center', justifyContent: 'space-between', gap: 10, paddingHorizontal: 16, paddingVertical: 12 },
  usesLabel: { color: C.inkSoft, fontSize: 10 },
  usesCount: { marginTop: 2, color: OLIVE, fontSize: 22, fontWeight: '900', lineHeight: 27 },
  usesTotal: { color: C.inkMuted, fontSize: 13, fontWeight: '600' },
  useDots: { flexWrap: 'wrap', gap: 6 },
  useDot: { width: 12, height: 12, borderRadius: 6 },
  usedDot: { backgroundColor: C.inkSoftOverlay },
  remainingDot: { backgroundColor: C.clay, borderWidth: 2, borderColor: C.claySoft },
  codeCard: { minHeight: 344, position: 'relative', overflow: 'hidden', alignItems: 'center', justifyContent: 'center', marginTop: 16, padding: 18, borderRadius: 16, borderWidth: 1, borderColor: C.borderSoft, backgroundColor: C.surface },
  codeEyebrow: { marginBottom: 9, color: C.inkSoft, fontSize: 12, fontWeight: '700' },
  qrFrame: { width: 176, height: 176, alignItems: 'center', justifyContent: 'center', borderWidth: 1, borderColor: C.borderCard, borderRadius: 16, backgroundColor: C.white },
  redeemCodeText: { marginTop: 10, color: C.ink, fontSize: 19, fontWeight: '900', letterSpacing: 2.5, textAlign: 'center', writingDirection: 'ltr' },
  codeTimer: { alignItems: 'center', gap: 6, marginTop: 8 },
  codeTimerText: { color: OLIVE, fontSize: 10, fontWeight: '700' },
  codeTimerWarning: { color: C.clay },
  codeNotice: { maxWidth: 270, marginTop: 7, color: C.inkSoft, fontSize: 10, lineHeight: 16, textAlign: 'center' },
  leftNotch: { position: 'absolute', left: -8, top: 24, width: 16, height: 16, borderRadius: 8, backgroundColor: C.paper },
  rightNotch: { position: 'absolute', right: -8, top: 24, width: 16, height: 16, borderRadius: 8, backgroundColor: C.paper },
  inactiveCodeCard: { borderColor: C.claySoft, backgroundColor: C.surface },
  inactiveContent: { alignItems: 'center', paddingHorizontal: 12 },
  inactiveIcon: { width: 56, height: 56, alignItems: 'center', justifyContent: 'center', borderRadius: 18, backgroundColor: C.claySoft },
  inactiveTitle: { marginTop: 12, color: C.clay, fontSize: 15, fontWeight: '800', textAlign: 'center' },
  inactiveDescription: { maxWidth: 240, marginTop: 5, color: C.inkSoft, fontSize: 10, lineHeight: 16, textAlign: 'center' },
  providerCard: { gap: 10, marginTop: 12, padding: 16, borderRadius: 16, borderWidth: 1, borderColor: C.borderSoft, backgroundColor: C.surface },
  infoRow: { alignItems: 'center', gap: 9 },
  infoText: { flex: 1, color: C.inkSoft, fontSize: 11, lineHeight: 17 },
  termsCard: { marginTop: 12, padding: 16, borderWidth: 1, borderStyle: 'dashed', borderColor: C.border, borderRadius: 16 },
  termsTitle: { marginBottom: 4, color: C.inkSoft, fontSize: 10, fontWeight: '800' },
  termsText: { color: C.inkSoft, fontSize: 10, lineHeight: 17 },
  historySection: { marginTop: 14 },
  historyTitle: { marginBottom: 8, color: C.inkSoft, fontSize: 11, fontWeight: '800' },
  historyEmpty: { padding: 12, borderRadius: 12, borderWidth: 1, borderColor: C.borderSoft, backgroundColor: C.surface, color: C.inkMuted, fontSize: 10, lineHeight: 16 },
  historyList: { gap: 8 },
  historyItem: { minHeight: 54, alignItems: 'center', gap: 10, padding: 10, borderRadius: 13, backgroundColor: C.surface },
  historyIcon: { width: 32, height: 32, alignItems: 'center', justifyContent: 'center', borderRadius: 16, backgroundColor: C.primarySoft },
  historyCopy: { flex: 1, minWidth: 0 },
  historyBranch: { color: C.ink, fontSize: 11, fontWeight: '700' },
  historyDate: { marginTop: 2, color: C.inkMuted, fontSize: 9 },
  confirmed: { color: C.inkMuted, fontSize: 9 },
  bottomSpace: { height: 96 },
  notFound: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: 12, padding: 24 },
  notFoundText: { color: C.ink, fontSize: 14, fontWeight: '800' },
  notFoundReason: { maxWidth: 280, color: C.inkSoft, fontSize: 11, lineHeight: 17, textAlign: 'center' },
  backFallback: { marginTop: 4, paddingHorizontal: 20, paddingVertical: 9, borderRadius: 12, backgroundColor: OLIVE },
  backFallbackText: { color: C.white, fontSize: 11, fontWeight: '800' },
});
