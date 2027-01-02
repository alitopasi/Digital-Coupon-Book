import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useRef, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, View, useWindowDimensions, type TextInputInstance, TextInput } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { AppFont } from '@/constants/app-fonts';
import { SafeAreaView } from 'react-native-safe-area-context';

import { IrbidbookButtonSizes, IrbidbookColors } from '../../../constants/theme';
import {
  useLanguage,
  type TranslationKey,
} from '../../../i18n/LanguageProvider';
import { useAuth } from '../../../providers/auth-provider';
import { isProviderAccount } from '@/features/provider/provider-config';

type LoginStep = 'phone' | 'code' | 'success';
type LoginIntent = 'buy' | 'gift';

const LOGIN_BACKGROUND = IrbidbookColors.olive;
const LOGIN_TEXT = IrbidbookColors.inkOnDark;
const LOGIN_MUTED = IrbidbookColors.whiteSoft;
const LOGIN_BROWN = IrbidbookColors.oliveDeep;
const OTP_VALIDITY_SECONDS = 5 * 60;
const OTP_RESEND_WAIT_SECONDS = 30;
const OTP_MAX_ATTEMPTS = 5;

const BOOK_IDS = new Set([
  'irbid-2026',
  'restaurants',
  'winter',
  'outings',
  'lifestyle',
]);

function normalizePhone(value: string) {
  const asciiDigits = value
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)));
  let digits = asciiDigits.replace(/[^\d+]/g, '');

  if (digits.startsWith('+962')) digits = digits.slice(4);
  else if (digits.startsWith('962')) digits = digits.slice(3);
  digits = digits.replace(/\D/g, '');

  if (digits.startsWith('0')) digits = digits.slice(1);
  if (!/^7[789]\d{7}$/.test(digits)) return undefined;
  return `+962${digits}`;
}

function normalizeDigits(value: string) {
  return value
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)))
    .replace(/\D/g, '');
}

