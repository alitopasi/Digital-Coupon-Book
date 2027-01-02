import {
    createContext,
    useContext,
    useMemo,
    useState,
    type ReactNode,
} from 'react';

import { ar } from './ar';
import { en } from './en';

export type Language = 'ar' | 'en';
export type TranslationKey = keyof typeof ar;

type LanguageContextValue = {
  language: Language;
  isRTL: boolean;
  setLanguage: (language: Language) => void;
  toggleLanguage: () => void;
  t: (key: TranslationKey) => string;
};

const LanguageContext = createContext<LanguageContextValue | undefined>(
  undefined,
);

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState<Language>('ar');

  const value = useMemo<LanguageContextValue>(() => {
    return {
      language,
      isRTL: language === 'ar',
      setLanguage,
      toggleLanguage: () => {
        setLanguage((currentLanguage) =>
          currentLanguage === 'ar' ? 'en' : 'ar',
        );
      },
      t: (key) => (language === 'ar' ? ar[key] : en[key]),
    };
  }, [language]);

  return (
    <LanguageContext.Provider value={value}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  const context = useContext(LanguageContext);

  if (!context) {
    throw new Error('useLanguage must be used inside LanguageProvider');
  }

  return context;
}