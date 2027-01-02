import type { TextStyle } from 'react-native';

export const AppFont = {
  thin: 'IBMPlexSansArabic_100Thin',
  extraLight: 'IBMPlexSansArabic_200ExtraLight',
  light: 'IBMPlexSansArabic_300Light',
  regular: 'IBMPlexSansArabic_400Regular',
  medium: 'IBMPlexSansArabic_500Medium',
  semiBold: 'IBMPlexSansArabic_600SemiBold',
  bold: 'IBMPlexSansArabic_700Bold',
} as const;

export function fontForWeight(weight?: TextStyle['fontWeight']) {
  if (weight === 'bold') return AppFont.bold;
  const numericWeight = typeof weight === 'number' ? weight : Number(weight);
  if (numericWeight >= 700) return AppFont.bold;
  if (numericWeight >= 600) return AppFont.semiBold;
  if (numericWeight >= 500) return AppFont.medium;
  if (numericWeight >= 400) return AppFont.regular;
  if (numericWeight >= 300) return AppFont.light;
  if (numericWeight >= 200) return AppFont.extraLight;
  if (numericWeight >= 100) return AppFont.thin;
  return AppFont.regular;
}
