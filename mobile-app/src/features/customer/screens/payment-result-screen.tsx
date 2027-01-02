import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';

export default function PaymentResultScreen() {
  const { status } = useLocalSearchParams<{ status?: string }>();
  const cancelled = status === 'cancelled';
  const { isRTL } = useLanguage();
  const t = (ar: string, en: string) => isRTL ? ar : en;
  return (
    <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
      <View style={styles.content}>
        <View style={styles.icon}>
          <Ionicons name={cancelled ? 'close-circle-outline' : 'alert-circle-outline'} size={40} color={C.clay} />
        </View>
        <Text style={styles.title}>{cancelled ? t('تم إلغاء الدفع', 'Payment cancelled') : t('تعذّر إتمام الدفع', 'Payment failed')}</Text>
        <Text style={styles.description}>{cancelled
          ? t('لم يكتمل الطلب ولم يُضف دفتر إلى كتبك. يمكنك العودة لإتمام الشراء.', 'Your order was not completed and no book was added. You can return to checkout.')
          : t('لم يتم تأكيد الدفع، ولم يُضف دفتر إلى كتبك. عُد إلى صفحة الدفع وحاول مرة أخرى.', 'Payment was not confirmed, so no book was added. Return to checkout and try again.')}</Text>
        <Pressable accessibilityRole="button" onPress={() => router.back()} style={styles.primary}>
          <Text style={styles.primaryText}>{t('العودة إلى الدفع', 'Return to checkout')}</Text>
        </Pressable>
        <Pressable accessibilityRole="button" onPress={() => router.replace('/tabs')} style={styles.secondary}>
          <Text style={styles.secondaryText}>{t('العودة إلى الرئيسية', 'Back to home')}</Text>
        </Pressable>
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  content: { flex: 1, justifyContent: 'center', alignItems: 'center', padding: 24, gap: 14 },
  icon: { width: 88, height: 88, borderRadius: 44, backgroundColor: C.claySoft, alignItems: 'center', justifyContent: 'center' },
  title: { color: C.ink, fontSize: 22, fontWeight: '700', textAlign: 'center' },
  description: { color: C.inkSoft, fontSize: 14, lineHeight: 22, textAlign: 'center', marginBottom: 12 },
  primary: { width: '100%', minHeight: IrbidbookButtonSizes.standard, borderRadius: 16, backgroundColor: C.olive, alignItems: 'center', justifyContent: 'center' },
  primaryText: { color: C.surface, fontSize: 15, fontWeight: '700' },
  secondary: { padding: 12 },
  secondaryText: { color: C.inkSoft, fontSize: 14, fontWeight: '600' },
});
