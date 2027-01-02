// Cities and categories: /api/admin/catalog
import { API_BASE_URL } from './adminApi';

async function request(path: string, init: RequestInit = {}) {
  const headers: Record<string, string> = {
    Authorization: `Bearer ${localStorage.getItem('ib-authToken') ?? ''}`,
  };
  // For file uploads the browser sets the Content-Type itself
  if (typeof init.body === 'string') headers['Content-Type'] = 'application/json';
  const res = await fetch(`${API_BASE_URL}${path}`, { ...init, headers });
  if (res.status === 409) throw new Error('لا يمكن الحذف: في مزودي خدمة مربوطين بهذا التصنيف.');
  if (!res.ok) throw new Error(`فشل الطلب (${res.status})`);
  return res.json().catch(() => ({}));
}

const send = (method: string, path: string, body: unknown) =>
  request(`/api/admin/catalog/${path}`, { method, body: JSON.stringify(body) });

export async function listCities() {
  const rows = await request('/api/admin/catalog/cities');
  return rows.map((c: any) => ({
    id: c.id,
    name: c.nameAr,
    nameEn: c.nameEn,
    status: c.isActive ? 'نشطة' : 'غير نشطة',
  }));
}

export async function saveCity(
  city: { id?: number; name: string; nameEn: string; active: boolean },
) {
  const body = { nameAr: city.name, nameEn: city.nameEn, isActive: city.active };
  if (city.id) return send('PUT', `cities/${city.id}`, body);
  const created = await send('POST', 'cities', body);
  if (!city.active) await send('PUT', `cities/${created.id}`, body);
}

export async function listCategories() {
  const rows = await request('/api/admin/catalog/categories');
  return rows.map((c: any) => ({
    id: c.id,
    name: c.nameAr,
    nameEn: c.nameEn,
    icon: c.icon || 'bag',
    iconImage: c.iconImageUrl ? `${API_BASE_URL}${c.iconImageUrl}` : '',
    status: c.isActive ? 'نشط' : 'موقوف',
    merchants: 0,
  }));
}

async function imageUrl(image: string) {
  if (!image) return null;
  if (!image.startsWith('data:')) return image.replace(API_BASE_URL, '');
  const form = new FormData();
  form.append('file', await (await fetch(image)).blob(), 'icon');
  const uploaded = await request('/api/admin/uploads/categories', { method: 'POST', body: form });
  return uploaded.url as string;
}

export async function saveCategory(
  category: { id?: number; name: string; nameEn: string; icon: string; iconImage?: string; active: boolean },
) {
  const body = {
    nameAr: category.name,
    nameEn: category.nameEn,
    icon: category.icon,
    iconImageUrl: category.icon === 'custom' ? await imageUrl(category.iconImage ?? '') : null,
    isActive: category.active,
  };
  if (category.id) return send('PUT', `categories/${category.id}`, body);
  const created = await send('POST', 'categories', body);
  if (!category.active) await send('PUT', `categories/${created.id}`, body);
}

export const deleteCatalogItem = (type: 'cities' | 'categories', id: number) =>
  request(`/api/admin/catalog/${type}/${id}`, { method: 'DELETE' });
