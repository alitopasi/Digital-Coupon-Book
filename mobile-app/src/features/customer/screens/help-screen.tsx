import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, TextInput, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { AppFont } from '@/constants/app-fonts';
import { SafeAreaView } from 'react-native-safe-area-context';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '../../../constants/theme';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { normalizePersonName } from '@/utils/input-format';

const OLIVE = C.olive;
type IconName = React.ComponentProps<typeof Ionicons>['name'];

export default function HelpScreen() {
  const { language, isRTL } = useLanguage();
  const ar = language === 'ar';
  const t = (arabic: string, english: string) => ar ? arabic : english;
  const [open, setOpen] = useState(-1);
  const [contactName, setContactName] = useState('');
  const [contactMessage, setContactMessage] = useState('');
  const [sent, setSent] = useState(false);
  const [contactError, setContactError] = useState(false);

  const steps: { icon: IconName; copy: string }[] = [
    { icon: 'bag-outline', copy: t('تصفّح الدفاتر وكل كوبوناتها وشروطها بدون حساب، واستكشف صفحات الدفتر قبل الشراء.', 'Browse books, coupons and terms without an account, and explore the notebook pages before buying.') },
    { icon: 'person-outline', copy: t('عند اختيار الشراء أو الإهداء، سجّل الدخول برقم هاتفك ورمز التحقق المرسل عبر واتساب، ثم تابع طلبك.', 'When you choose to buy or gift a book, sign in with your phone number and the verification code sent via WhatsApp, then continue with your order.') },
    { icon: 'card-outline', copy: t('راجع ملخص الطلب، وأدخل رمز الخصم إن وُجد، ثم ادفع بالبطاقة أو Apple Pay.', 'Review your order, enter a discount code if you have one, then pay by card or Apple Pay.') },
    { icon: 'book-outline', copy: t('بعد تأكيد الدفع، يظهر دفترُك في «كتبي» كنسخة مملوكة لك، وتتضمن قسائمه رمز QR للاستخدام.', 'After payment is confirmed, your copy appears in My Books, and its vouchers include QR codes for redemption.') },
  ];
  const faqs: [string, string][] = [
    [t('لماذا يُنزع الكوبون من الدفتر؟', 'Why is a coupon torn out of the book?'), t('يُزال الكوبون بعد استنفاد استخداماته أو انتهاء صلاحية الدفتر. وتبقى القصاصة لتوضيح حالة الكوبون.', 'A coupon is torn out after its uses are exhausted or the book expires. The stub remains to show the coupon’s status.')],
    [t('هل يصدر صوت عند تقليب كل صفحة؟', 'Is there a sound when turning each page?'), t('نعم، يصدر صوت خفيف عند تقليب الصفحة وصوت عند تمزيق الكوبون. يمكنك إيقاف الأصوات من زر الصوت.', 'Yes. You will hear a soft page-turn sound and a tear sound when a coupon is removed. You can turn sounds off with the sound button.')],
    [t('هل تبدأ الصلاحية من تاريخ الشراء أم من أول استخدام؟', 'Does validity start on the purchase date or at first use?'), t('تبدأ الصلاحية من تاريخ الشراء. عند انتهاء صلاحية الدفتر، تنتهي صلاحية جميع الاستخدامات المتبقية.', 'Validity starts on the purchase date. When the book expires, all remaining uses expire.')],
    [t('هل يمكن إهداء كتاب؟', 'Can I gift a book?'), t('نعم. اضغط أيقونة الهدية في صفحة الدفتر، وأدخل رقم هاتف المستلم ورسالة اختيارية. بعد الدفع، تُرسل إليه رسالة عبر واتساب.', 'Yes. Tap the gift icon on the book page, enter the recipient’s phone number and an optional message. A WhatsApp message is sent after payment.')],
  ];

  const submitContact = () => {
    if (!contactName.trim() || !contactMessage.trim()) {
      setContactError(true);
      setSent(false);
      return;
    }
    setContactError(false);
    setSent(true);
  };

  const sectionHeader = (title: string, icon?: IconName) => (
    <View style={[styles.sectionHeader, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
      {icon ? <Ionicons name={icon} size={18} color={OLIVE} /> : null}
      <Text style={[styles.sectionTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{title}</Text>
    </View>
  );

  const policyItems: { title: string; icon: IconName; copy: string }[] = [
    {
      title: t('الشروط والأحكام', 'Terms and conditions'),
      icon: 'book-outline',
      copy: t('تُستخدم العروض وفق تفاصيل وشروط كل قسيمة، وتُحتسب صلاحية الدفتر من تاريخ الشراء كما هو موضح في العرض.', 'Offers are subject to each coupon’s details and terms, and book validity starts on the purchase date shown in the offer.'),
    },
    {
      title: t('سياسة الخصوصية', 'Privacy policy'),
      icon: 'shield-checkmark-outline',
      copy: t('تُستخدم بيانات الحساب والطلبات لعرض دفاترك ومتابعة استخدام الكوبونات. يمكنك مراجعة سياسة الخصوصية لمعرفة تفاصيل بياناتك وحقوقك.', 'Account and order details are used to show your books and track coupon use. See the privacy policy for information about your data and rights.'),
    },
  ];

  return (
    <SafeAreaView style={styles.safe} edges={['top']}>
      <View style={[styles.topBar, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
        <View style={styles.headerCopy}>
          <Text style={[styles.topTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('كيف يعمل التطبيق', 'How it works')}</Text>
          <Text style={[styles.topSubtitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('أوفرات إربد — من الشراء إلى الاستخدام', 'Irbid Offers — from purchase to redemption')}</Text>
        </View>
      </View>

      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false} keyboardShouldPersistTaps="handled">
        <View style={styles.hero}>
          <Text style={[styles.eyebrow, { textAlign: isRTL ? 'right' : 'left' }]}>{t('بدل الدفتر الورقي', 'Instead of the paper book')}</Text>
          <Text style={[styles.heroTitle, { textAlign: isRTL ? 'right' : 'left' }]}>{t('كوبوناتك بمحفظتك، تنقلب وتنزع بصوتها', 'Your coupons in your pocket, with the flip and the rip')}</Text>
          <Text style={[styles.heroText, { textAlign: isRTL ? 'right' : 'left' }]}>{t('عند شراء أي كتاب، يتحول إلى دفتر تفاعلي بصفحات كوبونات، وحافة مثقّبة مثل الدفاتر الحقيقية.', 'Each book becomes an interactive notebook of coupon pages, each with a perforated edge like the real thing.')}</Text>
        </View>

        <View style={styles.steps}>
          {steps.map((step, index) => (
            <View key={step.icon} style={[styles.step, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              <View style={styles.stepIcon}>
                <Ionicons name={step.icon} size={20} color={OLIVE} />
                <View style={styles.stepNumber}><Text style={styles.stepNumberText}>{index + 1}</Text></View>
              </View>
              <Text style={[styles.stepText, { textAlign: isRTL ? 'right' : 'left' }]}>{step.copy}</Text>
            </View>
          ))}
        </View>

        {sectionHeader(t('استكشف الدفتر', 'Explore the notebook'))}
        <View style={[styles.tryRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          {([
            ['book-outline', t('قلّب الصفحات', 'Flip pages')],
            ['volume-high-outline', t('استمع إلى صوت الورق', 'Hear the page sound')],
            ['cut-outline', t('مزّق الكوبون بعد استخدامه', 'Tear out a used coupon')],
          ] as [IconName, string][]).map(([icon, label]) => (
            <Pressable key={label} accessibilityRole="button" onPress={() => router.push({ pathname: '/book-preview', params: { bookId: 'irbid-2026' } })} style={styles.tryItem}>
              <Ionicons name={icon} size={21} color={OLIVE} />
              <Text style={styles.tryText}>{label}</Text>
            </Pressable>
          ))}
        </View>
        <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={[styles.cta, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Ionicons name="book-outline" size={18} color={C.white} />
          <Text style={styles.ctaText}>{t('تصفّح الدفاتر واستكشف تفاصيلها', 'Browse books and explore their details')}</Text>
        </Pressable>

        {sectionHeader(t('أسئلة متكررة', 'FAQs'))}
        {faqs.map(([question, answer], index) => (
          <Pressable
            key={question}
            accessibilityRole="button"
            accessibilityState={{ expanded: open === index }}
            onPress={() => setOpen(open === index ? -1 : index)}
            style={styles.faq}
          >
            <View style={[styles.faqHead, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
              <Text style={[styles.faqQuestion, { textAlign: isRTL ? 'right' : 'left' }]}>{question}</Text>
              <Text style={styles.plus}>{open === index ? '−' : '＋'}</Text>
            </View>
            {open === index ? <Text style={[styles.faqAnswer, { textAlign: isRTL ? 'right' : 'left' }]}>{answer}</Text> : null}
          </Pressable>
        ))}

        {sectionHeader(t('تواصل معنا', 'Contact us'), 'chatbox-ellipses-outline')}
        <View style={styles.contact}>
          <Text style={[styles.contactNote, { textAlign: isRTL ? 'right' : 'left' }]}>{t('للاستفسارات أو الملاحظات، اكتب اسمك ورسالتك وسنتابعها.', 'For questions or feedback, enter your name and message and we will follow up.')}</Text>
          <Text style={[styles.inputLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('اسمك', 'Your name')}</Text>
          <TextInput
            accessibilityLabel={t('اسمك', 'Your name')}
            value={contactName}
            onChangeText={(value) => { setContactName(normalizePersonName(value)); setContactError(false); setSent(false); }}
            maxLength={80}
            autoCapitalize="words"
            autoCorrect={false}
            placeholder={t('اسمك', 'Your name')}
            placeholderTextColor={C.inkSoft}
            style={[styles.input, { textAlign: isRTL ? 'right' : 'left' }]}
          />
          <Text style={[styles.inputLabel, { textAlign: isRTL ? 'right' : 'left' }]}>{t('رسالتك', 'Your message')}</Text>
          <TextInput
            accessibilityLabel={t('رسالتك', 'Your message')}
            value={contactMessage}
            onChangeText={(value) => { setContactMessage(value); setContactError(false); setSent(false); }}
            maxLength={1000}
            multiline
            placeholder={t('رسالتك', 'Your message')}
            placeholderTextColor={C.inkSoft}
            style={[styles.input, styles.messageInput, { textAlign: isRTL ? 'right' : 'left' }]}
          />
          <Pressable accessibilityRole="button" onPress={submitContact} style={styles.send}>
            <Text style={styles.ctaText}>{t('إرسال الرسالة', 'Send message')}</Text>
          </Pressable>
          {contactError ? <Text accessibilityRole="alert" style={[styles.error, { textAlign: isRTL ? 'right' : 'left' }]}>{t('اكتب الاسم والرسالة أولًا.', 'Enter your name and message first.')}</Text> : null}
          {sent ? <Text accessibilityRole="summary" style={[styles.sent, { textAlign: isRTL ? 'right' : 'left' }]}>{t('شكرًا لتواصلك، سنراجع رسالتك.', 'Thanks for contacting us. We will review your message.')}</Text> : null}
        </View>

        <View style={styles.policyList}>
          {policyItems.map((item, index) => {
            return (
              <Pressable
                key={item.title}
                accessibilityRole="button"
                onPress={() => router.push(index === 0 ? '/terms' as never : '/privacy' as never)}
                style={styles.faq}
              >
                <View style={[styles.faqHead, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                  <View style={[styles.policyTitle, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
                    <Ionicons name={item.icon} size={16} color={OLIVE} />
                    <Text style={[styles.faqQuestion, { textAlign: isRTL ? 'right' : 'left' }]}>{item.title}</Text>
                  </View>
                  <Ionicons name={isRTL ? 'chevron-back' : 'chevron-forward'} size={18} color={C.inkSoft} />
                </View>
              </Pressable>
            );
          })}
        </View>

        <View style={[styles.giftNote, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
          <Ionicons name="gift-outline" size={23} color={C.clay} />
          <Text style={[styles.faqAnswer, styles.giftText, { textAlign: isRTL ? 'right' : 'left' }]}>{t('هدية؟ اضغط أيقونة الهدية في صفحة الدفتر. تبدأ الصلاحية من تاريخ الشراء.', 'Gifting? Tap the gift icon on a book page. Validity starts on the purchase date.')}</Text>
        </View>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  topBar: { minHeight: 62, paddingHorizontal: 16, paddingVertical: 10, borderBottomWidth: 1, borderBottomColor: C.borderSoft, backgroundColor: C.paper },
  headerCopy: { flex: 1 },
  topTitle: { fontSize: 17, fontWeight: '800', color: C.ink },
  topSubtitle: { marginTop: 2, fontSize: 11, color: C.inkSoft },
  content: { paddingHorizontal: 16, paddingTop: 16, paddingBottom: 28 },
  hero: { padding: 18, borderRadius: 16, backgroundColor: OLIVE },
  eyebrow: { color: C.whiteMuted, fontSize: 13 },
  heroTitle: { marginTop: 4, color: C.white, fontSize: 20, fontWeight: '900', lineHeight: 25 },
  heroText: { marginTop: 8, color: C.whiteFaint, fontSize: 11, lineHeight: 17 },
  steps: { gap: 10, marginTop: 18 },
  step: { alignItems: 'flex-start', gap: 12, padding: 15, borderRadius: 16, backgroundColor: C.surface },
  stepIcon: { position: 'relative', width: 40, height: 40, alignItems: 'center', justifyContent: 'center', borderRadius: 12, backgroundColor: C.primarySoft },
  stepNumber: { position: 'absolute', top: -6, right: -6, width: 20, height: 20, alignItems: 'center', justifyContent: 'center', borderRadius: 10, backgroundColor: C.clay },
  stepNumberText: { color: C.white, fontSize: 10, fontWeight: '800' },
  stepText: { flex: 1, paddingTop: 4, color: C.inkSoft, fontSize: 11, lineHeight: 17 },
  sectionHeader: { alignItems: 'center', gap: 8, marginTop: 24, marginBottom: 10 },
  sectionTitle: { color: C.ink, fontSize: 14, fontWeight: '800' },
  tryRow: { gap: 10 },
  tryItem: { flex: 1, minHeight: 78, alignItems: 'center', justifyContent: 'center', gap: 7, paddingHorizontal: 8, paddingVertical: 10, borderWidth: 1, borderStyle: 'dashed', borderColor: C.border, borderRadius: 16, backgroundColor: C.surface },
  tryText: { color: C.ink, fontSize: 10, fontWeight: '700', textAlign: 'center' },
  cta: { minHeight: IrbidbookButtonSizes.standard, marginTop: 12, alignItems: 'center', justifyContent: 'center', gap: 8, paddingHorizontal: 14, borderRadius: 16, backgroundColor: OLIVE },
  ctaText: { color: C.white, fontSize: 12, fontWeight: '800', textAlign: 'center' },
  faq: { marginBottom: 10, padding: 15, borderRadius: 16, backgroundColor: C.surface },
  faqHead: { minHeight: 24, alignItems: 'center', justifyContent: 'space-between', gap: 10 },
  faqQuestion: { flex: 1, minWidth: 0, color: C.ink, fontSize: 11, fontWeight: '700', lineHeight: 17 },
  plus: { width: 24, height: 24, flexShrink: 0, color: C.inkSoft, fontSize: 19, lineHeight: 24, textAlign: 'center', textAlignVertical: 'center' },
  faqAnswer: { marginTop: 8, color: C.inkSoft, fontSize: 10, lineHeight: 17 },
  contact: { padding: 16, borderRadius: 16, backgroundColor: C.surface },
  contactNote: { marginBottom: 9, color: C.inkSoft, fontSize: 10, lineHeight: 16 },
  inputLabel: { marginTop: 7, color: C.inkSoft, fontSize: 10, fontWeight: '700' },
  input: { minHeight: 40, marginTop: 8, paddingHorizontal: 11, borderWidth: 1, borderColor: C.border, borderRadius: 10, backgroundColor: C.white, color: C.ink, fontSize: 12, fontFamily: AppFont.regular },
  messageInput: { minHeight: 80, paddingTop: 10, textAlignVertical: 'top' },
  send: { minHeight: IrbidbookButtonSizes.standard, marginTop: 9, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 8, borderRadius: 16, backgroundColor: OLIVE },
  error: { marginTop: 8, color: C.clay, fontSize: 10, lineHeight: 15 },
  sent: { marginTop: 8, padding: 8, borderRadius: 9, backgroundColor: C.primarySoft, color: OLIVE, fontSize: 10, lineHeight: 15 },
  policyList: { marginTop: 20 },
  policyTitle: { flex: 1, minWidth: 0, alignItems: 'center', gap: 8 },
  giftNote: { alignItems: 'center', gap: 11, marginTop: 12, padding: 16, borderRadius: 16, backgroundColor: C.claySoft },
  giftText: { flex: 1 },
});
