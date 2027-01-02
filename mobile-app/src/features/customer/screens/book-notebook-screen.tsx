/* The animated notebook intentionally keeps imperative Animated/PanResponder refs
   and synchronizes them when a deep link changes. React Compiler cannot infer
   those native-driver lifecycles yet. */
/* eslint-disable react-hooks/refs, react-hooks/preserve-manual-memoization, react-hooks/set-state-in-effect */
import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import {
    useCallback,
    useEffect,
    useLayoutEffect,
    useMemo,
    useRef,
    useState,
    type ComponentProps,
} from 'react';
import { Animated, Easing, Image, Modal, PanResponder, Pressable, ScrollView, StyleSheet, View, useWindowDimensions } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';

import { BookCoverColors, IrbidbookButtonSizes, IrbidbookColors, NotebookColors } from '../../../constants/theme';
import { formatDate, formatDateTime } from '@/utils/date-format';
import { SoundToggle } from '../../../components/sound-toggle';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { useSound } from '../../../providers/sound-provider';
import { useAuth } from '../../../providers/auth-provider';
import {
  usePurchases,
  type CouponUse,
  type PurchasedVoucher,
} from '../../../providers/purchase-provider';

type IconName = ComponentProps<typeof Ionicons>['name'];
type ViewMode = 'book' | 'grid' | 'list';
type PageDirection = 'next' | 'previous';

const NOTEBOOK_OLIVE = IrbidbookColors.olive;
const NOTEBOOK_PAPER = IrbidbookColors.paper;
const NOTEBOOK_PAGE = IrbidbookColors.surface;


type Offer = {
  id: string;
  providerAr: string;
  providerEn: string;
  titleAr: string;
  titleEn: string;
  descriptionAr: string;
  descriptionEn: string;
  termsAr: string;
  termsEn: string;
  branchAr: string;
  branchEn: string;
  hoursAr: string;
  hoursEn: string;
  valueAr: string;
  valueEn: string;
  uses: number;
  icon: IconName;
};

type PreviewBook = {
  id: string;
  titleAr: string;
  titleEn: string;
  priceAr: string;
  priceEn: string;
  validityMonths: number;
  coverColor: string;
  offers: Offer[];
};

const previewBooks: PreviewBook[] = [
  {
    id: 'irbid-2026',
    titleAr: 'دفتر أوفرات إربد ٢٠٢٦',
    titleEn: 'Irbid Offers Book 2026',
    priceAr: '٥ د.أ',
    priceEn: 'JOD 5',
    validityMonths: 6,
    coverColor: BookCoverColors.irbid,
    offers: [
      {
        id: 'karam',
        providerAr: 'مطعم بيت الكرم',
        providerEn: 'Beit Al Karam Restaurant',
        titleAr: 'خصم ٢٠٪ على الفاتورة',
        titleEn: '20% off your bill',
        descriptionAr: 'خصم على كامل الفاتورة في الفرع الرئيسي.',
        descriptionEn: 'Discount on the full bill at the main branch.',
        termsAr: 'لا يُجمع مع عروض أخرى.',
        termsEn: 'Cannot be combined with other offers.',
        branchAr: 'الفرع الرئيسي — شارع الجامعة',
        branchEn: 'Main branch — University Street',
        hoursAr: 'يوميًا من ١٢ ظهرًا حتى منتصف الليل',
        hoursEn: 'Daily, 12 pm to midnight',
        valueAr: 'خصم ٢٠٪',
        valueEn: '20% off',
        uses: 1,
        icon: 'restaurant-outline',
      },
      {
        id: 'raseef',
        providerAr: 'مقهى رصيف',
        providerEn: 'Raseef Café',
        titleAr: 'قهوة مختصة وقطعة كيك',
        titleEn: 'Specialty coffee and cake',
        descriptionAr: 'قهوة مختارة مع قطعة كيك.',
        descriptionEn: 'A selected coffee with a slice of cake.',
        termsAr: 'متاح من الأحد إلى الخميس قبل الظهر.',
        termsEn: 'Available Sunday to Thursday before noon.',
        branchAr: 'فرع وسط البلد',
        branchEn: 'Downtown branch',
        hoursAr: 'من ٨ صباحًا حتى ١٢ ظهرًا',
        hoursEn: '8 am to 12 pm',
        valueAr: 'عرض خاص',
        valueEn: 'Special offer',
        uses: 1,
        icon: 'cafe-outline',
      },
      {
        id: 'sweets',
        providerAr: 'حلويات أبو حمد',
        providerEn: 'Abu Hamad Sweets',
        titleAr: 'خصم على الحلويات',
        titleEn: 'Discount on sweets',
        descriptionAr: 'عرض على تشكيلة الحلويات.',
        descriptionEn: 'An offer on assorted sweets.',
        termsAr: 'لا يشمل الطلبات الخاصة.',
        termsEn: 'Excludes custom orders.',
        branchAr: 'فرع شارع الحصن',
        branchEn: 'Al Hasan Street branch',
        hoursAr: 'يوميًا من ٩ صباحًا حتى ١١ مساءً',
        hoursEn: 'Daily, 9 am to 11 pm',
        valueAr: 'خصم ٢٠٪',
        valueEn: '20% off',
        uses: 1,
        icon: 'ice-cream-outline',
      },
    ],
  },
  {
    id: 'restaurants',
    titleAr: 'دفتر المطاعم',
    titleEn: 'Restaurants Book',
    priceAr: '٧ د.أ',
    priceEn: 'JOD 7',
    validityMonths: 6,
    coverColor: BookCoverColors.restaurants,
    offers: [
      {
        id: 'basha',
        providerAr: 'مطعم الباشا',
        providerEn: 'Al Basha Restaurant',
        titleAr: 'وجبة لشخصين بسعر واحد',
        titleEn: 'A meal for two at one price',
        descriptionAr: 'وجبة مختارة لشخصين بسعر مميز.',
        descriptionEn: 'A special price on a selected meal for two.',
        termsAr: 'متاح من الاثنين إلى الخميس.',
        termsEn: 'Available Monday to Thursday.',
        branchAr: 'فرع دوار القاضي',
        branchEn: 'Al Qadi Circle branch',
        hoursAr: 'من ١ ظهرًا حتى ٥ مساءً',
        hoursEn: '1 pm to 5 pm',
        valueAr: 'وجبة لشخصين',
        valueEn: 'Meal for two',
        uses: 1,
        icon: 'restaurant-outline',
      },
      {
        id: 'karam-meal',
        providerAr: 'مطعم بيت الكرم',
        providerEn: 'Beit Al Karam Restaurant',
        titleAr: 'مقبلات مجانية',
        titleEn: 'Free starters',
        descriptionAr: 'طبق مقبلات مع وجبتين رئيسيتين.',
        descriptionEn: 'A starter plate with two main courses.',
        termsAr: 'متاح يوميًا حسب شروط المتجر.',
        termsEn: 'Available daily, subject to store terms.',
        branchAr: 'الفرع الرئيسي',
        branchEn: 'Main branch',
        hoursAr: '١٢ ظهرًا — ١٢ منتصف الليل',
        hoursEn: '12 pm — midnight',
        valueAr: 'طبق مجاني',
        valueEn: 'Free plate',
        uses: 1,
        icon: 'fast-food-outline',
      },
      {
        id: 'raseef-breakfast',
        providerAr: 'مقهى رصيف',
        providerEn: 'Raseef Café',
        titleAr: 'عرض فطور ومشروب',
        titleEn: 'Breakfast and a drink',
        descriptionAr: 'فطور مع مشروب ساخن.',
        descriptionEn: 'Breakfast with a hot drink.',
        termsAr: 'حتى الساعة ١٢ ظهرًا.',
        termsEn: 'Available until 12 pm.',
        branchAr: 'فرع وسط البلد',
        branchEn: 'Downtown branch',
        hoursAr: 'من ٨ صباحًا حتى ١٢ ظهرًا',
        hoursEn: '8 am to 12 pm',
        valueAr: 'عرض فطور',
        valueEn: 'Breakfast offer',
        uses: 1,
        icon: 'cafe-outline',
      },
    ],
  },
  {
    id: 'winter',
    titleAr: 'دفتر الشتاء',
    titleEn: 'Winter Book',
    priceAr: '٤ د.أ',
    priceEn: 'JOD 4',
    validityMonths: 4,
    coverColor: BookCoverColors.winter,
    offers: [
      {
        id: 'winter-fashion',
        providerAr: 'أزياء النخبة',
        providerEn: 'Al Nokhba Fashion',
        titleAr: 'خصم على الملابس الشتوية',
        titleEn: 'Discount on winter clothing',
        descriptionAr: 'عرض على تشكيلة الموسم.',
        descriptionEn: 'An offer on the seasonal collection.',
        termsAr: 'لا يشمل القطع المخفضة.',
        termsEn: 'Excludes sale items.',
        branchAr: 'فرع شارع الهاشمي',
        branchEn: 'Al Hashimi Street branch',
        hoursAr: 'يوميًا من ١٠ صباحًا حتى ١٠ مساءً',
        hoursEn: 'Daily, 10 am to 10 pm',
        valueAr: 'خصم ٢٠٪',
        valueEn: '20% off',
        uses: 1,
        icon: 'shirt-outline',
      },
      {
        id: 'winter-coffee',
        providerAr: 'مقهى رصيف',
        providerEn: 'Raseef Café',
        titleAr: 'مشروبان بسعر واحد',
        titleEn: 'Two drinks for one',
        descriptionAr: 'اختر مشروبين من القائمة.',
        descriptionEn: 'Choose two drinks from the menu.',
        termsAr: 'مشروبان من الفئة نفسها.',
        termsEn: 'Both drinks must be from the same category.',
        branchAr: 'فرع وسط البلد',
        branchEn: 'Downtown branch',
        hoursAr: 'حسب ساعات عمل المقهى',
        hoursEn: 'During café opening hours',
        valueAr: 'مشروبان',
        valueEn: 'Two drinks',
        uses: 1,
        icon: 'cafe-outline',
      },
      {
        id: 'winter-wash',
        providerAr: 'غسيل سيارات الأمير',
        providerEn: 'Al Ameer Car Wash',
        titleAr: 'عرض على غسيل السيارة',
        titleEn: 'Car wash offer',
        descriptionAr: 'عرض على خدمة غسيل السيارات.',
        descriptionEn: 'An offer on a car-wash service.',
        termsAr: 'للسيارات الصغيرة فقط.',
        termsEn: 'For sedans only.',
        branchAr: 'فرع الحصن',
        branchEn: 'Al Husn branch',
        hoursAr: 'من ٨ صباحًا حتى ٨ مساءً',
        hoursEn: '8 am to 8 pm',
        valueAr: 'خصم ٥٠٪',
        valueEn: '50% off',
        uses: 1,
        icon: 'car-outline',
      },
    ],
  },
  {
    id: 'outings',
    titleAr: 'دفتر طلعات إربد',
    titleEn: 'Irbid Outings Book',
    priceAr: '٦ د.أ',
    priceEn: 'JOD 6',
    validityMonths: 6,
    coverColor: BookCoverColors.outings,
    offers: [
      {
        id: 'outing-dinner',
        providerAr: 'مطعم بيت الكرم',
        providerEn: 'Beit Al Karam Restaurant',
        titleAr: 'خصم على وجبة عائلية',
        titleEn: 'Discount on a family meal',
        descriptionAr: 'عرض على وجبة عائلية.',
        descriptionEn: 'An offer on a family meal.',
        termsAr: 'يلزم طلب وجبة رئيسية.',
        termsEn: 'A main course must be ordered.',
        branchAr: 'الفرع الرئيسي',
        branchEn: 'Main branch',
        hoursAr: 'يوميًا',
        hoursEn: 'Daily',
        valueAr: 'خصم ٢٥٪',
        valueEn: '25% off',
        uses: 1,
        icon: 'restaurant-outline',
      },
      {
        id: 'outing-coffee',
        providerAr: 'مقهى رصيف',
        providerEn: 'Raseef Café',
        titleAr: 'قهوة وحلوى',
        titleEn: 'Coffee and dessert',
        descriptionAr: 'قهوة مع قطعة حلوى بسعر خاص.',
        descriptionEn: 'Coffee with a dessert at a special price.',
        termsAr: 'متاح من الأحد إلى الخميس.',
        termsEn: 'Available Sunday to Thursday.',
        branchAr: 'فرع وسط البلد',
        branchEn: 'Downtown branch',
        hoursAr: 'حسب ساعات العمل',
        hoursEn: 'During opening hours',
        valueAr: 'عرض خاص',
        valueEn: 'Special offer',
        uses: 1,
        icon: 'cafe-outline',
      },
      {
        id: 'outing-club',
        providerAr: 'نادي إربد الرياضي',
        providerEn: 'Irbid Sports Club',
        titleAr: 'حصتان رياضيتان',
        titleEn: 'Two fitness sessions',
        descriptionAr: 'عرض لحصتين جماعيتين.',
        descriptionEn: 'An offer for two group sessions.',
        termsAr: 'يلزم الحجز المسبق.',
        termsEn: 'Advance booking required.',
        branchAr: 'المدينة الرياضية',
        branchEn: 'Sports City',
        hoursAr: 'حسب جدول النادي',
        hoursEn: 'According to the club schedule',
        valueAr: 'حصتان',
        valueEn: 'Two sessions',
        uses: 1,
        icon: 'fitness-outline',
      },
    ],
  },
  {
    id: 'lifestyle',
    titleAr: 'دفتر العناية والتسوق',
    titleEn: 'Care & Shopping Book',
    priceAr: '٥ د.أ',
    priceEn: 'JOD 5',
    validityMonths: 6,
    coverColor: BookCoverColors.lifestyle,
    offers: [
      {
        id: 'lifestyle-salon',
        providerAr: 'صالون لمسة',
        providerEn: 'Lamsa Salon',
        titleAr: 'عرض على خدمات التصفيف',
        titleEn: 'Styling service offer',
        descriptionAr: 'عروض على خدمات مختارة.',
        descriptionEn: 'Offers on selected services.',
        termsAr: 'بموعد مسبق.',
        termsEn: 'Appointment required.',
        branchAr: 'فرع النزهة',
        branchEn: 'Al Nozha branch',
        hoursAr: 'من ١٠ صباحًا حتى ٨ مساءً',
        hoursEn: '10 am to 8 pm',
        valueAr: 'خصم ٢٠٪',
        valueEn: '20% off',
        uses: 1,
        icon: 'cut-outline',
      },
      {
        id: 'lifestyle-books',
        providerAr: 'مكتبة العروبة',
        providerEn: 'Al Orouba Bookshop',
        titleAr: 'خصم على الكتب',
        titleEn: 'Discount on books',
        descriptionAr: 'عروض على الكتب العربية والإنجليزية.',
        descriptionEn: 'Offers on Arabic and English books.',
        termsAr: 'لا يشمل الأدوات المكتبية.',
        termsEn: 'Excludes stationery.',
        branchAr: 'فرع وسط البلد',
        branchEn: 'Downtown branch',
        hoursAr: 'من ٩ صباحًا حتى ٩ مساءً',
        hoursEn: '9 am to 9 pm',
        valueAr: 'خصم ١٥٪',
        valueEn: '15% off',
        uses: 1,
        icon: 'book-outline',
      },
      {
        id: 'lifestyle-car',
        providerAr: 'غسيل سيارات الأمير',
        providerEn: 'Al Ameer Car Wash',
        titleAr: 'عرض غسيل داخلي وخارجي',
        titleEn: 'Interior and exterior wash',
        descriptionAr: 'عرض على خدمة غسيل السيارة.',
        descriptionEn: 'An offer on a car-wash service.',
        termsAr: 'للسيارات الصغيرة فقط.',
        termsEn: 'For sedans only.',
        branchAr: 'فرع الحصن',
        branchEn: 'Al Husn branch',
        hoursAr: 'من ٨ صباحًا حتى ٨ مساءً',
        hoursEn: '8 am to 8 pm',
        valueAr: 'خصم ٢٥٪',
        valueEn: '25% off',
        uses: 1,
        icon: 'car-outline',
      },
    ],
  },
];

