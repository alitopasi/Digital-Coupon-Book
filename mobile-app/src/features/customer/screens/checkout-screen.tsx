import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useFocusEffect, useLocalSearchParams } from 'expo-router';
import * as Device from 'expo-device';
import { useCallback, useState } from 'react';
import { Keyboard, Platform, Pressable, ScrollView, StyleSheet, View, TextInput, type TextInputProps } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { AppFont } from '@/constants/app-fonts';
import { SafeAreaView } from 'react-native-safe-area-context';

import { IrbidbookButtonSizes, IrbidbookColors } from '../../../constants/theme';
import { useLanguage, type TranslationKey } from '../../../i18n/LanguageProvider';
import { useAuth } from '@/providers/auth-provider';
import { getNotebookBook } from './book-notebook-screen';
import {
  usePurchases,
  type VoucherDefinition,
} from '../../../providers/purchase-provider';
import { normalizePersonName, normalizePromoCode } from '@/utils/input-format';

type PaymentMethod = 'card' | 'apple-pay';
type CardDraft = {
  holder: string;
  number: string;
  expiry: string;
  cvv: string;
};

const EMPTY_CARD: CardDraft = { holder: '', number: '', expiry: '', cvv: '' };
const BASE_PRICE = 4;
type PromoCode = {
  code: string;
  discountType: 'percentage' | 'fixed';
  discountValue: number;
  validFrom?: string;
  validUntil?: string;
  totalUsageLimit?: number;
  totalUses?: number;
  perCustomerLimit: number;
  bookIds?: string[];
};

// Frontend preview data. Admin-managed limits and dates will come from the API.
const PROMO_CODES: PromoCode[] = [
  { code: 'IRBID10', discountType: 'percentage', discountValue: 10, perCustomerLimit: 1 },
];
const BOOK_VALIDITY_MONTHS: Record<string, number> = {
  'irbid-2026': 6,
  restaurants: 6,
  winter: 4,
  outings: 6,
  lifestyle: 6,
};

function parseVoucherDefinitions(value?: string): VoucherDefinition[] {
  if (!value) return [];
  try {
    const parsed: unknown = JSON.parse(value);
    if (!Array.isArray(parsed)) return [];
    return parsed.filter(
      (item): item is VoucherDefinition =>
        typeof item?.voucherId === 'string' &&
        typeof item?.usesTotal === 'number' &&
        Number.isInteger(item.usesTotal) &&
        item.usesTotal > 0,
    );
  } catch {
    return [];
  }
}

function normalizeJordanPhone(value: string) {
  let digits = value.replace(/[٠-٩]/g, (d) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(d)))
    .replace(/[۰-۹]/g, (d) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(d)))
    .replace(/[^\d+]/g, '');
  if (digits.startsWith('+962')) digits = digits.slice(4);
  else if (digits.startsWith('962')) digits = digits.slice(3);
  digits = digits.replace(/\D/g, '');
  if (!/^(?:07[789]\d{7}|7[789]\d{7})$/.test(digits)) return undefined;
  return `+962${digits.startsWith('0') ? digits.slice(1) : digits}`;
}

function normalizeDigits(value: string) {
  return value
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)))
    .replace(/\D/g, '');
}

