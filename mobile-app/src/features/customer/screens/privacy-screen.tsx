import PolicyLayout from './policy-layout';
import { useLanguage } from '@/i18n/LanguageProvider';

export default function PrivacyScreen() {
  const { isRTL } = useLanguage();
  const t = (ar: string, en: string) => isRTL ? ar : en;
  return <PolicyLayout title={t('سياسة الخصوصية', 'Privacy policy')} sections={[
    { title: t('بيانات الحساب', 'Account data'), body: t('تتضمن بيانات الحساب رقم الهاتف والاسم والبريد الإلكتروني عند إدخالهما، وإعداد اللغة.', 'Account data includes your phone number, name and email when provided, and language preference.') },
    { title: t('الطلبات والاستخدام', 'Orders and usage'), body: t('ترتبط بيانات الدفاتر والطلبات واستخدام الكوبونات بحسابك لعرضها في التطبيق.', 'Books, orders and coupon usage are associated with your account to display them in the app.') },
    { title: t('بيانات الدفع', 'Payment data'), body: t('يجب معالجة بيانات البطاقة عبر بوابة الدفع المخصصة. لا تخزن بيانات البطاقة الكاملة في التطبيق.', 'Card details must be processed through the payment gateway. Full card details must not be stored in the app.') },
    { title: t('حقوق الحساب', 'Account rights'), body: t('يمكنك تعديل بيانات حسابك أو طلب حذفها من صفحة حسابي.', 'You can edit your account details or request their deletion from My Profile.') },
  ]} />;
}
