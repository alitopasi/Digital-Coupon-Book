import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { getNotebookOffer } from './book-notebook-screen';

export default function ProviderDetailsScreen() {
  const params = useLocalSearchParams<{ bookId?: string | string[]; offerId?: string | string[] }>();
  const bookId = Array.isArray(params.bookId) ? params.bookId[0] : params.bookId;
  const offerId = Array.isArray(params.offerId) ? params.offerId[0] : params.offerId;
  const offer = getNotebookOffer(bookId ?? '', offerId ?? '');
  const { isRTL } = useLanguage();
  const t = (ar: string, en: string) => isRTL ? ar : en;
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  const row = { flexDirection: isRTL ? 'row-reverse' as const : 'row' as const };
  const category = offer?.icon === 'restaurant-outline'
    ? t('مطعم', 'Restaurant')
    : offer?.icon === 'fast-food-outline'
      ? t('مطعم وجبات سريعة', 'Fast food')
    : offer?.icon === 'cafe-outline'
      ? t('مقهى', 'Café')
      : offer?.icon === 'ice-cream-outline'
        ? t('حلويات ومثلجات', 'Sweets and ice cream')
        : offer?.icon === 'car-outline'
          ? t('خدمات سيارات', 'Automotive services')
          : offer?.icon === 'fitness-outline'
            ? t('لياقة بدنية', 'Fitness')
            : offer?.icon === 'shirt-outline'
              ? t('ملابس', 'Clothing')
              : offer?.icon === 'cut-outline'
                ? t('عناية وتجميل', 'Beauty and grooming')
                : t('أخرى', 'Other');
  return (
    <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
      <View style={[styles.header, row]}>
        <Pressable accessibilityRole="button" accessibilityLabel={t('رجوع', 'Back')} onPress={() => router.back()} style={styles.back}>
          <Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={23} color={C.ink} />
        </Pressable>
        <Text style={styles.title}>{t('تفاصيل المزوّد', 'Provider details')}</Text>
        <View style={styles.back} />
      </View>
      {offer ? <ScrollView contentContainerStyle={styles.content}>
        <View style={styles.hero}>
          <View style={styles.icon}><Ionicons name={offer.icon} size={30} color={C.surface} /></View>
          <Text style={styles.name}>{t(offer.providerAr, offer.providerEn)}</Text>
          <Text style={styles.subtitle}>{t('مزوّد العرض', 'Offer provider')}</Text>
        </View>
        <View style={styles.card}>
          <Text style={[styles.heading, align]}>{t('التصنيف', 'Category')}</Text>
          <Text style={[styles.body, align]}>{category}</Text>
        </View>
        <View style={styles.card}>
          <Text style={[styles.heading, align]}>{t('العرض', 'Offer')}</Text>
          <Text style={[styles.body, align]}>{t(offer.titleAr, offer.titleEn)}</Text>
          <Text style={[styles.body, align]}>{t(offer.descriptionAr, offer.descriptionEn)}</Text>
          <Text style={[styles.body, align]}>{t(offer.termsAr, offer.termsEn)}</Text>
        </View>
        {([
          ['location-outline', t('عنوان الفرع', 'Branch address'), t(offer.branchAr, offer.branchEn)],
          ['call-outline', t('رقم الهاتف', 'Phone number'), t('غير متوفر حاليًا', 'Not available yet')],
          ['time-outline', t('ساعات العمل', 'Working hours'), t(offer.hoursAr, offer.hoursEn)],
        ] as const).map(([icon, label, value]) => <View key={label} style={[styles.card, styles.row, row]}>
          <View style={styles.smallIcon}><Ionicons name={icon} size={20} color={C.olive} /></View>
          <View style={styles.copy}><Text style={[styles.heading, align]}>{label}</Text><Text style={[styles.body, align]}>{value}</Text></View>
        </View>)}
        <View style={[styles.mapCard, row]}>
          <View style={styles.smallIcon}><Ionicons name="map-outline" size={20} color={C.olive} /></View>
          <View style={styles.copy}>
            <Text style={[styles.heading, align]}>{t('موقع الفرع', 'Branch location')}</Text>
            <Text style={[styles.body, align]}>{t('موقع الخريطة غير متاح حاليًا', 'Map location is not available yet')}</Text>
          </View>
        </View>
      </ScrollView> : <View style={styles.empty}><Text style={styles.heading}>{t('المزوّد غير موجود', 'Provider not found')}</Text></View>}
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  header: { height: 54, alignItems: 'center', paddingHorizontal: 14 },
  back: { width: 40, height: 40, alignItems: 'center', justifyContent: 'center' },
  title: { flex: 1, textAlign: 'center', fontSize: 16, fontWeight: '700', color: C.ink },
  content: { padding: 16, gap: 12, paddingBottom: 24 },
  hero: { backgroundColor: C.olive, borderRadius: 20, alignItems: 'center', padding: 24, gap: 6 },
  icon: { width: 60, height: 60, borderRadius: 20, backgroundColor: C.whiteSubtle, alignItems: 'center', justifyContent: 'center' },
  name: { fontSize: 21, fontWeight: '700', color: C.surface, textAlign: 'center' },
  subtitle: { fontSize: 12, color: C.surface },
  card: { backgroundColor: C.surface, borderRadius: 16, padding: 16, gap: 6 },
  mapCard: { minHeight: 76, alignItems: 'center', gap: 12, padding: 16, borderWidth: 1, borderStyle: 'dashed', borderColor: C.border, borderRadius: 16, backgroundColor: C.surface },
  row: { alignItems: 'center', gap: 12 },
  smallIcon: { width: 40, height: 40, borderRadius: 12, backgroundColor: C.primarySoft, alignItems: 'center', justifyContent: 'center' },
  copy: { flex: 1 },
  heading: { color: C.ink, fontSize: 15, fontWeight: '700' },
  body: { color: C.inkSoft, fontSize: 13, lineHeight: 20 },
  empty: { flex: 1, alignItems: 'center', justifyContent: 'center' },
});