export function getNotebookOffer(bookId: string, voucherId: string) {
  return previewBooks
    .find((book) => book.id === bookId)
    ?.offers.find((offer) => offer.id === voucherId);
}

export function getNotebookBook(bookId: string) {
  return previewBooks.find((book) => book.id === bookId);
}

export default function BookNotebookScreen({
  mode = 'preview',
}: {
  mode?: 'preview' | 'owned';
}) {
  const { width: windowWidth } = useWindowDimensions();
  const { bookId, voucherId, purchaseId, tear } = useLocalSearchParams<{
    bookId?: string | string[];
    voucherId?: string | string[];
    purchaseId?: string | string[];
    tear?: string | string[];
  }>();
  const routeBookId = Array.isArray(bookId) ? bookId[0] : bookId;
  const routeVoucherId = Array.isArray(voucherId) ? voucherId[0] : voucherId;
  const routePurchaseId = Array.isArray(purchaseId) ? purchaseId[0] : purchaseId;
  const routeTearKey = Array.isArray(tear) ? tear[0] : tear;
  const { language, isRTL, t } = useLanguage();

  const [selectedBookId, setSelectedBookId] = useState(() =>
    routeBookId && previewBooks.some((item) => item.id === routeBookId)
      ? routeBookId
      : previewBooks[0].id,
  );
  const [flipState, setFlipState] = useState<{
    pageIndex: number;
    direction: PageDirection;
    settlingPageIndex: number | null;
  }>({ pageIndex: 0, direction: 'next', settlingPageIndex: null });
  const [viewMode, setViewMode] = useState<ViewMode>('book');
  const [detailsVisible, setDetailsVisible] = useState(false);
  const [expiryVisible, setExpiryVisible] = useState(false);
  const [pageWidth, setPageWidth] = useState(0);
  const [flipActive, setFlipActive] = useState(false);
  const { playPageFlip, playPageTear } = useSound();
  const { isAuthenticated, phone } = useAuth();
  const { purchases, tearVoucher } = usePurchases();

  const [flipProgress] = useState(() => new Animated.Value(0));
  const [couponTearProgress] = useState(() => new Animated.Value(0));
  const [tearingVoucherKey, setTearingVoucherKey] = useState<string | null>(null);
  const scheduledTearKeyRef = useRef<string | null>(null);
  const isFlippingRef = useRef(false);
  const flipDirectionRef = useRef<PageDirection>('next');
  const pendingFlipTargetRef = useRef<number | null>(null);
  const finalFlipSegmentRef = useRef<'waiting' | 'running' | null>(null);
  const {
    pageIndex,
    direction: flipDirection,
    settlingPageIndex,
  } = flipState;

  const completeFlip = useCallback(() => {
    pendingFlipTargetRef.current = null;
    finalFlipSegmentRef.current = null;
    isFlippingRef.current = false;
    flipProgress.setValue(0);
    setFlipActive(false);
    flipDirectionRef.current = 'next';
    setFlipState((current) => ({
      ...current,
      direction: 'next',
      settlingPageIndex: null,
    }));
  }, [flipProgress]);

  useEffect(() => {
    if (routeBookId && previewBooks.some((item) => item.id === routeBookId)) {
      setSelectedBookId(routeBookId);
    }
  }, [routeBookId]);

  const book = previewBooks.find((item) => item.id === selectedBookId);

  // Reset the page flip animation when the deep-linked book or voucher changes.
  useEffect(() => {
    const routePageIndex = routeVoucherId && routeBookId === selectedBookId
      ? previewBooks.find((item) => item.id === selectedBookId)?.offers.findIndex(
          (offer) => offer.id === routeVoucherId,
        ) ?? -1
      : -1;
    setFlipState({
      pageIndex: Math.max(0, routePageIndex),
      direction: 'next',
      settlingPageIndex: null,
    });
    setViewMode('book');
    isFlippingRef.current = false;
    pendingFlipTargetRef.current = null;
    finalFlipSegmentRef.current = null;
    flipDirectionRef.current = 'next';
    setFlipActive(false);
    flipProgress.stopAnimation();
    flipProgress.setValue(0);
  }, [routeBookId, routeVoucherId, selectedBookId, flipProgress]);

  useLayoutEffect(() => {
    if (
      pendingFlipTargetRef.current !== pageIndex ||
      settlingPageIndex !== pageIndex ||
      finalFlipSegmentRef.current !== 'waiting'
    ) {
      return;
    }

    finalFlipSegmentRef.current = 'running';
    Animated.timing(flipProgress, {
      toValue: 1,
      duration: 32,
      easing: Easing.linear,
      useNativeDriver: true,
    }).start(({ finished }) => {
      if (finished) completeFlip();
      else completeFlip();
    });
  }, [completeFlip, pageIndex, settlingPageIndex, flipProgress]);

  const currentOffer = book?.offers[pageIndex];
  const turningPageIndex =
    settlingPageIndex ?? pageIndex + (flipDirection === 'next' ? 0 : -1);
  const underPageIndex =
    settlingPageIndex ?? pageIndex + (flipDirection === 'next' ? 1 : 0);
  const turningOffer =
    book?.offers[turningPageIndex] ?? currentOffer ?? previewBooks[0].offers[0];
  const underOffer = book?.offers[underPageIndex] ?? currentOffer;
  const ownedPurchase = mode === 'owned'
    ? (routePurchaseId
        ? purchases.find((purchase) => purchase.id === routePurchaseId && purchase.bookId === selectedBookId && purchase.intent === 'buy')
        : purchases.find(
          (purchase) => purchase.bookId === selectedBookId && purchase.intent === 'buy',
        ))
    : undefined;
  const [renderedAt] = useState(() => Date.now());
  const purchaseExpired = ownedPurchase
    ? renderedAt >= new Date(ownedPurchase.expiresAt).getTime()
    : false;
  const availableCoupons = ownedPurchase?.vouchers.filter(
    (voucher) => !voucher.tornAt && !purchaseExpired,
  ).length ?? 0;
  const currentVoucher = ownedPurchase?.vouchers.find(
    (voucher) => voucher.voucherId === currentOffer?.id,
  );

  const tearTargetVoucher = ownedPurchase?.vouchers.find(
    (voucher) => voucher.key === routeTearKey,
  );
  const tearTargetPageIndex = book?.offers.findIndex(
    (offer) => offer.id === tearTargetVoucher?.voucherId,
  ) ?? -1;

  useEffect(() => {
    if (
      mode !== 'owned' ||
      !routeTearKey ||
      !ownedPurchase ||
      !tearTargetVoucher ||
      tearTargetVoucher.tornAt ||
      (tearTargetVoucher.usesLeft > 0 && !purchaseExpired) ||
      tearTargetPageIndex < 0 ||
      pageIndex !== tearTargetPageIndex ||
      viewMode !== 'book' ||
      scheduledTearKeyRef.current === routeTearKey
    ) {
      return;
    }

    scheduledTearKeyRef.current = routeTearKey;
    const timer = setTimeout(() => {
      setTearingVoucherKey(routeTearKey);
      couponTearProgress.setValue(0);
      playPageTear();
      Animated.timing(couponTearProgress, {
        toValue: 1,
        duration: 850,
        easing: Easing.bezier(0.4, 0.05, 0.7, 0.4),
        useNativeDriver: true,
      }).start(({ finished }) => {
        if (!finished) return;
        tearVoucher(ownedPurchase.id, routeTearKey);
        setTearingVoucherKey(null);
      });
    }, 650);

    return () => clearTimeout(timer);
  }, [
    couponTearProgress,
    mode,
    ownedPurchase,
    pageIndex,
    playPageTear,
    purchaseExpired,
    routeTearKey,
    tearTargetPageIndex,
    tearTargetVoucher,
    tearVoucher,
    viewMode,
  ]);

  const confirmUseCoupon = () => {
    if (!ownedPurchase || !currentVoucher || !currentOffer) return;
    router.push({
      pathname: '/voucher/[purchaseId]/[key]',
      params: { purchaseId: ownedPurchase.id, key: currentVoucher.key },
    });
  };

  const renderCouponPage = (
    offer: Offer | undefined,
    voucher: PurchasedVoucher | undefined,
    number: number,
  ) => {
    if (!offer) return null;
    if (ownedPurchase && (voucher?.tornAt || purchaseExpired)) {
      return (
        <TornCouponPage
          offer={offer}
          language={language}
          isRTL={isRTL}
          pageNumber={number}
          total={ownedPurchase.vouchers.length}
          expired={purchaseExpired}
          lastUse={voucher?.history[voucher.history.length - 1]}
        />
      );
    }
    return (
      <CouponPage
        offer={offer}
        language={language}
        isRTL={isRTL}
        pageNumber={number}
        total={ownedPurchase?.vouchers.length ?? book?.offers.length ?? 0}
        validityMonths={book?.validityMonths ?? 0}
        isWide={windowWidth >= 380}
        t={t}
        owned={Boolean(ownedPurchase)}
        usesLeft={voucher?.usesLeft ?? offer.uses}
        tearing={voucher?.key === tearingVoucherKey}
        tearProgress={couponTearProgress}
      />
    );
  };

  const pageProgressForDx = useCallback(
    (dx: number) => {
      if (!book || pageWidth <= 0) return 0;

      const requestedProgress = dx / (pageWidth * 0.9);
      const minimum = pageIndex > 0 ? -1 : 0;
      const maximum = pageIndex < book.offers.length - 1 ? 1 : 0;
      return Math.max(minimum, Math.min(maximum, requestedProgress));
    },
    [book, pageIndex, pageWidth],
  );

  const commitFlip = useCallback(
    (targetIndex: number, playSound = true) => {
      if (
        !book ||
        targetIndex === pageIndex ||
        targetIndex < 0 ||
        targetIndex >= book.offers.length
      ) {
        return false;
      }

      setFlipState((current) => ({ ...current, pageIndex: targetIndex }));
      if (playSound) playPageFlip();
      return true;
    },
    [book, pageIndex, playPageFlip],
  );

  const turnPage = useCallback(
    (direction: PageDirection, duration = 420, playSound = true) => {
      if (!book || isFlippingRef.current) return;

      const nextIndex = pageIndex + (direction === 'next' ? 1 : -1);
      if (nextIndex < 0 || nextIndex >= book.offers.length) return;

      isFlippingRef.current = true;
      finalFlipSegmentRef.current = null;
      flipDirectionRef.current = direction;
      setFlipState((current) => ({ ...current, direction }));
      setFlipActive(true);
      if (playSound) playPageFlip();

      Animated.timing(flipProgress, {
        toValue: 0.96,
        duration: Math.max(0, duration - 32),
        easing: Easing.bezier(0.25, 0.9, 0.3, 1),
        useNativeDriver: true,
      }).start(({ finished }) => {
        if (!finished) {
          completeFlip();
          return;
        }

        pendingFlipTargetRef.current = nextIndex;
        finalFlipSegmentRef.current = 'waiting';
        setFlipState({
          pageIndex: nextIndex,
          direction,
          settlingPageIndex: nextIndex,
        });
      });
    },
    [book, completeFlip, flipProgress, pageIndex, playPageFlip],
  );

  const selectPage = (index: number) => commitFlip(index);

  const pagePanResponder = useMemo(
    () => {
      const shouldStartSwipe = (_: unknown, gesture: { dx: number; dy: number }) => {
          if (
            viewMode !== 'book' ||
            !book ||
            pageWidth <= 0 ||
            isFlippingRef.current
          ) {
            return false;
          }

          const progress = pageProgressForDx(gesture.dx);
          return (
            progress !== 0 &&
            Math.abs(gesture.dx) > 10 &&
            Math.abs(gesture.dx) > Math.abs(gesture.dy)
          );
      };

      return PanResponder.create({
        onMoveShouldSetPanResponder: shouldStartSwipe,
        onMoveShouldSetPanResponderCapture: shouldStartSwipe,
        onPanResponderTerminationRequest: () => false,
        onPanResponderGrant: () => {
          flipProgress.stopAnimation();
          flipProgress.setValue(0);
        },
        onPanResponderMove: (_, gesture) => {
          const progress = pageProgressForDx(gesture.dx);
          if (progress !== 0) {
            setFlipActive(true);
            const direction = progress > 0 ? 'next' : 'previous';
            if (flipDirectionRef.current !== direction) {
              flipDirectionRef.current = direction;
              setFlipState((current) => ({ ...current, direction }));
            }
          }
          flipProgress.setValue(Math.abs(progress));
        },
        onPanResponderRelease: (_, gesture) => {
          const progress = pageProgressForDx(gesture.dx);
          if (progress > 0.3) {
            playPageFlip();
            turnPage('next', 380, false);
          } else if (progress < -0.3) {
            playPageFlip();
            turnPage('previous', 380, false);
          } else {
            Animated.timing(flipProgress, {
              toValue: 0,
              duration: 320,
              easing: Easing.bezier(0.25, 0.9, 0.3, 1),
              useNativeDriver: true,
            }).start(({ finished }) => {
              if (finished) {
                flipDirectionRef.current = 'next';
                setFlipState((current) => ({ ...current, direction: 'next' }));
                setFlipActive(false);
              }
            });
          }
        },
        onPanResponderTerminate: () => {
          Animated.timing(flipProgress, {
            toValue: 0,
            duration: 320,
            easing: Easing.bezier(0.25, 0.9, 0.3, 1),
            useNativeDriver: true,
          }).start(({ finished }) => {
            if (finished) {
              flipDirectionRef.current = 'next';
              setFlipState((current) => ({ ...current, direction: 'next' }));
              setFlipActive(false);
            }
          });
        },
      });
    },
    [book, flipProgress, pageProgressForDx, pageWidth, playPageFlip, turnPage, viewMode],
  );

  const pageRotation = flipProgress.interpolate({
    inputRange: [0, 1],
    outputRange:
      flipDirection === 'next' ? ['0deg', '180deg'] : ['180deg', '0deg'],
  });
  const turningFaceOpacity = flipProgress.interpolate({
    inputRange:
      flipDirection === 'next' ? [0, 0.499, 0.5, 1] : [0, 0.48, 0.55, 1],
    outputRange:
      flipDirection === 'next' ? [1, 1, 0, 0] : [0, 0, 1, 1],
  });
  const foldShadowOpacity = flipProgress.interpolate({
    inputRange: [0, 1],
    outputRange:
      flipDirection === 'next' ? [0.25, 0.75] : [0.75, 0.25],
  });

  const goBack = () => router.replace('/tabs');

  if (!book || (mode === 'owned' && !ownedPurchase)) {
    return (
      <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
        <View style={styles.notFound}>
          <Text style={styles.notFoundTitle}>{t('preview.bookNotFound')}</Text>
          <Pressable onPress={goBack} style={styles.backToBrowseButton}>
            <Text style={styles.backToBrowseText}>
              {t('preview.backToBrowse')}
            </Text>
          </Pressable>
        </View>
      </SafeAreaView>
    );
  }

  const bookTitle = language === 'ar' ? book.titleAr : book.titleEn;
  const couponVouchers = JSON.stringify(
    book.offers.map((offer) => ({ voucherId: offer.id, usesTotal: offer.uses })),
  );

  return (
    <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
      <View style={[styles.screen, { direction: isRTL ? 'rtl' : 'ltr' }]}>
        <View
          style={[
            styles.header,
            { flexDirection: 'row' },
          ]}
        >
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={t('preview.backToBrowse')}
            onPress={goBack}
            style={styles.headerButton}
          >
            <Ionicons
              name={isRTL ? 'chevron-forward' : 'chevron-back'}
              size={22}
              color={NOTEBOOK_PAPER}
            />
          </Pressable>

          <View style={styles.headerTitleBlock}>
            <Text style={styles.headerSubtitle}>
              {ownedPurchase
                ? language === 'ar'
                  ? 'دفتر الكوبونات'
                  : 'Coupon book'
                : t('preview.title')}
            </Text>
            <Text numberOfLines={1} style={styles.headerTitle}>
              {bookTitle}
            </Text>
          </View>

          <SoundToggle variant="paper" />
        </View>

        <View
          style={[
            styles.bookStatusRow,
            { flexDirection: 'row' },
          ]}
        >
          <Text style={styles.statusText}>
            {ownedPurchase
              ? language === 'ar'
                ? 'متبقي'
                : 'Remaining'
              : t('preview.fullBook')}{' '}
            <Text style={styles.statusStrong}>
              {ownedPurchase
                ? `${availableCoupons} / ${ownedPurchase.vouchers.length}`
                : `${book.offers.length} ${t('preview.coupons')}`}
            </Text>
          </Text>

          <View style={styles.flipHint}>
            <Ionicons name="cut-outline" size={12} color={NotebookColors.alpha.white48} />
            <Text style={styles.statusText}>{t('preview.flipHint')}</Text>
          </View>
        </View>

        {!ownedPurchase && <View style={styles.bookSwitcher}>
          <View
            style={[
              styles.switcherHeading,
              { flexDirection: 'row' },
            ]}
          >
            <Text style={styles.switcherTitle}>{t('preview.allBooks')}</Text>
            <Text style={styles.switcherHint}>
              {previewBooks.length} {t('preview.booksLabel')} · {t('preview.tapToSwitch')}
            </Text>
          </View>

          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            contentContainerStyle={[
              styles.bookChoices,
              {
                direction: isRTL ? 'rtl' : 'ltr',
                flexDirection: 'row',
              },
            ]}
          >
            {previewBooks.map((item) => {
              const selected = item.id === book.id;

              return (
                <Pressable
                  key={item.id}
                  accessibilityRole="button"
                  onPress={() => setSelectedBookId(item.id)}
                  style={[
                    styles.bookChoice,
                    selected && styles.bookChoiceSelected,
                  ]}
                >
                  <View
                    style={[
                      styles.miniBook,
                      { backgroundColor: item.coverColor },
                    ]}
                  >
                    <View style={styles.miniBookSpine} />
                    <Ionicons
                      name="book-outline"
                      size={17}
                      color={NotebookColors.alpha.white92}
                    />
                  </View>
                  {selected && <View style={styles.selectedMark} />}
                </Pressable>
              );
            })}
          </ScrollView>
        </View>}

        <View
          style={[
            styles.viewModeRow,
            {
              direction: isRTL ? 'rtl' : 'ltr',
              flexDirection: 'row',
              justifyContent: ownedPurchase ? 'flex-end' : 'space-between',
            },
          ]}
        >
          {!ownedPurchase && (
            <Text style={styles.viewModeLabel}>{t('preview.viewModes')}</Text>
          )}

          <View style={styles.viewModeButtons}>
            {[
              { icon: 'book-outline' as const, label: t('preview.bookView'), mode: 'book' as const },
              { icon: 'grid-outline' as const, label: t('common.gridView'), mode: 'grid' as const },
              { icon: 'list-outline' as const, label: t('common.listView'), mode: 'list' as const },
            ].map((item) => (
              <ViewButton
                key={item.mode}
                icon={item.icon}
                label={item.label}
                selected={viewMode === item.mode}
                onPress={() => setViewMode(item.mode)}
              />
            ))}
          </View>
        </View>

        <View style={styles.contentArea}>
          {viewMode === 'book' && currentOffer ? (
            <View style={styles.bookStage}>
              <View
                {...pagePanResponder.panHandlers}
                style={[
                  styles.pageStack,
                  { aspectRatio: windowWidth >= 380 ? 1.6 : 1.4 },
                ]}
                onLayout={({ nativeEvent }) =>
                  setPageWidth(nativeEvent.layout.width)
                }
              >
                <View pointerEvents="none" style={styles.bookShadow} />
                <View pointerEvents="none" style={styles.bookBack} />
                <View pointerEvents="none" style={styles.bookPagesEdge}>
                  {Array.from({ length: 6 }).map((_, index) => (
                    <View key={index} style={styles.bookPagesLine} />
                  ))}
                </View>
                {underOffer && (
                  <View
                    pointerEvents="none"
                    style={[styles.paperPage, styles.pageUnder]}
                  >
                    {renderCouponPage(
                      underOffer,
                      ownedPurchase?.vouchers.find(
                        (voucher) => voucher.voucherId === underOffer.id,
                      ),
                      underPageIndex + 1,
                    )}
                  </View>
                )}

                <Animated.View
                  style={[
                    styles.pageTurning,
                    {
                      zIndex: flipActive ? 7 : 4,
                      elevation: flipActive ? 13 : 0,
                      transform: [
                        { perspective: 1800 },
                        { rotateY: pageRotation },
                      ],
                    },
                  ]}
                >
                  <View
                    pointerEvents="none"
                    style={[
                      styles.turningPageOffset,
                      { opacity: settlingPageIndex === null ? 1 : 0 },
                    ]}
                  />
                  <Animated.View
                    style={[
                      styles.paperPage,
                      styles.turningPageFace,
                      {
                        opacity:
                          settlingPageIndex === null ? turningFaceOpacity : 0,
                      },
                    ]}
                  >
                    {renderCouponPage(
                      turningOffer,
                      ownedPurchase?.vouchers.find(
                        (voucher) => voucher.voucherId === turningOffer.id,
                      ),
                      turningPageIndex + 1,
                    )}
                  </Animated.View>
                  <Animated.View
                    pointerEvents="none"
                    style={[
                      styles.foldShadow,
                      { opacity: flipActive ? foldShadowOpacity : 0 },
                    ]}
                  >
                    <Image
                      source={require('../../../assets/images/page-flip-shadow.png')}
                      resizeMode="stretch"
                      style={styles.foldShadowImage}
                    />
                  </Animated.View>
                </Animated.View>
                <View
                  pointerEvents="none"
                  style={[styles.bookSpine, { backgroundColor: IrbidbookColors.primary }]}
                >
                  <View style={styles.bookSpineLine} />
                </View>
              </View>

              {ownedPurchase ? (
                currentVoucher &&
                currentVoucher.usesLeft > 0 &&
                !currentVoucher.tornAt &&
                !purchaseExpired && (
                  <View
                    style={[
                      styles.ownedCouponActions,
                      { flexDirection: 'row' },
                    ]}
                  >
                    <Pressable
                      accessibilityRole="button"
                      onPress={confirmUseCoupon}
                      style={styles.ownedPrimaryAction}
                    >
                      <Ionicons name="qr-code-outline" size={16} color={NOTEBOOK_PAPER} />
                      <Text style={styles.ownedPrimaryActionText}>
                        {language === 'ar' ? 'استخدم الكوبون' : 'Use coupon'}
                      </Text>
                    </Pressable>
                    <Pressable
                      accessibilityRole="button"
                      accessibilityLabel={language === 'ar' ? 'الشروط والتفاصيل' : 'Terms and details'}
                      onPress={() => setDetailsVisible(true)}
                      style={styles.ownedDetailsAction}
                    >
                      <Ionicons name="information-circle-outline" size={16} color={NOTEBOOK_PAPER} />
                      <Text style={styles.ownedDetailsActionText}>
                        {language === 'ar'
                          ? currentVoucher.usesLeft < currentVoucher.usesTotal
                            ? `باقي ${currentVoucher.usesLeft}`
                            : 'الشروط'
                          : currentVoucher.usesLeft < currentVoucher.usesTotal
                            ? `${currentVoucher.usesLeft} left`
                            : 'Terms'}
                      </Text>
                    </Pressable>
                  </View>
                )
              ) : (
                <Pressable
                  onPress={() => setDetailsVisible(true)}
                  style={styles.detailsButton}
                >
                  <Ionicons
                    name="information-circle-outline"
                    size={17}
                    color={NOTEBOOK_PAPER}
                  />
                  <Text style={styles.detailsButtonText}>
                    {t('preview.offerDetails')}
                  </Text>
                </Pressable>
              )}
            </View>
          ) : (
            <ScrollView
              style={styles.offersScroll}
              contentContainerStyle={[
                styles.offersContainer,
                viewMode === 'grid' && styles.offersGrid,
              ]}
              showsVerticalScrollIndicator={false}
            >
              {book.offers.map((offer, index) => (
                <Pressable
                  key={offer.id}
                  onPress={() => {
                    commitFlip(index);
                    setViewMode('book');
                  }}
                  style={[
                    styles.offerCard,
                    viewMode === 'grid' && styles.offerGridCard,
                    { flexDirection: 'row' },
                  ]}
                >
                  <View style={styles.offerCardIcon}>
                    <Ionicons
                      name={offer.icon}
                      size={22}
                      color={NOTEBOOK_OLIVE}
                    />
                  </View>

                  <View style={styles.offerCardCopy}>
                    <Text style={styles.offerProvider}>
                      {language === 'ar' ? offer.providerAr : offer.providerEn}
                    </Text>
                    <Text
                      numberOfLines={2}
                      style={[
                        styles.offerCardTitle,
                        { textAlign: isRTL ? 'right' : 'left' },
                      ]}
                    >
                      {language === 'ar' ? offer.titleAr : offer.titleEn}
                    </Text>
                    <Text style={styles.offerCardValue}>
                      {language === 'ar' ? offer.valueAr : offer.valueEn}
                    </Text>
                  </View>

                  <Ionicons
                    name={isRTL ? 'chevron-back' : 'chevron-forward'}
                    size={18}
                    color={IrbidbookColors.inkSoft}
                  />
                </Pressable>
              ))}
            </ScrollView>
          )}
        </View>

        {viewMode === 'book' && (
          <View
            style={[
              styles.pager,
              {
                direction: 'ltr',
                flexDirection: isRTL ? 'row-reverse' : 'row',
              },
            ]}
          >
            <Pressable
              accessibilityLabel={t('preview.previousPage')}
              disabled={pageIndex === 0}
              onPress={() => turnPage('previous')}
              style={[styles.pagerButton, pageIndex === 0 && styles.disabled]}
            >
              <Ionicons
                name="chevron-forward"
                size={22}
                color={NOTEBOOK_PAPER}
              />
            </Pressable>

            <View style={styles.pageDots}>
              {book.offers.map((offer, index) => (
                <Pressable
                  key={offer.id}
                  accessibilityRole="button"
                  onPress={() => selectPage(index)}
                  style={[
                    styles.pageDot,
                    index === pageIndex && styles.pageDotSelected,
                  ]}
                />
              ))}
            </View>

            <Pressable
              accessibilityLabel={t('preview.nextPage')}
              disabled={pageIndex === book.offers.length - 1}
              onPress={() => turnPage('next')}
              style={[
                styles.pagerButton,
                pageIndex === book.offers.length - 1 && styles.disabled,
              ]}
            >
              <Ionicons
                name="chevron-back"
                size={22}
                color={NOTEBOOK_PAPER}
              />
            </Pressable>
          </View>
        )}

        {ownedPurchase ? (
          viewMode === 'book' ? (
            <View
            style={[
              styles.ownedBookBar,
              { direction: isRTL ? 'rtl' : 'ltr', flexDirection: 'row' },
            ]}
          >
            <Pressable
              accessibilityRole="button"
              disabled={!currentVoucher || currentVoucher.usesLeft <= 0 || !!currentVoucher.tornAt || purchaseExpired}
              onPress={confirmUseCoupon}
              style={[
                styles.demoActionButton,
                (!currentVoucher || currentVoucher.usesLeft <= 0 || !!currentVoucher.tornAt || purchaseExpired) && styles.disabled,
              ]}
            >
              <Text style={styles.demoActionText}>{language === 'ar' ? 'استخدام' : 'Use'}</Text>
            </Pressable>
            <Pressable
              accessibilityRole="button"
              onPress={() => setExpiryVisible(true)}
              style={styles.demoActionButton}
            >
              <Text style={styles.demoActionText}>
                {language === 'ar' ? 'انتهاء الصلاحية' : 'Expiry'}
              </Text>
            </Pressable>
            <Pressable
              accessibilityRole="button"
              onPress={() => setDetailsVisible(true)}
              style={[styles.demoActionButton, viewMode === 'book' && styles.demoActionSelected]}
            >
              <Text style={styles.demoActionText}>
                {language === 'ar' ? 'الكوبون و QR' : 'Coupon & QR'}
              </Text>
            </Pressable>
            </View>
          ) : null
        ) : (
          <View
            style={[
              styles.purchaseBar,
              { flexDirection: 'row' },
            ]}
          >
          <View style={styles.priceBlock}>
            <Text style={styles.priceLabel}>
              {language === 'ar' ? 'السعر' : 'Price'}
            </Text>
            <Text style={styles.priceValue}>
              {language === 'ar' ? book.priceAr : book.priceEn}
            </Text>
          </View>

          <Pressable
            accessibilityLabel={t('preview.giftBook')}
            onPress={() =>
              router.push({
                pathname: isAuthenticated ? '/checkout' : '/login',
                params: {
                  intent: 'gift',
                  bookId: selectedBookId,
                  couponVouchers,
                  ...(isAuthenticated ? {} : { returnTo: 'checkout' }),
                  bookTitleAr: book.titleAr,
                  bookTitleEn: book.titleEn,
                  price: book.priceEn.replace(/[^\d.]/g, ''),
                  ...(isAuthenticated ? { buyer: phone } : {}),
                },
              })
            }
            style={styles.giftButton}
          >
            <Ionicons
              name="gift-outline"
              size={20}
              color={NOTEBOOK_PAPER}
            />
          </Pressable>

          <Pressable
            onPress={() =>
              router.push({
                pathname: isAuthenticated ? '/checkout' : '/login',
                params: {
                  intent: 'buy',
                  bookId: selectedBookId,
                  couponVouchers,
                  ...(isAuthenticated ? {} : { returnTo: 'checkout' }),
                  bookTitleAr: book.titleAr,
                  bookTitleEn: book.titleEn,
                  price: book.priceEn.replace(/[^\d.]/g, ''),
                  ...(isAuthenticated ? { buyer: phone } : {}),
                },
              })
            }
            style={styles.buyButton}
          >
            <Ionicons
              name="book-outline"
              size={17}
              color={NOTEBOOK_OLIVE}
            />
            <Text style={styles.buyButtonText}>
              {t('preview.buyBook')}
            </Text>
          </Pressable>
          </View>
        )}
      </View>

      <Modal
        visible={detailsVisible}
        transparent
        animationType="slide"
        onRequestClose={() => setDetailsVisible(false)}
      >
        <Pressable
          style={styles.modalBackdrop}
          onPress={() => setDetailsVisible(false)}
        >
          <Pressable style={styles.detailsSheet} onPress={() => {}}>
            <View style={styles.sheetHandle} />

            {currentOffer && (
              <ScrollView
                showsVerticalScrollIndicator={false}
                contentContainerStyle={styles.detailsContent}
              >
                <View
                  style={[
                    styles.detailsTitleRow,
                    { flexDirection: 'row' },
                  ]}
                >
                  <View style={styles.detailsIcon}>
                    <Ionicons
                      name={currentOffer.icon}
                      size={23}
                      color={NOTEBOOK_OLIVE}
                    />
                  </View>

                  <View style={styles.detailsTitleCopy}>
                    <Text style={styles.detailsProvider}>
                      {language === 'ar'
                        ? currentOffer.providerAr
                        : currentOffer.providerEn}
                    </Text>
                    <Text
                      style={[
                        styles.detailsTitle,
                        { textAlign: isRTL ? 'right' : 'left' },
                      ]}
                    >
                      {language === 'ar'
                        ? currentOffer.titleAr
                        : currentOffer.titleEn}
                    </Text>
                  </View>

                  <Pressable
                    onPress={() => setDetailsVisible(false)}
                    style={styles.closeButton}
                  >
                    <Ionicons
                      name="close"
                      size={19}
                      color={IrbidbookColors.ink}
                    />
                  </Pressable>
                </View>

                <DetailRow
                  label={t('preview.offer')}
                  value={
                    language === 'ar'
                      ? currentOffer.descriptionAr
                      : currentOffer.descriptionEn
                  }
                  isRTL={isRTL}
                />
                <DetailRow
                  label={t('preview.terms')}
                  value={
                    language === 'ar'
                      ? currentOffer.termsAr
                      : currentOffer.termsEn
                  }
                  isRTL={isRTL}
                />
                <DetailRow
                  label={t('preview.branch')}
                  value={
                    language === 'ar'
                      ? currentOffer.branchAr
                      : currentOffer.branchEn
                  }
                  isRTL={isRTL}
                />
                <DetailRow
                  label={t('preview.hours')}
                  value={
                    language === 'ar'
                      ? currentOffer.hoursAr
                      : currentOffer.hoursEn
                  }
                  isRTL={isRTL}
                />

                {ownedPurchase ? (
                  <View style={styles.historyBlock}>
                    <Text style={styles.historyTitle}>
                      {language === 'ar' ? 'سجل الاستخدام' : 'Use history'}
                    </Text>
                    {currentVoucher?.history.length ? (
                      [...currentVoucher.history].reverse().map((use) => (
                        <Text key={use.at} style={styles.historyLine}>
                          {formatDateTime(use.at, language)}{' · '}{language === 'ar' ? use.branch.ar : use.branch.en}
                        </Text>
                      ))
                    ) : (
                      <Text style={styles.historyEmpty}>
                        {language === 'ar'
                          ? 'ما استخدمته بعد — أول استخدام بيظهر هون.'
                          : 'Not used yet — your first use will appear here.'}
                      </Text>
                    )}
                    <Text style={styles.qrNotice}>
                      {language === 'ar'
                        ? 'افتح الكوبون لعرض رمز QR ورمز الاستخدام اليدوي.'
                        : 'Open the coupon to view its QR and manual redemption code.'}
                    </Text>
                  </View>
                ) : (
                  <View style={styles.previewNotice}>
                    <Ionicons
                      name="eye-outline"
                      size={16}
                      color={NOTEBOOK_OLIVE}
                    />
                    <Text style={styles.previewNoticeText}>
                      {t('preview.previewOnly')}
                    </Text>
                  </View>
                )}
              </ScrollView>
            )}
          </Pressable>
        </Pressable>
      </Modal>
      <Modal
        visible={expiryVisible}
        transparent
        animationType="fade"
        statusBarTranslucent
        onRequestClose={() => setExpiryVisible(false)}
      >
        <View style={styles.expiryBackdrop}>
          <Pressable
            accessibilityLabel={language === 'ar' ? 'إغلاق التنبيه' : 'Close expiration notice'}
            onPress={() => setExpiryVisible(false)}
            style={StyleSheet.absoluteFill}
          />
          <View style={styles.expiryDialog}>
            <View style={styles.expiryIcon}>
              <Ionicons name="calendar-outline" size={24} color={NOTEBOOK_OLIVE} />
            </View>
            <Text style={styles.expiryTitle}>
              {language === 'ar' ? 'تاريخ انتهاء الصلاحية' : 'Book expiration date'}
            </Text>
            <Text style={styles.expiryDateText}>
              {ownedPurchase ? formatDate(ownedPurchase.expiresAt, language) : '—'}
            </Text>
            <Pressable
              accessibilityRole="button"
              onPress={() => setExpiryVisible(false)}
              style={styles.expiryDoneButton}
            >
              <Text style={styles.expiryDoneText}>{language === 'ar' ? 'حسنًا' : 'Done'}</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </SafeAreaView>
  );
}

