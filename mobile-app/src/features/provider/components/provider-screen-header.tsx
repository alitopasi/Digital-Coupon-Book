import { Pressable, StyleSheet, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';

export function ProviderScreenHeader({ title }: { title: string }) {
  const { language, isRTL, toggleLanguage } = useLanguage();
  const ar = language === 'ar';
  return (
    <View style={[styles.row, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
      <Text style={[styles.title, { textAlign: isRTL ? 'right' : 'left' }]}>{title}</Text>
      <Pressable accessibilityRole="button" accessibilityLabel={ar ? 'تغيير اللغة' : 'Change language'} onPress={toggleLanguage} style={styles.languageButton}>
        <Text style={styles.languageText}>{ar ? 'English' : 'العربية'}</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { minHeight: 40, alignItems: 'center', justifyContent: 'space-between', gap: 8 },
  title: { flex: 1, color: C.ink, fontSize: 22, fontWeight: '800' },
  languageButton: { minWidth: 40, minHeight: 40, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 10, borderRadius: 20, borderWidth: 1, borderColor: C.border, backgroundColor: C.paper },
  languageText: { color: C.primaryPressed, fontSize: 12, fontWeight: '700' },
});
