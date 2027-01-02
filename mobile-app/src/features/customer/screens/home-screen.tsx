import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useEffect, useMemo, useState, type ComponentProps } from 'react';
import { ImageBackground, Pressable, ScrollView, StyleSheet, View, TextInput, useWindowDimensions } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { categoryKey, useCategories } from '@/hooks/use-categories';
import { AppFont } from '@/constants/app-fonts';
import { SafeAreaView } from 'react-native-safe-area-context';

import { BookCoverColors, IrbidbookButtonSizes, IrbidbookColors } from '../../../constants/theme';
import { SoundToggle } from '../../../components/sound-toggle';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { useAuth } from '../../../providers/auth-provider';
import { usePurchases } from '../../../providers/purchase-provider';
import { getNotebookBook } from './book-notebook-screen';

type IconName = ComponentProps<typeof Ionicons>['name'];
type ViewMode = 'grid' | 'list';

type Book = {
  id: string;
  titleAr: string;
  titleEn: string;
  category: string;
  couponCount: number;
  priceAr: string;
  priceEn: string;
  coverColor: string;
};

type HomeNotification = {
  id: string;
  titleAr: string;
  titleEn: string;
  detailAr: string;
  detailEn: string;
  createdAt: string;
  isRead: boolean;
};

function relativeNotificationTime(value: string, isRTL: boolean) {
  const timestamp = new Date(value).getTime();
  if (!Number.isFinite(timestamp)) return isRTL ? 'الآن' : 'Now';
  const minutes = Math.max(0, Math.floor((Date.now() - timestamp) / 60_000));
  if (minutes < 1) return isRTL ? 'الآن' : 'Now';
  if (minutes < 60) return isRTL ? `منذ ${minutes} د` : `${minutes}m ago`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return isRTL ? `منذ ${hours} س` : `${hours}h ago`;
  const days = Math.floor(hours / 24);
  return isRTL ? `منذ ${days} يوم` : `${days}d ago`;
}

const HOME_HERO_IMAGE =
  'https://irbidbook-wzdzgfn9.manus.space/manus-storage/public/async-images/FZYnxqK09XfR2wFT3Wj0BU/image-1.webp';

const books: Book[] = [
  {
    id: 'irbid-2026',
    titleAr: 'دفتر أوفرات إربد ٢٠٢٦',
    titleEn: 'Irbid Offers Book 2026',
    category: 'restaurants',
    couponCount: 10,
    priceAr: '٥ د.أ',
    priceEn: 'JOD 5',
    coverColor: BookCoverColors.irbid,
  },
  {
    id: 'restaurants',
    titleAr: 'دفتر المطاعم',
    titleEn: 'Restaurants Book',
    category: 'restaurants',
    couponCount: 8,
    priceAr: '٧ د.أ',
    priceEn: 'JOD 7',
    coverColor: BookCoverColors.restaurants,
  },
  {
    id: 'winter',
    titleAr: 'دفتر الشتاء',
    titleEn: 'Winter Book',
    category: 'winter',
    couponCount: 6,
    priceAr: '٤ د.أ',
    priceEn: 'JOD 4',
    coverColor: BookCoverColors.winter,
  },
  {
    id: 'outings',
    titleAr: 'دفتر طلعات إربد',
    titleEn: 'Irbid Outings Book',
    category: 'cafes',
    couponCount: 6,
    priceAr: '٦ د.أ',
    priceEn: 'JOD 6',
    coverColor: BookCoverColors.outings,
  },
  {
    id: 'lifestyle',
    titleAr: 'دفتر العناية والتسوق',
    titleEn: 'Care & Shopping Book',
    category: 'shopping',
    couponCount: 6,
    priceAr: '٥ د.أ',
    priceEn: 'JOD 5',
    coverColor: BookCoverColors.lifestyle,
  },
];

