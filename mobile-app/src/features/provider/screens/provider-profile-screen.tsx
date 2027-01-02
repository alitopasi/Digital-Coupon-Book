import { router } from 'expo-router';
import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C, LayoutSpacing } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { PROVIDER_BRANCH } from '@/features/provider/provider-config';
import { useAuth } from '@/providers/auth-provider';
import { ProviderScreenHeader } from '@/features/provider/components/provider-screen-header';

export default function ProviderProfileScreen() {
  const { language, isRTL } = useLanguage();
  const { phone } = useAuth();
  const ar = language === 'ar';
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  const item = (icon: React.ComponentProps<typeof Ionicons>['name'], title: string, value: string) => <View style={[styles.item, { flexDirection: isRTL ? 'row-reverse' : 'row' }]} key={title}><Ionicons name={icon} size={18} color={C.olive} /><View style={styles.itemText}><Text style={[styles.itemTitle, align]}>{title}</Text><Text style={[styles.itemValue, align]}>{value}</Text></View></View>;
  return <View style={styles.safe}><ScrollView contentContainerStyle={styles.page}><ProviderScreenHeader title={ar ? 'بيانات الفرع' : 'Branch details'} />
    <View style={styles.card}><View style={styles.logo}><Ionicons name="storefront-outline" size={26} color={C.olive} /></View><Text style={styles.name}>{ar ? PROVIDER_BRANCH.branchNameAr : PROVIDER_BRANCH.branchNameEn}</Text><View style={styles.badge}><View style={styles.dot} /><Text style={styles.badgeText}>{ar ? 'حساب نشط' : 'Active account'}</Text></View></View>
    <View style={styles.details}>
      {item('business-outline', ar ? 'اسم المزود' : 'Provider name', '—')}
      {item('location-outline', ar ? 'عنوان الفرع' : 'Branch address', '—')}
      {item('call-outline', ar ? 'رقم التواصل' : 'Contact phone', phone.startsWith('+962') ? `0${phone.slice(4)}` : phone)}
      {item('time-outline', ar ? 'ساعات العمل' : 'Working hours', '—')}
    </View>
    <Pressable onPress={() => router.replace('/tabs')} style={[styles.switch, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Ionicons name="swap-horizontal" size={19} color={C.primaryPressed} /><Text style={styles.switchText}>{ar ? 'التبديل إلى حساب المستخدم' : 'Switch to user account'}</Text></Pressable>
  </ScrollView></View>;
}
const styles=StyleSheet.create({safe:{flex:1,backgroundColor:C.paper},page:{padding:LayoutSpacing.page,paddingBottom:LayoutSpacing.bottom},card:{alignItems:'center',marginTop:LayoutSpacing.section,paddingHorizontal:LayoutSpacing.card,paddingVertical:20,borderRadius:18,backgroundColor:C.olive},logo:{width:58,height:58,alignItems:'center',justifyContent:'center',borderRadius:19,backgroundColor:C.surface},name:{marginTop:LayoutSpacing.item,color:C.surface,fontSize:18,fontWeight:'800'},badge:{flexDirection:'row',alignItems:'center',gap:5,marginTop:7,paddingHorizontal:9,paddingVertical:5,borderRadius:11,backgroundColor:C.whiteSubtle},dot:{width:6,height:6,borderRadius:3,backgroundColor:C.positiveDot},badgeText:{color:C.surface,fontSize:10,fontWeight:'700'},details:{marginTop:24},item:{minHeight:74,alignItems:'center',gap:LayoutSpacing.group,paddingHorizontal:LayoutSpacing.inset,paddingVertical:10,borderBottomWidth:1,borderBottomColor:C.border},itemText:{flex:1},itemTitle:{color:C.inkSoft,fontSize:10},itemValue:{marginTop:LayoutSpacing.tight,color:C.ink,fontSize:13,fontWeight:'600'},switch:{minHeight:IrbidbookButtonSizes.standard,alignItems:'center',justifyContent:'center',gap:LayoutSpacing.item,marginTop:24,borderWidth:1,borderColor:C.border,borderRadius:16,backgroundColor:C.surface},switchText:{color:C.primaryPressed,fontSize:12,fontWeight:'700'}});
