import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';

export default function PolicyLayout({ title, sections }: { title: string; sections: { title: string; body: string }[] }) {
  const { isRTL } = useLanguage();
  const align = { textAlign: isRTL ? 'right' as const : 'left' as const };
  return <SafeAreaView style={styles.safe} edges={['top', 'bottom']}>
    <View style={[styles.header, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
      <Pressable accessibilityRole="button" accessibilityLabel={isRTL ? 'رجوع' : 'Back'} onPress={() => router.back()} style={styles.back}>
        <Ionicons name={isRTL ? 'chevron-forward' : 'chevron-back'} size={23} color={C.ink} />
      </Pressable>
      <Text style={styles.title}>{title}</Text><View style={styles.back} />
    </View>
    <ScrollView contentContainerStyle={styles.content}>
      <View style={[styles.hero, { alignItems: isRTL ? 'flex-end' : 'flex-start' }]}>
        <Ionicons name="document-text-outline" size={26} color={C.surface} />
        <Text style={[styles.heroTitle, align]}>{title}</Text>
      </View>
      {sections.map((section, index) => <View key={section.title} style={styles.card}>
        <Text style={[styles.number, align]}>{String(index + 1).padStart(2, '0')}</Text>
        <Text style={[styles.heading, align]}>{section.title}</Text>
        <Text style={[styles.body, align]}>{section.body}</Text>
      </View>)}
    </ScrollView>
  </SafeAreaView>;
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: C.paper },
  header: { height: 54, alignItems: 'center', paddingHorizontal: 14 },
  back: { width: 40, height: 40, alignItems: 'center', justifyContent: 'center' },
  title: { flex: 1, textAlign: 'center', color: C.ink, fontSize: 17, fontWeight: '700' },
  content: { paddingHorizontal: 20, paddingTop: 14, paddingBottom: 32, gap: 14 },
  hero: { backgroundColor: C.olive, borderRadius: 18, paddingHorizontal: 20, paddingVertical: 22, gap: 9 },
  heroTitle: { color: C.surface, fontSize: 21, fontWeight: '700' },
  card: { backgroundColor: C.surface, borderRadius: 16, padding: 18, gap: 8 },
  number: { color: C.olive, fontSize: 12, fontWeight: '700' },
  heading: { color: C.ink, fontSize: 17, fontWeight: '700' },
  body: { color: C.inkSoft, fontSize: 15, lineHeight: 25 },
});
