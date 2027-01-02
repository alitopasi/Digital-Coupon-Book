import { Pressable, StyleSheet, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';

export type ProviderScanOutcome =
  | { status: 'valid'; offer: string; terms: string; usesLeft: number; customerFirstName: string }
  | { status: 'no-uses'; lastUsedAt?: string }
  | { status: 'expired'; expiredAt?: string }
  | { status: 'wrong-provider' }
  | { status: 'invalid-code' }
  | { status: 'service-unavailable' };

export function ProviderScanResult({ outcome, code, onRetry }: {
  outcome: ProviderScanOutcome;
  code: string;
  onRetry: () => void;
}) {
  const { language, isRTL } = useLanguage();
  const ar = language === 'ar';
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  const valid = outcome.status === 'valid';
  const title = valid
    ? (ar ? 'الكوبون صالح' : 'Voucher is valid')
    : outcome.status === 'no-uses'
      ? (ar ? 'لا توجد استخدامات متبقية للكوبون' : 'No uses remain')
      : outcome.status === 'expired'
        ? (ar ? 'انتهت صلاحية الكوبون' : 'Voucher expired')
        : outcome.status === 'wrong-provider'
          ? (ar ? 'الكوبون تابع لمزوّد آخر' : 'Voucher belongs to another provider')
          : outcome.status === 'invalid-code'
            ? (ar ? 'الرمز غير صالح' : 'Invalid voucher code')
            : (ar ? 'تعذّر التحقق من الكوبون' : 'Could not verify voucher');
  const icon = valid ? 'checkmark-circle-outline' : outcome.status === 'service-unavailable' ? 'cloud-offline-outline' : 'close-circle-outline';
  return <View style={[styles.card, valid ? styles.validCard : styles.errorCard]}>
    <View style={[styles.heading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><View style={[styles.statusIcon, valid ? styles.validIcon : styles.errorIcon]}><Ionicons name={icon} size={19} color={valid ? C.olive : C.clay} /></View><Text style={[styles.title, align, valid ? styles.validTitle : styles.errorTitle]}>{title}</Text></View>
    <Text style={styles.code}>{code}</Text>
    {valid && <View style={styles.details}>
      <Detail label={ar ? 'العرض' : 'Offer'} value={outcome.offer} align={align} isRTL={isRTL} />
      <Detail label={ar ? 'الشروط' : 'Terms'} value={outcome.terms} align={align} isRTL={isRTL} />
      <Detail label={ar ? 'المتبقي' : 'Uses left'} value={String(outcome.usesLeft)} align={align} isRTL={isRTL} />
      <Detail label={ar ? 'العميل' : 'Customer'} value={outcome.customerFirstName} align={align} isRTL={isRTL} />
    </View>}
    {outcome.status === 'no-uses' && !!outcome.lastUsedAt && <Text style={[styles.detail, align]}>{ar ? 'آخر استخدام: ' : 'Last use: '}{outcome.lastUsedAt}</Text>}
    {outcome.status === 'expired' && !!outcome.expiredAt && <Text style={[styles.detail, align]}>{ar ? 'انتهى بتاريخ: ' : 'Expired on: '}{outcome.expiredAt}</Text>}
    {outcome.status === 'service-unavailable' && <Text style={[styles.detail, align]}>{ar ? 'خدمة التحقق غير متصلة حاليًا.' : 'Voucher verification is currently unavailable.'}</Text>}
    <Pressable onPress={onRetry} style={[styles.retry, { alignSelf: isRTL ? 'flex-end' : 'flex-start' }]}><Text style={styles.retryText}>{ar ? 'مسح رمز آخر' : 'Scan another code'}</Text></Pressable>
  </View>;
}

function Detail({ label, value, align, isRTL }: { label: string; value: string; align: { textAlign: 'left' | 'right' }; isRTL: boolean }) {
  return <View style={[styles.detailRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Text style={[styles.detailLabel, align]}>{label}</Text><Text style={[styles.detailValue, align]}>{value}</Text></View>;
}

const styles = StyleSheet.create({ card: { marginTop: 12, padding: 14, borderRadius: 16, borderWidth: 1 }, validCard: { borderColor: C.primarySoft, backgroundColor: C.surface }, errorCard: { borderColor: C.claySoft, backgroundColor: C.surface }, heading: { alignItems: 'center', gap: 9 }, statusIcon: { width: 36, height: 36, alignItems: 'center', justifyContent: 'center', borderRadius: 13 }, validIcon: { backgroundColor: C.primarySoft }, errorIcon: { backgroundColor: C.claySoft }, title: { flex: 1, fontSize: 14, fontWeight: '800' }, validTitle: { color: C.olive }, errorTitle: { color: C.clay }, code: { marginTop: 7, color: C.inkSoft, fontSize: 11, textAlign: 'left', writingDirection: 'ltr' }, details: { gap: 8, marginTop: 12 }, detailRow: { flexDirection: 'row', justifyContent: 'space-between', gap: 12 }, detailLabel: { color: C.inkSoft, fontSize: 11 }, detailValue: { flex: 1, color: C.ink, fontSize: 11 }, detail: { marginTop: 8, color: C.inkSoft, fontSize: 11, lineHeight: 17 }, retry: { minHeight: IrbidbookButtonSizes.compact, alignItems: 'center', justifyContent: 'center', marginTop: 8, paddingHorizontal: 8 }, retryText: { color: C.primaryPressed, fontSize: 12, fontWeight: '700' } });
