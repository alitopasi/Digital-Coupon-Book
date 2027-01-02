import { createContext, useContext, useMemo, useState, type ReactNode } from 'react';

type AuthContextValue = {
  isAuthenticated: boolean;
  phone: string;
  name: string;
  email: string;
  updateProfile: (name: string, email: string) => void;
  deleteAccount: () => void;
  signIn: (phone: string) => void;
  signOut: () => void;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [phone, setPhone] = useState('');
  const [profiles, setProfiles] = useState<Record<string, { name: string; email: string }>>({});
  const value = useMemo<AuthContextValue>(() => ({
    isAuthenticated: phone.length > 0,
    phone,
    name: profiles[phone]?.name ?? '',
    email: profiles[phone]?.email ?? '',
    updateProfile: (name, email) => {
      if (phone) setProfiles((current) => ({ ...current, [phone]: { name, email } }));
    },
    deleteAccount: () => {
      setProfiles((current) => {
        const next = { ...current };
        delete next[phone];
        return next;
      });
      setPhone('');
    },
    signIn: setPhone,
    signOut: () => setPhone(''),
  }), [phone, profiles]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider');
  return context;
}
