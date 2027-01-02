import Ionicons from '@expo/vector-icons/Ionicons';
import { Slot, router, usePathname } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';

import { IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { useAuth } from '@/providers/auth-provider';

export default function AppTabs() {
  const { language, isRTL } = useLanguage();
  const { isAuthenticated } = useAuth();
  const pathname = usePathname();
  const ar = language === 'ar';
  const tabs = isAuthenticated
    ? [
        { path: '/tabs', label: ar ? 'الرئيسية' : 'Home', icon: 'home-outline' as const },
        { path: '/tabs/books', label: ar ? 'كتبي' : 'My books', icon: 'book-outline' as const },
        { path: '/tabs/history', label: ar ? 'السجل' : 'History', icon: 'receipt-outline' as const },
        { path: '/tabs/profile', label: ar ? 'حسابي' : 'Profile', icon: 'person-outline' as const },
        { path: '/tabs/help', label: ar ? 'مساعدة' : 'Help', icon: 'information-circle-outline' as const },
      ]
    : [
        { path: '/tabs', label: ar ? 'تصفح' : 'Browse', icon: 'home-outline' as const },
        { path: '/tabs/help', label: ar ? 'مساعدة' : 'Help', icon: 'information-circle-outline' as const },
        { path: '/login?source=home', label: ar ? 'دخول' : 'Sign in', icon: 'log-in-outline' as const },
      ];
  return (
    <SafeAreaView style={styles.safe} edges={['bottom']}>
      <View style={styles.page}>
        <View style={styles.slot}><Slot /></View>
        <View style={[styles.bar, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          {tabs.map((tab) => {
            const active = tab.path === '/tabs' ? pathname === '/tabs' || pathname === '/tabs/' : pathname === tab.path;
            return (
              <Pressable key={tab.path} accessibilityRole="tab" accessibilityState={{ selected: active }} onPress={() => router.replace(tab.path as never)} style={[styles.tab, active && styles.activeTab]}>
                <View style={styles.iconBox}>
                  <Ionicons name={tab.icon} size={22} color={active ? C.primaryPressed : C.inkFaint} />
                </View>
                <Text style={[styles.label, active && styles.activeLabel]}>{tab.label}</Text>
              </Pressable>
            );
          })}
        </View>
      </View>
    </SafeAreaView>
  );
}
const styles=StyleSheet.create({safe:{flex:1,backgroundColor:C.surface},page:{flex:1},slot:{flex:1},bar:{minHeight:75,alignItems:'stretch',justifyContent:'space-around',paddingHorizontal:7,backgroundColor:C.surface},tab:{flex:1,alignItems:'center',justifyContent:'center',gap:4,minHeight:75},activeTab:{backgroundColor:C.primarySoft},iconBox:{width:44,height:38,alignItems:'center',justifyContent:'center',borderRadius:15},label:{fontSize:10,color:C.inkFaint},activeLabel:{color:C.primaryPressed,fontWeight:'700'}});
