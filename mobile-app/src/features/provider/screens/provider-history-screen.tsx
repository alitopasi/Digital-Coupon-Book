import { useMemo, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C, LayoutSpacing } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { ProviderScreenHeader } from '@/features/provider/components/provider-screen-header';
import { ProviderDateRangeFields } from '@/features/provider/components/provider-date-range-fields';

export default function ProviderHistoryScreen() {
  const { language, isRTL } = useLanguage();
  const ar = language === 'ar';
  const [range, setRange] = useState<'today' | 'week' | 'month' | 'custom'>('month');
  const options = useMemo(() => ([{ id: 'today' as const, label: ar ? 'اليوم' : 'Today' }, { id: 'week' as const, label: ar ? 'أسبوع' : 'Week' }, { id: 'month' as const, label: ar ? 'شهر' : 'Month' }, { id: 'custom' as const, label: ar ? 'مخصص' : 'Custom' }]), [ar]);
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  return <View style={styles.safe}><ScrollView contentContainerStyle={styles.page}>
    <ProviderScreenHeader title={ar ? 'سجل الاستخدامات' : 'Redemption history'} />
    <Text style={[styles.subtitle, align]}>{ar ? 'استخدامات كوبونات فرعك' : 'Voucher uses at your branch'}</Text>
    <View style={[styles.filters, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>{options.map((option) => <Pressable key={option.id} accessibilityRole="button" accessibilityState={{ selected: range === option.id }} onPress={() => setRange(option.id)} style={[styles.filter, range === option.id && styles.activeFilter]}><Text style={[styles.filterText, range === option.id && styles.activeFilterText]}>{option.label}</Text></Pressable>)}</View>
    {range === 'custom' && <ProviderDateRangeFields />}
    <View style={[styles.summary, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><View style={{ alignItems: isRTL ? 'flex-end' : 'flex-start' }}><Text style={[styles.summaryLabel, align]}>{ar ? 'إجمالي الاستخدامات' : 'Total redemptions'}</Text><Text style={[styles.summaryValue, align]}>—</Text></View><Ionicons name="stats-chart-outline" size={23} color={C.olive} /></View>
    <View style={styles.empty}><View style={styles.emptyIcon}><Ionicons name="receipt-outline" size={24} color={C.olive} /></View><Text style={styles.emptyTitle}>{ar ? 'لا توجد استخدامات خلال هذه الفترة' : 'No redemptions in this period'}</Text><Text style={styles.emptyCopy}>{ar ? 'ستظهر تفاصيل التاريخ والوقت والموظف والعرض بعد تسجيل الاستخدامات.' : 'Date, time, staff, and offer details will appear here after redemptions are recorded.'}</Text></View>
  </ScrollView></View>;
}
const styles = StyleSheet.create({ safe: { flex: 1, backgroundColor: C.paper }, page: { padding: LayoutSpacing.page, paddingBottom: LayoutSpacing.bottom }, subtitle: { marginTop: LayoutSpacing.tight, color: C.inkSoft, fontSize: 12 }, filters: { gap: LayoutSpacing.item, marginTop: LayoutSpacing.section, marginBottom: LayoutSpacing.group }, filter: { flex: 1, minWidth: 0, minHeight: IrbidbookButtonSizes.compact, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 3, borderRadius: 13, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface }, activeFilter: { backgroundColor: C.olive, borderColor: C.olive }, filterText: { color: C.inkSoft, fontSize: 11, fontWeight: '600', textAlign: 'center' }, activeFilterText: { color: C.surface }, summary: { minHeight: 86, alignItems: 'center', justifyContent: 'space-between', marginTop: LayoutSpacing.group, paddingHorizontal: LayoutSpacing.item * 2, borderRadius: 16, backgroundColor: C.surfaceWarm }, summaryLabel: { color: C.inkSoft, fontSize: 11 }, summaryValue: { marginTop: 2, color: C.ink, fontSize: 24, fontWeight: '900' }, empty: { alignItems: 'center', marginTop: LayoutSpacing.section, padding: LayoutSpacing.card, borderRadius: 17, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface }, emptyIcon: { width: 48, height: 48, alignItems: 'center', justifyContent: 'center', borderRadius: 16, backgroundColor: C.surfaceWarm }, emptyTitle: { marginTop: LayoutSpacing.item + 4, color: C.ink, fontSize: 13, fontWeight: '800', textAlign: 'center' }, emptyCopy: { marginTop: LayoutSpacing.tight, color: C.inkSoft, fontSize: 11, lineHeight: 17, textAlign: 'center' } });
