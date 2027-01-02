import { Slot, router, usePathname } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import Ionicons from '@expo/vector-icons/Ionicons';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookColors as C, LayoutSpacing } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';

export default function ProviderLayout() {
  const { language, isRTL } = useLanguage();
  const path = usePathname();
  const ar = language === 'ar';
  const tabs = [
    { route: '/provider', icon: 'grid-outline' as const, label: ar ? 'الرئيسية' : 'Home' },
    { route: '/provider/scan', icon: 'scan-outline' as const, label: ar ? 'مسح' : 'Scan' },
    { route: '/provider/history', icon: 'time-outline' as const, label: ar ? 'السجل' : 'History' },
    { route: '/provider/profile', icon: 'storefront-outline' as const, label: ar ? 'الفرع' : 'Branch' },
  ];
  return <SafeAreaView style={styles.safe} edges={['top', 'bottom']}><View style={styles.fill}>
    <View style={styles.content}><Slot /></View><View style={[styles.bar, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>{tabs.map((tab) => { const selected = path === tab.route || (tab.route === '/provider' && path === '/provider/'); return <Pressable key={tab.route} accessibilityRole="tab" accessibilityState={{ selected }} onPress={() => router.replace(tab.route as never)} style={[styles.tab, selected && styles.selected]}><View style={styles.icon}><Ionicons name={tab.icon} size={20} color={selected ? C.primaryPressed : C.inkSoft} /></View><Text style={[styles.label, selected && styles.labelActive]}>{tab.label}</Text></Pressable>; })}</View></View></SafeAreaView>;
}

const styles = StyleSheet.create({ safe: { flex: 1, backgroundColor: C.surface }, fill: { flex: 1 }, content: { flex: 1, paddingTop: LayoutSpacing.inset }, bar: { minHeight: 75, alignItems: 'stretch', justifyContent: 'space-around', paddingHorizontal: 7, backgroundColor: C.surface }, tab: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: 3, minHeight: 75 }, icon: { width: 44, height: 38, alignItems: 'center', justifyContent: 'center', borderRadius: 15 }, selected: { backgroundColor: C.primarySoft }, label: { color: C.inkSoft, fontSize: 10 }, labelActive: { color: C.primaryPressed, fontWeight: '700' } });
