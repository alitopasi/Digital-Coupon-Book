// @vitest-environment jsdom
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MAX_IMAGE_DATA_URL_LENGTH, MAX_UPLOAD_FILE_BYTES, prepareImageDataUrl } from './imageUpload';

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe('prepareImageDataUrl', () => {
  it('rejects images over the upload size limit before decoding', async () => {
    const decode = vi.fn();
    vi.stubGlobal('createImageBitmap', decode);
    const file = new File([new Uint8Array(MAX_UPLOAD_FILE_BYTES + 1)], 'large.png', { type: 'image/png' });

    await expect(prepareImageDataUrl(file)).rejects.toThrow('12 MB');
    expect(decode).not.toHaveBeenCalled();
  });

  it('resizes and compresses an image into a bounded WebP data URL', async () => {
    const bitmap = { width: 2400, height: 1200, close: vi.fn() };
    vi.stubGlobal('createImageBitmap', vi.fn().mockResolvedValue(bitmap));
    const drawImage = vi.fn();
    const getContext = vi.spyOn(HTMLCanvasElement.prototype, 'getContext')
      .mockReturnValue({ drawImage } as unknown as CanvasRenderingContext2D);
    const encoded = `data:image/webp;base64,${'a'.repeat(MAX_IMAGE_DATA_URL_LENGTH + 5)}`;
    const toDataURL = vi.spyOn(HTMLCanvasElement.prototype, 'toDataURL')
      .mockReturnValueOnce(encoded)
      .mockReturnValue('data:image/webp;base64,small');

    const file = new File(['test image'], 'photo.png', { type: 'image/png' });
    const result = await prepareImageDataUrl(file);

    expect(result).toBe('data:image/webp;base64,small');
    expect(result.length).toBeLessThanOrEqual(MAX_IMAGE_DATA_URL_LENGTH);
    expect(drawImage.mock.calls[0]).toEqual([bitmap, 0, 0, 1280, 640]);
    expect(toDataURL).toHaveBeenNthCalledWith(1, 'image/webp', 0.82);
    expect(toDataURL).toHaveBeenNthCalledWith(2, 'image/webp', 0.72);
    expect(bitmap.close).toHaveBeenCalledOnce();
    expect(getContext).toHaveBeenCalledTimes(2);
  });
});
