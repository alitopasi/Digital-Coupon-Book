import PolicyLayout from './policy-layout';
import { useLanguage } from '@/i18n/LanguageProvider';

export default function TermsScreen() {
  const { isRTL } = useLanguage();
  const t = (ar: string, en: string) => isRTL ? ar : en;
  return <PolicyLayout title={t('الشروط والأحكام', 'Terms and conditions')} sections={[
    { title: t('الشراء والصلاحية', 'Purchase and validity'), body: t('تبدأ صلاحية الدفتر من تاريخ تأكيد الشراء. تظهر مدة الصلاحية والسعر في تفاصيل العرض قبل الدفع.', 'Book validity starts on the confirmed purchase date. The price and validity period are shown before payment.') },
    { title: t('استخدام الكوبونات', 'Coupon use'), body: t('لكل كوبون عدد استخدامات محدد وشروط خاصة بالمزوّد. تنتهي الاستخدامات المتبقية عند انتهاء صلاحية الدفتر.', 'Each coupon has a limited number of uses and provider terms. Remaining uses expire when the book expires.') },
    { title: t('الإهداء والاسترجاع', 'Gifts and refunds'), body: t('تُرسل الهدية إلى الرقم المحدد ولا يمكن تحويلها مجددًا. لا يُسترجع الشراء الناجح إلا عند وجود خطأ في الدفع.', 'Gifts go to the specified number and cannot be transferred again. Successful purchases are not refundable except for payment errors.') },
    { title: t('الالتزام بالشروط', 'Following the terms'), body: t('تُطبّق الشروط الموضّحة لكل عرض، وقد يُرفض الكوبون عند انتهاء صلاحيته أو استنفاد استخداماته.', 'Follow the terms shown for each offer. A coupon may be declined if it has expired or has no uses left.') },
  ]} />;
}
