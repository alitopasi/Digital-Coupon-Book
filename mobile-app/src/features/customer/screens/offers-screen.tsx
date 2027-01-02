import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useMemo, useState, type ComponentProps } from 'react';
import { Pressable, ScrollView, StyleSheet, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '@/constants/theme';
import { categoryKey, useCategories } from '@/hooks/use-categories';
import { useLanguage } from '@/i18n/LanguageProvider';
import { getNotebookBook } from './book-notebook-screen';

type IconName = ComponentProps<typeof Ionicons>['name'];
const books = ['irbid-2026', 'restaurants', 'winter', 'outings', 'lifestyle'];
const categoryFor = (icon: IconName) => {
  if (icon === 'restaurant-outline' || icon === 'fast-food-outline') return 'food';
  if (icon === 'cafe-outline' || icon === 'ice-cream-outline') return 'cafes';
  if (icon === 'shirt-outline' || icon === 'cut-outline' || icon === 'book-outline') return 'shopping';
  return 'activities';
};

export default function OffersScreen() {
  const { isRTL } = useLanguage();
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('all');
  const t = (ar: string, en: string) => isRTL ? ar : en;
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  const row = { flexDirection: isRTL ? 'row-reverse' as const : 'row' as const };
  const serverCategories = useCategories();
  const fallbackCategories = [
    ['all', t('الكل', 'All')], ['food', t('مطاعم', 'Restaurants')],
    ['cafes', t('مقاهي', 'Cafés')], ['shopping', t('تسوق وعناية', 'Shopping & care')],
    ['activities', t('أنشطة', 'Activities')],
  ];
  const offerKeys = { restaurants: 'food', cafes: 'cafes', 'shopping & care': 'shopping', shopping: 'shopping', activities: 'activities' };
  const categories = serverCategories
    ? [fallbackCategories[0], ...serverCategories.map((c) => [categoryKey(c, offerKeys), t(c.nameAr, c.nameEn)])]
    : fallbackCategories;
  const offers = useMemo(() => {
    const normalized = query.trim().toLocaleLowerCase();
    return books.flatMap((bookId) => {
      const book = getNotebookBook(bookId);
      return (book?.offers ?? []).filter((offer) => {
        const matchesCategory = category === 'all' || categoryFor(offer.icon) === category;
        const matchesQuery = !normalized || [offer.providerAr, offer.providerEn, offer.titleAr, offer.titleEn]
          .some((value) => value.toLocaleLowerCase().includes(normalized));
        return matchesCategory && matchesQuery;
      }).map((offer) => ({ bookId, book, offer }));
    });
  }, [category, query]);

  return <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
    <View style={[styles.header, row]}>
      <Pressable accessibilityRole="button" accessibilityLabel={t('رجوع', 'Back')} onPress={() => router.back()} style={styles.back}>
        <Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={23} color={C.ink} />
      </Pressable>
      <Text style={styles.title}>{t('تصفّح العروض', 'Browse offers')}</Text>
      <View style={styles.back} />
    </View>
    <View style={[styles.search, row]}>
      <Ionicons name="search-outline" size={20} color={C.inkSoft} />
      <TextInput value={query} onChangeText={setQuery} placeholder={t('ابحث عن عرض أو مزوّد', 'Search offers or providers')}
        maxLength={100} autoCorrect={false} placeholderTextColor={C.inkSoft} style={[styles.input, align]} returnKeyType="search" />
    </View>
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={[styles.filters, row]}>
      {categories.map(([id, label]) => <Pressable key={id} accessibilityRole="button" onPress={() => setCategory(id)}
        style={[styles.filter, category === id && styles.filterSelected]}>
        <Text style={[styles.filterText, category === id && styles.filterTextSelected]}>{label}</Text>
      </Pressable>)}
    </ScrollView>
    <ScrollView contentContainerStyle={styles.list}>
      {offers.map(({ bookId, book, offer }) => <Pressable key={`${bookId}:${offer.id}`} accessibilityRole="button"
        onPress={() => router.push({ pathname: '/provider-details', params: { bookId, offerId: offer.id } })} style={styles.card}>
        <View style={[styles.cardTop, row]}>
          <View style={styles.offerIcon}><Ionicons name={offer.icon} size={22} color={C.olive} /></View>
          <View style={styles.copy}>
            <Text style={[styles.provider, align]}>{t(offer.providerAr, offer.providerEn)}</Text>
            <Text style={[styles.offerTitle, align]}>{t(offer.titleAr, offer.titleEn)}</Text>
          </View>
          <Ionicons name={isRTL ? 'chevron-back' : 'chevron-forward'} size={19} color={C.inkSoft} />
        </View>
        <View style={[styles.cardBottom, row]}>
          <Text style={[styles.bookLabel, align]}>{t(book?.titleAr ?? '', book?.titleEn ?? '')}</Text>
          <Text style={styles.value}>{t(offer.valueAr, offer.valueEn)}</Text>
        </View>
      </Pressable>)}
      {offers.length === 0 && <View style={styles.empty}>
        <Ionicons name="search-outline" size={30} color={C.inkSoft} />
        <Text style={styles.emptyText}>{t('لم نعثر على عروض مطابقة', 'No matching offers found')}</Text>
      </View>}
    </ScrollView>
  </SafeAreaView>;
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  header: { height: 54, alignItems: 'center', paddingHorizontal: 14 },
  back: { width: 40, height: 40, alignItems: 'center', justifyContent: 'center' },
  title: { flex: 1, textAlign: 'center', fontSize: 16, fontWeight: '700', color: C.ink },
  search: { height: 48, marginTop: 12, marginHorizontal: 16, paddingHorizontal: 12, alignItems: 'center', gap: 8, borderRadius: 15, borderWidth: 1.5, borderColor: C.primary, backgroundColor: C.surface },
  input: { flex: 1, paddingVertical: 0, color: C.ink, fontSize: 13 },
  filters: { alignItems: 'center', paddingHorizontal: 16, paddingVertical: 14, gap: 8 },
  filter: { paddingHorizontal: 13, minHeight: IrbidbookButtonSizes.compact, justifyContent: 'center', borderRadius: 18, backgroundColor: C.surface, borderWidth: 1, borderColor: C.border },
  filterSelected: { backgroundColor: C.olive, borderColor: C.olive },
  filterText: { color: C.inkSoft, fontSize: 12 },
  filterTextSelected: { color: C.surface, fontWeight: '700' },
  list: { paddingHorizontal: 16, paddingBottom: 24, gap: 10 },
  card: { backgroundColor: C.surface, borderRadius: 16, padding: 14, gap: 12 },
  cardTop: { alignItems: 'center', gap: 11 },
  offerIcon: { width: 42, height: 42, borderRadius: 14, backgroundColor: C.primarySoft, alignItems: 'center', justifyContent: 'center' },
  copy: { flex: 1, gap: 3 },
  provider: { color: C.ink, fontSize: 14, fontWeight: '700' },
  offerTitle: { color: C.inkSoft, fontSize: 12 },
  cardBottom: { alignItems: 'center', justifyContent: 'space-between', borderTopWidth: StyleSheet.hairlineWidth, borderColor: C.border, paddingTop: 10, gap: 8 },
  bookLabel: { flex: 1, color: C.inkSoft, fontSize: 11 },
  value: { color: C.olive, fontSize: 12, fontWeight: '700' },
  empty: { alignItems: 'center', padding: 36, gap: 10 },
  emptyText: { color: C.inkSoft, fontSize: 13 },
});
