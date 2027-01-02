import { StyleSheet, Text as NativeText, type StyleProp, type TextProps, type TextStyle } from 'react-native';

import { fontForWeight } from '@/constants/app-fonts';

function withAppFont(style: StyleProp<TextStyle>) {
  const flattenedStyle = StyleSheet.flatten(style);
  if (flattenedStyle?.fontFamily) return style;

  return [
    style,
    {
      fontFamily: fontForWeight(flattenedStyle?.fontWeight),
      fontWeight: 'normal' as const,
    },
  ];
}

export function AppText({ style, ...props }: TextProps) {
  return <NativeText {...props} style={withAppFont(style)} />;
}
