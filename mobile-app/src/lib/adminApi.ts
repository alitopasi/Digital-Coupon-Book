// Backend API integration layer for admin account management.
// Configure VITE_API_BASE_URL in your .env file when connecting the backend:
//   VITE_API_BASE_URL=http://localhost:3000
// Expected backend endpoints:
//   POST   /api/admins              body: { email, phone, password }
//   PATCH  /api/admins/:id/status   body: { status: 'active' | 'suspended' }
//   DELETE /api/admins/:id
//   POST   /api/auth/forgot-password body: { email }

import type { AdminAccount } from './types';

export type CreateAdminPayload = {
  email: string;
  phone: string;
  password: string;
};

export type ApiResult<T> = {
  ok: boolean;
  mode: 'api' | 'demo';
  data?: T;
  error?: string;
};

const rawBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '';
export const API_BASE_URL = rawBaseUrl.replace(/\/+$/, '');
export const isBackendConnected = Boolean(API_BASE_URL);

const getAuthHeaders = (): Record<string, string> => {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  try {
    const token = localStorage.getItem('ib-authToken');
    if (token) headers.Authorization = `Bearer ${token}`;
  } catch {
    // Ignore storage access errors in restricted environments.
  }
  return headers;
};

export async function createAdminApi(
  payload: CreateAdminPayload
): Promise<ApiResult<Partial<AdminAccount>>> {
  if (!isBackendConnected) {
    return {
      ok: true,
      mode: 'demo',
      data: {
        id: Date.now(),
        email: payload.email,
        phone: payload.phone,
        password: payload.password,
        role: 'أدمن',
        status: 'نشط',
        createdAt: new Date().toLocaleDateString('ar-JO'),
      },
    };
  }

  try {
    const response = await fetch(`${API_BASE_URL}/api/admins`, {
      method: 'POST',
      headers: getAuthHeaders(),
      body: JSON.stringify({
        email: payload.email,
        phone: payload.phone,
        password: payload.password,
      }),
    });

    const body = await response.json().catch(() => ({}));
    if (!response.ok) {
      return {
        ok: false,
        mode: 'api',
        error: body?.message || 'تعذر إنشاء حساب الأدمن عبر الخادم.',
      };
    }

    return {
      ok: true,
      mode: 'api',
      data: {
        id: body?.id ?? body?.admin?.id ?? Date.now(),
        email: body?.email ?? body?.admin?.email ?? payload.email,
        phone: body?.phone ?? body?.admin?.phone ?? payload.phone,
        password: payload.password,
        role: body?.role ?? body?.admin?.role ?? 'أدمن',
        status: 'نشط',
        createdAt: body?.createdAt ?? body?.admin?.createdAt ?? new Date().toLocaleDateString('ar-JO'),
      },
    };
  } catch {
    return {
      ok: false,
      mode: 'api',
      error: 'تعذر الاتصال بالخادم. يرجى التحقق من رابط الـ Backend والمحاولة مرة أخرى.',
    };
  }
}

export async function toggleAdminStatusApi(
  id: number | string,
  nextStatus: 'نشط' | 'موقوف'
): Promise<ApiResult<null>> {
  if (!isBackendConnected) {
    return { ok: true, mode: 'demo', data: null };
  }

  try {
    const response = await fetch(`${API_BASE_URL}/api/admins/${encodeURIComponent(String(id))}/status`, {
      method: 'PATCH',
      headers: getAuthHeaders(),
      body: JSON.stringify({ status: nextStatus === 'نشط' ? 'active' : 'suspended' }),
    });
    if (!response.ok) {
      const body = await response.json().catch(() => ({}));
      return { ok: false, mode: 'api', error: body?.message || 'تعذر تحديث حالة الأدمن.' };
    }
    return { ok: true, mode: 'api', data: null };
  } catch {
    return { ok: false, mode: 'api', error: 'تعذر الاتصال بالخادم.' };
  }
}

export async function deleteAdminApi(id: number | string): Promise<ApiResult<null>> {
  if (!isBackendConnected) {
    return { ok: true, mode: 'demo', data: null };
  }

  try {
    const response = await fetch(`${API_BASE_URL}/api/admins/${encodeURIComponent(String(id))}`, {
      method: 'DELETE',
      headers: getAuthHeaders(),
    });
    if (!response.ok) {
      const body = await response.json().catch(() => ({}));
      return { ok: false, mode: 'api', error: body?.message || 'تعذر حذف حساب الأدمن.' };
    }
    return { ok: true, mode: 'api', data: null };
  } catch {
    return { ok: false, mode: 'api', error: 'تعذر الاتصال بالخادم.' };
  }
}

export async function requestPasswordResetApi(
  email: string
): Promise<ApiResult<null>> {
  if (!isBackendConnected) {
    return { ok: true, mode: 'demo', data: null };
  }

  try {
    const response = await fetch(`${API_BASE_URL}/api/auth/forgot-password`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email }),
    });
    const body = await response.json().catch(() => ({}));
    if (!response.ok) {
      return {
        ok: false,
        mode: 'api',
        error: body?.message || 'تعذر إرسال رابط استعادة كلمة المرور.',
      };
    }
    return { ok: true, mode: 'api', data: null };
  } catch {
    return {
      ok: false,
      mode: 'api',
      error: 'تعذر الاتصال بالخادم. يرجى التحقق من رابط الـ Backend والمحاولة مرة أخرى.',
    };
  }
}