function formatCountdown(seconds: number) {
  const minutes = Math.floor(seconds / 60);
  const remainingSeconds = seconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(remainingSeconds).padStart(2, '0')}`;
}

export default function LoginScreen() {
  const { height } = useWindowDimensions();
  const { isRTL, toggleLanguage, t } = useLanguage();
  const { signIn } = useAuth();
  const params = useLocalSearchParams<{
    intent?: string | string[];
    bookId?: string | string[];
    source?: string | string[];
    returnTo?: string | string[];
    bookTitleAr?: string | string[];
    bookTitleEn?: string | string[];
    price?: string | string[];
    couponVouchers?: string | string[];
  }>();
  const rawIntent = Array.isArray(params.intent)
    ? params.intent[0]
    : params.intent;
  const rawBookId = Array.isArray(params.bookId)
    ? params.bookId[0]
    : params.bookId;
  const source = Array.isArray(params.source) ? params.source[0] : params.source;
  const returnTo = Array.isArray(params.returnTo)
    ? params.returnTo[0]
    : params.returnTo;
  const bookTitleAr = Array.isArray(params.bookTitleAr)
    ? params.bookTitleAr[0]
    : params.bookTitleAr;
  const bookTitleEn = Array.isArray(params.bookTitleEn)
    ? params.bookTitleEn[0]
    : params.bookTitleEn;
  const price = Array.isArray(params.price) ? params.price[0] : params.price;
  const couponVouchers = Array.isArray(params.couponVouchers)
    ? params.couponVouchers[0]
    : params.couponVouchers;
  const intent: LoginIntent | undefined =
    rawIntent === 'buy' || rawIntent === 'gift' ? rawIntent : undefined;
  const bookId = rawBookId && BOOK_IDS.has(rawBookId) ? rawBookId : undefined;

  const [step, setStep] = useState<LoginStep>('phone');
  const [phone, setPhone] = useState('');
  const [normalizedPhone, setNormalizedPhone] = useState('');
  const [code, setCode] = useState<string[]>(['', '', '', '']);
  const [error, setError] = useState<TranslationKey | ''>('');
  const [codeSentAt, setCodeSentAt] = useState<number | null>(null);
  const [resendAvailableAt, setResendAvailableAt] = useState<number | null>(null);
  const [now, setNow] = useState(() => Date.now());
  const [attemptsRemaining, setAttemptsRemaining] = useState(OTP_MAX_ATTEMPTS);
  const codeInputs = useRef<(TextInputInstance | null)[]>([]);
  const heroTopMargin = Math.min(92, Math.max(28, height * 0.11));
  const codeSecondsRemaining = codeSentAt === null
    ? 0
    : Math.max(0, Math.ceil((codeSentAt + OTP_VALIDITY_SECONDS * 1000 - now) / 1000));
  const resendSecondsRemaining = resendAvailableAt === null
    ? 0
    : Math.max(0, Math.ceil((resendAvailableAt - now) / 1000));
  const codeExpired = step === 'code' && codeSecondsRemaining === 0;

  useEffect(() => {
    if (step !== 'code') return;
    const timer = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(timer);
  }, [step]);

  const focusCodeInput = (index: number) => {
    const input = codeInputs.current[index];
    if (input) TextInput.State.focusTextInput(input.getNativeRef());
  };

  const sendCode = () => {
    const normalized = normalizePhone(phone);
    if (!normalized) {
      setError('login.phoneError');
      return;
    }

    setError('');
    setNormalizedPhone(normalized);
    setCode(['', '', '', '']);
    const sentAt = Date.now();
    setNow(sentAt);
    setCodeSentAt(sentAt);
    setResendAvailableAt(sentAt + OTP_RESEND_WAIT_SECONDS * 1000);
    setAttemptsRemaining(OTP_MAX_ATTEMPTS);
    setStep('code');
  };

  const resendCode = () => {
    if (resendSecondsRemaining > 0) return;
    const sentAt = Date.now();
    setNow(sentAt);
    setCodeSentAt(sentAt);
    setResendAvailableAt(sentAt + OTP_RESEND_WAIT_SECONDS * 1000);
    setAttemptsRemaining(OTP_MAX_ATTEMPTS);
    setCode(['', '', '', '']);
    setError('');
  };

  const updateCode = (index: number, value: string) => {
    const digit = normalizeDigits(value).slice(-1);
    setCode((current) =>
      current.map((item, currentIndex) =>
        currentIndex === index ? digit : item,
      ),
    );
    setError('');
    if (digit && index < 3) focusCodeInput(index + 1);
  };

  const verifyCode = () => {
    if (codeExpired) {
      setError('login.codeExpired');
      return;
    }
    if (attemptsRemaining === 0) {
      setError('login.attemptsExceeded');
      return;
    }
    const enteredCode = code.join('');
    if (enteredCode.length !== 4) {
      setError('login.codeIncomplete');
      return;
    }
    if (enteredCode !== '1234') {
      const remaining = Math.max(0, attemptsRemaining - 1);
      setAttemptsRemaining(remaining);
      setError(remaining === 0 ? 'login.attemptsExceeded' : 'login.codeError');
      return;
    }
    setError('');
    signIn(normalizedPhone);
    if (isProviderAccount(normalizedPhone)) {
      router.replace('/provider');
      return;
    }
    if (
      returnTo === 'checkout' &&
      (intent === 'buy' || intent === 'gift') &&
      bookId
    ) {
      router.replace({
        pathname: '/checkout',
        params: {
          bookId,
          intent,
          ...(bookTitleAr ? { bookTitleAr } : {}),
          ...(bookTitleEn ? { bookTitleEn } : {}),
          ...(price ? { price } : {}),
          ...(couponVouchers ? { couponVouchers } : {}),
          buyer: normalizedPhone,
        },
      });
      return;
    }
    router.replace('/tabs');
  };

  const returnToBookOrBrowse = () => {
    if (bookId) {
      router.replace({
        pathname: '/book-preview',
        params: {
          bookId,
          ...(intent ? { intent } : {}),
        },
      });
      return;
    }
    router.replace('/tabs');
  };

  return (
    <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
      <ScrollView
        contentContainerStyle={styles.scrollContent}
        keyboardShouldPersistTaps="handled"
        showsVerticalScrollIndicator={false}
      >
        <View style={styles.container}>
          <View
            style={[
              styles.topBar,
              { flexDirection: isRTL ? 'row' : 'row-reverse' },
            ]}
          >
            <Pressable
              accessibilityRole="button"
              accessibilityLabel={t('login.language')}
              onPress={toggleLanguage}
              style={styles.languageButton}
            >
              <Text style={styles.languageText}>{t('login.language')}</Text>
            </Pressable>
            <Text style={styles.brand}>{t('login.brand')}</Text>
          </View>

          <View style={[styles.hero, { marginTop: heroTopMargin }]}>
            <View style={styles.iconTile}>
              <Ionicons
                name="book-outline"
                size={27}
                color={LOGIN_BROWN}
              />
            </View>
            <Text style={styles.heroTitle}>{t('login.heroTitle')}</Text>
            <Text style={styles.heroDescription}>
              {intent && source !== 'home'
                ? t('login.actionDescription')
                : t('login.heroDescription')}
            </Text>
          </View>

          {step === 'phone' && (
            <View style={styles.form}>
              <Text
                style={[styles.fieldLabel, { textAlign: isRTL ? 'right' : 'left' }]}
              >
                {t('login.phoneLabel')}
              </Text>
              <View style={styles.phoneField}>
                <Text style={styles.countryCode}>{t('login.countryCode')}</Text>
                <TextInput
                  accessibilityLabel={t('login.phoneLabel')}
                  autoComplete="tel-national"
                  keyboardType="phone-pad"
                  // The displayed value is 9 digits after +962. Allow a pasted
                  // local or international number, then normalize it below.
                  maxLength={15}
                  onChangeText={(value) => {
                    let digits = normalizeDigits(value);
                    if (digits.startsWith('962')) digits = digits.slice(3);
                    if (digits.startsWith('0')) digits = digits.slice(1);
                    digits = digits.slice(0, 9);
                    setPhone(digits);
                    setError('');
                  }}
                  placeholder={t('login.phonePlaceholder')}
                  placeholderTextColor={IrbidbookColors.whitePlaceholder}
                  selectionColor={IrbidbookColors.primary}
                  style={styles.phoneInput}
                  textAlign="left"
                  value={phone}
                />
                <Ionicons
                  name="call-outline"
                  size={17}
                  color={LOGIN_MUTED}
                  style={styles.phoneIcon}
                />
              </View>
              <Text
                style={[
                  styles.errorText,
                  !error && styles.phoneHint,
                  { textAlign: isRTL ? 'right' : 'left' },
                ]}
              >
                {t(error || 'login.phoneHint')}
              </Text>
              <Pressable
                accessibilityRole="button"
                onPress={sendCode}
                style={styles.primaryButton}
              >
                <Ionicons
                  name="chatbubble-outline"
                  size={19}
                  color={LOGIN_BROWN}
                />
                <Text style={styles.primaryButtonText}>{t('login.sendCode')}</Text>
              </Pressable>
              <View
                style={[
                  styles.noteRow,
                  { flexDirection: isRTL ? 'row-reverse' : 'row' },
                ]}
              >
                <Ionicons
                  name="shield-checkmark-outline"
                  size={15}
                  color={IrbidbookColors.whiteSoft}
                />
                <Text style={styles.noteText}>{t('login.whatsappNote')}</Text>
              </View>
            </View>
          )}

          {step === 'code' && (
            <View style={styles.form}>
              <Text style={styles.codeSentText}>{t('login.codeSent')}</Text>
              <Text style={styles.normalizedPhone}>{normalizedPhone}</Text>
              <Text
                style={[styles.fieldLabel, { textAlign: isRTL ? 'right' : 'left' }]}
              >
                {t('login.codeLabel')}
              </Text>
              <View style={styles.codeRow}>
                {code.map((digit, index) => (
                  <TextInput
                    key={index}
                    ref={(input) => {
                      codeInputs.current[index] = input;
                    }}
                    accessibilityLabel={`${t('login.codeLabel')} ${index + 1}`}
                    autoComplete="one-time-code"
                    keyboardType="number-pad"
                    maxLength={1}
                    onChangeText={(value) => updateCode(index, value)}
                    onKeyPress={({ nativeEvent }) => {
                      if (nativeEvent.key === 'Backspace' && !code[index] && index > 0) {
                        focusCodeInput(index - 1);
                      }
                    }}
                    selectionColor={IrbidbookColors.primary}
                    style={styles.codeInput}
                    textAlign="center"
                    value={digit}
                  />
                ))}
              </View>
              {!!error && <Text style={styles.errorText}>{t(error)}</Text>}
              <View style={styles.codeStatus}>
                <Text style={[styles.codeStatusText, codeExpired && styles.codeExpiredText]}>
                  {codeExpired
                    ? t('login.codeExpired')
                    : `${t('login.codeExpiresIn')} ${formatCountdown(codeSecondsRemaining)}`}
                </Text>
                <Text style={styles.codeStatusText}>
                  {t('login.attemptsRemaining').replace('{count}', String(attemptsRemaining))}
                </Text>
              </View>
              <Pressable
                accessibilityRole="button"
                accessibilityState={{ disabled: resendSecondsRemaining > 0 }}
                disabled={resendSecondsRemaining > 0}
                onPress={resendCode}
                style={styles.resendButton}
              >
                <Text style={[styles.resendText, resendSecondsRemaining > 0 && styles.resendDisabledText]}>
                  {resendSecondsRemaining > 0
                    ? `${t('login.resendIn')} ${formatCountdown(resendSecondsRemaining)}`
                    : t('login.resendCode')}
                </Text>
              </Pressable>
              <Pressable
                accessibilityRole="button"
                accessibilityState={{ disabled: codeExpired || attemptsRemaining === 0 }}
                disabled={codeExpired || attemptsRemaining === 0}
                onPress={verifyCode}
                style={[styles.primaryButton, (codeExpired || attemptsRemaining === 0) && styles.disabledButton]}
              >
                <Text style={styles.primaryButtonText}>{t('login.signIn')}</Text>
              </Pressable>
              <Pressable
                accessibilityRole="button"
                onPress={() => {
                  setStep('phone');
                  setCode(['', '', '', '']);
                  setError('');
                  setCodeSentAt(null);
                  setResendAvailableAt(null);
                  setAttemptsRemaining(OTP_MAX_ATTEMPTS);
                }}
                style={styles.textButton}
              >
                <Text style={styles.textButtonText}>{t('login.changePhone')}</Text>
              </Pressable>
            </View>
          )}

          {step === 'success' && (
            <View style={styles.form}>
              <View style={styles.successIcon}>
                <Ionicons
                  name="checkmark-circle"
                  size={36}
                  color={IrbidbookColors.primary}
                />
              </View>
              <Text style={styles.successTitle}>{t('login.signInSuccessTitle')}</Text>
              <Text style={styles.successDescription}>
                {intent === 'buy'
                  ? t('login.buyContinueMessage')
                  : intent === 'gift'
                    ? t('login.giftContinueMessage')
                    : t('login.signInContinueMessage')}
              </Text>
              <Text style={styles.noteText}>{t('login.signInSuccessMessage')}</Text>
              <Pressable
                accessibilityRole="button"
                onPress={returnToBookOrBrowse}
                style={styles.primaryButton}
              >
                <Text style={styles.primaryButtonText}>
                  {bookId ? t('login.returnToBook') : t('login.backToBrowse')}
                </Text>
              </Pressable>
            </View>
          )}

          {step !== 'success' && (
            <Pressable
              accessibilityRole="link"
              onPress={returnToBookOrBrowse}
              style={styles.guestButton}
            >
              <Text style={styles.guestText}>{t('login.guest')}</Text>
            </Pressable>
          )}
        </View>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: LOGIN_BACKGROUND,
  },
  scrollContent: {
    flexGrow: 1,
  },
  container: {
    flexGrow: 1,
    width: '100%',
    maxWidth: 480,
    minHeight: 680,
    alignSelf: 'center',
    paddingHorizontal: 20,
    paddingTop: 8,
    paddingBottom: 20,
  },
  topBar: {
    minHeight: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  brand: {
    color: IrbidbookColors.surface,
    fontSize: 17,
    fontWeight: '800',
  },
  languageButton: {
    minWidth: IrbidbookButtonSizes.icon,
    minHeight: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 10,
    borderRadius: 20,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
  },
  languageText: {
    color: IrbidbookColors.surface,
    fontSize: 12,
    fontWeight: '700',
  },
  hero: {
    justifyContent: 'center',
    alignItems: 'center',
    marginTop: 0,
    marginBottom: 10,
  },
  iconTile: {
    width: 50,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 20,
    borderRadius: 16,
    backgroundColor: IrbidbookColors.surface,
    shadowColor: IrbidbookColors.shadow,
    shadowOffset: { width: 0, height: 7 },
    shadowOpacity: 0.2,
    shadowRadius: 12,
    elevation: 5,
  },
  heroTitle: {
    color: LOGIN_TEXT,
    fontSize: 25,
    fontWeight: '900',
    textAlign: 'center',
  },
  heroDescription: {
    maxWidth: 340,
    marginTop: 10,
    color: LOGIN_MUTED,
    fontSize: 14,
    lineHeight: 23,
    textAlign: 'center',
  },
  form: {
    width: '100%',
    alignSelf: 'center',
  },
  fieldLabel: {
    marginBottom: 9,
    color: IrbidbookColors.surface,
    fontSize: 13,
    fontWeight: '700',
  },
  phoneField: {
    minHeight: 48,
    flexDirection: 'row',
    direction: 'ltr',
    alignItems: 'center',
    paddingHorizontal: 12,
    borderRadius: 17,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
    backgroundColor: IrbidbookColors.whiteWash,
  },
  countryCode: {
    paddingRight: 12,
    color: LOGIN_TEXT,
    fontSize: 15,
    fontWeight: '700',
    writingDirection: 'ltr',
  },
  phoneIcon: {
    marginLeft: 10,
  },
  phoneInput: {
    flex: 1,
    minHeight: 46,
    paddingHorizontal: 2,
    color: IrbidbookColors.surface,
    fontSize: 15,
    fontFamily: AppFont.medium,
    writingDirection: 'ltr',
  },
  errorText: {
    marginTop: 8,
    color: IrbidbookColors.errorOnDark,
    fontSize: 12,
    lineHeight: 17,
  },
  phoneHint: {
    color: LOGIN_MUTED,
  },
  primaryButton: {
    minHeight: IrbidbookButtonSizes.standard,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 9,
    marginTop: 12,
    paddingHorizontal: 16,
    borderRadius: 16,
    backgroundColor: IrbidbookColors.surface,
  },
  primaryButtonText: {
    color: LOGIN_BROWN,
    fontSize: 15,
    fontWeight: '800',
    textAlign: 'center',
  },
  noteRow: {
    alignItems: 'center',
    justifyContent: 'center',
    gap: 7,
    marginTop: 15,
  },
  noteText: {
    color: LOGIN_MUTED,
    fontSize: 11,
    lineHeight: 18,
    textAlign: 'center',
  },
  codeSentText: {
    color: LOGIN_MUTED,
    fontSize: 13,
    textAlign: 'center',
  },
  normalizedPhone: {
    marginTop: 5,
    marginBottom: 22,
    color: LOGIN_TEXT,
    fontSize: 16,
    fontWeight: '800',
    textAlign: 'center',
    writingDirection: 'ltr',
  },
  codeRow: {
    flexDirection: 'row',
    justifyContent: 'center',
    gap: 12,
    direction: 'ltr',
  },
  codeInput: {
    width: 54,
    height: 58,
    borderRadius: 13,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
    backgroundColor: IrbidbookColors.whiteWash,
    color: LOGIN_TEXT,
    fontSize: 22,
    fontFamily: AppFont.bold,
    writingDirection: 'ltr',
  },
  codeStatus: {
    alignItems: 'center',
    gap: 4,
    marginTop: 12,
  },
  codeStatusText: {
    color: LOGIN_MUTED,
    fontSize: 12,
    lineHeight: 18,
    textAlign: 'center',
  },
  codeExpiredText: {
    color: IrbidbookColors.errorOnDark,
  },
  resendButton: {
    minHeight: 44,
    alignSelf: 'center',
    justifyContent: 'center',
    paddingHorizontal: 12,
    marginTop: 2,
  },
  resendText: {
    color: LOGIN_TEXT,
    fontSize: 13,
    fontWeight: '700',
    textAlign: 'center',
  },
  resendDisabledText: {
    color: LOGIN_MUTED,
    fontWeight: '400',
  },
  disabledButton: {
    opacity: 0.55,
  },
  secondaryButton: {
    minHeight: IrbidbookButtonSizes.standard,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 11,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: IrbidbookColors.whiteBorder,
  },
  secondaryButtonText: {
    color: IrbidbookColors.surface,
    fontSize: 13,
    fontWeight: '700',
  },
  textButton: {
    alignSelf: 'center',
    paddingHorizontal: 14,
    paddingVertical: 12,
    marginTop: 2,
  },
  textButtonText: {
    color: IrbidbookColors.primary,
    fontSize: 13,
    fontWeight: '700',
  },
  guestButton: {
    alignSelf: 'center',
    paddingHorizontal: 14,
    paddingVertical: 14,
    marginTop: 14,
  },
  guestText: {
    color: LOGIN_TEXT,
    fontSize: 13,
    fontWeight: '700',
    textDecorationLine: 'underline',
  },
  successIcon: {
    alignSelf: 'center',
    marginBottom: 9,
  },
  successTitle: {
    color: LOGIN_TEXT,
    fontSize: 20,
    fontWeight: '900',
    textAlign: 'center',
  },
  successDescription: {
    marginTop: 9,
    color: LOGIN_MUTED,
    fontSize: 13,
    lineHeight: 21,
    textAlign: 'center',
  },
});
