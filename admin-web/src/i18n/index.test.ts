// @vitest-environment jsdom
import { describe, expect, it } from 'vitest';
import { toEnglish, translateVisibleText } from './index';

describe('translateVisibleText', () => {
  it('translates the first-time setup and destructive confirmation copy', () => {
    expect(toEnglish('متابعة إعداد الحساب')).toBe('Continue account setup');
    expect(toEnglish('هل تريد حذف التاجر «مقهى إربد» والقسائم المرتبطة به؟'))
      .toBe('Delete merchant “مقهى إربد” and its linked vouchers?');
    expect(toEnglish('هل تريد حذف الكتاب «عروض إربد» وقسائمه المرتبطة؟'))
      .toBe('Delete book “عروض إربد” and its linked vouchers?');
  });

  it('translates the clarified offer, notification, and voucher labels', () => {
    expect(toEnglish('قيمة العرض')).toBe('Offer value');
    expect(toEnglish('إعلانات الصفحة الرئيسية')).toBe('Homepage ads');
    expect(toEnglish('مرات الاستخدام لكل عميل (حد أقصى)')).toBe('Maximum uses per customer');
    expect(toEnglish('رقم عملية الدفع')).toBe('Payment transaction number');
  });

  it('translates common validation, quota, and content labels without Arabic leftovers', () => {
    expect(toEnglish('يرجى كتابة سبب الاسترداد.')).toBe('Enter a refund reason.');
    expect(toEnglish('حالة المطالبة')).toBe('Claim status');
    expect(toEnglish('قيمة العرض')).toBe('Offer value');
    expect(toEnglish('شريحة جديدة')).toBe('New banner');
    expect(toEnglish('وصلت الحصة إلى 100٪ — بيعت بالكامل')).toBe('Quota reached 100% — fully used');
  });

  it('does not keep mutating select options when observed DOM changes are translated', async () => {
    const root = document.createElement('div');
    const select = document.createElement('select');
    const option = document.createElement('option');
    option.textContent = 'كل الكتب';
    select.append(option);
    root.append(select);

    // Capture the original Arabic label before switching the translation to English.
    translateVisibleText(root, false);

    let observerCallbacks = 0;
    let observer: MutationObserver;
    observer = new MutationObserver(() => {
      observerCallbacks += 1;
      // Bound the test even if a regression reintroduces the observer loop.
      if (observerCallbacks >= 4) {
        observer.disconnect();
        return;
      }
      translateVisibleText(root, true);
    });
    observer.observe(root, { childList: true, subtree: true });

    // Simulate a React child-list update while the observer is active.
    root.append(document.createElement('span'));
    await new Promise((resolve) => setTimeout(resolve, 0));
    observer.disconnect();

    expect(option.textContent).toBe('All books');
    expect(observerCallbacks).toBe(1);
  });

  it('keeps reused React text nodes in the selected language after their source changes', () => {
    const root = document.createElement('div');
    const text = document.createTextNode('الرئيسية');
    root.append(text);

    translateVisibleText(root, true);
    expect(text.textContent).toBe('Main');
    text.textContent = 'الإعدادات'; // React can update the same text node.
    translateVisibleText(root, true);
    expect(text.textContent).toBe('Settings');
    translateVisibleText(root, false);
    expect(text.textContent).toBe('الإعدادات');
  });

  it('keeps reused options and attributes in sync with their new Arabic source', () => {
    const root = document.createElement('div');
    const input = document.createElement('input');
    input.setAttribute('placeholder', 'ابحث في لوحة الإدارة...');
    const option = document.createElement('option');
    option.textContent = 'كل الكتب';
    const select = document.createElement('select');
    select.append(option);
    root.append(input, select);

    translateVisibleText(root, true);
    input.setAttribute('placeholder', 'اسم المتجر');
    option.textContent = 'كل التجار';
    translateVisibleText(root, true);
    expect(input.getAttribute('placeholder')).toBe('Store Name');
    expect(option.textContent).toBe('All merchants');
    translateVisibleText(root, false);
    expect(input.getAttribute('placeholder')).toBe('اسم المتجر');
    expect(option.textContent).toBe('كل التجار');
  });
});