export default function CheckoutScreen() {
  const { language, isRTL, t } = useLanguage();
  const { addPurchase, purchases } = usePurchases();
  const params = useLocalSearchParams<{
    bookId?: string | string[];
    bookTitle?: string | string[];
    bookTitleAr?: string | string[];
    bookTitleEn?: string | string[];
    intent?: string | string[];
    price?: string | string[];
    buyer?: string | string[];
    couponVouchers?: string | string[];
  }>();
  const bookId = Array.isArray(params.bookId) ? params.bookId[0] : params.bookId;
  const catalogBook = getNotebookBook(bookId ?? '');
  const { isAuthenticated, name: accountName, phone: accountPhone } = useAuth();
  const legacyBookTitle = Array.isArray(params.bookTitle)
    ? params.bookTitle[0]
    : params.bookTitle;
  const bookTitleAr = Array.isArray(params.bookTitleAr)
    ? params.bookTitleAr[0]
    : params.bookTitleAr;
  const bookTitleEn = Array.isArray(params.bookTitleEn)
    ? params.bookTitleEn[0]
    : params.bookTitleEn;
  const bookTitle = language === 'ar'
    ? catalogBook?.titleAr || bookTitleAr || legacyBookTitle
    : catalogBook?.titleEn || bookTitleEn || legacyBookTitle;
  const intent = Array.isArray(params.intent) ? params.intent[0] : params.intent;
  const buyer = Array.isArray(params.buyer) ? params.buyer[0] : params.buyer;
  const rawCouponVouchers = Array.isArray(params.couponVouchers)
    ? params.couponVouchers[0]
    : params.couponVouchers;
  const couponVouchers = catalogBook
    ? catalogBook.offers.map((offer) => ({ voucherId: offer.id, usesTotal: offer.uses }))
    : parseVoucherDefinitions(rawCouponVouchers);
  const isGift = intent === 'gift';
  const rawPrice = Array.isArray(params.price) ? params.price[0] : params.price;
  const parsedPrice = Number(rawPrice);
  const basePrice = Number.isFinite(parsedPrice) && parsedPrice > 0
    ? parsedPrice
    : BASE_PRICE;
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('card');
  const [discountCode, setDiscountCode] = useState('');
  const [discountApplied, setDiscountApplied] = useState(false);
  const [appliedCode, setAppliedCode] = useState('');
  const [discountAmount, setDiscountAmount] = useState(0);
  const [discountError, setDiscountError] = useState(false);
  const [promoError, setPromoError] = useState('');
  const [cardDraft, setCardDraft] = useState<CardDraft>(EMPTY_CARD);
  const [cardError, setCardError] = useState<TranslationKey | ''>('');
  const [recipientPhone, setRecipientPhone] = useState('');
  const [giftMessage, setGiftMessage] = useState('');
  const [recipientError, setRecipientError] = useState(false);
  const validityMonths = BOOK_VALIDITY_MONTHS[bookId ?? ''] ?? 6;

  // Expo can identify a physical iOS device, but does not expose Wallet readiness here.
  const applePayAvailable =
    Platform.OS === 'ios' && (Device.osName === 'iOS' || Device.osName === 'iPadOS') && Device.isDevice;

  useFocusEffect(
    useCallback(
      () => () => {
        setCardDraft(EMPTY_CARD);
        setCardError('');
      },
      [],
    ),
  );
  const total = discountApplied ? Math.max(0.001, basePrice - discountAmount) : basePrice;
  const formattedPrice = (amount: number) => {
    const value = Number.isInteger(amount) ? String(amount) : amount.toFixed(2);
    return language === 'ar'
      ? `${value} ${t('checkout.currency')}`
      : `${t('checkout.currency')} ${value}`;
  };

  const validateCard = () => {
    const digits = cardDraft.number.replace(/\D/g, '');
    const [monthText, yearText] = cardDraft.expiry.split('/');
    const month = Number(monthText);
    const year = Number(yearText);
    const now = new Date();
    const currentYear = now.getFullYear() % 100;
    const isExpiryValid =
      /^\d{2}\/\d{2}$/.test(cardDraft.expiry) &&
      month >= 1 &&
      month <= 12 &&
      (year > currentYear || (year === currentYear && month >= now.getMonth() + 1));

    if (
      cardDraft.holder.trim().length < 2 ||
      digits.length < 13 ||
      digits.length > 19 ||
      !isExpiryValid ||
      !/^\d{3,4}$/.test(cardDraft.cvv)
    ) {
      setCardError('checkout.cardValidationError');
      return false;
    }

    setCardError('');
    return true;
  };

  const applyDiscount = () => {
    const normalizedCode = discountCode.trim().toUpperCase();
    const promo = PROMO_CODES.find((item) => normalizePromoCode(item.code) === normalizedCode);
    const now = Date.now();
    const uses = purchases.filter((purchase) => normalizePromoCode(purchase.discountCode ?? '') === normalizedCode).length;
    let error = '';

    if (!promo) {
      error = isRTL ? 'رمز الخصم غير صالح.' : 'Invalid promo code.';
    } else if (promo.validFrom && now < new Date(promo.validFrom).getTime()) {
      error = isRTL ? 'لم تبدأ صلاحية رمز الخصم بعد.' : 'This promo code is not active yet.';
    } else if (promo.validUntil && now > new Date(promo.validUntil).getTime()) {
      error = isRTL ? 'انتهت صلاحية رمز الخصم.' : 'This promo code has expired.';
    } else if (promo.bookIds && !promo.bookIds.includes(bookId ?? 'irbid-2026')) {
      error = isRTL ? 'لا ينطبق رمز الخصم على هذا الكتاب.' : 'This code does not apply to this book.';
    } else if (promo.totalUsageLimit !== undefined && (promo.totalUses ?? 0) >= promo.totalUsageLimit) {
      error = isRTL ? 'وصل رمز الخصم إلى حد الاستخدام الإجمالي.' : 'This promo code has reached its total usage limit.';
    } else if (uses >= promo.perCustomerLimit) {
      error = isRTL ? 'تم بلوغ حد استخدام رمز الخصم لهذا الحساب.' : 'This account has reached the code usage limit.';
    }

    if (error || !promo) {
      setDiscountApplied(false);
      setAppliedCode('');
      setDiscountAmount(0);
      setDiscountError(true);
      setPromoError(error);
      return;
    }

    const rawDiscount = promo.discountType === 'percentage'
      ? basePrice * promo.discountValue / 100
      : promo.discountValue;
    const appliedDiscount = Math.min(rawDiscount, Math.max(0, basePrice - 0.001));
    setDiscountApplied(true);
    setAppliedCode(normalizedCode);
    setDiscountAmount(appliedDiscount);
    setDiscountError(false);
    setPromoError('');
  };

  const confirmPayment = () => {
    if (!isAuthenticated) {
      router.replace({ pathname: '/login', params: {
        bookId: bookId ?? '', intent: isGift ? 'gift' : 'buy', returnTo: 'checkout',
        ...(bookTitleAr ? { bookTitleAr } : {}), ...(bookTitleEn ? { bookTitleEn } : {}),
        price: String(basePrice),
      } });
      return;
    }
    const normalizedRecipient = isGift ? normalizeJordanPhone(recipientPhone) : undefined;
    if (isGift && !normalizedRecipient) {
      setRecipientError(true);
      return;
    }
    setRecipientError(false);
    if (paymentMethod === 'card' && !validateCard()) return;

    const purchasedAt = new Date();
    const expiresAt = new Date(purchasedAt);
    expiresAt.setMonth(expiresAt.getMonth() + validityMonths);
    const orderNumber = `IB-${Date.now().toString().slice(-8)}`;
    const finalBookTitle = bookTitle || t('checkout.bookDefault');
    const finalBookId = bookId || 'irbid-2026';
    // The current frontend flow reaches here only after payment fields validate.
    // Record before navigating so the library and history update immediately.
    addPurchase({
      id: orderNumber,
      bookId: finalBookId,
      title: finalBookTitle,
      amount: total,
      savedAmount: discountApplied ? discountAmount : 0,
      boughtAt: purchasedAt.toISOString(),
      expiresAt: expiresAt.toISOString(),
      paymentMethod,
      intent: isGift ? 'gift' : 'buy',
      vouchers: couponVouchers,
      ...(discountApplied ? { discountCode: appliedCode } : {}),
      ...(normalizedRecipient && isGift ? { giftTo: normalizedRecipient } : {}),
      ...(isGift && giftMessage.trim() ? { giftMessage: giftMessage.trim() } : {}),
    });
    setCardDraft(EMPTY_CARD);
    Keyboard.dismiss();
    router.replace({
      pathname: '/purchase-success',
      params: {
        bookId: finalBookId,
        bookTitle: finalBookTitle,
        orderNumber,
        buyer: accountName.trim() || accountPhone || buyer || '',
        purchasedAt: purchasedAt.toISOString(),
        expiresAt: expiresAt.toISOString(),
        ...(discountApplied ? { discountCode: appliedCode } : {}),
        paymentMethod,
        paymentStatus: 'succeeded',
        intent: isGift ? 'gift' : 'buy',
        ...(normalizedRecipient ? { recipientPhone: normalizedRecipient } : {}),
        ...(isGift && giftMessage.trim() ? { giftMessage: giftMessage.trim() } : {}),
        amount: String(total),
        validityMonths: String(validityMonths),
      },
    });
  };

  const renderChoiceMark = (selected: boolean) => (
    <View style={styles.choiceMark}>
      {selected && <Ionicons name="checkmark" size={18} color={IrbidbookColors.primaryPressed} />}
    </View>
  );

  return (
    <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
      <View style={styles.screen}>
        <ScrollView
          contentContainerStyle={styles.content}
          keyboardShouldPersistTaps="handled"
          showsVerticalScrollIndicator={false}
        >
        <View style={[styles.header, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={t('checkout.back')}
            onPress={() => router.back()}
            style={styles.backButton}
          >
            <Ionicons
              name={isRTL ? 'chevron-forward' : 'chevron-back'}
              size={22}
              color={IrbidbookColors.ink}
            />
          </Pressable>
          <View style={styles.headerTitleBlock}>
            <Text style={[styles.title, { textAlign: isRTL ? 'right' : 'left' }]}>
              {t('checkout.title')}
            </Text>
            <Text style={[styles.headerSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>
              {bookTitle || t('checkout.bookDefault')}
            </Text>
          </View>
        </View>

        <View style={styles.section}>
          <View key={bookId || 'default-order'} style={styles.summaryCard}>
            <View style={[styles.summaryHeader, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              <Text style={styles.summaryTitle}>{t('checkout.orderSummary')}</Text>
              <View style={styles.summaryBadges}>
                {isGift && <Text style={styles.giftBadge}>{t('checkout.giftBadge')}</Text>}
                <Text style={styles.brandBadge}>{t('checkout.brandTag')}</Text>
              </View>
            </View>
            <View style={styles.summaryDivider} />
            <View style={styles.summaryRows}>
              <View style={[styles.summaryRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <Text style={[styles.summaryLabel, { textAlign: isRTL ? 'right' : 'left' }]}>
                  {t('checkout.bookPrice')}
                </Text>
                <Text style={[styles.summaryValue, { textAlign: isRTL ? 'left' : 'right' }]}>
                  {formattedPrice(basePrice)}
                </Text>
              </View>
              {discountApplied && <View style={[styles.summaryRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <Text style={[styles.summaryLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('checkout.discount')}</Text>
                <Text style={[styles.summaryValue, styles.discountValue, { textAlign: isRTL ? 'left' : 'right' }]}>−{formattedPrice(discountAmount)}</Text>
              </View>}
              <View style={[styles.summaryRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <Text style={[styles.summaryLabel, { textAlign: isRTL ? 'right' : 'left' }]}>
                  {t('checkout.validity')}
                </Text>
                <Text style={[styles.summaryValue, { textAlign: isRTL ? 'left' : 'right' }]}>
                  {validityMonths} {t('checkout.validityUnit')}
                </Text>
              </View>
              <View style={styles.totalDivider} />
              <View style={[styles.summaryRow, styles.summaryTotalRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <Text style={[styles.summaryTotalLabel, { textAlign: isRTL ? 'right' : 'left' }]}>
                  {t('checkout.total')}
                </Text>
                <Text style={[styles.summaryTotalValue, { textAlign: isRTL ? 'left' : 'right' }]}>
                  {formattedPrice(total)}
                </Text>
              </View>
            </View>
          </View>
        </View>

        {isGift && (
          <View style={styles.section}>
            <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              <Ionicons name="gift-outline" size={17} color={IrbidbookColors.clay} />
              <Text style={styles.sectionTitle}>{t('checkout.giftRecipientTitle')}</Text>
            </View>
            <View style={styles.giftCard}>
              <Text style={[styles.fieldLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('checkout.giftRecipientPhone')}</Text>
              <View style={styles.recipientPhoneRow}>
                <TextInput
                  accessibilityLabel={t('checkout.giftRecipientPhone')}
                  autoComplete="tel-national"
                  keyboardType="phone-pad"
                  // Stored as 9 digits after +962; allow common pasted formats.
                  maxLength={15}
                  onChangeText={(value) => {
                    let digits = normalizeDigits(value);
                    if (digits.startsWith('962')) digits = digits.slice(3);
                    if (digits.startsWith('0')) digits = digits.slice(1);
                    setRecipientPhone(digits.slice(0, 9));
                    setRecipientError(false);
                  }}
                  placeholder={t('checkout.giftRecipientPlaceholder')}
                  placeholderTextColor={IrbidbookColors.inkSoft}
                  style={styles.recipientPhoneInput}
                  textAlign="left"
                  value={recipientPhone}
                />
                <Text style={styles.recipientCountryCode}>+962</Text>
                <Ionicons name="call-outline" size={17} color={IrbidbookColors.inkSoft} />
              </View>
              {recipientError && <Text style={styles.errorText}>{t('checkout.giftRecipientError')}</Text>}
              <View style={styles.giftMessageField}>
                <Text style={[styles.fieldLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('checkout.giftMessageLabel')}</Text>
                <TextInput
                  accessibilityLabel={t('checkout.giftMessageLabel')}
                  maxLength={120}
                  multiline
                  onChangeText={setGiftMessage}
                  placeholder={t('checkout.giftMessagePlaceholder')}
                  placeholderTextColor={IrbidbookColors.inkSoft}
                  style={[styles.giftMessageInput, { textAlign: isRTL ? 'right' : 'left' }]}
                  value={giftMessage}
                />
              </View>
              <View style={styles.giftPreview}>
                <Text style={[styles.giftPreviewTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('checkout.giftPreviewTitle')}</Text>
                <Text style={[styles.giftPreviewText, { textAlign: isRTL ? 'right' : 'left' }]}>
                  {t('checkout.giftPreviewIntro')} {recipientPhone.trim() || '…'}، {bookTitle || t('checkout.bookDefault')}
                </Text>
                {!!giftMessage.trim() && <Text style={[styles.giftPreviewMessage, { textAlign: isRTL ? 'right' : 'left' }]}>{giftMessage.trim()}</Text>}
              </View>
            </View>
          </View>
        )}

        <View style={styles.section}>
          <View style={[styles.sectionHeading, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <Ionicons name="pricetag-outline" size={20} color={IrbidbookColors.primaryPressed} />
            <Text style={styles.sectionTitle}>{t('checkout.discountTitle')}</Text>
          </View>
          <View style={[styles.discountRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
            <TextInput
              accessibilityLabel={t('checkout.discountTitle')}
              autoCapitalize="characters"
              onChangeText={(value) => {
                setDiscountCode(normalizePromoCode(value));
                setDiscountApplied(false);
                setAppliedCode('');
                setDiscountAmount(0);
                setDiscountError(false);
                setPromoError('');
              }}
              placeholder={t('checkout.discountPlaceholder')}
              placeholderTextColor={IrbidbookColors.inkSoft}
              autoCorrect={false}
              maxLength={32}
              style={[styles.discountInput, { textAlign: isRTL ? 'right' : 'left', writingDirection: isRTL ? 'rtl' : 'ltr' }]}
              value={discountCode}
            />
          <Pressable onPress={applyDiscount} style={styles.discountButton}>
              <Text style={styles.discountButtonText}>{t('checkout.applyDiscount')}</Text>
            </Pressable>
          </View>
          {(discountApplied || discountError) && (
            <Text style={[styles.feedback, discountError && styles.errorText]}>
              {discountApplied ? t('checkout.discountApplied') : promoError || t('checkout.discountInvalid')}
            </Text>
          )}
        </View>

        <View style={styles.section}>
          <Text style={[styles.sectionTitle, { textAlign: isRTL ? 'right' : 'left' }]}>
            {t('checkout.paymentMethod')}
          </Text>

          <View style={[styles.paymentCard, paymentMethod === 'card' && styles.paymentSelected]}>
            <Pressable
              accessibilityRole="radio"
              accessibilityState={{ selected: paymentMethod === 'card' }}
              onPress={() => setPaymentMethod('card')}
              style={[styles.paymentRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}
            >
              <View style={styles.paymentIcon}>
                <Ionicons name="card-outline" size={25} color={IrbidbookColors.surface} />
              </View>
              <View style={styles.paymentText}>
                <Text style={styles.paymentTitle}>{t('checkout.cardOption')}</Text>
                <Text style={styles.muted}>{t('checkout.cardOptionDescription')}</Text>
              </View>
              {renderChoiceMark(paymentMethod === 'card')}
            </Pressable>

            {paymentMethod === 'card' && (
              <View style={styles.cardForm}>
              <Text style={styles.paymentTitle}>{t('checkout.cardDetails')}</Text>
              <CardField
                label={t('checkout.cardHolder')}
                value={cardDraft.holder}
                onChangeText={(holder) => setCardDraft((current) => ({ ...current, holder: normalizePersonName(holder) }))}
                textAlign={isRTL ? 'right' : 'left'}
                autoCapitalize="words"
                autoComplete="cc-name"
                maxLength={80}
              />
              <CardField
                label={t('checkout.cardNumber')}
                value={cardDraft.number}
                onChangeText={(number) => setCardDraft((current) => ({ ...current, number: normalizeDigits(number).slice(0, 19) }))}
                placeholder={t('checkout.cardNumberPlaceholder')}
                autoComplete="cc-number"
                keyboardType="number-pad"
                maxLength={23}
                textAlign="left"
              />
              <View style={[styles.smallFields, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                <View style={styles.smallField}>
                  <CardField
                    label={t('checkout.expiry')}
                    value={cardDraft.expiry}
                    onChangeText={(expiry) => {
                      const digits = normalizeDigits(expiry).slice(0, 4);
                      const formatted = digits.length > 2
                        ? `${digits.slice(0, 2)}/${digits.slice(2)}`
                        : digits;
                      setCardDraft((current) => ({ ...current, expiry: formatted }));
                    }}
                    placeholder="MM/YY"
                    autoComplete="cc-exp"
                    keyboardType="number-pad"
                    maxLength={5}
                    textAlign="left"
                  />
                </View>
                <View style={styles.smallField}>
                  <CardField
                    label={t('checkout.cvv')}
                    value={cardDraft.cvv}
                    onChangeText={(cvv) => setCardDraft((current) => ({ ...current, cvv: normalizeDigits(cvv).slice(0, 4) }))}
                    placeholder="•••"
                    autoComplete="cc-csc"
                    keyboardType="number-pad"
                    maxLength={4}
                    secureTextEntry
                    textAlign="left"
                  />
                </View>
              </View>
              {cardError !== '' && <Text style={styles.errorText}>{t(cardError)}</Text>}
              </View>
            )}
          </View>

          <Pressable
            accessibilityRole="radio"
            accessibilityState={{ selected: paymentMethod === 'apple-pay', disabled: !applePayAvailable }}
            disabled={!applePayAvailable}
            onPress={() => {
              setCardDraft(EMPTY_CARD);
              setCardError('');
              setPaymentMethod('apple-pay');
            }}
            style={[
              styles.paymentCard,
              styles.applePayCard,
              paymentMethod === 'apple-pay' && styles.paymentSelected,
              !applePayAvailable && styles.paymentUnavailable,
            ]}
          >
            <View style={[styles.paymentRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              <View style={styles.appleMark}>
                <Ionicons name="logo-apple" size={17} color={IrbidbookColors.applePay} />
              </View>
              <View style={styles.paymentText}>
                <Text style={styles.paymentTitle}>{t('checkout.applePay')}</Text>
                <Text style={styles.muted}>
                  {applePayAvailable ? t('checkout.applePayDescription') : t('checkout.applePayUnavailable')}
                </Text>
              </View>
              {renderChoiceMark(paymentMethod === 'apple-pay')}
            </View>
          </Pressable>
        </View>
        </ScrollView>
        <View style={styles.footer}>
          <Pressable accessibilityRole="button" onPress={() => {
            Keyboard.dismiss();
            router.push({ pathname: '/payment-result', params: { status: 'cancelled' } } as never);
          }} style={{ alignItems: 'center', paddingVertical: 8 }}>
            <Text style={{ color: IrbidbookColors.inkSoft, fontSize: 13 }}>{isRTL ? 'إلغاء الدفع' : 'Cancel payment'}</Text>
          </Pressable>
          <Pressable onPress={confirmPayment} style={styles.payButton}>
            <Text style={styles.payButtonText}>
              {t('checkout.payNow')} {formattedPrice(total)}
            </Text>
            <Ionicons
              name="card-outline"
              size={22}
              color={IrbidbookColors.surface}
              style={[styles.payIcon, isRTL ? styles.payIconRTL : styles.payIconLTR]}
            />
          </Pressable>
        </View>
      </View>
    </SafeAreaView>
  );
}

type CardFieldProps = {
  label: string;
  value: string;
  onChangeText: (value: string) => void;
  textAlign: 'left' | 'right';
  placeholder?: string;
  keyboardType?: 'default' | 'number-pad';
  maxLength?: number;
  secureTextEntry?: boolean;
  autoCapitalize?: 'none' | 'sentences' | 'words' | 'characters';
  autoComplete?: TextInputProps['autoComplete'];
};

function CardField({ label, value, onChangeText, textAlign, ...inputProps }: CardFieldProps) {
  return (
    <View style={styles.field}>
      <Text style={[styles.fieldLabel, { textAlign }]}>{label}</Text>
      <TextInput
        autoCapitalize={inputProps.autoCapitalize ?? 'none'}
        autoCorrect={false}
        autoComplete={inputProps.autoComplete}
        keyboardType={inputProps.keyboardType ?? 'default'}
        maxLength={inputProps.maxLength}
        onChangeText={onChangeText}
        placeholder={inputProps.placeholder}
        placeholderTextColor={IrbidbookColors.inkSoft}
        secureTextEntry={inputProps.secureTextEntry}
        style={[styles.input, { textAlign, writingDirection: inputProps.keyboardType === 'number-pad' ? 'ltr' : undefined }]}
        value={value}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  safeArea: { flex: 1, backgroundColor: IrbidbookColors.paper },
  screen: { flex: 1, width: '100%', maxWidth: 560, alignSelf: 'center' },
  content: { paddingHorizontal: 14, paddingBottom: 20 },
  header: {
    minHeight: 84,
    alignItems: 'center',
    marginHorizontal: -14,
    paddingHorizontal: 14,
    paddingVertical: 14,
    borderBottomWidth: 1,
    borderBottomColor: IrbidbookColors.borderCard,
  },
  backButton: {
    width: 56,
    height: 56,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 17,
    backgroundColor: IrbidbookColors.surface,
    borderWidth: 1,
    borderColor: IrbidbookColors.border,
  },
  headerTitleBlock: { flex: 1, marginHorizontal: 14 },
  title: { color: IrbidbookColors.ink, fontSize: 20, fontWeight: '800' },
  headerSubtitle: { marginTop: 3, color: IrbidbookColors.inkSoft, fontSize: 13 },
  section: { marginTop: 21 },
  summaryCard: {
    overflow: 'hidden',
    borderRadius: 20,
    backgroundColor: IrbidbookColors.surface,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderCard,
  },
  summaryHeader: {
    minHeight: 50,
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 18,
  },
  summaryTitle: { color: IrbidbookColors.ink, fontSize: 16, fontWeight: '800' },
  summaryBadges: { flexDirection: 'row', alignItems: 'center', gap: 6 },
  brandBadge: {
    overflow: 'hidden',
    paddingHorizontal: 11,
    paddingVertical: 5,
    borderRadius: 20,
    backgroundColor: IrbidbookColors.primarySoft,
    color: IrbidbookColors.primaryPressed,
    fontSize: 11,
    fontWeight: '800',
  },
  giftBadge: {
    overflow: 'hidden',
    paddingHorizontal: 10,
    paddingVertical: 5,
    borderRadius: 20,
    backgroundColor: IrbidbookColors.claySoft,
    color: IrbidbookColors.clay,
    fontSize: 11,
    fontWeight: '800',
  },
  summaryDivider: { borderTopWidth: 1, borderStyle: 'dashed', borderColor: IrbidbookColors.borderCard },
  summaryRows: { paddingHorizontal: 18, paddingVertical: 5 },
  summaryRow: { minHeight: 29, alignItems: 'center', justifyContent: 'space-between' },
  summaryTotalRow: { minHeight: 36 },
  summaryLabel: { color: IrbidbookColors.inkSoft, fontSize: 14 },
  summaryValue: { color: IrbidbookColors.ink, fontSize: 14 },
  discountValue: { color: IrbidbookColors.success, fontWeight: '700' },
  totalDivider: { borderTopWidth: 1, borderStyle: 'dashed', borderColor: IrbidbookColors.borderCard },
  summaryTotalLabel: { color: IrbidbookColors.ink, fontSize: 15, fontWeight: '800' },
  summaryTotalValue: { color: IrbidbookColors.ink, fontSize: 17, fontWeight: '900' },
  sectionHeading: { alignItems: 'center', gap: 8, marginBottom: 10 },
  sectionTitle: { color: IrbidbookColors.ink, fontSize: 16, fontWeight: '800' },
  discountRow: {
    alignItems: 'center',
    gap: 9,
    padding: 10,
    borderRadius: 19,
    backgroundColor: IrbidbookColors.surface,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderCard,
  },
  giftCard: { padding: 14, borderRadius: 19, backgroundColor: IrbidbookColors.surface, borderWidth: 1, borderColor: IrbidbookColors.borderCard },
  recipientPhoneRow: { minHeight: 44, flexDirection: 'row', alignItems: 'center', gap: 10, paddingHorizontal: 12, borderRadius: 12, backgroundColor: IrbidbookColors.field, borderWidth: 1, borderColor: IrbidbookColors.borderCard },
  recipientPhoneInput: { flex: 1, minHeight: 42, color: IrbidbookColors.ink, fontSize: 13, fontFamily: AppFont.regular, writingDirection: 'ltr' },
  recipientCountryCode: { color: IrbidbookColors.ink, fontSize: 13, fontWeight: '700' },
  giftMessageField: { marginTop: 11 },
  giftMessageInput: { minHeight: 62, paddingHorizontal: 11, paddingVertical: 9, borderRadius: 12, borderWidth: 1, borderColor: IrbidbookColors.border, backgroundColor: IrbidbookColors.field, color: IrbidbookColors.ink, fontSize: 13, fontFamily: AppFont.regular, textAlignVertical: 'top' },
  giftPreview: { marginTop: 12, padding: 11, borderRadius: 13, backgroundColor: IrbidbookColors.primarySoft },
  giftPreviewTitle: { marginBottom: 5, color: IrbidbookColors.inkSoft, fontSize: 11, fontWeight: '700' },
  giftPreviewText: { color: IrbidbookColors.primaryPressed, fontSize: 12, lineHeight: 18 },
  giftPreviewMessage: { marginTop: 6, color: IrbidbookColors.ink, fontSize: 12, lineHeight: 17 },
  discountInput: {
    flex: 1,
    minHeight: IrbidbookButtonSizes.standard,
    paddingHorizontal: 15,
    borderRadius: 22,
    backgroundColor: IrbidbookColors.field,
    color: IrbidbookColors.ink,
    fontSize: 14,
    fontFamily: AppFont.regular,
  },
  discountButton: {
    minWidth: 92,
    minHeight: IrbidbookButtonSizes.standard,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 16,
    borderRadius: 16,
    backgroundColor: IrbidbookColors.ink,
  },
  discountButtonText: { color: IrbidbookColors.surface, fontSize: 14, fontWeight: '800' },
  feedback: { marginTop: 6, color: IrbidbookColors.success, fontSize: 12 },
  errorText: { marginTop: 7, color: IrbidbookColors.clay, fontSize: 12 },
  paymentCard: {
    marginBottom: 10,
    paddingHorizontal: 12,
    borderRadius: 21,
    backgroundColor: IrbidbookColors.surface,
    borderWidth: 1,
    borderColor: IrbidbookColors.borderCard,
  },
  paymentSelected: { backgroundColor: IrbidbookColors.surfaceWarm, borderColor: IrbidbookColors.olive },
  paymentUnavailable: { opacity: 0.62 },
  paymentRow: { minHeight: 78, alignItems: 'center', gap: 12 },
  choiceMark: { width: 24, alignItems: 'center', justifyContent: 'center' },
  paymentIcon: {
    width: 76,
    height: 58,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 17,
    backgroundColor: IrbidbookColors.oliveDeep,
  },
  paymentText: { flex: 1 },
  paymentTitle: { color: IrbidbookColors.ink, fontSize: 15, fontWeight: '800' },
  muted: { marginTop: 3, color: IrbidbookColors.inkSoft, fontSize: 12 },
  cardForm: {
    marginBottom: 13,
    paddingTop: 8,
    paddingHorizontal: 8,
    borderTopWidth: 1,
    borderTopColor: IrbidbookColors.borderCard,
  },
  field: { marginTop: 8 },
  fieldLabel: { marginBottom: 5, color: IrbidbookColors.ink, fontSize: 12, fontWeight: '700' },
  input: {
    minHeight: 42,
    paddingHorizontal: 10,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: IrbidbookColors.border,
    backgroundColor: IrbidbookColors.surface,
    color: IrbidbookColors.ink,
    fontSize: 14,
    fontFamily: AppFont.regular,
  },
  smallFields: { gap: 10 },
  smallField: { flex: 1 },
  applePayCard: { minHeight: 78, justifyContent: 'center' },
  appleMark: {
    width: 76,
    height: 58,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 17,
    backgroundColor: IrbidbookColors.applePay,
  },
  footer: {
    paddingHorizontal: 10,
    paddingTop: 12,
    paddingBottom: 10,
    borderTopWidth: 1,
    borderTopColor: IrbidbookColors.borderCard,
    backgroundColor: IrbidbookColors.surface,
  },
  payButton: {
    minHeight: IrbidbookButtonSizes.standard,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 16,
    backgroundColor: IrbidbookColors.primaryPressed,
    elevation: 4,
  },
  payButtonText: { color: IrbidbookColors.surface, fontSize: 17, fontWeight: '900' },
  payIcon: { position: 'absolute', top: 13 },
  payIconRTL: { right: 20 },
  payIconLTR: { left: 20 },
});
