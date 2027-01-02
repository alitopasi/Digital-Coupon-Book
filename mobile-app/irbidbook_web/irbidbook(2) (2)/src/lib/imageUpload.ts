export const MAX_UPLOAD_FILE_BYTES = 12 * 1024 * 1024;
export const MAX_IMAGE_DATA_URL_LENGTH = 500_000;
const MAX_IMAGE_EDGE = 1280;

export async function prepareImageDataUrl(file: File): Promise<string> {
  if (!file.type.toLowerCase().startsWith('image/')) {
    throw new Error('The selected file is not an image.');
  }
  if (file.size > MAX_UPLOAD_FILE_BYTES) {
    throw new Error('The image is larger than 12 MB.');
  }
  if (typeof createImageBitmap !== 'function') {
    throw new Error('This browser cannot process the image.');
  }

  const bitmap = await createImageBitmap(file);
  try {
    if (bitmap.width < 1 || bitmap.height < 1) {
      throw new Error('The image has invalid dimensions.');
    }

    let scale = Math.min(1, MAX_IMAGE_EDGE / bitmap.width, MAX_IMAGE_EDGE / bitmap.height);
    let quality = 0.82;
    const canvas = document.createElement('canvas');

    for (let attempt = 0; attempt < 7; attempt += 1) {
      canvas.width = Math.max(1, Math.round(bitmap.width * scale));
      canvas.height = Math.max(1, Math.round(bitmap.height * scale));
      const context = canvas.getContext('2d');
      if (!context) throw new Error('Could not create an image canvas.');

      context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
      const dataUrl = canvas.toDataURL('image/webp', quality);
      if (dataUrl.length <= MAX_IMAGE_DATA_URL_LENGTH) return dataUrl;

      if (quality > 0.55) quality = Math.max(0.55, quality - 0.1);
      else scale *= 0.75;
    }

    throw new Error('The compressed image is still too large.');
  } finally {
    bitmap.close();
  }
}
