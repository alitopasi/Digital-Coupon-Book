import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C, LayoutSpacing } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { useState } from 'react';
import { PROVIDER_BRANCH } from '@/features/provider/provider-config';
import { ProviderDateRangeFields } from '@/features/provider/components/provider-date-range-fields';

export default function ProviderHomeScreen() {
  const { isRTL, language, toggleLanguage } = useLanguage();
  const ar = language === 'ar';
  const [period, setPeriod] = useState<'today' | 'week' | 'month' | 'custom'>('month');
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  const periods = [
    { id: 'today' as const, ar: 'اليوم', en: 'Today' },
    { id: 'week' as const, ar: 'هذا الأسبوع', en: 'This week' },
    { id: 'month' as const, ar: 'هذا الشهر', en: 'This month' },
    { id: 'custom' as const, ar: 'فترة مخصصة', en: 'Custom period' },
  ];

  return (
    <View style={styles.safe}>
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={[styles.top, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <View style={[styles.brandBlock, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
            <Text style={styles.eyebrow}>{ar ? 'مساحة المزود' : 'PROVIDER SPACE'}</Text>
            <Text style={[styles.title, align]}>{ar ? 'أهلًا بك' : 'Welcome'}</Text>
          </View>
          <View style={[styles.topActions, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <Pressable accessibilityRole="button" accessibilityLabel={ar ? 'تغيير اللغة' : 'Change language'} onPress={toggleLanguage} style={styles.languageButton}><Text style={styles.languageText}>{ar ? 'English' : 'العربية'}</Text></Pressable>
            <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={[styles.switchButton, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Ionicons name="swap-horizontal" size={17} color={C.primaryPressed} /><Text style={[styles.switchText, align]}>{ar ? 'حساب المستخدم' : 'User account'}</Text></Pressable>
          </View>
        </View>

        <View style={styles.branchCard}>
          <View style={[styles.branchTop, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <View style={styles.branchIcon}><Ionicons name="storefront-outline" size={23} color={C.primaryPressed} /></View>
            <View style={[styles.branchInfo, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
              <Text style={[styles.branchLabel, align]}>{ar ? 'حساب الفرع' : 'BRANCH ACCOUNT'}</Text>
              <Text style={[styles.branchName, align]}>{ar ? PROVIDER_BRANCH.branchNameAr : PROVIDER_BRANCH.branchNameEn}</Text>
            </View>
            <View style={[styles.activeBadge, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><View style={styles.activeDot} /><Text style={styles.activeText}>{ar ? 'نشط' : 'Active'}</Text></View>
          </View>
          <Text style={[styles.branchHint, align]}>
            {ar ? 'هذا الحساب مرتبط بفرع واحد.' : 'This account is linked to one branch.'}
          </Text>
        </View>

        <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Text style={[styles.sectionTitle, align]}>{ar ? 'ملخص الأداء' : 'Performance'}</Text>
        </View>
        <View style={[styles.periods, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>{periods.map((item) => <Pressable key={item.id} onPress={() => setPeriod(item.id)} style={[styles.periodChip, period === item.id && styles.periodActive]}><Text style={[styles.periodText, period === item.id && styles.periodTextActive]}>{ar ? item.ar : item.en}</Text></Pressable>)}</View>
        {period === 'custom' && <ProviderDateRangeFields />}
        <View style={[styles.metrics, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Metric icon="people-outline" label={ar ? 'عملاء زاروا الفرع' : 'Customers visited'} value="—" isRTL={isRTL} />
          <Metric icon="checkmark-done-outline" label={ar ? 'إجمالي الاستخدامات' : 'Total uses'} value="—" isRTL={isRTL} />
        </View>
        <View style={[styles.metrics, { flexDirection: isRTL ? 'row-reverse' : 'row', marginTop: 9 }]}>
          <Metric icon="trending-up-outline" label={ar ? 'معدل استخدام الكوبونات' : 'Redemption rate'} value="—" isRTL={isRTL} />
          <Metric icon="ticket-outline" label={ar ? 'الكوبونات المباعة' : 'Vouchers sold'} value="— / —" isRTL={isRTL} />
        </View>

        <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Text style={[styles.sectionTitle, align]}>{ar ? 'الاستخدامات خلال الفترة' : 'Uses over time'}</Text></View>
        <View style={[styles.chartPlaceholder, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Ionicons name="bar-chart-outline" size={22} color={C.olive} /><Text style={[styles.chartText, align]}>{ar ? 'سيظهر الرسم البياني بعد تسجيل الاستخدامات' : 'The chart will appear after redemptions are recorded'}</Text></View>
        <View style={[styles.expectCard, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Ionicons name="calendar-clear-outline" size={20} color={C.olive} /><View style={styles.expectCopy}><Text style={[styles.expectTitle, align]}>{ar ? 'زيارات متوقعة' : 'Expected visits'}</Text><Text style={[styles.expectText, align]}>{ar ? 'كوبونات فعّالة: — · تنتهي صلاحيتها خلال 30 يومًا: —' : 'Active vouchers: — · Expiring in 30 days: —'}</Text></View></View>

        <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Text style={[styles.sectionTitle, align]}>{ar ? 'العروض' : 'Offers'}</Text>
          <Text style={styles.adminTagText}>{ar ? 'عروض الفرع' : 'Branch offers'}</Text>
        </View>
        <View style={styles.emptyCard}>
          <View style={styles.emptyIcon}><Ionicons name="pricetag-outline" size={22} color={C.olive} /></View>
          <Text style={[styles.emptyTitle, align]}>{ar ? 'عروض فرعك' : 'Your branch offers'}</Text>
          <Text style={[styles.emptyCopy, align]}>
            {ar ? 'ستظهر عروض هذا الفرع هنا.' : 'This branch’s offers will appear here.'}
          </Text>
        </View>

        <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Text style={[styles.sectionTitle, align]}>{ar ? 'آخر الاستخدامات' : 'Recent redemptions'}</Text>
          <Text style={styles.seeAll}>{ar ? 'آخر السجلات' : 'Latest entries'}</Text>
        </View>
        <View style={styles.emptyHistory}>
          <Ionicons name="time-outline" size={20} color={C.inkSoft} />
          <Text style={[styles.emptyHistoryText, { textAlign: 'center' }]}>{ar ? 'لا توجد استخدامات مسجلة حتى الآن' : 'No redemptions recorded yet'}</Text>
        </View>
      </ScrollView>
    </View>
  );
}

function Metric({ icon, label, value, isRTL }: { icon: React.ComponentProps<typeof Ionicons>['name']; label: string; value: string; isRTL: boolean }) {
  return (
    <View style={[styles.metricCard, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
      <Ionicons name={icon} size={19} color={C.olive} />
      <Text style={[styles.metricValue, { textAlign: isRTL ? 'right' : 'left' }]}>{value}</Text>
          <Text style={[styles.metricLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  content: { width: '100%', maxWidth: 560, alignSelf: 'center', paddingHorizontal: LayoutSpacing.page, paddingTop: LayoutSpacing.top, paddingBottom: LayoutSpacing.bottom },
  top: { alignItems: 'center', justifyContent: 'space-between', gap: LayoutSpacing.group, marginBottom: LayoutSpacing.section },
  brandBlock: { flex: 1 },
  eyebrow: { color: C.olive, fontSize: 10, fontWeight: '800', letterSpacing: 1.2 },
  title: { marginTop: 3, color: C.ink, fontSize: 23, fontWeight: '900' },
  switchButton: { minHeight: IrbidbookButtonSizes.compact, flexDirection: 'row', alignItems: 'center', gap: 4, paddingHorizontal: 7, borderRadius: 16, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  topActions: { alignItems: 'center', gap: 7 },
  languageButton: { minWidth: IrbidbookButtonSizes.icon, minHeight: IrbidbookButtonSizes.icon, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 10, borderRadius: 20, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  languageText: { color: C.primaryPressed, fontSize: 12, fontWeight: '700' },
  switchText: { color: C.primaryPressed, fontSize: 10, fontWeight: '700' },
  branchCard: { padding: 16, borderRadius: 20, backgroundColor: C.olive },
  branchTop: { alignItems: 'center', gap: 11 },
  branchIcon: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderRadius: 15, backgroundColor: C.whiteSubtle },
  branchInfo: { flex: 1 },
  branchLabel: { color: C.whiteSoft, fontSize: 9, fontWeight: '800', letterSpacing: 0.8 },
  branchName: { marginTop: 2, color: C.surface, fontSize: 17, fontWeight: '800' },
  activeBadge: { flexDirection: 'row', alignItems: 'center', gap: 5, paddingHorizontal: 9, paddingVertical: 5, borderRadius: 12, backgroundColor: C.whiteSubtle },
  activeDot: { width: 6, height: 6, borderRadius: 3, backgroundColor: C.positiveDot },
  activeText: { color: C.surface, fontSize: 10, fontWeight: '700' },
  branchHint: { marginTop: 12, color: C.whiteMuted, fontSize: 11, lineHeight: 17 },
  sectionHeading: { alignItems: 'center', justifyContent: 'space-between', marginTop: LayoutSpacing.section, marginBottom: LayoutSpacing.item },
  sectionTitle: { color: C.ink, fontSize: 15, fontWeight: '800' },
  period: { color: C.inkSoft, fontSize: 11 },
  periods: { gap: 6, marginBottom: 10 },
  periodChip: { flex: 1, minHeight: IrbidbookButtonSizes.compact, alignItems: 'center', justifyContent: 'center', borderRadius: 11, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  periodActive: { backgroundColor: C.olive, borderColor: C.olive },
  periodText: { color: C.inkSoft, fontSize: 10, fontWeight: '600' },
  periodTextActive: { color: C.surface },
  metrics: { gap: LayoutSpacing.item },
  metricCard: { flex: 1, minHeight: 104, alignItems: 'stretch', justifyContent: 'center', gap: 5, padding: 13, borderRadius: 17, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  metricValue: { color: C.ink, fontSize: 23, fontWeight: '900' },
  metricLabel: { color: C.inkSoft, fontSize: 11 },
  chartPlaceholder: { minHeight: 84, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 9, padding: 12, borderRadius: 15, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  chartText: { color: C.inkSoft, fontSize: 11 },
  expectCard: { alignItems: 'center', gap: 10, marginTop: 10, padding: 13, borderRadius: 15, backgroundColor: C.surfaceWarm },
  expectCopy: { flex: 1 },
  expectTitle: { color: C.ink, fontSize: 12, fontWeight: '800' },
  expectText: { marginTop: 3, color: C.inkSoft, fontSize: 10 },
  adminTag: { alignItems: 'center', gap: 4 },
  adminTagText: { color: C.inkSoft, fontSize: 10 },
  emptyCard: { padding: 15, borderRadius: 17, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface },
  emptyIcon: { width: 38, height: 38, alignItems: 'center', justifyContent: 'center', borderRadius: 12, backgroundColor: C.surfaceWarm },
  emptyTitle: { marginTop: 10, color: C.ink, fontSize: 13, fontWeight: '800' },
  emptyCopy: { marginTop: 3, color: C.inkSoft, fontSize: 11, lineHeight: 17 },
  seeAll: { color: C.primaryPressed, fontSize: 11, fontWeight: '700' },
  emptyHistory: { minHeight: 58, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 8, borderRadius: 15, backgroundColor: C.paper },
  emptyHistoryText: { color: C.inkSoft, fontSize: 11 },
});