function CouponPage({
  offer,
  language,
  isRTL,
  pageNumber,
  total,
  validityMonths,
  isWide,
  t,
  owned = false,
  usesLeft,
  tearing = false,
  tearProgress,
}: {
  offer: Offer;
  language: 'ar' | 'en';
  isRTL: boolean;
  pageNumber: number;
  total: number;
  validityMonths: number;
  isWide: boolean;
  t: (key: any) => string;
  owned?: boolean;
  usesLeft: number;
  tearing?: boolean;
  tearProgress: Animated.Value;
}) {
  const { width: windowWidth } = useWindowDimensions();
  const tearStyle = {
    opacity: tearProgress.interpolate({ inputRange: [0, 0.35, 1], outputRange: [1, 1, 0] }),
    transform: [
      { translateX: tearProgress.interpolate({ inputRange: [0, 0.35, 1], outputRange: [0, -((windowWidth - 32) * 0.18), -((windowWidth - 32) * 0.58)] }) },
      { translateY: tearProgress.interpolate({ inputRange: [0, 0.35, 1], outputRange: [0, 4, 132] }) },
      { rotate: tearProgress.interpolate({ inputRange: [0, 0.35, 1], outputRange: ['0deg', '-4deg', '-24deg'] }) },
    ],
  };
  return (
    <View style={styles.couponFaceContent}>
      <Text style={styles.pageNumber}>
        {pageNumber} / {total}
      </Text>
      <Text style={styles.couponCategoryPill}>{t('preview.coupon')}</Text>

      <Animated.View
        style={[
          styles.couponPaper,
          { aspectRatio: isWide ? 1.9 : 1.55 },
          tearing && tearStyle,
        ]}
      >
        <View style={styles.couponBorder} />

      <View
        style={[
          styles.providerRow,
          { flexDirection: 'row' },
        ]}
      >
        <View style={styles.providerLogoPlaceholder}>
          <Ionicons
            name={offer.icon}
            size={20}
            color={NOTEBOOK_OLIVE}
          />
        </View>
        <View style={styles.providerCopy}>
          <Text
            numberOfLines={1}
            style={[
              styles.providerName,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {language === 'ar' ? offer.providerAr : offer.providerEn}
          </Text>
          <Text
            numberOfLines={1}
            style={[
              styles.providerBranch,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {language === 'ar' ? offer.branchAr : offer.branchEn}
          </Text>
        </View>
      </View>

      <View
        style={[
          styles.offerMain,
          { flexDirection: 'row' },
        ]}
      >
        <View style={styles.offerText}>
          <Text style={styles.couponEyebrow}>{t('preview.offer')}</Text>
          <Text
            numberOfLines={2}
            style={[
              styles.couponTitle,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {language === 'ar' ? offer.titleAr : offer.titleEn}
          </Text>
          <Text
            numberOfLines={2}
            style={[
              styles.couponDescription,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {language === 'ar'
              ? offer.descriptionAr
              : offer.descriptionEn}
          </Text>
        </View>

        <View style={styles.offerImagePlaceholder}>
          <Ionicons
            name={offer.icon}
            size={29}
            color={NotebookColors.alpha.olive68}
          />
        </View>
      </View>

      <View style={styles.dashedDivider} />

      <View
        style={[
          styles.couponBottom,
          { flexDirection: 'row' },
        ]}
      >
        <View style={styles.couponMetric}>
          <Text style={styles.metricLabel}>
            {t('preview.discountValue')}
          </Text>
          <Text style={styles.metricValue}>
            {language === 'ar' ? offer.valueAr : offer.valueEn}
          </Text>
        </View>

        <View style={styles.couponMetric}>
          <Text style={styles.metricLabel}>
            {owned
              ? language === 'ar'
                ? 'المتبقي'
                : 'Uses left'
              : t('preview.uses')}
          </Text>
          <Text style={styles.metricValue}>
            {owned ? `${usesLeft} / ${offer.uses}` : `${offer.uses} ×`}
          </Text>
        </View>

        <View style={styles.couponMetric}>
          <Text style={styles.metricLabel}>{t('preview.validity')}</Text>
          <Text style={styles.metricSmall}>
            {validityMonths} {t('preview.fromPurchase')}
          </Text>
        </View>
      </View>
      {owned && usesLeft === 0 && (
        <View pointerEvents="none" style={styles.usedCouponStamp}>
          <Text style={styles.usedCouponStampText}>
            {language === 'ar' ? 'تم الاستخدام' : 'USED'}
          </Text>
        </View>
      )}
      </Animated.View>
    </View>
  );
}

function formatCouponUseDate(value: string, language: 'ar' | 'en') {
  return formatDateTime(value, language);
}

function TornCouponPage({
  offer,
  language,
  isRTL,
  pageNumber,
  total,
  expired,
  lastUse,
}: {
  offer: Offer;
  language: 'ar' | 'en';
  isRTL: boolean;
  pageNumber: number;
  total: number;
  expired: boolean;
  lastUse?: CouponUse;
}) {
  return (
    <View style={styles.tornCouponPage}>
      <Text style={styles.tornPageNumber}>
        {pageNumber} / {total}
      </Text>
      <View style={styles.tornCouponBody}>
        <View style={styles.couponStubArea}>
          <View style={styles.couponStub}>
            <Ionicons
              name="cut-outline"
              size={20}
              color={NotebookColors.alpha.clay45}
            />
            <Text style={styles.couponStubTitle}>
              {expired
                ? language === 'ar'
                  ? 'انتهت صلاحية الكوبون'
                  : 'Coupon expired'
                : language === 'ar'
                  ? 'قصاصة الكوبون بقيت بالدفتر'
                  : 'Coupon stub remains'}
            </Text>
            <Text style={styles.couponStubDescription}>
              {language === 'ar'
                ? 'بتضلّ القصاصة لتتذكّر العروض اللي استخدمتها.'
                : 'The stub stays as a reminder of the offer you used.'}
            </Text>
            {lastUse && (
              <Text style={styles.couponLastUse}>
                {language === 'ar' ? 'آخر استخدام' : 'Last use'}: {' '}
                {formatCouponUseDate(lastUse.at, language)}{' · '}
                {language === 'ar' ? lastUse.branch.ar : lastUse.branch.en}
              </Text>
            )}
          </View>
        </View>
        <View
          style={[
            styles.tornCouponTicket,
            { direction: isRTL ? 'rtl' : 'ltr' },
          ]}
        >
          <View style={styles.tornTicketLogo}>
            <Ionicons
              name={offer.icon}
              size={16}
              color={NOTEBOOK_OLIVE}
            />
          </View>
          <Text
            numberOfLines={2}
            style={[
              styles.tornTicketProvider,
              { textAlign: isRTL ? 'right' : 'left' },
            ]}
          >
            {language === 'ar' ? offer.providerAr : offer.providerEn}
          </Text>
          <View style={styles.tornTicketOfferBlock}>
            <Text
              numberOfLines={3}
              style={[
                styles.tornTicketOffer,
                { textAlign: isRTL ? 'right' : 'left' },
              ]}
            >
              {language === 'ar' ? offer.titleAr : offer.titleEn}
            </Text>
          </View>
          <View style={styles.tornEdge}>
            {Array.from({ length: 18 }).map((_, index) => (
              <View key={index} style={styles.tornEdgeTooth} />
            ))}
          </View>
          <Text style={styles.tornTicketStamp}>
            {expired
              ? language === 'ar'
                ? 'منتهي'
                : 'EXPIRED'
              : language === 'ar'
                ? 'ممزوع'
                : 'TORN'}
          </Text>
        </View>
      </View>
    </View>
  );
}

function ViewButton({
  icon,
  label,
  selected,
  onPress,
}: {
  icon: IconName;
  label: string;
  selected: boolean;
  onPress: () => void;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      onPress={onPress}
      style={[styles.viewButton, selected && styles.viewButtonSelected]}
    >
      <Ionicons
        name={icon}
        size={17}
        color={
          selected
            ? IrbidbookColors.ink
            : NotebookColors.alpha.white58
        }
      />
    </Pressable>
  );
}

function DetailRow({
  label,
  value,
  isRTL,
}: {
  label: string;
  value: string;
  isRTL: boolean;
}) {
  return (
    <View style={styles.detailRow}>
      <Text
        style={[
          styles.detailLabel,
          { textAlign: isRTL ? 'right' : 'left' },
        ]}
      >
        {label}
      </Text>
      <Text
        style={[
          styles.detailValue,
          { textAlign: isRTL ? 'right' : 'left' },
        ]}
      >
        {value}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: NotebookColors.binding.deepOlive,
  },
  screen: {
    flex: 1,
    backgroundColor: NotebookColors.binding.deepOlive,
  },
  header: {
    minHeight: 54,
    alignItems: 'center',
    paddingHorizontal: 13,
    gap: 10,
  },
  headerButton: {
    width: IrbidbookButtonSizes.icon,
    height: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 20,
    backgroundColor: NotebookColors.alpha.paper10,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.paper15,
  },
  headerTitleBlock: {
    flex: 1,
    alignItems: 'center',
  },
  headerSubtitle: {
    color: NotebookColors.alpha.paper60,
    fontSize: 10,
  },
  headerTitle: {
    maxWidth: '100%',
    color: NOTEBOOK_PAPER,
    fontSize: 14,
    fontWeight: '800',
  },
  bookStatusRow: {
    minHeight: 29,
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingHorizontal: 19,
  },
  statusText: {
    color: NotebookColors.alpha.paper55,
    fontSize: 9,
  },
  statusStrong: {
    color: NOTEBOOK_PAPER,
    fontWeight: '800',
  },
  flipHint: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  bookSwitcher: {
    marginHorizontal: 12,
    marginTop: 8,
    marginBottom: 8,
    paddingHorizontal: 9,
    paddingTop: 7,
    paddingBottom: 8,
    borderRadius: 12,
    backgroundColor: NotebookColors.alpha.darkOlive75,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.white08,
  },
  switcherHeading: {
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 7,
  },
  switcherTitle: {
    color: NotebookColors.alpha.white86,
    fontSize: 9,
    fontWeight: '700',
  },
  switcherHint: {
    color: NotebookColors.alpha.white43,
    fontSize: 8,
  },
  bookChoices: {
    flexGrow: 1,
    alignItems: 'center',
    justifyContent: 'flex-start',
    gap: 7,
    paddingHorizontal: 2,
  },
  bookChoice: {
    width: 52,
    height: 62,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 9,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.white09,
    backgroundColor: NotebookColors.alpha.white03,
  },
  bookChoiceSelected: {
    borderColor: NotebookColors.alpha.gold65,
    backgroundColor: NotebookColors.alpha.paper10,
  },
  miniBook: {
    width: 36,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
    borderRadius: 4,
  },
  miniBookSpine: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    width: 5,
    backgroundColor: NotebookColors.alpha.black22,
  },
  selectedMark: {
    position: 'absolute',
    bottom: 2,
    width: 12,
    height: 3,
    borderRadius: 2,
    backgroundColor: NotebookColors.paper.edge,
  },
  viewModeRow: {
    minHeight: 40,
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 15,
    paddingTop: 3,
  },
  viewModeLabel: {
    color: NotebookColors.alpha.paper60,
    fontSize: 10,
  },
  viewModeButtons: {
    flexDirection: 'row',
    padding: 3,
    gap: 2,
    borderRadius: 9,
    backgroundColor: NotebookColors.alpha.paper10,
  },
  viewButton: {
    width: IrbidbookButtonSizes.compact,
    height: IrbidbookButtonSizes.compact,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 7,
  },
  viewButtonSelected: {
    backgroundColor: NOTEBOOK_PAPER,
  },
  contentArea: {
    flex: 1,
    minHeight: 150,
    alignItems: 'center',
    justifyContent: 'center',
  },
  bookStage: {
    width: '100%',
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    paddingHorizontal: 20,
  },
  pageStack: {
    width: '92%',
    maxWidth: 360,
    aspectRatio: 1.4,
    maxHeight: 220,
    position: 'relative',
  },
  bookShadow: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    transform: [{ translateX: -3 }, { translateY: 5 }],
    borderRadius: 8,
    backgroundColor: NotebookColors.binding.shadowOlive,
    shadowColor: NotebookColors.accents.blackShadow,
    shadowOpacity: 0.42,
    shadowRadius: 16,
    shadowOffset: { width: 0, height: 12 },
  },
  bookBack: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    zIndex: 1,
    borderRadius: 8,
    backgroundColor: NotebookColors.paper.layer,
    shadowColor: NotebookColors.accents.blackShadow,
    shadowOpacity: 0.22,
    shadowRadius: 14,
    shadowOffset: { width: 0, height: 8 },
  },
  bookPagesEdge: {
    position: 'absolute',
    top: 6,
    bottom: 6,
    left: -7,
    zIndex: 2,
    width: 12,
    overflow: 'hidden',
    flexDirection: 'row',
    borderRadius: 6,
    backgroundColor: NotebookColors.paper.cream,
    shadowColor: NotebookColors.accents.blackShadow,
    shadowOpacity: 0.13,
    shadowRadius: 5,
    shadowOffset: { width: -2, height: 0 },
  },
  bookPagesLine: {
    width: 2,
    borderRightWidth: 1,
    borderRightColor: NotebookColors.paper.fold,
    backgroundColor: NotebookColors.paper.cream,
  },
  paperPage: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    borderTopLeftRadius: 6,
    borderTopRightRadius: 16,
    borderBottomRightRadius: 16,
    borderBottomLeftRadius: 6,
    backgroundColor: NOTEBOOK_PAGE,
    elevation: 8,
    shadowColor: NotebookColors.accents.blackShadow,
    shadowOpacity: 0.27,
    shadowRadius: 14,
    shadowOffset: { width: 0, height: 8 },
  },
  pageUnder: {
    zIndex: 3,
    elevation: 3,
    shadowOpacity: 0.12,
  },
  pageTurning: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    zIndex: 4,
    transformOrigin: 'right center',
  },
  turningPageFace: {
    backfaceVisibility: 'hidden',
  },
  turningPageOffset: {
    ...StyleSheet.absoluteFill,
    transform: [{ translateX: 6 }],
    borderTopLeftRadius: 8,
    borderTopRightRadius: 18,
    borderBottomRightRadius: 18,
    borderBottomLeftRadius: 8,
    backgroundColor: NotebookColors.alpha.darkOlive25,
  },
  foldShadow: {
    position: 'absolute',
    top: 0,
    bottom: 0,
    left: 0,
    right: 0,
    zIndex: 3,
    overflow: 'hidden',
  },
  foldShadowImage: {
    ...StyleSheet.absoluteFill,
    borderTopLeftRadius: 6,
    borderTopRightRadius: 16,
    borderBottomRightRadius: 16,
    borderBottomLeftRadius: 6,
  },
  bookSpine: {
    position: 'absolute',
    top: 0,
    bottom: 0,
    right: -8,
    width: 13,
    zIndex: 6,
    elevation: 12,
    borderTopRightRadius: 7,
    borderBottomRightRadius: 7,
    borderRightWidth: 1,
    borderRightColor: NotebookColors.alpha.edge38,
    shadowColor: NotebookColors.accents.blackShadow,
    shadowOpacity: 0.24,
    shadowRadius: 7,
    shadowOffset: { width: 2, height: 2 },
  },
  bookSpineLine: {
    position: 'absolute',
    top: 7,
    right: 3,
    bottom: 7,
    width: 1,
    backgroundColor: NotebookColors.alpha.fold34,
  },
  couponPaper: {
    width: '96%',
    maxWidth: 350,
    maxHeight: 220,
    alignSelf: 'center',
    overflow: 'hidden',
    padding: 10,
    borderRadius: 5,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.sepia48,
    backgroundColor: NotebookColors.paper.parchment,
  },
  couponBorder: {
    position: 'absolute',
    top: 5,
    right: 5,
    bottom: 5,
    left: 5,
    borderRadius: 3,
    borderWidth: 1,
    borderStyle: 'dashed',
    borderColor: NotebookColors.alpha.sepia22,
  },
  couponFaceContent: {
    flex: 1,
    width: '100%',
    alignItems: 'center',
    justifyContent: 'center',
  },
  pageNumber: {
    position: 'absolute',
    top: 1,
    left: 2,
    color: NotebookColors.alpha.warmInk42,
    fontSize: 8,
  },
  couponCategoryPill: {
    position: 'absolute',
    top: 1,
    zIndex: 4,
    overflow: 'hidden',
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.ink15,
    backgroundColor: NotebookColors.alpha.paper95,
    color: NOTEBOOK_OLIVE,
    fontSize: 8,
    fontWeight: '700',
  },
  providerRow: {
    alignItems: 'center',
    gap: 7,
    marginTop: 5,
  },
  providerLogoPlaceholder: {
    width: 29,
    height: 29,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 7,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.warmInk08,
    backgroundColor: IrbidbookColors.surface,
  },
  providerCopy: {
    flex: 1,
  },
  providerName: {
    color: IrbidbookColors.ink,
    fontSize: 10,
    fontWeight: '800',
  },
  providerBranch: {
    marginTop: 1,
    color: IrbidbookColors.inkSoft,
    fontSize: 7,
  },
  offerMain: {
    flex: 1,
    alignItems: 'center',
    gap: 9,
    paddingHorizontal: 2,
  },
  offerText: {
    flex: 1,
    alignItems: 'center',
  },
  couponEyebrow: {
    color: IrbidbookColors.clay,
    fontSize: 8,
    fontWeight: '700',
  },
  couponTitle: {
    marginTop: 2,
    color: IrbidbookColors.ink,
    fontSize: 13,
    fontWeight: '900',
  },
  couponDescription: {
    marginTop: 3,
    color: IrbidbookColors.inkSoft,
    fontSize: 8,
    lineHeight: 12,
  },
  offerImagePlaceholder: {
    width: 56,
    height: 49,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 6,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.sepia20,
    backgroundColor: NotebookColors.alpha.white46,
  },
  dashedDivider: {
    height: 1,
    borderTopWidth: 1,
    borderStyle: 'dashed',
    borderColor: NotebookColors.alpha.warmInk22,
  },
  couponBottom: {
    minHeight: IrbidbookButtonSizes.compact,
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingTop: 5,
    gap: 5,
  },
  couponMetric: {
    flex: 1,
    alignItems: 'center',
  },
  metricLabel: {
    color: NotebookColors.alpha.warmInk50,
    fontSize: 7,
  },
  metricValue: {
    marginTop: 2,
    color: NOTEBOOK_OLIVE,
    fontSize: 9,
    fontWeight: '900',
  },
  metricSmall: {
    marginTop: 2,
    color: IrbidbookColors.ink,
    fontSize: 7,
    textAlign: 'center',
  },
  usedCouponStamp: {
    position: 'absolute',
    top: '38%',
    left: 18,
    right: 18,
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 5,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.teal48,
    backgroundColor: NotebookColors.alpha.cream82,
    transform: [{ rotate: '-4deg' }],
  },
  usedCouponStampText: {
    color: IrbidbookColors.deepTeal,
    fontSize: 17,
    fontWeight: '800',
  },
  tornCouponPage: {
    flex: 1,
    width: '100%',
    overflow: 'hidden',
    backgroundColor: NotebookColors.paper.pale,
  },
  tornPageNumber: {
    position: 'absolute',
    top: 5,
    left: 7,
    zIndex: 2,
    color: NotebookColors.alpha.warmInk42,
    fontSize: 7,
  },
  tornCouponBody: {
    flex: 1,
    direction: 'ltr',
    flexDirection: 'row',
    paddingHorizontal: 8,
    paddingTop: 8,
    paddingBottom: 8,
  },
  couponStubArea: {
    flex: 1,
    minWidth: 0,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 8,
  },
  couponStub: {
    width: '100%',
    maxWidth: 190,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 16,
    paddingVertical: 20,
    borderRadius: 16,
    borderWidth: 1,
    borderStyle: 'dashed',
    borderColor: NotebookColors.alpha.ink10,
    backgroundColor: NotebookColors.alpha.white25,
  },
  couponStubTitle: {
    marginTop: 8,
    color: NotebookColors.alpha.ink55,
    fontSize: 14,
    lineHeight: 21,
    fontWeight: '700',
    textAlign: 'center',
  },
  couponStubDescription: {
    marginTop: 4,
    color: NotebookColors.alpha.ink40,
    fontSize: 9,
    lineHeight: 15,
    textAlign: 'center',
  },
  couponLastUse: {
    marginTop: 12,
    paddingHorizontal: 8,
    paddingVertical: 6,
    borderRadius: 8,
    backgroundColor: NotebookColors.alpha.ink05,
    color: NotebookColors.alpha.ink50,
    fontSize: 8,
    lineHeight: 13,
    textAlign: 'center',
  },
  tornCouponTicket: {
    width: '28%',
    minWidth: 76,
    maxWidth: 104,
    alignItems: 'center',
    gap: 8,
    paddingHorizontal: 6,
    paddingVertical: 12,
    backgroundColor: NotebookColors.paper.tan,
    borderLeftWidth: 1,
    borderStyle: 'dashed',
    borderColor: NotebookColors.alpha.sepia36,
  },
  tornTicketLogo: {
    width: 32,
    height: 32,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 18,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.parchment60,
    backgroundColor: NotebookColors.paper.warm,
  },
  tornTicketProvider: {
    width: '100%',
    lineHeight: 13,
    color: NotebookColors.alpha.ink72,
    fontSize: 8,
    fontWeight: '800',
  },
  tornTicketOfferBlock: {
    width: '100%',
    borderTopWidth: 1,
    borderStyle: 'dashed',
    borderColor: NotebookColors.alpha.sepia36,
    paddingTop: 8,
  },
  tornTicketOffer: {
    width: '100%',
    color: NotebookColors.alpha.ink55,
    fontSize: 8,
    lineHeight: 13,
  },
  tornTicketStamp: {
    marginTop: 'auto',
    paddingHorizontal: 6,
    paddingVertical: 2,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.clay55,
    borderRadius: 3,
    color: IrbidbookColors.clay,
    fontSize: 8,
    lineHeight: 12,
    fontWeight: '700',
    letterSpacing: 0.32,
    opacity: 0.85,
    transform: [{ rotate: '-2deg' }],
  },
  tornEdge: {
    position: 'absolute',
    top: 0,
    bottom: 0,
    left: -7,
    justifyContent: 'space-between',
  },
  tornEdgeTooth: {
    width: 6,
    height: 6,
    backgroundColor: NotebookColors.paper.tan,
    transform: [{ rotate: '45deg' }],
  },
  detailsButton: {
    minHeight: IrbidbookButtonSizes.standard,
    minWidth: 190,
    marginTop: 13,
    paddingHorizontal: 13,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 6,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.white15,
    backgroundColor: NotebookColors.alpha.white10,
  },
  ownedCouponActions: {
    width: '84%',
    maxWidth: 280,
    alignItems: 'stretch',
    gap: 8,
    paddingBottom: 4,
  },
  ownedPrimaryAction: {
    flex: 1,
    minHeight: IrbidbookButtonSizes.standard,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 7,
    paddingHorizontal: 8,
    borderRadius: 12,
    backgroundColor: NOTEBOOK_OLIVE,
  },
  ownedPrimaryActionText: {
    color: NOTEBOOK_PAPER,
    fontSize: 11,
    fontWeight: '800',
    textAlign: 'center',
  },
  ownedDetailsAction: {
    minHeight: IrbidbookButtonSizes.standard,
    minWidth: 70,
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 2,
    paddingHorizontal: 8,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.white15,
    backgroundColor: NotebookColors.alpha.white10,
  },
  ownedDetailsActionText: {
    color: NotebookColors.alpha.white82,
    fontSize: 8,
    fontWeight: '700',
  },
  detailsButtonText: {
    color: NOTEBOOK_PAPER,
    fontSize: 10,
    fontWeight: '700',
  },
  offersScroll: {
    width: '100%',
    flex: 1,
  },
  offersContainer: {
    paddingHorizontal: 12,
    paddingVertical: 8,
    gap: 8,
  },
  offersGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    justifyContent: 'space-between',
  },
  offerCard: {
    minHeight: 70,
    width: '100%',
    alignItems: 'center',
    padding: 9,
    gap: 9,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.warmInk08,
    backgroundColor: IrbidbookColors.surface,
  },
  offerGridCard: {
    width: '48.5%',
    minHeight: 116,
    alignItems: 'flex-start',
  },
  offerCardIcon: {
    width: 38,
    height: 38,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 10,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  offerCardCopy: {
    flex: 1,
  },
  offerProvider: {
    color: IrbidbookColors.inkSoft,
    fontSize: 8,
  },
  offerCardTitle: {
    marginTop: 2,
    color: IrbidbookColors.ink,
    fontSize: 11,
    fontWeight: '800',
  },
  offerCardValue: {
    marginTop: 4,
    color: NOTEBOOK_OLIVE,
    fontSize: 9,
    fontWeight: '800',
  },
  pager: {
    minHeight: 43,
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 20,
  },
  pagerButton: {
    width: IrbidbookButtonSizes.icon,
    height: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 18,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.paper15,
    backgroundColor: NotebookColors.alpha.paper10,
  },
  disabled: {
    opacity: 0.32,
  },
  pageDots: {
    maxWidth: '65%',
    flexDirection: 'row',
    flexWrap: 'wrap',
    justifyContent: 'center',
    alignItems: 'center',
    gap: 5,
  },
  pageDot: {
    width: 6,
    height: 6,
    borderRadius: 4,
    backgroundColor: NotebookColors.alpha.paper30,
  },
  pageDotSelected: {
    width: 16,
    backgroundColor: NOTEBOOK_PAPER,
  },
  purchaseBar: {
    minHeight: 57,
    alignItems: 'center',
    paddingHorizontal: 12,
    paddingTop: 6,
    gap: 8,
    borderTopWidth: 1,
    borderTopColor: NotebookColors.alpha.white12,
    backgroundColor: NotebookColors.binding.deepOlive,
  },
  ownedBookBar: {
    minHeight: 40,
    flexWrap: 'wrap',
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 12,
    paddingTop: 2,
    paddingBottom: 8,
    gap: 6,
  },
  demoActionsLabel: {
    color: NotebookColors.alpha.paper40,
    fontSize: 9,
  },
  demoActionButton: {
    minHeight: IrbidbookButtonSizes.compact,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 10,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.paper15,
    backgroundColor: NotebookColors.alpha.paper10,
  },
  demoActionSelected: {
    borderColor: NotebookColors.alpha.paper20,
    backgroundColor: NotebookColors.alpha.paper15,
  },
  demoActionText: {
    color: NotebookColors.alpha.paper80,
    fontSize: 9,
    fontWeight: '600',
  },
  historyBlock: {
    marginTop: 14,
    padding: 12,
    borderRadius: 12,
    backgroundColor: NotebookColors.alpha.teal08,
  },
  historyTitle: {
    color: IrbidbookColors.ink,
    fontSize: 11,
    fontWeight: '800',
  },
  historyLine: {
    marginTop: 6,
    color: IrbidbookColors.inkSoft,
    fontSize: 10,
  },
  historyEmpty: {
    marginTop: 5,
    color: NotebookColors.alpha.ink48,
    fontSize: 10,
  },
  qrNotice: {
    marginTop: 8,
    color: NOTEBOOK_OLIVE,
    fontSize: 9,
  },
  priceBlock: {
    minWidth: 54,
  },
  priceLabel: {
    color: NotebookColors.alpha.paper55,
    fontSize: 8,
  },
  priceValue: {
    marginTop: 2,
    color: NOTEBOOK_PAPER,
    fontSize: 13,
    fontWeight: '900',
  },
  giftButton: {
    width: IrbidbookButtonSizes.icon,
    height: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 11,
    borderWidth: 1,
    borderColor: NotebookColors.alpha.paper20,
    backgroundColor: NotebookColors.alpha.paper15,
  },
  buyButton: {
    flex: 1,
    minHeight: IrbidbookButtonSizes.standard,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 7,
    borderRadius: 11,
    backgroundColor: NOTEBOOK_PAPER,
  },
  buyButtonText: {
    color: NOTEBOOK_OLIVE,
    fontSize: 11,
    fontWeight: '900',
  },
  modalBackdrop: {
    flex: 1,
    justifyContent: 'flex-end',
    backgroundColor: NotebookColors.alpha.warmOlive52,
  },
  expiryBackdrop: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
    backgroundColor: IrbidbookColors.overlay,
  },
  expiryDialog: {
    width: '100%',
    maxWidth: 340,
    alignItems: 'center',
    padding: 22,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderSoft,
    borderRadius: 22,
    backgroundColor: IrbidbookColors.surface,
  },
  expiryIcon: {
    width: 54,
    height: 54,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 18,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  expiryTitle: {
    marginTop: 14,
    color: IrbidbookColors.ink,
    fontSize: 16,
    fontWeight: '800',
    textAlign: 'center',
  },
  expiryDateText: {
    marginTop: 8,
    paddingHorizontal: 14,
    paddingVertical: 9,
    overflow: 'hidden',
    borderRadius: 12,
    backgroundColor: IrbidbookColors.paper,
    color: NOTEBOOK_OLIVE,
    fontSize: 14,
    fontWeight: '800',
    textAlign: 'center',
  },
  expiryDoneButton: {
    minHeight: IrbidbookButtonSizes.standard,
    alignSelf: 'stretch',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 18,
    borderRadius: 14,
    backgroundColor: IrbidbookColors.primaryPressed,
  },
  expiryDoneText: {
    color: IrbidbookColors.white,
    fontSize: 12,
    fontWeight: '800',
  },
  detailsSheet: {
    maxHeight: '78%',
    paddingHorizontal: 18,
    paddingTop: 10,
    paddingBottom: 24,
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    backgroundColor: IrbidbookColors.surface,
  },
  sheetHandle: {
    width: 38,
    height: 4,
    alignSelf: 'center',
    marginBottom: 15,
    borderRadius: 3,
    backgroundColor: NotebookColors.alpha.ink20,
  },
  detailsContent: {
    paddingBottom: 12,
  },
  detailsTitleRow: {
    alignItems: 'center',
    gap: 10,
    marginBottom: 14,
  },
  detailsIcon: {
    width: 40,
    height: 40,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 12,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  detailsTitleCopy: {
    flex: 1,
  },
  detailsProvider: {
    color: IrbidbookColors.inkSoft,
    fontSize: 10,
  },
  detailsTitle: {
    marginTop: 3,
    color: IrbidbookColors.ink,
    fontSize: 15,
    fontWeight: '900',
  },
  closeButton: {
    width: 31,
    height: 31,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 16,
    backgroundColor: IrbidbookColors.paper,
  },
  detailRow: {
    paddingVertical: 10,
    borderTopWidth: 1,
    borderTopColor: IrbidbookColors.border,
  },
  detailLabel: {
    color: NOTEBOOK_OLIVE,
    fontSize: 10,
    fontWeight: '800',
  },
  detailValue: {
    marginTop: 4,
    color: IrbidbookColors.ink,
    fontSize: 12,
    lineHeight: 19,
  },
  previewNotice: {
    marginTop: 10,
    padding: 11,
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 7,
    borderRadius: 11,
    backgroundColor: IrbidbookColors.primarySoft,
  },
  previewNoticeText: {
    flex: 1,
    color: IrbidbookColors.ink,
    fontSize: 10,
    lineHeight: 16,
  },
  notFound: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
    backgroundColor: IrbidbookColors.paper,
  },
  notFoundTitle: {
    color: IrbidbookColors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  backToBrowseButton: {
    minHeight: IrbidbookButtonSizes.standard,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 15,
    paddingHorizontal: 16,
    paddingVertical: 6,
    borderRadius: 12,
    backgroundColor: IrbidbookColors.primary,
  },
  backToBrowseText: {
    color: IrbidbookColors.ink,
    fontSize: 12,
    fontWeight: '800',
  },
});
