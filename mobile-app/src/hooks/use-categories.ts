import { useFocusEffect } from 'expo-router';
import { useCallback, useState } from 'react';

// Set in mobile-app/.env, for example: EXPO_PUBLIC_API_URL=http://192.168.1.5:5121
const API_URL = process.env.EXPO_PUBLIC_API_URL ?? 'http://localhost:5121';

export type ApiCategory = { id: string; nameAr: string; nameEn: string };

// Loads categories from the backend every time the screen is opened.
// Returns null until loaded, or if the server cannot be reached.
export function useCategories() {
  const [categories, setCategories] = useState<ApiCategory[] | null>(null);

  useFocusEffect(useCallback(() => {
    let active = true;
    fetch(`${API_URL}/api/categories`)
      .then((res) => (res.ok ? res.json() : Promise.reject(new Error(`${res.status}`))))
      .then((rows: any[]) => {
        if (!active) return;
        setCategories(rows.filter((c) => c.isActive !== false).map((c) => ({
          id: String(c.id),
          nameAr: c.nameAr ?? c.name ?? '',
          nameEn: c.nameEn ?? c.name ?? '',
        })));
      })
      .catch((error) => console.warn('Categories failed to load:', error.message));
    return () => { active = false; };
  }, []));

  return categories;
}

// The sample books still use fixed keys, so match a server category by its English name
export const categoryKey = (c: ApiCategory, keys: Record<string, string>) =>
  keys[c.nameEn.trim().toLowerCase().replace('é', 'e')] ?? `server-${c.id}`;