export default function HomeScreen() {
  const { isAuthenticated, phone } = useAuth();
  const { purchases } = usePurchases();
  const { language, isRTL, toggleLanguage, t } = useLanguage();
  const { width: windowWidth, height: windowHeight } = useWindowDimensions();
  const [search, setSearch] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('all');
  const [viewMode, setViewMode] = useState<ViewMode>('grid');
  const [notificationsOpen, setNotificationsOpen] = useState(false);
  const [readNotificationIds, setReadNotificationIds] = useState<Set<string>>(() => new Set());

  const serverCategories = useCategories();
  const fallbackCategories = [
    { id: 'all', label: t('common.all') },
    { id: 'restaurants', label: t('home.restaurants') },
    { id: 'cafes', label: t('home.cafes') },
    { id: 'sweets', label: t('home.sweets') },
    { id: 'winter', label: t('home.winter') },
    { id: 'shopping', label: t('home.shopping') },
  ];
  const homeKeys = { restaurants: 'restaurants', cafes: 'cafes', sweets: 'sweets', winter: 'winter', shopping: 'shopping' };
  const categories = serverCategories
    ? [fallbackCategories[0], ...serverCategories.map((c) => ({
        id: categoryKey(c, homeKeys),
        label: language === 'ar' ? c.nameAr : c.nameEn,
      }))]
    : fallbackCategories;

  const visibleBooks = useMemo(() => {
    const query = search.trim().toLocaleLowerCase();

    return books.filter((book) => {
      const title = language === 'ar' ? book.titleAr : book.titleEn;
      const matchesCategory =
        selectedCategory === 'all' || book.category === selectedCategory;
      const offers = getNotebookBook(book.id)?.offers ?? [];
      const matchesSearch = !query || [title, ...offers.flatMap((offer) => [
        offer.providerAr, offer.providerEn, offer.titleAr, offer.titleEn,
      ])].some((value) => value.toLocaleLowerCase().includes(query));
      const matchesOfferCategory = offers.some((offer) => {
        const categoryByIcon: Partial<Record<IconName, string>> = {
          'restaurant-outline': 'restaurants', 'cafe-outline': 'cafes',
          'ice-cream-outline': 'sweets', 'shirt-outline': 'shopping',
        };
        return categoryByIcon[offer.icon] === selectedCategory;
      });

      return (matchesCategory || matchesOfferCategory) && matchesSearch;
    });
  }, [language, search, selectedCategory]);
  const ownedBookIds = useMemo(
    () => new Set(purchases.filter((purchase) => purchase.intent === 'buy').map((purchase) => purchase.bookId)),
    [purchases],
  );
  const totalSaved = purchases.reduce((sum, purchase) => sum + purchase.vouchers.reduce(
    (total, voucher) => total + voucher.history.reduce((amount, use) => amount + (use.savedAmount ?? 0), 0), 0,
  ), 0);

  const notifications = useMemo<HomeNotification[]>(() => {
    const events = purchases.flatMap((purchase) => [
      {
        id: `purchase:${purchase.id}`,
        titleAr: purchase.intent === 'gift'
          ? 'تم إرسال دفتر كهدية'
          : purchase.giftTo ? 'وصلتك هدية' : 'تم شراء دفتر',
        titleEn: purchase.intent === 'gift'
          ? 'Book sent as a gift'
          : purchase.giftTo ? 'You received a gift' : 'Book purchased',
        detailAr: purchase.title,
        detailEn: purchase.title,
        createdAt: purchase.boughtAt,
      },
      ...(purchase.intent === 'gift' && purchase.giftClaimedAt ? [{
        id: `gift-claimed:${purchase.id}`,
        titleAr: 'استلم المستلم هديتك',
        titleEn: 'Your gift was claimed',
        detailAr: purchase.title,
        detailEn: purchase.title,
        createdAt: purchase.giftClaimedAt,
      }] : []),
      ...purchase.vouchers.flatMap((voucher) => voucher.history.map((use) => ({
        id: `use:${voucher.key}:${use.at}`,
        titleAr: 'تم استخدام كوبون',
        titleEn: 'Coupon redeemed',
        detailAr: `${purchase.title} · ${use.branch.ar}`,
        detailEn: `${purchase.title} · ${use.branch.en}`,
        createdAt: use.at,
      }))),
      ...([14, 3] as const).flatMap((days) => {
        const reminder = new Date(purchase.expiresAt).getTime() - days * 86_400_000;
        const now = Date.now();
        if (purchase.intent === 'gift' || !Number.isFinite(reminder) || reminder > now || now >= new Date(purchase.expiresAt).getTime()) return [];
        return [{
          id: `expiry:${purchase.id}:${days}`,
          titleAr: `ينتهي الدفتر خلال ${days} يومًا`,
          titleEn: `Book expires in ${days} days`,
          detailAr: purchase.title,
          detailEn: purchase.title,
          createdAt: new Date(reminder).toISOString(),
        }];
      }),
    ]);

    return events
      .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
      .map((event) => ({ ...event, isRead: readNotificationIds.has(event.id) }));
  }, [purchases, readNotificationIds]);
  const unreadNotifications = notifications.filter((notification) => !notification.isRead).length;
  const pendingGift = purchases.find((purchase) =>
    purchase.intent === 'buy' &&
    purchase.giftTo === phone &&
    !purchase.giftClaimedAt,
  );

  useEffect(() => {
    if (!pendingGift) return;
    router.replace({
      pathname: '/gift-received',
      params: { purchaseId: pendingGift.id },
    });
  }, [pendingGift]);

  return (
    <SafeAreaView style={styles.safeArea} edges={['top']}>
      <ScrollView
        style={styles.screen}
        contentContainerStyle={styles.scrollContent}
        showsVerticalScrollIndicator={false}
        keyboardShouldPersistTaps="handled"
      >
        <View>
          <ImageBackground
            source={{ uri: HOME_HERO_IMAGE }}
            resizeMode="cover"
            style={styles.hero}
          >
            <View pointerEvents="none" style={styles.heroOverlay} />

            <View style={[styles.heroContent, isAuthenticated && styles.authenticatedHeroContent]}>
              <View
                style={[
                  styles.headerActions,
                  {
                    direction: isRTL ? 'rtl' : 'ltr',
                    flexDirection: 'row',
                    justifyContent: 'flex-end',
                  },
                ]}
              >
                <View style={styles.notificationAnchor}>
                  <Pressable
                    accessibilityRole="button"
                    accessibilityLabel={t('common.notifications')}
                    accessibilityState={{ expanded: notificationsOpen }}
                    onPress={() => setNotificationsOpen((open) => !open)}
                    style={styles.headerIconButton}
                  >
                    <Ionicons
                      name="notifications-outline"
                      size={18}
                      color={IrbidbookColors.white}
                    />
                    {unreadNotifications > 0 && (
                      <View style={styles.notificationBadge}>
                        <Text style={styles.notificationBadgeText}>
                          {unreadNotifications}
                        </Text>
                      </View>
                    )}
                  </Pressable>
                </View>

                {notificationsOpen && (
                    <View
                      style={[
                        styles.notificationPanel,
                        {
                          direction: isRTL ? 'rtl' : 'ltr',
                          right: 0,
                          width: Math.min(330, windowWidth - 32),
                          maxWidth: windowWidth - 32,
                          maxHeight: windowHeight * 0.55,
                        },
                      ]}
                    >
                      <View
                        style={[
                          styles.notificationPanelHeader,
                          {
                            direction: isRTL ? 'rtl' : 'ltr',
                            flexDirection: 'row',
                          },
                        ]}
                      >
                        <View
                          style={[
                            styles.notificationHeading,
                            { alignItems: isRTL ? 'flex-end' : 'flex-start' },
                          ]}
                        >
                          <Text style={[styles.notificationTitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                            {t('common.notifications')}
                          </Text>
                          <Text numberOfLines={2} style={[styles.notificationSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                            {isRTL
                              ? 'تحديثات مشترياتك واستخدامات كوبوناتك'
                              : 'Updates about your purchases and coupon uses'}
                          </Text>
                        </View>

                        <View
                          style={[
                            styles.notificationPanelActions,
                            {
                              direction: isRTL ? 'rtl' : 'ltr',
                              flexDirection: 'row',
                            },
                          ]}
                        >
                          <Pressable
                            accessibilityRole="button"
                            onPress={() => setReadNotificationIds((current) =>
                              new Set([...current, ...notifications.map((notification) => notification.id)]),
                            )}
                            style={[
                              styles.markAllReadButton,
                              {
                                direction: isRTL ? 'rtl' : 'ltr',
                                flexDirection: 'row',
                              },
                            ]}
                          >
                            <Ionicons
                              name="checkmark-done-outline"
                              size={14}
                              color={IrbidbookColors.deepTeal}
                            />
                            <Text style={styles.markAllReadText}>
                              {isRTL ? 'قراءة الكل' : 'Mark all read'}
                            </Text>
                          </Pressable>
                          <Pressable
                            accessibilityRole="button"
                            accessibilityLabel={isRTL ? 'إغلاق' : 'Close'}
                            onPress={() => setNotificationsOpen(false)}
                            style={styles.closeNotificationsButton}
                          >
                            <Text style={styles.closeNotificationsText}>×</Text>
                          </Pressable>
                        </View>
                      </View>

                      <Pressable accessibilityRole="button" onPress={() => { setNotificationsOpen(false); router.push('/notifications' as never); }}>
                        <Text style={[styles.markAllReadText, { textAlign: isRTL ? 'right' : 'left', paddingVertical: 8 }]}>{isRTL ? 'عرض صفحة الإشعارات' : 'Open notifications page'}</Text>
                      </Pressable>

                      <ScrollView
                        style={styles.notificationList}
                        contentContainerStyle={styles.notificationListContent}
                        nestedScrollEnabled
                        showsVerticalScrollIndicator
                      >
                        {notifications.length === 0 ? (
                          <Text
                            style={[
                              styles.emptyNotifications,
                              { textAlign: isRTL ? 'right' : 'left' },
                            ]}
                          >
                            {isRTL ? 'ما عندك إشعارات جديدة' : 'No notifications yet'}
                          </Text>
                        ) : notifications.map((notification) => {
                          return (
                            <Pressable
                              key={notification.id}
                              accessibilityRole="button"
                              onPress={() => setReadNotificationIds((current) =>
                                new Set([...current, notification.id]),
                              )}
                              style={[
                                styles.notificationItem,
                                {
                                  direction: isRTL ? 'rtl' : 'ltr',
                                  flexDirection: 'row',
                                },
                                !notification.isRead && styles.unreadNotificationItem,
                              ]}
                            >
                              <View
                                style={[
                                  styles.notificationUnreadDot,
                                  notification.isRead && styles.readNotificationDot,
                                ]}
                              />
                              <View style={styles.notificationCopy}>
                                <View
                                  style={[
                                    styles.notificationItemHeading,
                                    {
                                      direction: isRTL ? 'rtl' : 'ltr',
                                      flexDirection: 'row',
                                    },
                                  ]}
                                >
                                  <Text
                                    numberOfLines={2}
                                    style={[
                                      styles.notificationItemTitle,
                                      { textAlign: isRTL ? 'right' : 'left' },
                                    ]}
                                  >
                                    {isRTL
                                      ? notification.titleAr
                                      : notification.titleEn}
                                  </Text>
                                  <Text style={[styles.notificationTime, { textAlign: isRTL ? 'left' : 'right' }]}>
                                    {relativeNotificationTime(notification.createdAt, isRTL)}
                                  </Text>
                                </View>
                                <Text
                                  style={[
                                    styles.notificationDetail,
                                    { textAlign: isRTL ? 'right' : 'left' },
                                  ]}
                                >
                                  {isRTL
                                    ? notification.detailAr
                                    : notification.detailEn}
                                </Text>
                              </View>
                            </Pressable>
                          );
                        })}
                      </ScrollView>
                    </View>
                )}

                {!isAuthenticated && <HeaderTextButton
                  label={t('common.signIn')}
                  onPress={() => router.push({ pathname: '/login', params: { source: 'home' } })}
                />}

                <HeaderTextButton
                  label={t('common.language')}
                  onPress={toggleLanguage}
                />

                <SoundToggle />
              </View>

              <View
                style={[
                  styles.heroCopy,
                  isAuthenticated && styles.authenticatedHeroCopy,
                  { alignItems: isRTL ? 'flex-end' : 'flex-start' },
                ]}
              >
                {!isAuthenticated && (
                  <Text
                    style={[
                      styles.eyebrow,
                      { textAlign: isRTL ? 'right' : 'left' },
                    ]}
                  >
                    {t('home.guestGreeting')}
                  </Text>
                )}

                <Text
                  style={[
                    styles.heroTitle,
                    { textAlign: isRTL ? 'right' : 'left' },
                  ]}
                >
                  {t('home.title')}
                </Text>
                {isAuthenticated && <Text style={[styles.heroSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
                  {isRTL ? 'وفّرت' : 'You saved'} {new Intl.NumberFormat(isRTL ? 'ar-JO' : 'en-JO', { minimumFractionDigits: 3, maximumFractionDigits: 3 }).format(totalSaved)} {isRTL ? 'د.أ' : 'JOD'}
                </Text>}

                <View
                  style={[
                    styles.heroSubtitleRow,
                    { flexDirection: isRTL ? 'row-reverse' : 'row' },
                  ]}
                >
                  <Ionicons
                    name="ticket-outline"
                    size={15}
                    color={IrbidbookColors.whiteStrong}
                  />
                  <Text
                    style={[
                      styles.heroSubtitle,
                      { textAlign: isRTL ? 'right' : 'left' },
                    ]}
                  >
                    {t('home.subtitle')}
                  </Text>
                </View>
              </View>
            </View>
          </ImageBackground>

          {!isAuthenticated && (
            <View
              style={[
                styles.guestCard,
                { flexDirection: isRTL ? 'row-reverse' : 'row' },
              ]}
            >
              <View style={styles.guestIcon}>
                <Ionicons
                  name="book"
                  size={21}
                  color={IrbidbookColors.ink}
                />
              </View>

              <View
                style={[
                  styles.guestCopy,
                  { alignItems: isRTL ? 'flex-end' : 'flex-start' },
                ]}
              >
                <Text
                  style={[
                    styles.guestTitle,
                    { textAlign: isRTL ? 'right' : 'left' },
                  ]}
                >
                  {t('home.guestCardTitle')}
                </Text>

                <Text
                  style={[
                    styles.guestDescription,
                    { textAlign: isRTL ? 'right' : 'left' },
                  ]}
                >
                  {t('home.guestCardDescription')}
                </Text>
              </View>
            </View>
          )}
        </View>

        <View
          style={[
            styles.searchBox,
            { flexDirection: isRTL ? 'row-reverse' : 'row' },
          ]}
        >
          <Ionicons
            name="search-outline"
            size={20}
            color={IrbidbookColors.inkSoft}
          />

          <TextInput
            value={search}
            onChangeText={setSearch}
            placeholder={t('home.searchPlaceholder')}
            placeholderTextColor={IrbidbookColors.inkSoft}
            style={[
              styles.searchInput,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
            returnKeyType="search"
          />
        </View>

        <ScrollView
          horizontal
          showsHorizontalScrollIndicator={false}
          contentContainerStyle={[
            styles.categories,
            { flexDirection: isRTL ? 'row-reverse' : 'row' },
          ]}
        >
          {categories.map((category) => {
            const selected = selectedCategory === category.id;

            return (
              <Pressable
                key={category.id}
                onPress={() => setSelectedCategory(category.id)}
                style={[
                  styles.categoryChip,
                  selected && styles.categoryChipSelected,
                ]}
              >
                {selected && (
                  <Ionicons
                    name="chevron-down"
                    size={14}
                    color={IrbidbookColors.ink}
                  />
                )}

                <Text style={styles.categoryText}>
                  {category.label}
                </Text>
              </Pressable>
            );
          })}
        </ScrollView>

        <Pressable
          accessibilityRole="button"
          onPress={() => router.push('/offers' as never)}
          style={[
            styles.offersLink,
            {
              alignSelf: isRTL ? 'flex-start' : 'flex-end',
              flexDirection: isRTL ? 'row-reverse' : 'row',
            },
          ]}
        >
          <Text style={styles.offersLinkText}>{isRTL ? 'كل العروض' : 'All offers'}</Text>
          <Ionicons name={isRTL ? 'chevron-back' : 'chevron-forward'} size={16} color={IrbidbookColors.olive} />
        </Pressable>

        <View
          style={[
            styles.catalogueHeader,
            { flexDirection: isRTL ? 'row-reverse' : 'row' },
          ]}
        >
          <Text
            style={[
              styles.catalogueTitle,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {t('home.couponBooks')}
          </Text>

          <View
            style={[
              styles.catalogueControls,
              { flexDirection: isRTL ? 'row' : 'row-reverse' },
            ]}
          >
            <View
              style={[
                styles.viewToggle,
                { flexDirection: 'row' },
              ]}
            >
              <ViewModeButton
                icon="list"
                selected={viewMode === 'list'}
                label={t('common.listView')}
                onPress={() => setViewMode('list')}
              />

              <ViewModeButton
                icon="grid"
                selected={viewMode === 'grid'}
                label={t('common.gridView')}
                onPress={() => setViewMode('grid')}
              />
            </View>

            <Text style={styles.bookCount}>
              {visibleBooks.length} {t('home.booksAvailable')}
            </Text>
          </View>
        </View>

        {visibleBooks.length === 0 ? (
          <View style={styles.emptyState}>
            <Ionicons
              name="search-outline"
              size={25}
              color={IrbidbookColors.inkSoft}
            />
            <Text style={styles.emptyText}>
              {t('home.emptySearch')}
            </Text>
          </View>
        ) : (
          <View
            style={[
              styles.booksContainer,
              {
                flexDirection:
                  viewMode === 'list'
                    ? 'column'
                    : isRTL
                      ? 'row-reverse'
                      : 'row',
              },
            ]}
          >
            {visibleBooks.map((book) => {
              const owned = ownedBookIds.has(book.id);
              const title = language === 'ar' ? book.titleAr : book.titleEn;

              return <Pressable
                key={book.id}
                accessibilityRole="button"
                accessibilityLabel={owned ? `${title}, ${t('home.ownedBook')}` : title}
                accessibilityHint={owned ? t('home.openOwnedBook') : undefined}
                onPress={() =>
                  router.push({
                    pathname: owned ? '/owned-book' : '/book-preview',
                    params: { bookId: book.id },
                  })
                }
                style={[
                  styles.bookCard,
                  viewMode === 'list' && styles.bookCardList,
                  viewMode === 'list' &&
                    !isRTL &&
                    styles.bookCardListLTR,
                ]}
              >
                <BookCover
                  book={book}
                  language={language}
                  isRTL={isRTL}
                  list={viewMode === 'list'}
                />

                <View style={styles.bookInfo}>
                  <Text
                    numberOfLines={1}
                    style={[
                      styles.bookTitle,
                      { textAlign: isRTL ? 'right' : 'left' },
                    ]}
                  >
                    {language === 'ar' ? book.titleAr : book.titleEn}
                  </Text>

                  <View
                    style={[
                      styles.bookMeta,
                      { flexDirection: isRTL ? 'row' : 'row-reverse' },
                    ]}
                  >
                    <Text style={styles.couponCount}>
                      {getNotebookBook(book.id)?.offers.length ?? 0} {t('home.coupons')}
                    </Text>

                    {owned ? (
                      <View style={styles.ownedBookBadge}>
                        <Ionicons name="checkmark-circle" size={12} color={IrbidbookColors.primaryPressed} />
                        <Text style={styles.ownedBookBadgeText}>{t('home.ownedBook')}</Text>
                      </View>
                    ) : (
                      <Text style={styles.bookPrice}>
                        {language === 'ar' ? book.priceAr : book.priceEn}
                      </Text>
                    )}
                  </View>
                </View>
              </Pressable>;
            })}
          </View>
        )}

        <Text style={styles.footer}>{t('home.footer')}</Text>
      </ScrollView>
    </SafeAreaView>
  );
}

function HeaderTextButton({
  label,
  onPress,
}: {
  label: string;
  onPress: () => void;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={styles.headerTextButton}
    >
      <Text style={styles.headerButtonLabel}>{label}</Text>
    </Pressable>
  );
}

function ViewModeButton({
  icon,
  selected,
  label,
  onPress,
}: {
  icon: IconName;
  selected: boolean;
  label: string;
  onPress: () => void;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      onPress={onPress}
      style={[
        styles.viewButton,
        selected && styles.viewButtonSelected,
      ]}
    >
      <Ionicons
        name={icon}
        size={17}
        color={
          selected
            ? IrbidbookColors.ink
            : IrbidbookColors.inkSoft
        }
      />
    </Pressable>
  );
}

function BookCover({
  book,
  language,
  isRTL,
  list,
}: {
  book: Book;
  language: 'ar' | 'en';
  isRTL: boolean;
  list: boolean;
}) {
  return (
    <View
      style={[
        styles.bookCover,
        { backgroundColor: book.coverColor },
        list && styles.bookCoverList,
      ]}
    >
      <View pointerEvents="none" style={styles.coverShade} />
      <View pointerEvents="none" style={styles.coverSpine} />

      <Text
        style={[
          styles.coverLabel,
          { textAlign: isRTL ? 'right' : 'left' },
        ]}
      >
        {language === 'ar' ? 'دفتر كوبونات' : 'COUPON BOOK'}
      </Text>

      <View
        style={[
          styles.coverCopy,
          { alignItems: isRTL ? 'flex-end' : 'flex-start' },
        ]}
      >
        <Text
          style={[
            styles.coverBrand,
            { textAlign: isRTL ? 'right' : 'left' },
          ]}
        >
          {language === 'ar' ? 'أوفرات إربد' : 'IRBID OFFERS'}
        </Text>

        <Text
          numberOfLines={2}
          style={[
            styles.coverTitle,
            { textAlign: isRTL ? 'right' : 'left' },
          ]}
        >
          {language === 'ar' ? book.titleAr : book.titleEn}
        </Text>

        <Text style={styles.coverPrice}>
          {language === 'ar' ? book.priceAr : book.priceEn}
        </Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: IrbidbookColors.paper,
  },
  screen: {
    flex: 1,
  },
  scrollContent: {
    paddingBottom: 18,
  },

  hero: {
    height: 205,
    backgroundColor: IrbidbookColors.oliveDeep,
  },
  heroOverlay: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    backgroundColor: IrbidbookColors.heroOverlay,
  },
  heroContent: {
    flex: 1,
    justifyContent: 'space-between',
    paddingHorizontal: 16,
    paddingTop: 12,
    paddingBottom: 53,
  },
  authenticatedHeroContent: {
    justifyContent: 'flex-start',
    paddingBottom: 12,
  },
  headerActions: {
    alignItems: 'center',
    gap: 7,
    position: 'relative',
    zIndex: 30,
    elevation: 20,
  },
  notificationAnchor: {
    position: 'relative',
    zIndex: 31,
    elevation: 21,
  },
  headerIconButton: {
    width: IrbidbookButtonSizes.icon,
    height: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 22,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
    backgroundColor: IrbidbookColors.whiteGlass,
  },
  notificationBadge: {
    position: 'absolute',
    top: -2,
    right: -2,
    minWidth: 16,
    height: 16,
    paddingHorizontal: 3,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 8,
    backgroundColor: IrbidbookColors.primary,
  },
  notificationBadgeText: {
    color: IrbidbookColors.ink,
    fontSize: 8,
    fontWeight: '800',
    lineHeight: 10,
  },
  notificationPanel: {
    position: 'absolute',
    top: '100%',
    marginTop: 8,
    overflow: 'hidden',
    borderRadius: 16,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderSoft,
    backgroundColor: IrbidbookColors.surface,
    elevation: 16,
    shadowColor: IrbidbookColors.shadow,
    shadowOpacity: 0.24,
    shadowRadius: 20,
    shadowOffset: { width: 0, height: 10 },
  },
  notificationPanelHeader: {
    minHeight: 58,
    paddingHorizontal: 12,
    paddingVertical: 9,
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
    borderBottomWidth: StyleSheet.hairlineWidth,
    borderBottomColor: IrbidbookColors.borderSoft,
  },
  notificationHeading: {
    flex: 1,
    minWidth: 0,
  },
  notificationTitle: {
    color: IrbidbookColors.ink,
    fontSize: 13,
    fontWeight: '800',
  },
  notificationSubtitle: {
    marginTop: 2,
    color: IrbidbookColors.inkFaint,
    fontSize: 9,
  },
  notificationPanelActions: {
    alignItems: 'center',
    gap: 5,
  },
  markAllReadButton: {
    minHeight: IrbidbookButtonSizes.compact,
    paddingHorizontal: 5,
    alignItems: 'center',
    gap: 4,
    borderRadius: 8,
  },
  markAllReadText: {
    color: IrbidbookColors.deepTeal,
    fontSize: 9,
    fontWeight: '700',
  },
  closeNotificationsButton: {
    width: IrbidbookButtonSizes.compact,
    height: IrbidbookButtonSizes.compact,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 14,
    backgroundColor: IrbidbookColors.paper,
  },
  closeNotificationsText: {
    marginTop: -2,
    color: IrbidbookColors.inkSoft,
    fontSize: 21,
    lineHeight: 25,
  },
  notificationList: {
    flexShrink: 1,
  },
  notificationListContent: {
    padding: 6,
    gap: 5,
  },
  emptyNotifications: {
    paddingHorizontal: 10,
    paddingVertical: 18,
    color: IrbidbookColors.inkSoft,
    fontSize: 11,
  },
  notificationItem: {
    width: '100%',
    paddingHorizontal: 10,
    paddingVertical: 8,
    alignItems: 'flex-start',
    gap: 9,
    borderRadius: 12,
  },
  unreadNotificationItem: {
    backgroundColor: IrbidbookColors.primarySoft,
  },
  notificationUnreadDot: {
    width: 8,
    height: 8,
    marginTop: 4,
    flexShrink: 0,
    borderRadius: 4,
    backgroundColor: IrbidbookColors.primaryPressed,
  },
  readNotificationDot: {
    backgroundColor: IrbidbookColors.inkSoftOverlay,
  },
  notificationCopy: {
    flex: 1,
    minWidth: 0,
  },
  notificationItemHeading: {
    width: '100%',
    minWidth: 0,
    alignItems: 'flex-start',
    justifyContent: 'space-between',
    gap: 7,
  },
  notificationItemTitle: {
    flex: 1,
    minWidth: 0,
    flexShrink: 1,
    color: IrbidbookColors.ink,
    fontSize: 10,
    fontWeight: '700',
    lineHeight: 15,
  },
  notificationTime: {
    maxWidth: 64,
    flexShrink: 0,
    paddingTop: 2,
    color: IrbidbookColors.inkMuted,
    fontSize: 8,
  },
  notificationDetail: {
    width: '100%',
    flexShrink: 1,
    marginTop: 2,
    color: IrbidbookColors.inkSoft,
    fontSize: 9,
    lineHeight: 14,
  },
  headerTextButton: {
    height: IrbidbookButtonSizes.compact,
    minWidth: 45,
    paddingHorizontal: 10,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 22,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
    backgroundColor: IrbidbookColors.whiteGlass,
  },
  headerButtonLabel: {
    color: IrbidbookColors.white,
    fontSize: 12,
    fontWeight: '700',
  },
  heroCopy: {
    alignItems: 'flex-end',
  },
  authenticatedHeroCopy: {
    marginTop: 12,
  },
  eyebrow: {
    color: IrbidbookColors.whiteMuted,
    fontSize: 15,
  },
  heroTitle: {
    marginTop: 3,
    color: IrbidbookColors.white,
    fontSize: 24,
    fontWeight: '800',
  },
  heroSubtitleRow: {
    alignItems: 'center',
    gap: 5,
    marginTop: 6,
  },
  heroSubtitle: {
    maxWidth: '92%',
    color: IrbidbookColors.whiteFaint,
    fontSize: 11,
  },

  guestCard: {
    minHeight: 72,
    marginTop: -12,
    marginHorizontal: 16,
    paddingHorizontal: 13,
    paddingVertical: 11,
    alignItems: 'center',
    borderRadius: 16,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderSoft,
    backgroundColor: IrbidbookColors.surface,
    position: 'relative',
    zIndex: 2,
    elevation: 5,
    shadowColor: IrbidbookColors.shadow,
    shadowOpacity: 0.08,
    shadowRadius: 11,
    shadowOffset: { width: 0, height: 4 },
  },
  guestIcon: {
    width: 42,
    height: 42,
    marginHorizontal: 10,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 12,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  guestCopy: {
    flex: 1,
  },
  guestTitle: {
    color: IrbidbookColors.ink,
    fontSize: 12,
    lineHeight: 17,
    fontWeight: '800',
  },
  guestDescription: {
    marginTop: 3,
    color: IrbidbookColors.inkSoft,
    fontSize: 11,
    lineHeight: 16,
  },

  searchBox: {
    height: 48,
    marginTop: 19,
    marginHorizontal: 16,
    paddingHorizontal: 12,
    alignItems: 'center',
    borderRadius: 15,
    borderWidth: 1.5,
    borderColor: IrbidbookColors.primary,
    backgroundColor: IrbidbookColors.surface,
  },
  searchInput: {
    flex: 1,
    marginHorizontal: 8,
    paddingVertical: 0,
    color: IrbidbookColors.ink,
    fontSize: 12,
    fontFamily: AppFont.regular,
  },
  offersLink: {
    marginHorizontal: 16,
    marginTop: 2,
    marginBottom: 4,
    alignItems: 'center',
    gap: 2,
  },
  offersLinkText: {
    color: IrbidbookColors.olive,
    fontSize: 12,
    fontWeight: '700',
  },
  categories: {
    alignItems: 'center',
    paddingHorizontal: 16,
    paddingTop: 12,
    paddingBottom: 5,
    gap: 7,
  },
  categoryChip: {
    minHeight: 36,
    paddingHorizontal: 13,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 4,
    borderRadius: 11,
    borderWidth: 1,
    borderColor: IrbidbookColors.border,
    backgroundColor: IrbidbookColors.surface,
  },
  categoryChipSelected: {
    borderColor: IrbidbookColors.primary,
    backgroundColor: IrbidbookColors.primary,
  },
  categoryText: {
    color: IrbidbookColors.ink,
    fontSize: 11,
    fontWeight: '600',
  },

  catalogueHeader: {
    minHeight: 51,
    paddingHorizontal: 16,
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  catalogueTitle: {
    color: IrbidbookColors.ink,
    fontSize: 16,
    fontWeight: '800',
  },
  catalogueControls: {
    alignItems: 'center',
    gap: 8,
  },
  bookCount: {
    color: IrbidbookColors.inkSoft,
    fontSize: 10,
  },
  viewToggle: {
    padding: 3,
    alignItems: 'center',
    borderRadius: 11,
    backgroundColor: IrbidbookColors.paper,
    gap: 2,
  },
  viewButton: {
    width: IrbidbookButtonSizes.compact,
    height: IrbidbookButtonSizes.compact,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 8,
  },
  viewButtonSelected: {
    backgroundColor: IrbidbookColors.white,
  },

  booksContainer: {
    flexWrap: 'wrap',
    justifyContent: 'space-between',
    paddingHorizontal: 16,
  },
  bookCard: {
    width: '48.5%',
    marginBottom: 12,
    padding: 7,
    borderRadius: 13,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderSoft,
    backgroundColor: IrbidbookColors.surface,
    elevation: 2,
    shadowColor: IrbidbookColors.shadow,
    shadowOpacity: 0.05,
    shadowRadius: 8,
    shadowOffset: { width: 0, height: 3 },
  },
  bookCardList: {
    width: '100%',
    flexDirection: 'row-reverse',
    alignItems: 'center',
  },
  bookCardListLTR: {
    flexDirection: 'row',
  },
  bookCover: {
    width: '100%',
    aspectRatio: 3 / 4.1,
    overflow: 'hidden',
    justifyContent: 'space-between',
    padding: 11,
    borderRadius: 9,
  },
  bookCoverList: {
    width: 76,
    height: 100,
    aspectRatio: undefined,
    flexShrink: 0,
  },
  coverShade: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    backgroundColor: IrbidbookColors.darkShade,
  },
  coverSpine: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    width: 9,
    backgroundColor: IrbidbookColors.darkShadeStrong,
  },
  coverLabel: {
    color: IrbidbookColors.whiteFaint,
    fontSize: 8,
    fontWeight: '600',
  },
  coverCopy: {
    alignItems: 'flex-end',
  },
  coverBrand: {
    color: IrbidbookColors.whiteMuted,
    fontSize: 9,
  },
  coverTitle: {
    marginTop: 3,
    color: IrbidbookColors.white,
    fontSize: 14,
    fontWeight: '800',
  },
  coverPrice: {
    marginTop: 5,
    color: IrbidbookColors.white,
    fontSize: 12,
    fontWeight: '800',
  },
  bookInfo: {
    flex: 1,
    paddingTop: 7,
    paddingHorizontal: 2,
  },
  bookTitle: {
    color: IrbidbookColors.ink,
    fontSize: 11,
    fontWeight: '700',
  },
  bookMeta: {
    marginTop: 5,
    justifyContent: 'space-between',
  },
  couponCount: {
    color: IrbidbookColors.inkSoft,
    fontSize: 10,
  },
  bookPrice: {
    color: IrbidbookColors.ink,
    fontSize: 11,
    fontWeight: '700',
  },
  ownedBookBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 3,
    paddingHorizontal: 6,
    paddingVertical: 3,
    borderRadius: 10,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  ownedBookBadgeText: {
    color: IrbidbookColors.primaryPressed,
    fontSize: 9,
    fontWeight: '800',
  },

  emptyState: {
    marginHorizontal: 16,
    padding: 25,
    alignItems: 'center',
    borderRadius: 14,
    backgroundColor: IrbidbookColors.surface,
  },
  emptyText: {
    marginTop: 8,
    color: IrbidbookColors.inkSoft,
    fontSize: 12,
  },
  footer: {
    paddingHorizontal: 20,
    paddingVertical: 10,
    color: IrbidbookColors.inkSoft,
    fontSize: 9,
    textAlign: 'center',
  },
});
