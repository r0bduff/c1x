const LONG_SIDE = 2048;
const MAX_BYTES = 3 * 1024 * 1024;

/**
 * A photo redrawn as a JPEG of at most 2,048 px on its long side and 3 MB (EP-Site-Shell/ST-17 Req 5). Redrawing keeps the
 * pixels only, so the location a phone saves inside a photo goes. Rejects for a file the browser can't open.
 */
export async function toJpeg(file: Blob): Promise<Blob> {
  const image = await createImageBitmap(file, { imageOrientation: 'from-image' });
  const scale = Math.min(1, LONG_SIDE / Math.max(image.width, image.height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(image.width * scale));
  canvas.height = Math.max(1, Math.round(image.height * scale));
  const draw = canvas.getContext('2d')!;
  draw.fillStyle = 'white'; // a see-through picture would turn black as a JPEG
  draw.fillRect(0, 0, canvas.width, canvas.height);
  draw.drawImage(image, 0, 0, canvas.width, canvas.height);
  image.close();
  for (const quality of [0.85, 0.7, 0.55, 0.4]) {
    const jpeg = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', quality));
    if (jpeg && jpeg.size <= MAX_BYTES) return jpeg;
  }
  throw new Error('The photo could not be made small enough');
}
